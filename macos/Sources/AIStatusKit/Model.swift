import Foundation
import ServiceManagement

public enum Product {
    public static let name = "AI Status"
    static let author = "Voroshilov Dmitriy"
    static let authorEmail = "avaryclan@gmail.com"
    static let licenseName = "PolyForm Noncommercial License 1.0.0"
    static let licenseURL = "https://polyformproject.org/licenses/noncommercial/1.0.0"
    static var version: String {
        Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String ?? "–"
    }
}

/// What the widget, the menu bar item and the settings window show.
@MainActor
final class Model: ObservableObject {
    @Published var data: UsageData?
    @Published var error: String?

    @Published var detailed: Bool { didSet { defaults.set(detailed, forKey: "detailed") } }
    @Published var onTop: Bool { didSet { defaults.set(onTop, forKey: "onTop") } }
    @Published var startHidden: Bool { didSet { defaults.set(startHidden, forKey: "startHidden") } }

    let defaults: UserDefaults

    init(defaults: UserDefaults = .standard) {
        self.defaults = defaults
        detailed = defaults.bool(forKey: "detailed")
        onTop = defaults.bool(forKey: "onTop")
        startHidden = defaults.bool(forKey: "startHidden")
    }

    var stale: Bool { error != nil }

    var statusLine: String? {
        guard let error else { return data == nil ? "Загрузка…" : nil }
        guard let data else { return error }
        let format = DateFormatter()
        format.dateFormat = "HH:mm"
        return "\(error) · данные от \(format.string(from: data.fetchedAt))"
    }

    // Login item. The system keeps this switch, so it is read back rather than stored.
    var startsAtLogin: Bool { SMAppService.mainApp.status == .enabled }

    func setStartsAtLogin(_ on: Bool) throws {
        objectWillChange.send()
        if on { try SMAppService.mainApp.register() } else { try SMAppService.mainApp.unregister() }
    }
}
