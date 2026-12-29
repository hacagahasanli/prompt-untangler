import AppKit

let args = CommandLine.arguments
signal(SIGPIPE, SIG_IGN) // a dead claude process must surface as an error, not kill the app

func runAsync(_ work: @escaping () async throws -> Void) -> Never {
    Task.detached {
        do { try await work(); exit(0) } catch { FileHandle.standardError.write(Data((error.localizedDescription + "\n").utf8)); exit(1) }
    }
    dispatchMain()
}
func option(_ name: String) -> String? { args.firstIndex(of: name).flatMap { $0 + 1 < args.count ? args[$0 + 1] : nil } }

MainActor.assumeIsolated {
    let e = Engine.shared, saved = UserDefaults.standard
    e.language = option("--language") ?? saved.string(forKey: "language") ?? e.language
}

if args.contains("--fix") {
    // Draft on stdin, result on stdout: the same engine as the app, for tests and scripts.
    let draft = String(decoding: FileHandle.standardInput.readDataToEndOfFile(), as: UTF8.self)
    let category = Category.named(option("--category") ?? UserDefaults.standard.string(forKey: "category") ?? "")
    let strength = Strength.named(option("--strength") ?? UserDefaults.standard.string(forKey: "strength") ?? "")
    if args.contains("--dry") { print(category.isAuto ? Engine.sorting(Shield.seal(draft)) : Engine.message(Shield.seal(draft), category: category, strength: strength)); exit(0) }
    runAsync { print(try await Engine.shared.write(draft, as: category, strength, onSort: { FileHandle.standardError.write(Data("category: \($0.id)\n".utf8)) })) }
} else {
    MainActor.assumeIsolated {
        let app = NSApplication.shared, delegate = AppDelegate()
        app.delegate = delegate
        app.setActivationPolicy(.accessory)
        withExtendedLifetime(delegate) { app.run() }
    }
}
