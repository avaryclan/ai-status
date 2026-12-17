import SwiftUI

struct SettingsView: View {
    @ObservedObject var model: Model
    @State private var failure: String?

    var body: some View {
        VStack(alignment: .leading, spacing: 20) {
            VStack(alignment: .leading, spacing: 4) {
                Toggle("Запускать при входе в систему", isOn: Binding(
                    get: { model.startsAtLogin },
                    set: { on in
                        do { try model.setStartsAtLogin(on); failure = nil }
                        catch { failure = "Не удалось изменить автозапуск: \(error.localizedDescription)" }
                    }))
                if let failure {
                    Text(failure).font(.caption).foregroundStyle(.red).fixedSize(horizontal: false, vertical: true)
                }
            }
            group("При запуске открывать", $model.startHidden,
                  "Виджет и значок в строке меню", "Только значок в строке меню (виджет свёрнут)")
            Toggle("Держать виджет поверх всех окон", isOn: $model.onTop)
            group("Вид виджета", $model.detailed,
                  "Кратко: только бублики", "Подробно: учётная запись, подписка и баланс")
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
    var body: some View {
        HStack(alignment: .top, spacing: 20) {
            Image(nsImage: NSApp.applicationIconImage).resizable().frame(width: 80, height: 80)
            VStack(alignment: .leading, spacing: 8) {
                VStack(alignment: .leading, spacing: 2) {
                    Text(Product.name).font(.system(size: 22, weight: .semibold))
                    Text("Версия \(Product.version)")
                }
                .padding(.bottom, 4)
                Text("Показывает, сколько израсходовано из лимитов Claude: за текущее 5-часовое окно и за неделю.")
                Text("Данные даёт консольная версия Claude Code (CLI, команда claude), она должна быть установлена. Токены на это не тратятся, пароли и ключи программа не читает.")
                Text("Разработчик: \(Product.author), [\(Product.authorEmail)](mailto:\(Product.authorEmail))")
                Text("Бесплатна для некоммерческого использования. Лицензия: [\(Product.licenseName)](\(Product.licenseURL))")
                Text("Неофициальная программа, не связана с компанией Anthropic.")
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
    private let title: String
    private let content: () -> Content
    private var window: NSWindow?

    init(_ title: String, @ViewBuilder content: @escaping () -> Content) {
        self.title = title
        self.content = content
    }

    func show() {
        if window == nil {
            let w = NSWindow(contentViewController: NSHostingController(rootView: content()))
            w.title = title
            w.styleMask = [.titled, .closable]
            w.isReleasedWhenClosed = false
            w.center()
            window = w
        }
        NSApp.activate(ignoringOtherApps: true)
        window?.makeKeyAndOrderFront(nil)
    }
}
