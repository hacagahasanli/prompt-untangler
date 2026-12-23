import AppKit
import Carbon.HIToolbox
import ServiceManagement
import SwiftUI

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private let model = CardModel()
    private var panel: NSPanel!
    private var status: NSStatusItem!
    private var hotKey: EventHotKeyRef?
    private var run = 0
    private var hideTimer: Timer?
    private var lastDraft = "", lastResult = ""
    private let paster = Paster()
    // Tests use a private pasteboard so they never touch what the user has copied.
    private let board = ProcessInfo.processInfo.environment["UNTANGLER_BOARD"].map { NSPasteboard(name: .init($0)) } ?? .general

    func applicationDidFinishLaunching(_ n: Notification) {
        buildPanel(); buildMenu(); registerHotKey()
        Engine.shared.warm()
        Timer.scheduledTimer(withTimeInterval: 1500, repeats: true) { _ in Task { @MainActor in Engine.shared.reset() } }
        if args.contains("--now") { trigger() }
    }
    func applicationWillTerminate(_ n: Notification) { Engine.shared.shutdown() }
    /// Opening the app again from Finder or Spotlight works as the shortcut.
    func applicationShouldHandleReopen(_ a: NSApplication, hasVisibleWindows: Bool) -> Bool { trigger(); return false }

    // MARK: the one action

    @objc func trigger() {
        if panel.isVisible, model.busy { return stop() }
        let text = board.string(forType: .string)?.trimmingCharacters(in: .whitespacesAndNewlines) ?? ""
        if !lastResult.isEmpty, text == lastResult { // our own output: show it again, do not rewrite a rewrite
            if panel.isVisible { return close() }
            show(); hideLater(6); return
        }
        if board.types?.contains(.init("org.nspasteboard.ConcealedType")) == true { return fail(L("Kopyaladığın parol kimi işarələnib, onu oxumadım.", "What you copied is marked as a password, so I didn't read it.")) }
        guard !text.isEmpty else { return fail(L("Əvvəlcə promptu kopyala (⌘C), sonra ⌃⌥D bas.", "Copy your prompt first (⌘C), then press ⌃⌥D.")) }
        start(text)
    }

    private func start(_ text: String) {
        run += 1; Engine.shared.cancel()
        let id = run, stamp = board.changeCount
        paster.remember()
        lastDraft = text; lastResult = ""
        model.begin(); show()
        Task {
            var drawn = Date.distantPast
            do {
                let result = try await Engine.shared.write(text) { partial in
                    DispatchQueue.main.async { // at most 12 updates a second: the eye gains nothing from more, the layout costs
                        guard self.run == id, self.model.busy, Date().timeIntervalSince(drawn) > 0.08 else { return }
                        drawn = Date()
                        if self.model.phase == .thinking { self.model.enter(.writing) }
                        self.model.text = partial
                    }
                }
                guard run == id else { return }
                lastResult = result
                model.text = result; model.enter(.done)
                // Never overwrite something the user copied in the meantime.
                if board.changeCount == stamp { copy(result); model.note = paster.deliver(draft: text) }
                else { model.note = L("Hazırdır, amma başqa şey kopyalamısan", "Ready, but you copied something else") }
                hideLater(8)
            } catch { if run == id { fail(error.localizedDescription) } }
            Engine.shared.warm()
        }
    }

    private func stop() { run += 1; Engine.shared.cancel(); model.enter(.stopped); hideLater(8) }
    private func close() { run += 1; Engine.shared.cancel(); hide() }
    private func copy(_ s: String) { board.clearContents(); board.setString(s, forType: .string) }
    private func copyShown() {
        copy(model.text); lastResult = model.text
        model.copied = true; model.note = L("Kopyalandı", "Copied"); hideLater(4)
    }
    private func fail(_ s: String) { model.begin(); model.enter(.failed(s)); show(); hideLater(6) }

    // MARK: window

    private func buildPanel() {
        // Never takes focus, so the text field you were in still has the cursor when you press ⌘V.
        panel = NSPanel(contentRect: .init(x: 0, y: 0, width: 760, height: 600), styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        panel.isOpaque = false; panel.backgroundColor = .clear; panel.hasShadow = false
        panel.level = .statusBar; panel.hidesOnDeactivate = false
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .transient]
    }

    private func show() {
        hideTimer?.invalidate()
        let root = VStack(spacing: 0) {
            Card(m: model, act: .init(stop: { [weak self] in self?.stop() }, copy: { [weak self] in self?.copyShown() },
                                      retry: { [weak self] in self.map { $0.start($0.lastDraft) } }, close: { [weak self] in self?.close() }))
            Spacer(minLength: 0)
        }.frame(maxWidth: .infinity)
        let host = ClickThroughHost(rootView: root)
        host.sizingOptions = [] // otherwise the window shrinks to the strip and drifts off centre
        panel.contentView = host
        let screen = NSScreen.screens.first { $0.frame.contains(NSEvent.mouseLocation) } ?? NSScreen.main ?? NSScreen.screens[0]
        let f = screen.visibleFrame
        // Flush with the menu bar, centred: it hangs from the top and leaves the work below free.
        let end = NSRect(x: f.midX - 330, y: f.maxY - 460, width: 660, height: 460)
        if panel.isVisible && panel.alphaValue == 1 { return panel.setFrame(end, display: true) }
        panel.setFrame(end.offsetBy(dx: 0, dy: 26), display: true)
        panel.alphaValue = 0; panel.orderFrontRegardless()
        NSAnimationContext.runAnimationGroup { $0.duration = 0.22; $0.timingFunction = .init(name: .easeOut); panel.animator().alphaValue = 1; panel.animator().setFrame(end, display: true) }
    }
    private func hide() {
        hideTimer?.invalidate(); hideTimer = nil
        let id = run
        NSAnimationContext.runAnimationGroup({ $0.duration = 0.2; panel.animator().alphaValue = 0 }) {
            MainActor.assumeIsolated { if self.run == id { self.panel.orderOut(nil); self.panel.contentView = nil; self.model.open = false } } // stops the animation clock
        }
    }
    private func hideLater(_ s: Double) {
        hideTimer?.invalidate()
        hideTimer = .scheduledTimer(withTimeInterval: s, repeats: false) { _ in
            MainActor.assumeIsolated { if self.model.hovering || self.model.open { self.hideLater(2) } else { self.hide() } }
        }
    }

    // MARK: shortcut and menu

    private func registerHotKey() {
        var spec = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        InstallEventHandler(GetApplicationEventTarget(), { _, _, _ in
            MainActor.assumeIsolated { (NSApp.delegate as? AppDelegate)?.trigger() }; return noErr
        }, 1, &spec, nil, nil)
        let r = RegisterEventHotKey(UInt32(kVK_ANSI_D), UInt32(controlKey | optionKey), EventHotKeyID(signature: 0x44555A45, id: 1), GetApplicationEventTarget(), 0, &hotKey)
        if r != noErr { fail(L("⌃⌥D başqa app tərəfindən tutulub. Yuxarıdakı menyudan istifadə et.", "Another app uses ⌃⌥D. Use the menu bar icon instead.")) }
    }

    private func buildMenu() {
        status = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        let icon = NSImage(size: .init(width: 20, height: 18), flipped: false) { _ in
            let g = NSGraphicsContext.current!.cgContext, c = CGPoint(x: 10, y: 9)
            g.addPath(Mascot.thread(center: c, radius: 7.2, mess: 0.45, time: 1)); g.setLineWidth(1.1); g.strokePath()
            for x in [7.6, 12.4] { g.fillEllipse(in: .init(x: x - 1.2, y: 7.8, width: 2.4, height: 3)) }
            return true
        }
        icon.isTemplate = true; icon.accessibilityDescription = "Prompt Untangler"
        status.button?.image = icon
        let menu = NSMenu(); menu.delegate = self; status.menu = menu
    }

    func menuNeedsUpdate(_ menu: NSMenu) {
        menu.removeAllItems()
        func add(_ title: String, _ action: Selector, on: Bool = false, value: String? = nil) {
            let i = NSMenuItem(title: title, action: action, keyEquivalent: "")
            i.target = self; i.state = on ? .on : .off; i.representedObject = value
            menu.addItem(i)
        }
        add(L("Son kopyalananı düzəlt", "Fix what I copied"), #selector(trigger))
        menu.items[0].keyEquivalent = "d"; menu.items[0].keyEquivalentModifierMask = [.control, .option]
        if !lastResult.isEmpty {
            add(L("Son nəticəni kopyala", "Copy last result"), #selector(copyResult)); add(L("İlkin mətnimi kopyala", "Copy my original text"), #selector(copyDraft))
        }
        menu.addItem(.separator())
        let e = Engine.shared
        add(L("Nəticə yazdığım dildə", "Result in the language I wrote"), #selector(setLanguage), on: e.language == "same", value: "same")
        add(L("Nəticə ingiliscə", "Result in English"), #selector(setLanguage), on: e.language == "en", value: "en")
        menu.addItem(.separator())
        add(L("Hazır olanda özü yapışdırsın", "Paste it for me when ready"), #selector(togglePaste), on: Paster.pasteOn)
        if Paster.pasteOn { add(L("Sonra özü göndərsin (Enter)", "Then send it (Enter)"), #selector(toggleSend), on: Paster.sendOn) }
        menu.addItem(.separator())
        add(L("Mac açılanda başlasın", "Open at login"), #selector(toggleLogin), on: SMAppService.mainApp.status == .enabled)
        add(L("Interface in English", "İnterfeys azərbaycanca"), #selector(toggleInterface))
        add(L("Çıx", "Quit"), #selector(quit))
    }
    @objc private func copyResult() { copy(lastResult) }
    @objc private func copyDraft() { copy(lastDraft) }
    @objc private func setLanguage(_ i: NSMenuItem) {
        Engine.shared.language = i.representedObject as! String
        UserDefaults.standard.set(Engine.shared.language, forKey: "language"); Engine.shared.reset()
    }
    @objc private func togglePaste() {
        Paster.pasteOn.toggle(); if !Paster.pasteOn { Paster.sendOn = false }
        if Paster.pasteOn { Paster.askPermission() }
    }
    @objc private func toggleInterface() { interfaceIsAzerbaijani.toggle() }
    @objc private func toggleSend() { Paster.sendOn.toggle() }
    @objc private func toggleLogin() {
        do { if SMAppService.mainApp.status == .enabled { try SMAppService.mainApp.unregister() } else { try SMAppService.mainApp.register() } }
        catch { fail(error.localizedDescription) }
    }
    @objc private func quit() { NSApp.terminate(nil) }
}

/// Buttons work on the first click even though the panel never becomes the active window.
final class ClickThroughHost<V: View>: NSHostingView<V> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
}
