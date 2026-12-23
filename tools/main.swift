import AppKit

// Draws the app icon: the mascot, half untangled.
let out = CommandLine.arguments[1]
let sizes = [("16x16", 16), ("16x16@2x", 32), ("32x32", 32), ("32x32@2x", 64), ("128x128", 128), ("128x128@2x", 256),
             ("256x256", 256), ("256x256@2x", 512), ("512x512", 512), ("512x512@2x", 1024)]
for (name, px) in sizes {
    let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: px, pixelsHigh: px, bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true,
                               isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
    let t = NSAffineTransform(); t.scale(by: CGFloat(px) / 1024); t.concat()
    NSColor(red: 0.055, green: 0.06, blue: 0.085, alpha: 1).setFill()
    NSBezierPath(roundedRect: .init(x: 100, y: 100, width: 824, height: 824), xRadius: 185, yRadius: 185).fill()
    Mascot.draw(NSGraphicsContext.current!.cgContext, center: .init(x: 512, y: 512), radius: 265, mess: 0.62, mood: .curious, time: 0.9, up: 1, line: 34)
    try! rep.representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: "\(out)/icon_\(name).png"))
}
