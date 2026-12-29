import SwiftUI

enum Form { case hidden, mini, strip }
enum Phase: Equatable { case idle, thinking, writing, done, stopped, failed(String) }

final class CardModel: ObservableObject {
    @Published var phase = Phase.idle
    @Published var text = ""
    @Published var note = ""
    @Published var open = false
    @Published var copied = false
    /// The field the prompt is written for: the running one, at rest the user's own.
    @Published var category = Category.named("auto") { didSet { found = nil } }
    /// What Auto took this draft for.
    @Published var found: Category?
    /// How far results go beyond the draft: the slider.
    @Published var strength = Strength.all[0]
    /// The categories and the slider are showing.
    @Published var picking = false { didSet { if picking != oldValue { picked() } } }
    var sliding = false
    @Published var form = Form.hidden
    /// Nothing new to say: the small size drops its word.
    @Published var resting = true { didSet { if resting != oldValue { resized() } } }
    /// The drawing moves only while something is happening. It can be on screen all day, so it must cost nothing at rest.
    @Published private(set) var awake = false
    @Published var gap: CGFloat = 0
    var resized: () -> Void = {}, picked: () -> Void = {}
    private var sleep: Timer?
    var hovering = false, started = Date(), changed = Date()
    private var mess: CGFloat = 1, last = Date()

    var busy: Bool { phase == .thinking || phase == .writing }

    func begin() { phase = .thinking; resting = false; text = ""; note = ""; copied = false; open = false; picking = false; mess = 1; started = Date(); changed = started; last = started }
    func enter(_ p: Phase) { phase = p; changed = Date(); resting = p == .idle; wake(); resized() }
    func wake() {
        sleep?.invalidate(); awake = true
        if !busy { sleep = .scheduledTimer(withTimeInterval: 3, repeats: false) { _ in MainActor.assumeIsolated { self.awake = false } } }
    }

    /// One word for the small size.
    var word: String {
        if resting { return "" }
        switch phase {
        case .idle: return ""
        case .thinking: let c = found ?? category; return c.guide.isEmpty ? "Reading" : c.name // which field it understood
        case .writing: return "Writing"
        case .done: return note.hasPrefix("Pasted") ? "Pasted" : "Ready"
        case .stopped: return "Stopped"
        case .failed: return "Failed"
        }
    }
    var wordWidth: CGFloat { word.isEmpty ? 0 : word.count > 8 ? 90 : 62 }
    var mood: Mascot.Mood {
        switch phase {
        case .idle, .thinking: return .curious
        case .writing: return .working
        case .done: return .happy
        case .stopped: return .asleep
        case .failed: return .worried
        }
    }

    /// The tangle clears as the prompt grows and is gone when it is finished.
    func tangle(_ now: Date) -> CGFloat {
        let goal: CGFloat
        switch phase {
        case .idle: goal = 0.4
        case .thinking, .failed: goal = 1
        case .writing: goal = 0.2 + 0.8 * exp(-CGFloat(text.count) / 600)
        case .done: goal = 0
        case .stopped: goal = mess
        }
        mess += (goal - mess) * min(1, CGFloat(now.timeIntervalSince(last)) * 3.5); last = now
        return mess
    }
}

struct CardActions { let stop, copy, retry, toggle, shrink, close: () -> Void; let choose: (Category) -> Void; let strengthen: (Strength) -> Void }

/// A strip that hangs from the top edge of the screen. Small by default; opens to the full text on a click.
struct Card: View {
    @ObservedObject var m: CardModel
    @Environment(\.accessibilityReduceMotion) private var still
    let act: CardActions

    static let ink = Color(red: 0.055, green: 0.06, blue: 0.085)
    static let paper = Color(red: 0.95, green: 0.95, blue: 0.92)
    static let raw = Color(red: 1.0, green: 0.47, blue: 0.36)
    static let clean = Color(red: 0.42, green: 0.93, blue: 0.72)

    /// The categories need the width of the open strip.
    private var width: CGFloat { m.open || m.picking ? 600 : 510 }
    static let sliderRow: CGFloat = 46
    /// Where the finger is, 0...1, while the slider is held.
    @State private var held: CGFloat?

    var body: some View {
        VStack(spacing: 0) {
            if m.picking { picker } else { strip }
            if m.open && !shownText.isEmpty { full.transition(.opacity) }
        }
        .frame(width: width)
        .background(shape.fill(Self.ink).shadow(color: .black.opacity(0.35), radius: 14, y: 6))
        .onHover { m.hovering = $0; if !$0, !m.sliding { m.picking = false } }
        .padding(.horizontal, 30).padding(.bottom, 30)
        .environment(\.colorScheme, .dark)
    }

    private var shape: UnevenRoundedRectangle {
        UnevenRoundedRectangle(bottomLeadingRadius: 22, bottomTrailingRadius: 22, style: .continuous)
    }

    private var strip: some View {
        HStack(spacing: 2) {
            VStack(alignment: .leading, spacing: 3) {
                Text(label).font(.system(size: 13, weight: .semibold)).foregroundColor(Self.paper)
                Text(line).font(.system(size: 12)).foregroundColor(Self.paper.opacity(0.62))
                    .truncationMode(m.phase == .writing ? .head : .tail)
            }
            .lineLimit(1).frame(maxWidth: .infinity, alignment: .leading).padding(.leading, 76).padding(.bottom, 4)
            .frame(maxHeight: .infinity).contentShape(Rectangle()).onTapGesture(perform: act.toggle)
            if showsCategory { chip }
            if m.busy { icon("stop.fill", "Stop", Self.raw, act.stop) }
            if m.phase == .stopped { icon("arrow.clockwise", "Start again", Self.clean, act.retry) }
            if !m.busy && !m.text.isEmpty { icon(m.copied ? "checkmark" : "doc.on.doc", "Copy", Self.clean, act.copy) }
            if !m.text.isEmpty { icon(m.open ? "chevron.up" : "chevron.down", m.open ? "Collapse" : "Expand", Self.paper.opacity(0.8), act.toggle) }
            icon("minus", "Shrink", Self.paper.opacity(0.8), act.shrink)
            if !m.busy && UserDefaults.standard.object(forKey: "keep") as? Bool == false { icon("xmark", "Close", Self.paper.opacity(0.8), act.close) }
        }
        .padding(.trailing, 12).frame(height: 66)
        .background(figure.allowsHitTesting(false))
    }

    /// Messages need the room more than the category does.
    private var showsCategory: Bool {
        if case .failed = m.phase { return false }
        return m.note.isEmpty || m.copied || m.note.hasPrefix("Pasted")
    }
    private var kind: String { m.category.name + (m.found.map { ": " + $0.name } ?? "") }
    private var chip: some View {
        pill(kind + (m.strength.guide.isEmpty ? "" : " · " + m.strength.name), chosen: false) { m.picking = true }
            .help("What kind of work the prompt is for, and how far it goes beyond your words").accessibilityLabel("Category: \(kind), strength: \(m.strength.name)").accessibilityHint("Shows the categories and the strength slider").padding(.trailing, 4)
    }
    /// One click on the category, one on the new one. No menu, so nothing takes the focus.
    private var picker: some View {
        VStack(spacing: 0) { categories; slider.padding(.leading, 82).padding(.trailing, 22).frame(height: Self.sliderRow) }
            .background(figure.allowsHitTesting(false))
            .contentShape(Rectangle()).onTapGesture { m.picking = false }
    }
    private var categories: some View {
        HStack(spacing: 5) {
            ForEach(Category.all, id: \.id) { c in
                pill(c.name, chosen: c.id == m.category.id) { act.choose(c) }
                    .help(c.isAuto ? "Reads your draft and picks one of these itself" : c.key.isEmpty ? "Any topic" : "\(c.name). For one prompt only: ⌃⌥\(c.key)")
                    .accessibilityAddTraits(c.id == m.category.id ? .isSelected : [])
            }
            Spacer(minLength: 0)
        }
        .padding(.leading, 76).padding(.bottom, 4).frame(height: 66)
    }

    /// It moves with the finger and takes effect when let go, so passing a stop on the way starts nothing.
    private var slider: some View {
        let all = Strength.all, last = CGFloat(all.count - 1), track: CGFloat = 230
        let now = held.map { all[Int(($0 * last).rounded())] } ?? m.strength
        let at = held ?? CGFloat(all.firstIndex { $0.id == m.strength.id } ?? 0) / last
        func place(_ x: CGFloat) -> CGFloat { min(1, max(0, (x - 9) / (track - 18))) }
        return HStack(spacing: 16) {
            VStack(spacing: 3) {
                ZStack(alignment: .leading) {
                    Capsule().fill(Self.paper.opacity(0.16)).frame(height: 4)
                    Capsule().fill(Self.clean).frame(width: 9 + at * (track - 18), height: 4)
                    ForEach(all.indices, id: \.self) { i in
                        Circle().fill(CGFloat(i) / last <= at ? Self.clean : Self.paper.opacity(0.4)).frame(width: 7, height: 7).offset(x: 5.5 + CGFloat(i) / last * (track - 18))
                    }
                    Circle().fill(Self.paper).frame(width: 18, height: 18).shadow(color: .black.opacity(0.4), radius: 2, y: 1).offset(x: at * (track - 18))
                }.frame(height: 18)
                ZStack { // each name under its stop, the outer two flush with the ends
                    ForEach(all.indices, id: \.self) { i in
                        Text(all[i].name).font(.system(size: 11, weight: .semibold)).foregroundColor(all[i].id == now.id ? Self.clean : Self.paper.opacity(0.6))
                            .fixedSize().frame(width: i == 0 || i == all.count - 1 ? track : nil, alignment: i == 0 ? .leading : i == all.count - 1 ? .trailing : .center)
                            .offset(x: i == 0 || i == all.count - 1 ? 0 : (CGFloat(i) / last - 0.5) * (track - 18))
                    }
                }
            }
            .frame(width: track).contentShape(Rectangle())
            .gesture(DragGesture(minimumDistance: 0)
                .onChanged { m.sliding = true; held = place($0.location.x) }
                .onEnded { let s = all[Int((place($0.location.x) * last).rounded())]; held = nil; m.sliding = false; act.strengthen(s) })
            Text(now.hint).font(.system(size: 12)).foregroundColor(Self.paper.opacity(0.7)).lineLimit(1).frame(maxWidth: .infinity, alignment: .leading)
        }
        .animation(still ? nil : .easeOut(duration: 0.12), value: at)
        .accessibilityElement(children: .ignore).accessibilityLabel("Strength").accessibilityValue("\(now.name): \(now.hint)")
        .accessibilityAdjustableAction { d in
            let i = (all.firstIndex { $0.id == m.strength.id } ?? 0) + (d == .increment ? 1 : -1)
            if all.indices.contains(i) { act.strengthen(all[i]) }
        }
    }
    private func pill(_ title: String, chosen: Bool, _ action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Text(title).font(.system(size: 11.5, weight: .semibold)).foregroundColor(chosen ? Self.ink : Self.paper.opacity(0.85)).fixedSize()
                .padding(.horizontal, 10).frame(height: 26).background(Capsule().fill(chosen ? Self.clean : Self.paper.opacity(0.1)))
                .frame(height: 44).contentShape(Rectangle())
        }.buttonStyle(.plain)
    }

    private func icon(_ name: String, _ title: String, _ color: Color, _ action: @escaping () -> Void) -> some View {
        Button(action: action) {
            Image(systemName: name).font(.system(size: 12.5, weight: .semibold)).foregroundColor(color)
                .frame(width: 30, height: 30).background(Circle().fill(Self.paper.opacity(0.08)))
                .frame(width: 32, height: 44).contentShape(Rectangle())
        }.buttonStyle(.plain).help(title).accessibilityLabel(title)
    }

    private var label: String {
        if !m.note.isEmpty { return m.note }
        switch m.phase {
        case .idle: return "Ready when you are"
        case .thinking: return "Getting your idea"
        case .writing: return "Writing"
        case .done: return "Ready, press ⌘V"
        case .stopped: return "Stopped, your text is untouched"
        case .failed: return "That didn't work"
        }
    }
    private var line: String {
        switch m.phase {
        case .idle: return "Copy a prompt, then press ⌃⌥D"
        case .thinking: return "Carry on with your work"
        case .failed(let e): return e
        case .writing: return String(m.text.suffix(90)).replacingOccurrences(of: "\n", with: " ")
        default: return String(m.text.prefix(120)).replacingOccurrences(of: "\n", with: " ")
        }
    }
    private var shownText: String { if case .failed = m.phase { return "" }; return m.text }

    private var full: some View {
        ScrollViewReader { proxy in
            ScrollView {
                Text(shownText).font(.system(size: 14)).lineSpacing(4.5).foregroundColor(Self.paper)
                    .frame(maxWidth: .infinity, alignment: .leading).padding(.horizontal, 24).padding(.top, 6).padding(.bottom, 20)
                    .transaction { $0.animation = nil }
                Color.clear.frame(height: 1).id("end")
            }
            .frame(height: 340)
            .onChange(of: m.text.count / 60) { _ in if m.phase == .writing && !m.hovering { proxy.scrollTo("end", anchor: .bottom) } }
        }
    }

    // MARK: the mascot and its thread

    /// The only thing that moves every frame: one small drawing, no text, no blur.
    private var figure: some View {
        TimelineView(.animation(minimumInterval: m.busy ? 1.0 / 30 : 1.0 / 20, paused: still || !m.awake || m.form != .strip)) { t in
            Canvas { g, size in paint(&g, size, t.date) }
        }.accessibilityHidden(true)
    }

    private func paint(_ g: inout GraphicsContext, _ size: CGSize, _ now: Date) {
        let time = m.awake ? CGFloat(now.timeIntervalSince(m.started)) : 1, since = CGFloat(now.timeIntervalSince(m.changed))
        let mess: CGFloat = still ? (m.phase == .done ? 0 : 0.6) : m.tangle(now)
        var c = CGPoint(x: 41, y: 32 + 1.6 * sin(time * 2.4))
        if m.phase == .done && since < 1.1 { // two hops
            let hop: CGFloat = abs(sin(since * .pi / 0.55))
            c.y -= hop * 11 * (1 - since / 1.1)
        }
        // Its loose end runs under the words: wavy at first, a straight line when done.
        let (red, green, blue) = Mascot.rgb(mess)
        let color = Color(.sRGB, red: Double(red), green: Double(green), blue: Double(blue), opacity: 0.75)
        let tail = looseEnd(to: size.width - 22, from: c.y + 14, mess: mess, time: time)
        g.stroke(tail, with: .color(color), style: StrokeStyle(lineWidth: 1.8, lineCap: .round, lineJoin: .round))
        g.withCGContext { Mascot.draw($0, center: c, radius: 21, mess: mess, mood: m.mood, time: time, up: -1, line: 2.4) }
    }

    private func looseEnd(to end: CGFloat, from startY: CGFloat, mess: CGFloat, time: CGFloat) -> Path {
        var p = Path()
        let startX: CGFloat = 60, base: CGFloat = 57
        for x in stride(from: startX, through: end, by: 5) {
            let k: CGFloat = (x - startX) / (end - startX)
            let wave: CGFloat = mess * 4.5 * sin(x * 0.085 - time * 4) * min(1, k * 6)
            let join: CGFloat = (1 - min(1, k * 9)) * (base - startY)
            let q = CGPoint(x: x, y: base + wave - join)
            if x == startX { p.move(to: q) } else { p.addLine(to: q) }
        }
        return p
    }
}

/// The small size: it sits in the menu bar, and grows a word while there is something to say.
struct Mini: View {
    @ObservedObject var m: CardModel
    @Environment(\.accessibilityReduceMotion) private var still
    let expand: () -> Void
    static let face: CGFloat = 36

    var body: some View {
        Button(action: expand) {
            HStack(spacing: 0) {
                TimelineView(.animation(minimumInterval: 1.0 / 20, paused: still || !m.awake || m.form != .mini)) { t in
                    Canvas { g, size in
                        let time = m.awake ? CGFloat(t.date.timeIntervalSince(m.started)) : 1
                        let mess: CGFloat = still ? (m.phase == .done ? 0 : 0.5) : m.tangle(t.date)
                        g.withCGContext { Mascot.draw($0, center: .init(x: size.width / 2 + 1, y: size.height / 2), radius: 8.5, mess: mess, mood: m.mood, time: time, up: -1, line: 1.4) }
                    }
                }.frame(width: Self.face)
                Color.clear.frame(width: m.gap)
                if !m.word.isEmpty {
                    Text(m.word).font(.system(size: 12, weight: .semibold)).foregroundColor(m.phase == .done ? Card.clean : Card.paper)
                        .lineLimit(1).frame(width: m.wordWidth - 6, alignment: .center).padding(.trailing, 6)
                }
            }
            .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .leading)
            .background(UnevenRoundedRectangle(bottomLeadingRadius: 10, bottomTrailingRadius: 10, style: .continuous).fill(.black))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain).environment(\.colorScheme, .dark)
        .help("Prompt Untangler: click to open")
        .accessibilityLabel("Prompt Untangler" + (m.word.isEmpty ? "" : ", " + m.word)).accessibilityHint("Opens the strip")
    }
}
