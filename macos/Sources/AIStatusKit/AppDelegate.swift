import AppKit
import Combine

@MainActor
public final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private static let interval: TimeInterval = 180

    private let model = Model()
    private let menu = NSMenu()
    private var item: NSStatusItem?
    private var widget: WidgetPanel?
    private var timer: Timer?
    private var loading = false
    private lazy var settings = DialogWindow(tr("Settings", "Настройки") + " — " + Product.name) { [model] in SettingsView(model: model) }
    private lazy var about = DialogWindow(tr("About", "О программе")) { [model] in AboutView(model: model) }

    // Titles are set in menuNeedsUpdate, in the language chosen by then.
    private let refreshItem = NSMenuItem(title: "", action: #selector(refresh), keyEquivalent: "")
    private let showItem = NSMenuItem(title: "", action: #selector(toggleWidget), keyEquivalent: "")
    private let viewItem = NSMenuItem(title: "", action: nil, keyEquivalent: "")
    private let briefItem = NSMenuItem(title: "", action: #selector(showBrief), keyEquivalent: "")
    private let detailedItem = NSMenuItem(title: "", action: #selector(showDetailed), keyEquivalent: "")
    private let settingsItem = NSMenuItem(title: "", action: #selector(showSettings), keyEquivalent: "")
    private let aboutItem = NSMenuItem(title: "", action: #selector(showAbout), keyEquivalent: "")
    private let quitItem = NSMenuItem(title: "", action: #selector(quit), keyEquivalent: "")
    private var languageChange: AnyCancellable?

    public override init() { super.init() }

    public func applicationDidFinishLaunching(_ notification: Notification) {
        buildMenu()
        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        item.button?.target = self
        item.button?.action = #selector(statusItemClicked)
        item.button?.sendAction(on: [.leftMouseUp, .rightMouseUp])
        self.item = item
        updateStatusItem()

        let widget = WidgetPanel(model: model, menu: menu)
        self.widget = widget
        if !model.startHidden { widget.orderFrontRegardless() }

        NSWorkspace.shared.notificationCenter.addObserver(
            self, selector: #selector(refresh), name: NSWorkspace.didWakeNotification, object: nil)
        NotificationCenter.default.addObserver(
            self, selector: #selector(screensChanged), name: NSApplication.didChangeScreenParametersNotification, object: nil)
        // The value is published before it is stored, hence the hop to the next turn of the run loop.
        languageChange = model.$russian.dropFirst().receive(on: DispatchQueue.main).sink { [weak self] _ in
            self?.settings.updateTitle()
            self?.about.updateTitle()
            self?.updateStatusItem()
        }
        refresh()
    }

    /// Opening the program again from Finder brings the widget back.
    public func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows: Bool) -> Bool {
        widget?.orderFrontRegardless()
        return false
    }

    // MARK: Menu

    private func buildMenu() {
        viewItem.submenu = NSMenu()
        viewItem.submenu?.autoenablesItems = false
        viewItem.submenu?.items = [briefItem, detailedItem]
        menu.autoenablesItems = false
        menu.delegate = self
        menu.items = [refreshItem, showItem, viewItem, settingsItem, aboutItem, .separator(), quitItem]
        for i in menu.items + [briefItem, detailedItem] where i.action != nil { i.target = self }
    }

    public func menuNeedsUpdate(_ menu: NSMenu) {
        refreshItem.title = tr("Refresh now", "Обновить сейчас")
        showItem.title = tr("Show the widget", "Показывать виджет")
        viewItem.title = tr("View", "Вид")
        briefItem.title = tr("Brief", "Кратко")
        detailedItem.title = tr("Detailed", "Подробно")
        settingsItem.title = tr("Settings…", "Настройки…")
        aboutItem.title = tr("About", "О программе")
        quitItem.title = tr("Quit", "Выход")
        refreshItem.isEnabled = !loading
        showItem.state = widget?.isVisible == true ? .on : .off
        briefItem.state = model.detailed ? .off : .on
        detailedItem.state = model.detailed ? .on : .off
    }

    @objc private func statusItemClicked() {
        let event = NSApp.currentEvent
        if event?.type == .rightMouseUp || event?.modifierFlags.contains(.control) == true {
            guard let button = item?.button else { return }
            menu.popUp(positioning: nil, at: NSPoint(x: 0, y: button.bounds.maxY + 5), in: button)
        } else {
            toggleWidget()
        }
    }

    @objc private func toggleWidget() {
        guard let widget else { return }
        if widget.isVisible { widget.orderOut(nil) } else { widget.orderFrontRegardless() }
    }

    @objc private func showBrief() { model.detailed = false }
    @objc private func showDetailed() { model.detailed = true }
    @objc private func showSettings() { settings.show() }
    @objc private func showAbout() { about.show() }
    @objc private func quit() { NSApp.terminate(nil) }
    @objc private func screensChanged() { widget?.place() }

    // MARK: Data

    @objc private func refresh() {
        guard !loading else { return }
        loading = true
        timer?.invalidate()
        DispatchQueue.global(qos: .utility).async {
            let result = Result { try UsageReader.read() }
            DispatchQueue.main.async { [weak self] in self?.loaded(result) }
        }
    }

    private func loaded(_ result: Result<UsageData, Error>) {
        loading = false
        switch result {
        case .success(let data):
            model.data = data
            model.error = nil
        case .failure(let error):
            model.error = (error as? UsageError)?.reason ?? Phrase("Could not start Claude Code", "Не удалось запустить Claude Code")
        }
        updateStatusItem()
        let timer = Timer(timeInterval: nextDelay(), target: self, selector: #selector(refresh), userInfo: nil, repeats: false)
        timer.tolerance = 5
        RunLoop.main.add(timer, forMode: .common)
        self.timer = timer
    }

    /// Every 3 minutes, or sooner when the 5-hour window is about to reset.
    private func nextDelay() -> TimeInterval {
        if model.error == nil, let left = model.data?.session.resetsAt?.timeIntervalSinceNow, left > 0, left < Self.interval {
            return left + 15
        }
        return Self.interval
    }

    private func updateStatusItem() {
        guard let button = item?.button else { return }
        let percent = model.data?.session.percent
        button.image = StatusIcon.draw(percent: percent, stale: model.stale)
        button.imagePosition = .imageLeading
        button.font = .monospacedDigitSystemFont(ofSize: NSFont.systemFontSize, weight: .medium)
        button.title = percent.map { " \($0)%" } ?? " –"
        if let data = model.data {
            let reset = data.session.resetText(now: Date())
            button.toolTip = tr("Claude: 5 hours \(data.session.percent)%, week \(data.week.percent)%",
                                "Claude: 5 часов \(data.session.percent)%, неделя \(data.week.percent)%") + (reset.isEmpty ? "" : "\n\(reset)")
        } else {
            button.toolTip = model.statusLine
        }
    }
}

/// The menu bar picture: a small ring filled to the 5-hour percentage.
enum StatusIcon {
    static func draw(percent: Int?, stale: Bool) -> NSImage {
        NSImage(size: NSSize(width: 16, height: 16), flipped: false) { rect in
            let width: CGFloat = 3
            let ring = rect.insetBy(dx: width / 2 + 0.5, dy: width / 2 + 0.5)
            let track = NSBezierPath(ovalIn: ring)
            track.lineWidth = width
            NSColor.labelColor.withAlphaComponent(0.25).setStroke()
            track.stroke()
            if let percent, percent > 0 {
                let arc = NSBezierPath()
                arc.appendArc(withCenter: NSPoint(x: ring.midX, y: ring.midY), radius: ring.width / 2,
                              startAngle: 90, endAngle: 90 - 3.6 * CGFloat(percent), clockwise: true)
                arc.lineWidth = width
                Palette.color(percent: percent, stale: stale).setStroke()
                arc.stroke()
            }
            return true
        }
    }
}
