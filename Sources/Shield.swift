import Foundation

/// Keeps secrets out of what is sent, and keeps blocks the model must not touch byte-for-byte intact.
enum Shield {
    static func rx(_ p: String, _ o: NSRegularExpression.Options = []) -> NSRegularExpression {
        try! NSRegularExpression(pattern: p, options: o)
    }

    // Each entry: pattern, and the capture group that holds the secret.
    private static let secrets: [(NSRegularExpression, Int)] = [
        (rx("-----BEGIN [A-Z ]*PRIVATE KEY-----[\\s\\S]*?(?:-----END [A-Z ]*PRIVATE KEY-----|$)"), 0),
        (rx("\\beyJ[A-Za-z0-9_-]{8,}\\.[A-Za-z0-9_-]{8,}(?:\\.[A-Za-z0-9_-]*)?"), 0),
        (rx("\\b(?:sk|pk|rk)[-_][A-Za-z0-9_-]{16,}|\\bgh[pousr]_[A-Za-z0-9]{20,}|\\bgithub_pat_[A-Za-z0-9_]{20,}|\\bglpat-[A-Za-z0-9_-]{16,}|\\b(?:AKIA|ASIA)[A-Z0-9]{16}\\b|\\bxox[a-z]-[A-Za-z0-9-]{10,}|\\bAIza[A-Za-z0-9_-]{30,}|\\bGOCSPX-[A-Za-z0-9_-]{10,}"), 0),
        (rx("://[^\\s/:@]+:([^\\s/@]+)@"), 1),
        (rx("\\bBearer\\s+([A-Za-z0-9._~+/=-]{12,})", .caseInsensitive), 1),
        // PASSWORD=..., "smtp_password": "...", api key: ...
        (rx("[\\w-]*(?:passwo?r?d|passwd|parol|şifrə|sifre|secret|token|api[_-]?key|access[_-]?key|private[_-]?key|credential)[\\w-]*[\"'`]?\\s*(?:[:=]|=>)\\s*(\"[^\"\\n]{4,}\"|'[^'\\n]{4,}'|[^\\s\"',;]{4,})", .caseInsensitive), 1),
        // Long mixed random-looking strings.
        (rx("(?<![\\w/.-])(?=[A-Za-z0-9+_-]*[0-9])(?=[A-Za-z0-9+_-]*[a-z])(?=[A-Za-z0-9+_-]*[A-Z])[A-Za-z0-9+_-]{32,}={0,2}(?![\\w/.-])"), 0),
    ]
    private static let blocks: [NSRegularExpression] = [
        rx("<pasted_content[^>]*>[\\s\\S]*?</pasted_content[^>]*>"),
        rx("```[\\s\\S]*?```"),
    ]

    static func redact(_ s: String) -> String {
        var out = s
        for (r, g) in secrets {
            for m in r.matches(in: out, range: NSRange(out.startIndex..., in: out)).reversed() {
                if let range = Range(m.range(at: g), in: out) { out.replaceSubrange(range, with: "[hidden]") }
            }
        }
        return out
    }

    struct Sealed { var text: String; var parts: [String]; var notes: [String] }

    /// Swaps long blocks and secrets for ⟦n⟧ so the model can place them but not see or change them.
    static func seal(_ s: String) -> Sealed {
        var parts: [String] = [], notes: [String] = [], out = s
        func swap(_ range: Range<String.Index>, _ note: (String) -> String) {
            let original = String(out[range])
            if original.contains("⟦") { return }
            parts.append(original)
            notes.append("⟦\(parts.count)⟧ = " + note(original))
            out.replaceSubrange(range, with: "⟦\(parts.count)⟧")
        }
        for r in blocks {
            while let m = r.firstMatch(in: out, range: NSRange(out.startIndex..., in: out)), let range = Range(m.range, in: out) {
                let before = parts.count
                swap(range) { "pasted block, starts with: " + redact(String($0.prefix(400))) }
                if parts.count == before { break }
            }
        }
        for (r, g) in secrets {
            for m in r.matches(in: out, range: NSRange(out.startIndex..., in: out)).reversed() {
                if let range = Range(m.range(at: g), in: out) { swap(range) { _ in "a secret value" } }
            }
        }
        return Sealed(text: out, parts: parts, notes: notes)
    }

    /// Puts the hidden parts back. Returns nil if the model lost, repeated or invented one.
    static func unseal(_ s: String, _ sealed: Sealed) -> String? {
        var out = s
        for (i, _) in sealed.parts.enumerated() where out.components(separatedBy: "⟦\(i + 1)⟧").count != 2 { return nil }
        // Highest first: a sealed block never contains a later token, so order is safe.
        for i in sealed.parts.indices.reversed() {
            out = out.replacingOccurrences(of: "⟦\(i + 1)⟧", with: sealed.parts[i])
        }
        return out
    }

    /// Links, @mentions and a leading /command that were in the draft but are gone from the result.
    static func missing(from draft: String, in result: String) -> [String] {
        var must: [String] = []
        for r in [rx("https?://[^\\s<>\"'⟦⟧]+"), rx("(?<=^|\\s)@[\\w./-]+")] {
            must += r.matches(in: draft, range: NSRange(draft.startIndex..., in: draft)).compactMap { Range($0.range, in: draft).map { String(draft[$0]) } }
        }
        if let m = rx("^\\s*(/[\\w:-]+)(?=\\s|$)").firstMatch(in: draft, range: NSRange(draft.startIndex..., in: draft)),
           let r = Range(m.range(at: 1), in: draft) { must.append(String(draft[r])) }
        return must.map { $0.trimmingCharacters(in: CharacterSet(charactersIn: ".,;:!?)")) }.filter { !result.contains($0) }
    }
}
