import Foundation

let home = FileManager.default.homeDirectoryForCurrentUser.path

struct Failure: LocalizedError { let errorDescription: String?; init(_ s: String) { errorDescription = s } }

/// One `claude` process, started ahead of time and used once. Uses the login Claude Code already has.
final class Worker: @unchecked Sendable { // shared state is guarded by `lock`
    let process = Process(), born = Date()
    private let input = Pipe(), output = Pipe()
    private let lock = NSLock()
    private var buffer = Data(), text = "", more = false
    private var onText: ((String) -> Void)?, onDone: ((Result<String, Error>) -> Void)?

    static let model = "claude-opus-5-6"
    static let binary: String? = ["\(home)/.local/bin/claude", "/opt/homebrew/bin/claude", "/usr/local/bin/claude", "\(home)/.claude/local/claude"]
        .first { FileManager.default.isExecutableFile(atPath: $0) } ?? askShell()

    /// Installed somewhere else (nvm, volta, ...): ask the user's own shell where.
    static func askShell() -> String? {
        let p = Process(), out = Pipe()
        p.executableURL = URL(fileURLWithPath: "/bin/zsh"); p.arguments = ["-lic", "whence -p claude"]
        p.standardInput = FileHandle.nullDevice; p.standardOutput = out; p.standardError = FileHandle.nullDevice
        guard (try? p.run()) != nil else { return nil }
        let text = String(decoding: out.fileHandleForReading.readDataToEndOfFile(), as: UTF8.self)
        return text.split(separator: "\n").map(String.init).last { $0.hasPrefix("/") && FileManager.default.isExecutableFile(atPath: $0) }
    }

    init(language: String) throws {
        guard let bin = Self.binary else { throw Failure("Claude Code was not found (the claude command).") }
        let dir = home + "/Library/Application Support/PromptUntangler"
        try FileManager.default.createDirectory(atPath: dir, withIntermediateDirectories: true)
        process.executableURL = URL(fileURLWithPath: bin)
        process.currentDirectoryURL = URL(fileURLWithPath: dir)
        // No settings, no hooks, nothing saved. No tools: it can only turn text into text.
        process.arguments = ["-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose", "--model", Self.model, "--effort", "low",
                             "--strict-mcp-config", "--setting-sources", "", "--no-session-persistence", "--disable-slash-commands",
                             "--include-partial-messages", "--system-prompt", rules(language: language), "--tools", ""]
        let env = ProcessInfo.processInfo.environment
        process.environment = env.filter { ["HOME", "USER", "LOGNAME", "TMPDIR", "LANG", "HTTPS_PROXY", "HTTP_PROXY", "NO_PROXY"].contains($0.key) }
            .merging(["PATH": "/usr/bin:/bin:/usr/sbin:/sbin:" + (bin as NSString).deletingLastPathComponent]) { $1 }
        process.standardInput = input; process.standardOutput = output; process.standardError = FileHandle.nullDevice
        output.fileHandleForReading.readabilityHandler = { [weak self] h in
            let d = h.availableData
            if d.isEmpty { h.readabilityHandler = nil; self?.finish(.failure(Failure("Claude stopped without an answer. Run `claude` in a terminal and check that you are signed in."))) } else { self?.feed(d) }
        }
        try process.run()
    }

    /// `more`: another message follows, so the process stays.
    func ask(_ message: String, more: Bool = false, onText: @escaping (String) -> Void) async throws -> String {
        try await withCheckedThrowingContinuation { c in
            lock.lock(); text = ""; self.more = more; self.onText = onText; onDone = { c.resume(with: $0) }; lock.unlock()
            var line = try! JSONSerialization.data(withJSONObject: ["type": "user", "message": ["role": "user", "content": message]]); line.append(10)
            do { try input.fileHandleForWriting.write(contentsOf: line) } catch { finish(.failure(Failure("The Claude process has closed, try again."))) }
            DispatchQueue.global().asyncAfter(deadline: .now() + 60) { [weak self] in self?.finish(.failure(Failure("Claude did not answer in time. Check your connection."))) }
        }
    }

    func stop() { if process.isRunning { process.terminate() } }

    private func finish(_ r: Result<String, Error>) {
        lock.lock(); let done = onDone, last = !more; onDone = nil; onText = nil; lock.unlock()
        done?(r)
        if done != nil, last { stop() }
    }

    private func feed(_ d: Data) {
        buffer.append(d)
        while let i = buffer.firstIndex(of: 10) {
            let line = buffer[buffer.startIndex..<i]; buffer = Data(buffer[(i + 1)...])
            guard let j = (try? JSONSerialization.jsonObject(with: line)) as? [String: Any] else { continue }
            if j["type"] as? String == "stream_event" {
                if let t = ((j["event"] as? [String: Any])?["delta"] as? [String: Any])?["text"] as? String { text += t; onText?(text) }
            } else if j["type"] as? String == "result" {
                let r = j["result"] as? String ?? ""
                finish(j["is_error"] as? Bool == true || r.isEmpty ? .failure(Failure("Claude error: " + (r.isEmpty ? "empty answer" : r))) : .success(r))
            }
        }
    }
}

@MainActor
final class Engine {
    static let shared = Engine()
    var language = "same"
    private var spare: Worker?, active: Worker?

    func warm() {
        if let s = spare, s.process.isRunning, Date().timeIntervalSince(s.born) < 1800 { return }
        spare?.stop(); spare = try? Worker(language: language)
    }
    func reset() { spare?.stop(); spare = nil; warm() }
    func cancel() { active?.stop(); active = nil }
    func shutdown() { spare?.stop(); cancel() }

    nonisolated static func message(_ sealed: Shield.Sealed, language: String = "same", category: Category = .named("general"), strength: Strength = .all[0]) -> String {
        var m = field(category, strength)
        if !sealed.notes.isEmpty { m += "<hidden>\n\(sealed.notes.joined(separator: "\n"))\n</hidden>\n\n" }
        return m + strong(strength, category) + "<draft>\n\(sealed.text)\n</draft>\n\nWrite the master prompt for this draft. Output only that message." + (language == "en" ? " Write it in English." : "")
    }

    nonisolated static func sorting(_ sealed: Shield.Sealed) -> String { sortQuestion + "\n\n<draft>\n\(sealed.text)\n</draft>" }

    /// The draft becomes a master prompt. With Auto, `onSort` hears which category it turned out to be.
    func write(_ text: String, as category: Category, _ strength: Strength, onSort: (Category) -> Void = { _ in }, onText: @escaping (String) -> Void = { _ in }) async throws -> String {
        let text = text.trimmingCharacters(in: .whitespacesAndNewlines)
        guard text.count > 1 else { throw Failure("There is no text.") }
        let sealed = Shield.seal(text)
        guard sealed.text.count <= 20_000 else { throw Failure("The text is too long (over 20,000 characters).") }
        var extra = "", category = category
        for _ in 0..<2 {
            let worker: Worker
            if let s = spare, s.process.isRunning, Date().timeIntervalSince(s.born) < 1800 { worker = s; spare = nil } else { worker = try Worker(language: language) }
            active = worker
            if category.isAuto {
                category = .sorted(try await worker.ask(Self.sorting(sealed), more: true) { _ in })
                guard active === worker else { throw Failure("Stopped.") }
                onSort(category)
            }
            let raw = try await worker.ask(Self.message(sealed, language: language, category: category, strength: strength) + extra, onText: onText)
            let body = raw.trimmingCharacters(in: .whitespacesAndNewlines)
            let lost = Shield.missing(from: sealed.text, in: body)
            if lost.isEmpty, let whole = Shield.unseal(body, sealed) { return whole }
            extra = "\n\nImportant: keep each of these exactly once: "
                + (lost + sealed.parts.indices.map { "⟦\($0 + 1)⟧" }).joined(separator: ", ")
        }
        throw Failure("The rewrite lost a link or some code, so I left your text alone.")
    }
}
