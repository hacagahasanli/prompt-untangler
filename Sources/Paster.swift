import AppKit

/// Optional last step, off by default: put the prompt back where the user was, and press Enter if they asked for that too.
@MainActor
final class Paster {
    static var pasteOn: Bool { get { UserDefaults.standard.bool(forKey: "paste") } set { UserDefaults.standard.set(newValue, forKey: "paste") } }
    static var sendOn: Bool { get { UserDefaults.standard.bool(forKey: "send") } set { UserDefaults.standard.set(newValue, forKey: "send") } }
    static func askPermission() { _ = AXIsProcessTrustedWithOptions([kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: true] as CFDictionary) }

    private static let terminals: Set = ["com.mitchellh.ghostty", "com.apple.Terminal", "com.googlecode.iterm2", "dev.warp.Warp-Stable", "net.kovidgoyal.kitty", "org.alacritty"]
    private var app: NSRunningApplication?, since = Date()

    func remember() { app = NSWorkspace.shared.frontmostApplication; since = Date() }

    /// Returns what to tell the user; empty means "ready, press ⌘V".
    func deliver(draft: String) -> String {
        guard Self.pasteOn, let app else { return "" }
        guard AXIsProcessTrusted() else { return L("Hazırdır. Yapışdırmaq üçün icazə lazımdır", "Ready. Pasting needs your permission") }
        // Only if nothing moved since the shortcut: same app in front, no typing, no clicks. Otherwise it could land in, or wipe, new text.
        let quiet = Date().timeIntervalSince(since) - 0.8
        let idle = [CGEventType.keyDown, .leftMouseDown].map { CGEventSource.secondsSinceLastEventType(.combinedSessionState, eventType: $0) }.min() ?? 0
        guard NSWorkspace.shared.frontmostApplication?.processIdentifier == app.processIdentifier, idle > quiet else { return L("Hazırdır, sən işlədiyin üçün yapışdırmadım", "Ready. You were busy, so I didn't paste") }
        let id = app.bundleIdentifier ?? ""
        var keys: [(CGKeyCode, CGEventFlags)] = []
        if Self.terminals.contains(id) {
            guard inClaudeCode(app.processIdentifier) else { return "" } // vim or a shell would take these keys as commands
            // Ctrl+U clears one visual line of Claude Code's input; extra presses do nothing and Ctrl+Y brings it all back.
            let lines = draft.split(separator: "\n", omittingEmptySubsequences: false).reduce(0) { $0 + 1 + $1.count / 50 }
            keys += Array(repeating: (32, .maskControl), count: min(lines * 2 + 2, 80))
        } else if id == "com.anthropic.claudefordesktop" {
            keys.append((0, .maskCommand)) // ⌘A: the whole message box
        } // elsewhere the copied draft is normally still selected, so ⌘V replaces it
        keys.append((9, .maskCommand))
        for (i, k) in keys.enumerated() { DispatchQueue.main.asyncAfter(deadline: .now() + 0.012 * Double(i)) { Self.press(k.0, k.1) } }
        guard Self.sendOn else { return L("Yapışdırdım, Enter səndədir", "Pasted. Enter is yours") }
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.012 * Double(keys.count) + 0.5) {
            if NSWorkspace.shared.frontmostApplication?.processIdentifier == app.processIdentifier { Self.press(36, []) }
        }
        return L("Yapışdırıb göndərdim", "Pasted and sent")
    }

    private static func press(_ key: CGKeyCode, _ flags: CGEventFlags) {
        for down in [true, false] { let e = CGEvent(keyboardEventSource: nil, virtualKey: key, keyDown: down); e?.flags = flags; e?.post(tap: .cghidEventTap) }
    }

    /// Claude Code titles its window with ✳ or a braille spinner in front of the session name.
    private func inClaudeCode(_ pid: pid_t) -> Bool {
        var w: CFTypeRef?, t: CFTypeRef?
        guard AXUIElementCopyAttributeValue(AXUIElementCreateApplication(pid), kAXFocusedWindowAttribute as CFString, &w) == .success, let w,
              AXUIElementCopyAttributeValue(w as! AXUIElement, kAXTitleAttribute as CFString, &t) == .success, let title = t as? String else { return false }
        return title.lowercased().contains("claude") || title.unicodeScalars.first.map { $0 == "✳" || (0x2800...0x28FF).contains($0.value) } == true
    }
}
