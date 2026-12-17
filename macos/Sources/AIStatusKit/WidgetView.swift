import SwiftUI

enum Palette {
    static let ok = NSColor(srgbRed: 0x2E / 255, green: 0xA0 / 255, blue: 0x7A / 255, alpha: 1)
    static let warn = NSColor(srgbRed: 0xE5 / 255, green: 0xA0 / 255, blue: 0x1F / 255, alpha: 1)
    static let full = NSColor(srgbRed: 0xDC / 255, green: 0x3F / 255, blue: 0x45 / 255, alpha: 1)
    static let stale = NSColor(srgbRed: 0x80 / 255, green: 0x84 / 255, blue: 0x8C / 255, alpha: 1)

    static func color(percent: Int?, stale isStale: Bool) -> NSColor {
        guard let percent, !isStale else { return stale }
        return percent >= 90 ? full : percent >= 70 ? warn : ok
    }
}

/// A ring that fills clockwise from the top, with the percentage in the middle.
struct Donut: View {
    let percent: Int?
    let stale: Bool

    var body: some View {
        ZStack {
            Circle().stroke(Color.primary.opacity(0.13), lineWidth: 11)
            Circle()
                .trim(from: 0, to: CGFloat(percent ?? 0) / 100)
                .stroke(Color(nsColor: Palette.color(percent: percent, stale: stale)),
                        style: StrokeStyle(lineWidth: 11, lineCap: (percent ?? 0) > 0 ? .round : .butt))
                .rotationEffect(.degrees(-90))
                .animation(.easeOut(duration: 0.6), value: percent)
            Text(percent.map { "\($0)%" } ?? "–")
                .font(.system(size: 22, weight: .semibold))
                .monospacedDigit()
        }
        .padding(5.5)
        .frame(width: 92, height: 92)
    }
}

struct WidgetView: View {
    @ObservedObject var model: Model
    @Environment(\.colorScheme) private var scheme

    var body: some View {
        VStack(spacing: 0) {
            HStack(spacing: 0) {
                column(model.data?.session, tr("5 hours", "5 часов"))
                column(model.data?.week, tr("Week", "Неделя"))
            }
            if model.detailed, let data = model.data { account(data) }
            if let line = model.statusLine {
                Text(line)
                    .font(.system(size: 11))
                    .foregroundStyle(.secondary)
                    .multilineTextAlignment(.center)
                    .fixedSize(horizontal: false, vertical: true)
                    .frame(width: 248)
                    .padding(.top, 8)
            }
        }
        .padding(EdgeInsets(top: 14, leading: 8, bottom: 12, trailing: 8))
        .background(card)
        .fixedSize()
    }

    private var card: some View {
        let shape = RoundedRectangle(cornerRadius: 14, style: .continuous)
        let fill = scheme == .dark ? Color(red: 0.118, green: 0.125, blue: 0.145).opacity(0.93)
                                   : Color(red: 0.984, green: 0.984, blue: 0.988).opacity(0.95)
        return shape.fill(fill).overlay(shape.strokeBorder(Color.primary.opacity(0.13)))
    }

    private func column(_ limit: Limit?, _ title: String) -> some View {
        VStack(spacing: 0) {
            Donut(percent: limit?.percent, stale: model.stale)
            Text(title).font(.system(size: 13, weight: .semibold)).padding(.top, 8)
            // A space keeps the line's height when there is nothing to say.
            Text(limit.map { $0.resetText(now: Date()) }.flatMap { $0.isEmpty ? nil : $0 } ?? " ")
                .font(.system(size: 11)).foregroundStyle(.secondary).padding(.top, 1)
        }
        .frame(width: 134)
    }

    private func account(_ data: UsageData) -> some View {
        VStack(spacing: 3) {
            Divider().padding(.bottom, 5)
            row(tr("Account", "Учётная запись"), data.email ?? "–")
            row(tr("Plan", "Подписка"), data.plan.map { "Claude \($0)" } ?? "–")
            row(tr("Balance", "Баланс"), data.extra?.balanceText ?? tr("no data", "нет данных"))
        }
        .frame(width: 248)
        .padding(.top, 10)
    }

    private func row(_ name: String, _ value: String) -> some View {
        HStack(spacing: 8) {
            Text(name).foregroundStyle(.secondary).fixedSize()
            Text(value).lineLimit(1).truncationMode(.middle).help(value)
                .frame(maxWidth: .infinity, alignment: .trailing)
        }
        .font(.system(size: 12))
    }
}
