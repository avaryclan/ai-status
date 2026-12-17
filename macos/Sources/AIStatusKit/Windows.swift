import SwiftUI

struct SettingsView: View {
    @ObservedObject var model: Model
    @State private var failure: String?

    var body: some View {
        VStack(alignment: .leading, spacing: 20) {
            VStack(alignment: .leading, spacing: 8) {
                Text("Language / Язык").fontWeight(.semibold)
                Picker("Language", selection: $model.russian) {
                    Text("English").tag(false)
                    Text("Русский").tag(true)
                }
                .pickerStyle(.radioGroup)
                .horizontalRadioGroupLayout()
                .labelsHidden()
            }
            VStack(alignment: .leading, spacing: 8) {
                Text(tr("Theme", "Тема")).fontWeight(.semibold)
                Picker("Theme", selection: $model.theme) {
                    ForEach(Theme.allCases, id: \.self) { Text($0.title).tag($0) }
                }
                .pickerStyle(.radioGroup)
                .horizontalRadioGroupLayout()
                .labelsHidden()
            }
            VStack(alignment: .leading, spacing: 4) {
                Toggle(tr("Start at login", "Запускать при входе в систему"), isOn: Binding(
                    get: { model.startsAtLogin },
                    set: { on in
                        do { try model.setStartsAtLogin(on); failure = nil }
                        catch { failure = tr("Could not change autostart: ", "Не удалось изменить автозапуск: ") + error.localizedDescription }
                    }))
                if let failure {
                    Text(failure).font(.caption).foregroundStyle(.red).fixedSize(horizontal: false, vertical: true)
                }
            }
            group(tr("At startup open", "При запуске открывать"), $model.startHidden,
                  tr("The widget and the menu bar icon", "Виджет и значок в строке меню"),
                  tr("Only the menu bar icon (widget hidden)", "Только значок в строке меню (виджет свёрнут)"))
            Toggle(tr("Keep the widget on top of all windows", "Держать виджет поверх всех окон"), isOn: $model.onTop)
            group(tr("Widget view", "Вид виджета"), $model.detailed,
                  tr("Brief: only the rings", "Кратко: только бублики"),
                  tr("Detailed: account, plan and balance", "Подробно: учётная запись, подписка и баланс"))
        }
        .padding(24)
        .frame(width: 400, alignment: .leading)
    }

    private func group(_ title: String, _ value: Binding<Bool>, _ off: String, _ on: String) -> some View {
        VStack(alignment: .leading, spacing: 8) {
            Text(title).fontWeight(.semibold)
            Picker(title, selection: value) {
                Text(off).tag(false)
                Text(on).tag(true)
            }
            .pickerStyle(.radioGroup)
            .labelsHidden()
        }
    }
}

struct AboutView: View {
    @ObservedObject var model: Model   // only to redraw when the language changes

    var body: some View {
        HStack(alignment: .top, spacing: 20) {
            Image(nsImage: NSApp.applicationIconImage).resizable().frame(width: 80, height: 80)
            VStack(alignment: .leading, spacing: 8) {
                VStack(alignment: .leading, spacing: 2) {
                    Text(Product.name).font(.system(size: 22, weight: .semibold))
                    Text(tr("Version", "Версия") + " " + Product.version)
                }
                .padding(.bottom, 4)
                Text(tr("Shows how much of your Claude limits is used: in the current 5-hour window and this week.",
                        "Показывает, сколько израсходовано из лимитов Claude: за текущее 5-часовое окно и за неделю."))
                Text(tr("The data comes from the Claude Code CLI (the claude command), which must be installed. This spends no tokens, and the program does not read passwords or keys.",
                        "Данные даёт консольная версия Claude Code (CLI, команда claude), она должна быть установлена. Токены на это не тратятся, пароли и ключи программа не читает."))
                // LocalizedStringKey turns the Markdown links into real ones.
                Text(LocalizedStringKey(tr("Developer", "Разработчик")
                    + ": \(Product.author), [\(Product.authorEmail)](mailto:\(Product.authorEmail))"))
                Text(LocalizedStringKey(tr("Free for noncommercial use. License", "Бесплатна для некоммерческого использования. Лицензия")
                    + ": [\(Product.licenseName)](\(Product.licenseURL))"))
                Text(tr("An unofficial program, not affiliated with Anthropic.",
                        "Неофициальная программа, не связана с компанией Anthropic."))
            }
            .fixedSize(horizontal: false, vertical: true)
            .frame(width: 330, alignment: .leading)
        }
        .padding(24)
    }
}

/// A titled window made on first use and then kept.
@MainActor
final class DialogWindow<Content: View> {
    private let model: Model
    private let title: () -> String
    private let content: () -> Content
    private var window: NSWindow?

    init(_ model: Model, _ title: @escaping @autoclosure () -> String, @ViewBuilder content: @escaping () -> Content) {
        self.model = model
        self.title = title
        self.content = content
    }

    func show() {
        if window == nil {
            let w = NSWindow(contentViewController: NSHostingController(rootView: content()))
            w.styleMask = [.titled, .closable]
            w.isReleasedWhenClosed = false
            w.center()
            window = w
        }
        update()
        NSApp.activate(ignoringOtherApps: true)
        window?.makeKeyAndOrderFront(nil)
    }

    /// Takes over a changed language or theme.
    func update() {
        window?.title = title()
        window?.appearance = model.theme.appearance
    }
}
