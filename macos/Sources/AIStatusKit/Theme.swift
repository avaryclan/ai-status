import AppKit

/// Light or dark look of the widget and the windows. The menu bar and its menu always follow the system.
enum Theme: String, CaseIterable {
    case system, light, dark

    var title: String {
        switch self {
        case .system: return tr("As in macOS", "Как в macOS")
        case .light: return tr("Light", "Светлая")
        case .dark: return tr("Dark", "Тёмная")
        }
    }

    /// What a window takes as its `appearance`; nil follows the system, also when the system changes.
    var appearance: NSAppearance? {
        switch self {
        case .system: return nil
        case .light: return NSAppearance(named: .aqua)
        case .dark: return NSAppearance(named: .darkAqua)
        }
    }
}
