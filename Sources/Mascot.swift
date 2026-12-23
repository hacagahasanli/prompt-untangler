import CoreGraphics
import Foundation

/// Yumaq: a loop of thread with eyes. Tangled while the thought is rough, a clean ring once it is clear.
enum Yumaq {
    enum Mood { case curious, working, happy, asleep, worried }

    /// mess 1 = tangle, 0 = ring. Three turns of the same thread that fall into one another as it clears up.
    static func thread(center c: CGPoint, radius r: CGFloat, mess: CGFloat, time: CGFloat) -> CGPath {
        let p = CGMutablePath(), steps = 150
        for i in 0...steps {
            let a = CGFloat(i) / CGFloat(steps) * 6 * .pi
            let wobble = 0.26 * sin(a * 5 / 3 + time * 1.7) + 0.2 * cos(a * 7 / 3 - time * 1.1)
            let k = r * (1 - 0.1 * mess + mess * wobble + 0.02 * sin(a * 2 + time * 2))
            let q = CGPoint(x: c.x + k * cos(a) + mess * r * 0.12 * sin(a / 3 + time), y: c.y + k * sin(a))
            if i == 0 { p.move(to: q) } else { p.addLine(to: q) }
        }
        p.closeSubpath()
        return p
    }

    /// Coral through amber to mint, so the way between never turns muddy.
    static func rgb(_ mess: CGFloat) -> (CGFloat, CGFloat, CGFloat) {
        let coral: [CGFloat] = [1, 0.47, 0.36], amber: [CGFloat] = [1, 0.8, 0.4], mint: [CGFloat] = [0.42, 0.93, 0.72]
        let m = min(max(mess, 0), 1), (a, b, k) = m > 0.5 ? (amber, coral, m * 2 - 1) : (mint, amber, m * 2)
        return (a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k, a[2] + (b[2] - a[2]) * k)
    }

    /// Eyes in the middle of the ring. `up` is -1 where y grows downwards.
    static func eyes(_ g: CGContext, center c: CGPoint, radius r: CGFloat, mood: Mood, time: CGFloat, up: CGFloat, white: CGColor, dark: CGColor) {
        let gap = r * 0.37, e = r * 0.29
        let blink = mood != .happy && mood != .asleep && time.truncatingRemainder(dividingBy: 3.4) > 3.25
        for side in [-1, 1] as [CGFloat] {
            let o = CGPoint(x: c.x + side * gap, y: c.y + up * r * 0.06)
            if mood == .happy || mood == .asleep || blink {
                let bend = mood == .happy ? up * e * 1.3 : -up * e * 0.7 // smiling arcs or closed lids
                g.setStrokeColor(white); g.setLineWidth(r * 0.13); g.setLineCap(.round)
                g.move(to: .init(x: o.x - e * 0.85, y: o.y - bend * 0.3))
                g.addQuadCurve(to: .init(x: o.x + e * 0.85, y: o.y - bend * 0.3), control: .init(x: o.x, y: o.y + bend))
                g.strokePath()
                continue
            }
            let look: CGPoint
            switch mood {
            case .working: look = .init(x: e * 0.42 * (0.35 + 0.65 * abs(sin(time * 2.2))), y: -up * e * 0.3) // reads along the line
            case .worried: look = .init(x: 0, y: -up * e * 0.35)
            default: look = .init(x: e * 0.45 * sin(time * 1.3), y: up * e * 0.35 * abs(cos(time * 0.9)))
            }
            g.setFillColor(white); g.fillEllipse(in: .init(x: o.x - e, y: o.y - e * 1.1, width: e * 2, height: e * 2.2))
            let p = e * 0.55
            g.setFillColor(dark); g.fillEllipse(in: .init(x: o.x + look.x - p, y: o.y + look.y - p, width: p * 2, height: p * 2))
        }
    }

    static func draw(_ g: CGContext, center c: CGPoint, radius r: CGFloat, mess: CGFloat, mood: Mood, time: CGFloat, up: CGFloat, line: CGFloat) {
        let (cr, cg, cb) = rgb(mess), path = thread(center: c, radius: r, mess: mess, time: time)
        g.setLineJoin(.round); g.setLineCap(.round)
        g.addEllipse(in: .init(x: c.x - r, y: c.y - r, width: r * 2, height: r * 2))
        g.setFillColor(CGColor(srgbRed: cr, green: cg, blue: cb, alpha: 0.16)); g.fillPath()
        g.addPath(path); g.setStrokeColor(CGColor(srgbRed: cr, green: cg, blue: cb, alpha: 1)); g.setLineWidth(line); g.strokePath()
        eyes(g, center: c, radius: r, mood: mood, time: time, up: up,
             white: CGColor(srgbRed: 0.97, green: 0.97, blue: 0.94, alpha: 1), dark: CGColor(srgbRed: 0.05, green: 0.06, blue: 0.09, alpha: 1))
    }
}
