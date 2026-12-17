import Foundation

/// One limit window: how full it is and when it resets.
public struct Limit: Equatable {
    public var percent: Int
    public var resetsAt: Date?

    public func resetText(now: Date, calendar: Calendar = .current) -> String {
        guard let date = resetsAt else { return "" }
        let format = DateFormatter()
        format.locale = Locale(identifier: "en_US_POSIX")
        format.timeZone = calendar.timeZone
        format.dateFormat = "HH:mm"
        let time = format.string(from: date)
        if calendar.isDate(date, inSameDayAs: now) { return tr("resets at \(time)", "сброс в \(time)") }
        if let tomorrow = calendar.date(byAdding: .day, value: 1, to: now), calendar.isDate(date, inSameDayAs: tomorrow) {
            return tr("resets tomorrow, \(time)", "сброс завтра, \(time)")
        }
        format.locale = Locale(identifier: tr("en_US", "ru_RU"))
        format.dateFormat = "EE"
        let day = format.string(from: date)
        return tr("resets \(day), \(time)", "сброс \(day.lowercased()), \(time)")
    }
}

/// Paid usage beyond the plan. Amounts are in minor units (cents).
public struct ExtraUsage: Equatable {
    public var enabled: Bool
    public var used: Double?
    public var limit: Double?
    public var currency = "USD"

    public var balanceText: String {
        guard enabled else { return tr("extra usage is off", "доплата отключена") }
        if let limit { return money(max(0, limit - (used ?? 0))) + tr(" of ", " из ") + money(limit) }
        if let used { return tr("spent ", "расход ") + money(used) }
        return tr("no limit", "без лимита")
    }

    private func money(_ minor: Double) -> String {
        let whole = ["JPY", "KRW"].contains(currency)   // these have no cents
        let text = String(format: whole ? "%.0f" : "%.2f", whole ? minor : minor / 100)
        return currency == "USD" ? "$\(text)" : "\(text) \(currency)"
    }
}

public struct UsageData: Equatable {
    public var session: Limit   // rolling 5-hour window
    public var week: Limit      // 7 days, all models
    public var extra: ExtraUsage?
    public var fetchedAt: Date
    public var email: String?
    public var plan: String?
}

public struct UsageError: Error, Equatable {
    let reason: Phrase

    init(_ en: String, _ ru: String) { reason = Phrase(en, ru) }
}

/// Reads the limits through the official CLI: `claude -p /usage`. It is a local command (no model
/// request, no tokens spent), and the CLI takes care of signing in and refreshing the token.
public enum UsageReader {
    static let timeout: TimeInterval = 60
    // No session file, no MCP servers: only the limits are needed.
    static let usageArguments = ["-p", "/usage", "--output-format", "stream-json", "--verbose",
                                 "--no-session-persistence", "--strict-mcp-config"]

    /// Blocks for a few seconds; call it off the main thread.
    public static func read() throws -> UsageData {
        guard let cli = findCLI() else {
            throw UsageError("Claude Code CLI (the claude command) not found", "Не найден Claude Code CLI (команда claude)")
        }
        let usage = parseUsage(try run(cli, usageArguments), now: Date())
        let account = object(try run(cli, ["auth", "status"]))
        guard var data = usage else {
            if account?["loggedIn"] as? Bool == false {
                throw UsageError("Sign in first: run claude", "Нужен вход: запустите claude")
            }
            throw UsageError("The limits are not available", "Лимиты недоступны")
        }
        data.email = account?["email"] as? String
        data.plan = (account?["subscriptionType"] as? String).flatMap(planName)
        return data
    }

    // MARK: Parsing

    /// Finds the usage report in the CLI's output: one JSON object per line.
    static func parseUsage(_ output: String, now: Date) -> UsageData? {
        for line in output.split(whereSeparator: \.isNewline) where line.contains("\"usage_report\"") {
            guard let report = object(String(line))?["usage_report"] as? [String: Any],
                  let rates = report["rate_limits"] as? [String: Any],
                  let limits = rates["limits"] as? [[String: Any]] else { continue }
            func limit(_ kind: String) -> Limit? {
                limits.first { $0["kind"] as? String == kind }.map(parseLimit)
            }
            guard let session = limit("session"), let week = limit("weekly_all") else { continue }
            return UsageData(session: session, week: week, extra: parseExtra(rates["extra_usage"]), fetchedAt: now)
        }
        return nil
    }

    private static func parseLimit(_ o: [String: Any]) -> Limit {
        let percent = (o["percent"] as? NSNumber)?.doubleValue ?? 0
        return Limit(percent: Int(min(100, max(0, percent))), resetsAt: (o["resets_at"] as? String).flatMap(parseDate))
    }

    static func parseDate(_ text: String) -> Date? {
        // Fractions of a second come with any number of digits, which the formatter rejects.
        let plain = text.replacingOccurrences(of: #"\.\d+"#, with: "", options: .regularExpression)
        guard let date = ISO8601DateFormatter().date(from: plain) else { return nil }
        let minutes = ((date.timeIntervalSince1970 + 30) / 60).rounded(.down)   // 15:59:59 means 16:00
        return Date(timeIntervalSince1970: minutes * 60)
    }

    private static func parseExtra(_ value: Any?) -> ExtraUsage? {
        guard let o = value as? [String: Any] else { return nil }
        return ExtraUsage(enabled: o["is_enabled"] as? Bool ?? false,
                          used: (o["used_credits"] as? NSNumber)?.doubleValue,
                          limit: (o["monthly_limit"] as? NSNumber)?.doubleValue,
                          currency: (o["currency"] as? String)?.uppercased() ?? "USD")
    }

    private static func planName(_ type: String) -> String? {
        type.isEmpty ? nil : type.prefix(1).uppercased() + type.dropFirst()   // "team" -> "Team"
    }

    private static func object(_ json: String) -> [String: Any]? {
        (try? JSONSerialization.jsonObject(with: Data(json.utf8))) as? [String: Any]
    }

    // MARK: Running the CLI

    static func findCLI() -> String? {
        let home = NSHomeDirectory()
        let known = ["\(home)/.local/bin/claude", "/opt/homebrew/bin/claude", "/usr/local/bin/claude",
                     "\(home)/.claude/local/claude"]
        if let path = known.first(where: FileManager.default.isExecutableFile) { return path }
        // Installed somewhere else (nvm, for example): programs started from Finder do not get the
        // terminal's PATH, so ask the login shell.
        let output = try? run("/bin/zsh", ["-lic", "command -v claude"])
        return output?.split(whereSeparator: \.isNewline).map(String.init)
            .last { $0.hasPrefix("/") && FileManager.default.isExecutableFile(atPath: $0) }
    }

    static func run(_ path: String, _ arguments: [String]) throws -> String {
        let process = Process()
        process.executableURL = URL(fileURLWithPath: path)
        process.arguments = arguments
        process.currentDirectoryURL = FileManager.default.temporaryDirectory
        process.standardInput = FileHandle.nullDevice
        process.standardError = FileHandle.nullDevice
        let pipe = Pipe()
        process.standardOutput = pipe

        // An inherited API key or a parent Claude session would switch the CLI to another account.
        var env = ProcessInfo.processInfo.environment.filter { key, _ in
            key == "CLAUDE_CONFIG_DIR" || !(key.hasPrefix("CLAUDE") || key.hasPrefix("ANTHROPIC_"))
        }
        // An npm-installed CLI needs `node`, which lies next to it or in one of the usual places.
        let folder = (path as NSString).deletingLastPathComponent
        env["PATH"] = [folder, "/opt/homebrew/bin", "/usr/local/bin", env["PATH"] ?? "/usr/bin:/bin"].joined(separator: ":")
        process.environment = env

        do { try process.run() } catch {
            throw UsageError("Could not start Claude Code", "Не удалось запустить Claude Code")
        }
        let killer = DispatchWorkItem { process.terminate() }
        DispatchQueue.global().asyncAfter(deadline: .now() + timeout, execute: killer)
        let data = pipe.fileHandleForReading.readDataToEndOfFile()
        process.waitUntilExit()
        killer.cancel()
        if process.terminationReason == .uncaughtSignal {
            throw UsageError("Claude Code does not respond", "Claude Code не отвечает")
        }
        return String(decoding: data, as: UTF8.self)
    }
}
