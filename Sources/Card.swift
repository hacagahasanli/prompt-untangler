import SwiftUI

enum Phase: Equatable { case thinking, writing, done, stopped, failed(String) }

final class CardModel: ObservableObject {
    @Published var phase = Phase.thinking
    @Published var text = ""
    @Published var note = ""
    @Published var open = false
    @Published var copied = false
    var hovering = false, started = Date(), changed = Date()
    private var mess: CGFloat = 1, last = Date()

    var busy: Bool { phase == .thinking || phase == .writing }

    func begin() { phase = .thinking; text = ""; note = ""; copied = false; mess = 1; started = Date(); changed = started; last = started }
    func enter(_ p: Phase) { phase = p; changed = Date() }

    /// The tangle clears as the prompt grows and is gone when it is finished.
    func tangle(_ now: Date) -> CGFloat {
        let goal: CGFloat
        switch phase {
        case .thinking, .failed: goal = 1
        case .writing: goal = 0.2 + 0.8 * exp(-CGFloat(text.count) / 600)
        case .done: goal = 0
        case .stopped: goal = mess
        }
        mess += (goal - mess) * min(1, CGFloat(now.timeIntervalSince(last)) * 3.5); last = now
        return mess
    }
}

struct CardActions { let stop, copy, retry, close: () -> Void }

/// A strip that hangs from the top edge of the screen. Small by default; opens to the full text on a click.
struct Card: View {
    @ObservedObject var m: CardModel
    @Environment(\.accessibilityReduceMotion) private var still
    let act: CardActions

    static let ink = Color(red: 0.055, green: 0.06, blue: 0.085)
    static let paper = Color(red: 0.95, green: 0.95, blue: 0.92)
    static let raw = Color(red: 1.0, green: 0.47, blue: 0.36)
    static let clean = Color(red: 0.42, green: 0.93, blue: 0.72)

    private var width: CGFloat { m.open ? 600 : 470 }

    var body: some View {
        VStack(spacing: 0) {
            strip
            if m.open && !shownText.isEmpty { full.transition(.opacity) }
        }
        .frame(width: width)
        .background(shape.fill(Self.ink).shadow(color: .black.opacity(0.35), radius: 14, y: 6))
        .onHover { m.hovering = $0 }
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
            .frame(maxHeight: .infinity).contentShape(Rectangle()).onTapGesture(perform: toggle)
            if m.busy { icon("stop.fill", L("Dayandır", "Stop"), Self.raw, act.stop) }
            if m.phase == .stopped { icon("arrow.clockwise", L("Yenidən başla", "Start again"), Self.clean, act.retry) }
            if !m.busy && !m.text.isEmpty { icon(m.copied ? "checkmark" : "doc.on.doc", L("Kopyala", "Copy"), Self.clean, act.copy) }
            if !m.text.isEmpty { icon(m.open ? "chevron.up" : "chevron.down", m.open ? L("Yığ", "Collapse") : L("Genişləndir", "Expand"), Self.paper.opacity(0.8), toggle) }
            if !m.busy { icon("xmark", L("Bağla", "Close"), Self.paper.opacity(0.8), act.close) }
        }
        .padding(.trailing, 12).frame(height: 66)
        .background(figure.allowsHitTesting(false))
    }

    private func toggle() {
        guard !m.text.isEmpty else { return }
        withAnimation(still ? nil : .spring(response: 0.32, dampingFraction: 0.86)) { m.open.toggle() }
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
        case .thinking: return L("Fikrini tuturam", "Getting your idea")
        case .writing: return L("Yazıram", "Writing")
        case .done: return L("Hazırdır, ⌘V bas", "Ready, press ⌘V")
        case .stopped: return L("Dayandırdım, mətnin yerindədir", "Stopped, your text is untouched")
        case .failed: return L("Alınmadı", "That didn't work")
        }
    }
    private var line: String {
        switch m.phase {
        case .thinking: return L("Sən işinə davam et", "Carry on with your work")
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
        TimelineView(.animation(minimumInterval: m.busy ? 1.0 / 30 : 1.0 / 20, paused: still)) { t in
            Canvas { g, size in paint(&g, size, t.date) }
        }.accessibilityHidden(true)
    }

    private var mood: Mascot.Mood {
        switch m.phase {
        case .thinking: return .curious
        case .writing: return .working
        case .done: return .happy
        case .stopped: return .asleep
        case .failed: return .worried
        }
    }

    private func paint(_ g: inout GraphicsContext, _ size: CGSize, _ now: Date) {
        let time = CGFloat(now.timeIntervalSince(m.started)), since = CGFloat(now.timeIntervalSince(m.changed))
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
        g.withCGContext { Mascot.draw($0, center: c, radius: 21, mess: mess, mood: mood, time: time, up: -1, line: 2.4) }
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
