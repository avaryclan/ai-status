import SwiftUI
import XCTest
@testable import AIStatusKit

final class UsageTests: XCTestCase {
    private let now = ISO8601DateFormatter().date(from: "2026-12-17T09:56:00Z")!
    private var minsk: Calendar {
        var c = Calendar(identifier: .gregorian)
        c.timeZone = TimeZone(identifier: "Europe/Minsk")!
        return c
    }
    private let both = """
    {"kind":"session","percent":9.7,"resets_at":null},{"kind":"weekly_all","percent":100,"resets_at":"2026-12-19T15:59:59.912345+00:00"}
    """

    override func setUp() { Lang.russian = false }
    override func tearDown() { Lang.russian = false }

    /// Each pair is the English and the Russian wording.
    private func check(_ text: @autoclosure () -> String?, _ en: String, _ ru: String, line: UInt = #line) {
        Lang.russian = false
        XCTAssertEqual(text(), en, line: line)
        Lang.russian = true
        XCTAssertEqual(text(), ru, line: line)
    }

    private func parse(_ limits: String, extra: String = "null") -> UsageData? {
        UsageReader.parseUsage("""
        {"type":"system"}
        {"type":"assistant","usage_report":{"rate_limits":{"limits":[\(limits)],"extra_usage":\(extra)}}}
        {"type":"result"}
        """, now: now)
    }

    func testLimits() throws {
        let data = try XCTUnwrap(parse(both))
        XCTAssertEqual(data.session, Limit(percent: 9, resetsAt: nil))
        XCTAssertEqual(data.session.resetText(now: now), "")
        XCTAssertEqual(data.week.percent, 100)
        check(data.week.resetText(now: now, calendar: minsk), "resets Sat, 19:00", "сброс сб, 19:00")
        XCTAssertNil(data.extra)
    }

    func testResetTextTodayAndTomorrow() {
        func text(_ iso: String) -> String {
            Limit(percent: 1, resetsAt: UsageReader.parseDate(iso)).resetText(now: now, calendar: minsk)
        }
        check(text("2026-12-17T10:00:00+00:00"), "resets at 13:00", "сброс в 13:00")
        check(text("2026-12-17T22:00:00Z"), "resets tomorrow, 01:00", "сброс завтра, 01:00")
    }

    func testBalance() {
        func balance(_ extra: String) -> String? { parse(both, extra: extra)?.extra?.balanceText }
        check(balance(#"{"is_enabled":false,"monthly_limit":null,"used_credits":null,"currency":null}"#), "extra usage is off", "доплата отключена")
        check(balance(#"{"is_enabled":true,"monthly_limit":5000,"used_credits":1250.0,"currency":"usd"}"#), "$37.50 of $50.00", "$37.50 из $50.00")
        check(balance(#"{"is_enabled":true,"monthly_limit":null,"used_credits":1250,"currency":"EUR"}"#), "spent 12.50 EUR", "расход 12.50 EUR")
    }

    func testUnusableOutput() {
        XCTAssertNil(parse(#"{"kind":"session","percent":1}"#))
        XCTAssertNil(UsageReader.parseUsage("Please run /login \"usage_report\" {", now: now))
    }

    func testRunReadsOutputAndReportsMissingProgram() throws {
        XCTAssertEqual(try UsageReader.run("/bin/echo", ["привет"]), "привет\n")
        XCTAssertThrowsError(try UsageReader.run("/nonexistent", []))
    }
}

/// Checks sizes and, when SNAPSHOTS names a folder, saves pictures of the windows there.
@MainActor
final class ViewTests: XCTestCase {
    private func model(_ session: Int, _ week: Int) -> Model {
        let name = "AIStatusTests-\(UUID().uuidString)"
        let defaults = UserDefaults(suiteName: name)!
        addTeardownBlock { defaults.removePersistentDomain(forName: name) }
        let m = Model(defaults: defaults)
        m.data = UsageData(session: Limit(percent: session, resetsAt: Date().addingTimeInterval(3600)),
                           week: Limit(percent: week, resetsAt: Date().addingTimeInterval(3 * 86400)),
                           extra: ExtraUsage(enabled: true, used: 1250, limit: 100000), fetchedAt: Date(),
                           email: "someone@example.com", plan: "Team")
        return m
    }

    @discardableResult
    private func snapshot<V: View>(_ view: V, _ name: String, dark: Bool = false) throws -> NSSize {
        let host = NSHostingView(rootView: view)
        let window = NSWindow(contentRect: NSRect(origin: .zero, size: host.fittingSize), styleMask: [.borderless],
                              backing: .buffered, defer: false)
        window.isReleasedWhenClosed = false
        window.appearance = NSAppearance(named: dark ? .darkAqua : .aqua)
        window.contentView = host
        host.layoutSubtreeIfNeeded()
        RunLoop.main.run(until: Date().addingTimeInterval(0.3))
        if let folder = ProcessInfo.processInfo.environment["SNAPSHOTS"] {
            // Twice the size in points, as on a Retina screen.
            let rep = try XCTUnwrap(NSBitmapImageRep(
                bitmapDataPlanes: nil, pixelsWide: Int(host.bounds.width * 2), pixelsHigh: Int(host.bounds.height * 2),
                bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
                colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0))
            rep.size = host.bounds.size
            host.cacheDisplay(in: host.bounds, to: rep)
            let png = try XCTUnwrap(rep.representation(using: .png, properties: [:]))
            try png.write(to: URL(fileURLWithPath: folder).appendingPathComponent(name + ".png"))
        }
        return host.fittingSize
    }

    func testWidgetViews() throws {
        let m = model(78, 100)
        XCTAssertFalse(m.detailed, "the brief view is the default")
        let brief = try snapshot(WidgetView(model: m), "widget-brief", dark: true)
        m.detailed = true
        let detailed = try snapshot(WidgetView(model: m), "widget-detailed", dark: true)
        XCTAssertGreaterThan(detailed.height, brief.height)
        XCTAssertEqual(detailed.width, brief.width)
        try snapshot(WidgetView(model: model(9, 30)), "widget-light")
        m.error = Phrase("Claude Code does not respond", "Claude Code не отвечает")
        try snapshot(WidgetView(model: m), "widget-stale", dark: true)
        m.russian = true
        XCTAssertEqual(try snapshot(WidgetView(model: m), "widget-stale-ru", dark: true).width, brief.width)
        m.russian = false
    }

    func testSettingsAreRemembered() throws {
        let m = model(1, 1)
        m.detailed = true
        m.startHidden = true
        let again = Model(defaults: m.defaults)
        XCTAssertTrue(again.detailed)
        XCTAssertTrue(again.startHidden)
        XCTAssertFalse(again.onTop)
        XCTAssertFalse(again.russian, "English is the default")
        XCTAssertFalse(Lang.russian)
        again.russian = true
        XCTAssertTrue(Model(defaults: m.defaults).russian)
        XCTAssertTrue(Lang.russian)
        try snapshot(SettingsView(model: again), "settings-ru")
        again.russian = false
        XCTAssertEqual(again.theme, .system, "the theme of the system is the default")
        again.theme = .dark
        XCTAssertEqual(Model(defaults: m.defaults).theme, .dark)
        try snapshot(SettingsView(model: again), "settings-dark", dark: true)
        try snapshot(SettingsView(model: model(1, 1)), "settings")
        // Under the test runner the icon has to be given by hand; this also proves that the file is readable.
        let icon = URL(fileURLWithPath: #filePath).appendingPathComponent("../../../AppIcon.icns").standardized
        _ = NSApplication.shared
        NSApp.applicationIconImage = try XCTUnwrap(NSImage(contentsOf: icon))
        try snapshot(AboutView(model: m), "about")
    }

    func testPanelKeepsItsCornerWhenTheViewChanges() {
        _ = NSApplication.shared
        let m = model(1, 1)
        let panel = WidgetPanel(model: m, menu: NSMenu())
        let before = panel.frame
        XCTAssertGreaterThan(before.height, 100)
        m.detailed = true
        RunLoop.main.run(until: Date().addingTimeInterval(0.3))
        XCTAssertGreaterThan(panel.frame.height, before.height)
        XCTAssertEqual(panel.frame.maxY, before.maxY, accuracy: 0.5)
        XCTAssertEqual(panel.frame.minX, before.minX, accuracy: 0.5)
    }

    func testPanelFollowsTheTheme() {
        _ = NSApplication.shared
        let m = model(1, 1)
        let panel = WidgetPanel(model: m, menu: NSMenu())
        XCTAssertNil(panel.appearance, "by default the system decides")
        for (theme, name) in [(Theme.dark, NSAppearance.Name.darkAqua), (.light, .aqua)] {
            m.theme = theme
            RunLoop.main.run(until: Date().addingTimeInterval(0.2))
            XCTAssertEqual(panel.effectiveAppearance.name, name)
        }
        m.theme = .system
        RunLoop.main.run(until: Date().addingTimeInterval(0.2))
        XCTAssertNil(panel.appearance)
    }
}
