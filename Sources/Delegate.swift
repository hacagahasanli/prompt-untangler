import AppKit
import Carbon.HIToolbox
import ServiceManagement
import SwiftUI

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private let model = CardModel()
    private var panel: NSPanel!, mini: NSPanel!
    private var screen = NSScreen.main ?? NSScreen.screens[0]
    private var returnTo: Form?
    private var status: NSStatusItem!
    private var hotKeys: [String: EventHotKeyRef] = [:]
    private var made = Category.named("auto"), madeStrength = Strength.all[0] // what the last result was written as
    private var run = 0
    private var restTimer: Timer?
    private var lastDraft = "", lastResult = ""
    private let paster = Paster()
    // Tests use a private pasteboard so they never touch what the user has copied.
    private let board = ProcessInfo.processInfo.environment["UNTANGLER_BOARD"].map { NSPasteboard(name: .init($0)) } ?? .general

    func applicationDidFinishLaunching(_ n: Notification) {
        model.category = mine; model.strength = strength
        buildPanels(); buildMenu()
        if keep { go(.mini) }
        registerHotKeys()
        // Another Space, a full-screen app or a new display can move the top edge.
        NSWorkspace.shared.notificationCenter.addObserver(self, selector: #selector(place), name: NSWorkspace.activeSpaceDidChangeNotification, object: nil)
        NotificationCenter.default.addObserver(self, selector: #selector(place), name: NSApplication.didChangeScreenParametersNotification, object: nil)
        Engine.shared.warm()
        Timer.scheduledTimer(withTimeInterval: 1500, repeats: true) { _ in Task { @MainActor in Engine.shared.reset() } }
        if args.contains("--now") { trigger() }
    }
    func applicationWillTerminate(_ n: Notification) { Engine.shared.shutdown() }
    /// Opening the app again from Finder or Spotlight works as the shortcut.
    func applicationShouldHandleReopen(_ a: NSApplication, hasVisibleWindows: Bool) -> Bool { trigger(); return false }

    // MARK: the one action

    @objc func trigger() { fix(as: nil) }
    /// `once` is a category for this prompt only; without it the user's own category is used.
    func fix(as once: Category?) {
        let other = once != nil && once!.id != made.id
        if model.busy { return other ? start(lastDraft, as: once!, again: true) : stop() }
        let text = board.string(forType: .string)?.trimmingCharacters(in: .whitespacesAndNewlines) ?? ""
        if !lastResult.isEmpty, text == lastResult, other || strength.id != madeStrength.id, !lastDraft.isEmpty { return start(lastDraft, as: once ?? made, again: true) }
        if !lastResult.isEmpty, text == lastResult { // our own output: show it again, do not rewrite a rewrite
            if model.form == .strip { return keep ? shrink() : close() }
            screen = mouseScreen; expand(); restLater(6); return
        }
        if board.types?.contains(.init("org.nspasteboard.ConcealedType")) == true { return fail("What you copied is marked as a password, so I didn't read it.") }
        guard !text.isEmpty else { return fail("Copy your prompt first (⌘C), then press ⌃⌥D.") }
        start(text, as: once ?? mine)
    }

    /// `again`: the same draft for another category or strength.
    private func start(_ text: String, as category: Category, again: Bool = false) {
        run += 1; Engine.shared.cancel()
        let id = run, stamp = board.changeCount
        if again { paster.forget() } else { paster.remember() }
        made = category; model.category = category
        let strength = strength; madeStrength = strength; model.strength = strength
        lastDraft = text; lastResult = ""
        returnTo = nil; screen = mouseScreen
        model.begin(); go(small ? .mini : .strip)
        Task {
            var drawn = Date.distantPast
            do {
                let result = try await Engine.shared.write(text, as: category, strength, onSort: { if self.run == id { self.model.found = $0; self.model.resized() } }) { partial in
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
                else { model.note = "Ready, but you copied something else" }
                if !model.note.isEmpty, !model.note.hasPrefix("Pasted") { peek() } // worth reading in full
                restLater(8)
            } catch { if run == id { fail(error.localizedDescription) } }
            Engine.shared.warm()
        }
    }

    private func stop() { run += 1; Engine.shared.cancel(); model.enter(.stopped); restLater(8) }
    private func close() { run += 1; Engine.shared.cancel(); go(.hidden) }
    private func copy(_ s: String) { board.clearContents(); board.setString(s, forType: .string) }
    private func copyShown() {
        copy(model.text); lastResult = model.text
        model.copied = true; model.note = "Copied"; restLater(4)
    }
    private func fail(_ s: String) { screen = mouseScreen; model.begin(); model.enter(.failed(s)); peek(); restLater(6) }

    /// The user's own category, the one ⌃⌥D uses.
    private var mine: Category {
        get { .named(UserDefaults.standard.string(forKey: "category") ?? "") }
        set { UserDefaults.standard.set(newValue.id, forKey: "category") }
    }
    /// Picked in the strip: it stays, and the prompt in hand is written again for it.
    private func choose(_ c: Category) {
        let taken = model.found?.id // Auto had already found it
        mine = c; model.picking = false; model.category = c
        if c.id != made.id, c.id != taken, inHand { start(lastDraft, as: c, again: true) }
    }
    /// How far results go beyond the draft, for every category.
    private var strength: Strength {
        get { .named(UserDefaults.standard.string(forKey: "strength") ?? "") }
        set { UserDefaults.standard.set(newValue.id, forKey: "strength"); if !model.busy { model.strength = newValue } }
    }
    private func strengthen(_ s: Strength) {
        strength = s; model.picking = false; model.strength = s
        if s.id != madeStrength.id, inHand { start(lastDraft, as: made, again: true) }
    }
    /// The prompt being written, or the last one if it is still what the user has copied. Otherwise they have moved on.
    private var inHand: Bool {
        let copied = board.string(forType: .string)?.trimmingCharacters(in: .whitespacesAndNewlines) ?? ""
        return !lastDraft.isEmpty && (model.busy || (!copied.isEmpty && (copied == lastResult || copied == lastDraft)))
    }

    // MARK: size and place

    /// The size picked last is the size the next prompt starts in.
    private var small: Bool {
        get { UserDefaults.standard.bool(forKey: "small") }
        set { UserDefaults.standard.set(newValue, forKey: "small") }
    }
    /// On: it is always at the top, in one size or the other. Off: it leaves once the prompt is ready.
    private var keep: Bool {
        get { UserDefaults.standard.object(forKey: "keep") as? Bool ?? true }
        set { UserDefaults.standard.set(newValue, forKey: "keep") }
    }
    private func expand() { small = false; returnTo = nil; go(.strip) }
    private func shrink() { small = true; returnTo = nil; settle(); go(.mini) }
    /// Shows the strip for a message that does not fit in the small size, then goes back.
    private func peek() {
        if model.form != .strip { returnTo = model.form }
        go(.strip)
    }
    /// A message that has been read makes way for the last result.
    private func settle() {
        guard case .failed = model.phase else { return }
        model.begin(); model.text = lastResult; model.enter(lastResult.isEmpty ? .idle : .done); model.resting = true
    }
    private func restLater(_ s: Double) {
        restTimer?.invalidate()
        restTimer = .scheduledTimer(withTimeInterval: s, repeats: false) { _ in
            MainActor.assumeIsolated {
                if self.model.form == .strip, self.model.hovering || self.model.open, self.returnTo != nil || !self.keep { return self.restLater(2) }
                if !self.model.busy { self.model.resting = true; if self.model.category.id != self.mine.id { self.model.category = self.mine } }
                if !self.keep { self.returnTo = nil; self.settle(); return self.go(.hidden) }
                if let back = self.returnTo { self.returnTo = nil; self.settle(); self.go(back) }
            }
        }
    }

    private func buildPanels() {
        func make<V: View>(_ root: V) -> NSPanel {
            // Never takes focus, so the text field you were in still has the cursor when you press ⌘V.
            let p = NSPanel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
            p.isOpaque = false; p.backgroundColor = .clear; p.hasShadow = false
            p.level = .statusBar; p.hidesOnDeactivate = false
            // On every Space and over full-screen apps, and it stays put while you swipe between them.
            p.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
            let host = ClickThroughHost(rootView: root)
            host.sizingOptions = [] // otherwise the window shrinks to the strip and drifts off centre
            p.contentView = host
            return p
        }
        panel = make(VStack(spacing: 0) {
            Card(m: model, act: .init(stop: { [weak self] in self?.stop() }, copy: { [weak self] in self?.copyShown() },
                                      retry: { [weak self] in self.map { $0.start($0.lastDraft, as: $0.made) } }, toggle: { [weak self] in self?.toggleOpen() },
                                      shrink: { [weak self] in self?.shrink() }, close: { [weak self] in self?.close() },
                                      choose: { [weak self] in self?.choose($0) }, strengthen: { [weak self] in self?.strengthen($0) }))
            Spacer(minLength: 0)
        }.frame(maxWidth: .infinity))
        mini = make(Mini(m: model) { [weak self] in self?.expand() })
        model.resized = { [weak self] in self?.placeMini() }
        model.picked = { [weak self] in self.map { $0.panel.setFrame($0.stripFrame, display: true) } }
    }

    private var mouseScreen: NSScreen { NSScreen.screens.first { $0.frame.contains(NSEvent.mouseLocation) } ?? NSScreen.main ?? NSScreen.screens[0] }

    @objc private func place() {
        guard let now = NSScreen.screens.first(where: { $0.number == screen.number }) ?? NSScreen.main else { return }
        screen = now
        panel.setFrame(stripFrame, display: true); placeMini()
    }
    /// Flush with the menu bar, centred. No larger than it has to be, because it can stay there for hours.
    private var stripFrame: NSRect {
        var size = model.open ? NSSize(width: 660, height: 440) : NSSize(width: 570, height: 96)
        if model.picking { size.width = 660; size.height += Card.sliderRow }
        let top = min(screen.visibleFrame.maxY, screen.frame.maxY - screen.safeAreaInsets.top)
        return .init(x: screen.frame.midX - size.width / 2, y: top - size.height, width: size.width, height: size.height)
    }
    /// Inside the menu bar: around the camera housing where there is one, otherwise in the middle.
    private func placeMini() {
        var left = screen.frame.midX, height = NSStatusBar.system.thickness
        model.gap = 0
        if let l = screen.auxiliaryTopLeftArea, let r = screen.auxiliaryTopRightArea, screen.safeAreaInsets.top > 0 {
            model.gap = r.minX - l.maxX; left = l.maxX - Mini.face; height = screen.safeAreaInsets.top
        } else { left -= (Mini.face + model.wordWidth) / 2 }
        mini.setFrame(.init(x: left, y: screen.frame.maxY - height, width: Mini.face + model.gap + model.wordWidth, height: height), display: true)
    }

    private func go(_ form: Form) {
        let was = model.form
        if form != .strip { model.open = false; model.picking = false }
        model.form = form; model.wake(); place()
        guard form != was else { return }
        fade(mini, in: form == .mini)
        fade(panel, in: form == .strip)
        if form == .hidden { restTimer?.invalidate() }
    }
    private func fade(_ p: NSPanel, in shown: Bool) {
        guard shown || p.isVisible else { return }
        let end = p.frame, slides = shown && p === panel && !NSWorkspace.shared.accessibilityDisplayShouldReduceMotion
        if shown {
            p.alphaValue = 0
            if slides { p.setFrame(end.offsetBy(dx: 0, dy: 26), display: true) }
            p.orderFrontRegardless()
        }
        NSAnimationContext.runAnimationGroup({
            $0.duration = 0.2; $0.timingFunction = .init(name: .easeOut)
            p.animator().alphaValue = shown ? 1 : 0
            if slides { p.animator().setFrame(end, display: true) }
        }) { MainActor.assumeIsolated { if !shown, self.model.form != (p === self.panel ? .strip : .mini) { p.orderOut(nil) } } }
    }

    /// The window grows before the strip does and shrinks after it, so nothing is cut off on the way.
    private func toggleOpen() {
        guard !model.text.isEmpty else { return }
        let motion: Animation? = NSWorkspace.shared.accessibilityDisplayShouldReduceMotion ? nil : .spring(response: 0.32, dampingFraction: 0.86)
        if model.open {
            withAnimation(motion) { model.open = false }
            DispatchQueue.main.asyncAfter(deadline: .now() + 0.5) { if !self.model.open { self.place() } }
        } else {
            let f = stripFrame
            panel.setFrame(.init(x: screen.frame.midX - 330, y: f.maxY - 440, width: 660, height: 440), display: true)
            withAnimation(motion) { model.open = true }
        }
    }

    // MARK: shortcut and menu

    private func registerHotKeys() {
        var spec = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        InstallEventHandler(GetApplicationEventTarget(), { _, event, _ in
            var id = EventHotKeyID()
            GetEventParameter(event, EventParamName(kEventParamDirectObject), EventParamType(typeEventHotKeyID), nil, MemoryLayout<EventHotKeyID>.size, nil, &id)
            let n = Int(id.id)
            MainActor.assumeIsolated { (NSApp.delegate as? AppDelegate)?.fix(as: n > 0 && n < Category.all.count ? Category.all[n] : nil) }; return noErr
        }, 1, &spec, nil, nil)
        let codes = ["": kVK_ANSI_D, "A": kVK_ANSI_A, "G": kVK_ANSI_G, "B": kVK_ANSI_B, "W": kVK_ANSI_W, "R": kVK_ANSI_R]
        for (n, c) in Category.all.enumerated() where n == 0 || !c.key.isEmpty { // the first place is ⌃⌥D: whatever the user's own category is
            var ref: EventHotKeyRef?
            if let code = codes[c.key], RegisterEventHotKey(UInt32(code), UInt32(controlKey | optionKey), EventHotKeyID(signature: 0x44555A45, id: UInt32(n)), GetApplicationEventTarget(), 0, &ref) == noErr { hotKeys[c.key] = ref }
        }
        if hotKeys[""] == nil { fail("Another app uses ⌃⌥D. Use the menu bar icon instead.") }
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
        add("Fix what I copied", #selector(trigger))
        menu.items[0].keyEquivalent = "d"; menu.items[0].keyEquivalentModifierMask = [.control, .option]
        for c in Category.all where !c.key.isEmpty {
            add("Fix it as \(c.name)", #selector(triggerOnce), value: c.id)
            if hotKeys[c.key] != nil { menu.items.last!.keyEquivalent = c.key.lowercased(); menu.items.last!.keyEquivalentModifierMask = [.control, .option] }
        }
        let own = NSMenuItem(title: "My category: \(mine.name)", action: nil, keyEquivalent: ""), choices = NSMenu()
        for c in Category.all {
            let i = NSMenuItem(title: c.name, action: #selector(setCategory), keyEquivalent: "")
            i.target = self; i.state = c.id == mine.id ? .on : .off; i.representedObject = c.id; choices.addItem(i)
        }
        menu.addItem(.separator()); own.submenu = choices; menu.addItem(own)
        let far = NSMenuItem(title: "Strength: \(strength.name)", action: nil, keyEquivalent: ""), stops = NSMenu()
        for s in Strength.all {
            let i = NSMenuItem(title: "\(s.name): \(s.hint.prefix(1).lowercased() + s.hint.dropFirst())", action: #selector(setStrength), keyEquivalent: "")
            i.target = self; i.state = s.id == strength.id ? .on : .off; i.representedObject = s.id; stops.addItem(i)
        }
        far.submenu = stops; menu.addItem(far)
        if !lastResult.isEmpty {
            menu.addItem(.separator())
            add("Copy last result", #selector(copyResult)); add("Copy my original text", #selector(copyDraft))
        }
        menu.addItem(.separator())
        let e = Engine.shared
        add("Result in the language I wrote", #selector(setLanguage), on: e.language == "same", value: "same")
        add("Result in English", #selector(setLanguage), on: e.language == "en", value: "en")
        menu.addItem(.separator())
        add("Paste it for me when ready", #selector(togglePaste), on: Paster.pasteOn)
        if Paster.pasteOn { add("Then send it (Enter)", #selector(toggleSend), on: Paster.sendOn) }
        menu.addItem(.separator())
        add("Always keep at the top", #selector(toggleKeep), on: keep)
        add("Open at login", #selector(toggleLogin), on: SMAppService.mainApp.status == .enabled)
        add("Quit", #selector(quit))
    }
    @objc private func triggerOnce(_ i: NSMenuItem) { fix(as: .named(i.representedObject as! String)) }
    @objc private func setCategory(_ i: NSMenuItem) { mine = .named(i.representedObject as! String); if !model.busy { model.category = mine } }
    @objc private func setStrength(_ i: NSMenuItem) { strengthen(.named(i.representedObject as! String)) }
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
    @objc private func toggleKeep() {
        keep.toggle()
        if keep { if model.form == .hidden { go(small || model.phase == .idle ? .mini : .strip) } } else if !model.busy { go(.hidden) }
    }
    @objc private func toggleSend() { Paster.sendOn.toggle() }
    @objc private func toggleLogin() {
        do { if SMAppService.mainApp.status == .enabled { try SMAppService.mainApp.unregister() } else { try SMAppService.mainApp.register() } }
        catch { fail(error.localizedDescription) }
    }
    @objc private func quit() { NSApp.terminate(nil) }
}

private extension NSScreen {
    var number: NSNumber? { deviceDescription[.init("NSScreenNumber")] as? NSNumber }
}

/// Buttons work on the first click even though the panel never becomes the active window.
final class ClickThroughHost<V: View>: NSHostingView<V> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
}
