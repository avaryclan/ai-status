import Combine
import SwiftUI

/// The borderless window on the desktop: above the icons, below all ordinary windows, on every Space.
@MainActor
final class WidgetPanel: NSPanel, NSWindowDelegate {
    private let model: Model
    private var changes: Set<AnyCancellable> = []
    private var placing = false

    init(model: Model, menu: NSMenu) {
        self.model = model
        super.init(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        title = Product.name
        isOpaque = false
        backgroundColor = .clear
        hasShadow = true
        hidesOnDeactivate = false
        isReleasedWhenClosed = false
        let view = DraggableHostingView(rootView: WidgetView(model: model))
        view.menu = menu
        contentView = view
        delegate = self

        // The model publishes before it changes, hence the hop to the next turn of the run loop.
        model.objectWillChange.receive(on: DispatchQueue.main).sink { [weak self] in
            self?.applyLevel()
            self?.fit()
        }.store(in: &changes)
        applyLevel()
        fit()
        place()
    }

    private func applyLevel() {
        if model.onTop {
            level = .floating
            collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle, .fullScreenAuxiliary]
        } else {
            level = NSWindow.Level(rawValue: Int(CGWindowLevelForKey(.desktopIconWindow)) + 1)
            collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle]
        }
    }

    /// Follows the size of the content; the top left corner stays where it is.
    private func fit() {
        guard let size = contentView?.fittingSize, size != frame.size else { return }
        placing = true
        setFrame(NSRect(x: frame.minX, y: frame.maxY - size.height, width: size.width, height: size.height), display: true)
        placing = false
        invalidateShadow()
    }

    /// Puts the window at the saved place, or top right; never outside the screens.
    func place() {
        guard let main = NSScreen.main ?? NSScreen.screens.first else { return }
        placing = true
        defer { placing = false }
        if let x = model.defaults.object(forKey: "left") as? Double, let top = model.defaults.object(forKey: "top") as? Double {
            setFrameTopLeftPoint(NSPoint(x: x, y: top))
            if NSScreen.screens.contains(where: { $0.visibleFrame.intersection(frame).height > 40 }) { return }
        }
        let area = main.visibleFrame
        setFrameTopLeftPoint(NSPoint(x: area.maxX - frame.width - 24, y: area.maxY - 24))
    }

    func windowDidMove(_ notification: Notification) {
        guard !placing else { return }
        model.defaults.set(Double(frame.minX), forKey: "left")
        model.defaults.set(Double(frame.maxY), forKey: "top")
    }
}

/// Dragging anywhere moves the window; a right click opens `menu`.
private final class DraggableHostingView: NSHostingView<WidgetView> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func mouseDown(with event: NSEvent) { window?.performDrag(with: event) }
    override func menu(for event: NSEvent) -> NSMenu? { menu }
}
