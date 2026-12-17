using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace AiStatus
{
    /// <summary>One limit window: how full it is and when it resets.</summary>
    public class Limit
    {
        public int Percent;
        public DateTime? ResetsAt;   // local time; null when the CLI reports none

        public string ResetText(DateTime now)
        {
            if (ResetsAt == null) return "";
            DateTime t = ResetsAt.Value;
            string time = t.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (t.Date == now.Date) return Lang.T("resets at ", "сброс в ") + time;
            if (t.Date == now.Date.AddDays(1)) return Lang.T("resets tomorrow, ", "сброс завтра, ") + time;
            string day = t.ToString("ddd", CultureInfo.GetCultureInfo(Lang.T("en-US", "ru-RU")));
            return Lang.T("resets " + day, "сброс " + day.ToLowerInvariant()) + ", " + time;
        }
    }

    public class UsageData
    {
        public Limit Session;   // rolling 5-hour window
        public Limit Week;      // 7 days, all models
        public ExtraUsage Extra;
        public DateTime FetchedAt;
        public string Email;    // null when the CLI does not say
        public string Plan;
    }

    /// <summary>Paid usage beyond the plan. Amounts are in minor units (cents).</summary>
    public class ExtraUsage
    {
        public bool Enabled;
        public decimal? Used, Limit;
        public string Currency = "USD";

        public string BalanceText()
        {
            if (!Enabled) return Lang.T("extra usage is off", "доплата отключена");
            if (Limit != null)
                return Money(Math.Max(0, Limit.Value - (Used ?? 0))) + Lang.T(" of ", " из ") + Money(Limit.Value);
            return Used != null ? Lang.T("spent ", "расход ") + Money(Used.Value) : Lang.T("no limit", "без лимита");
        }

        string Money(decimal minor)
        {
            bool whole = Currency == "JPY" || Currency == "KRW";   // these have no cents
            string n = (whole ? minor : minor / 100).ToString(whole ? "0" : "0.00", CultureInfo.InvariantCulture);
            return Currency == "USD" ? "$" + n : n + " " + Currency;
        }
    }

    public class UsageException : Exception
    {
        public readonly Phrase Reason;

        public UsageException(string en, string ru) : base(en)
        {
            Reason = new Phrase(en, ru);
        }
    }

    /// <summary>
    /// Reads the limits through the official CLI: `claude -p /usage`. It is a local command (no model
    /// request, no tokens spent), and the CLI takes care of signing in and refreshing the token.
    /// </summary>
    public static class UsageReader
    {
        const int TimeoutMs = 60000;
        // No session file, no MCP servers: only the limits are needed.
        const string UsageArgs = "-p /usage --output-format stream-json --verbose --no-session-persistence --strict-mcp-config";

        public static UsageData Read()
        {
            UsageData data = ParseUsage(RunCli(UsageArgs), DateTime.Now);
            IDictionary<string, object> account = AsObject(RunCli("auth status"));
            if (data == null)
            {
                bool signedOut = account != null && Equals(Get(account, "loggedIn"), false);
                if (signedOut) throw new UsageException("Sign in first: run claude", "Нужен вход: запустите claude");
                throw new UsageException("The limits are not available", "Лимиты недоступны");
            }
            if (account != null)
            {
                data.Email = Get(account, "email") as string;
                data.Plan = PlanName(Get(account, "subscriptionType") as string);
            }
            return data;
        }

        /// <summary>Finds the usage report in the CLI's output: one JSON object per line.</summary>
        public static UsageData ParseUsage(string output, DateTime now)
        {
            foreach (string line in output.Split('\n'))
            {
                if (line.IndexOf("\"usage_report\"", StringComparison.Ordinal) < 0) continue;
                object rates = Get(Get(AsObject(line), "usage_report"), "rate_limits");
                IEnumerable limits = Get(rates, "limits") as IEnumerable;
                if (limits == null) continue;

                UsageData data = new UsageData { FetchedAt = now, Extra = ParseExtra(Get(rates, "extra_usage")) };
                foreach (object item in limits)
                {
                    string kind = Get(item, "kind") as string;
                    if (kind == "session") data.Session = ParseLimit(item);
                    if (kind == "weekly_all") data.Week = ParseLimit(item);
                }
                if (data.Session != null && data.Week != null) return data;
            }
            return null;
        }

        static Limit ParseLimit(object o)
        {
            decimal percent = Number(Get(o, "percent")) ?? 0;
            Limit limit = new Limit { Percent = (int)Math.Floor(Math.Max(0, Math.Min(100, percent))) };
            DateTimeOffset t;
            if (DateTimeOffset.TryParse(Get(o, "resets_at") as string, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out t))
            {
                DateTime local = t.LocalDateTime.AddSeconds(30);   // the server may send 15:59:59.9
                limit.ResetsAt = local.Date.AddMinutes(Math.Floor(local.TimeOfDay.TotalMinutes));
            }
            return limit;
        }

        static ExtraUsage ParseExtra(object o)
        {
            if (o == null) return null;
            return new ExtraUsage
            {
                Enabled = Equals(Get(o, "is_enabled"), true),
                Used = Number(Get(o, "used_credits")),
                Limit = Number(Get(o, "monthly_limit")),
                Currency = ((Get(o, "currency") as string) ?? "USD").ToUpperInvariant()
            };
        }

        static string PlanName(string type)
        {
            if (string.IsNullOrEmpty(type)) return null;
            return char.ToUpperInvariant(type[0]) + type.Substring(1);   // "team" -> "Team"
        }

        static IDictionary<string, object> AsObject(string json)
        {
            try { return new JavaScriptSerializer().DeserializeObject(json) as IDictionary<string, object>; }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        static object Get(object o, string key)
        {
            IDictionary<string, object> d = o as IDictionary<string, object>;
            object value;
            return d != null && d.TryGetValue(key, out value) ? value : null;
        }

        static decimal? Number(object o)
        {
            return o is int || o is long || o is decimal || o is double
                ? Convert.ToDecimal(o, CultureInfo.InvariantCulture) : (decimal?)null;
        }

        static string RunCli(string args)
        {
            string exe = FindCli();
            if (exe == null) throw new UsageException("Claude Code CLI (the claude command) not found", "Не найден Claude Code CLI (команда claude)");

            ProcessStartInfo psi = new ProcessStartInfo();
            if (exe.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase))
            {
                psi.FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe";
                psi.Arguments = "/d /s /c \"\"" + exe + "\" " + args + "\"";
            }
            else
            {
                psi.FileName = exe;
                psi.Arguments = args;
            }
            psi.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardInput = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;

            // An inherited API key or a parent Claude session would switch the CLI to another account.
            List<string> drop = new List<string>();
            foreach (DictionaryEntry e in psi.EnvironmentVariables)
            {
                string k = ((string)e.Key).ToUpperInvariant();
                if ((k.StartsWith("CLAUDE") || k.StartsWith("ANTHROPIC_")) && k != "CLAUDE_CONFIG_DIR")
                    drop.Add((string)e.Key);
            }
            foreach (string k in drop) psi.EnvironmentVariables.Remove(k);

            StringBuilder sb = new StringBuilder();
            DataReceivedEventHandler collect = delegate(object s, DataReceivedEventArgs e)
            {
                if (e.Data != null) lock (sb) sb.AppendLine(e.Data);
            };
            using (Process p = new Process())
            {
                p.StartInfo = psi;
                p.OutputDataReceived += collect;
                p.ErrorDataReceived += delegate { };   // drained so that the CLI never blocks on it
                p.Start();
                p.StandardInput.Close();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                if (!p.WaitForExit(TimeoutMs))
                {
                    try { p.Kill(); } catch (Exception) { }
                    throw new UsageException("Claude Code does not respond", "Claude Code не отвечает");
                }
                p.WaitForExit();   // flush the redirected streams
            }
            lock (sb) return sb.ToString();
        }

        static string FindCli()
        {
            List<string> candidates = new List<string>();
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            candidates.Add(Path.Combine(home, @".local\bin\claude.exe"));
            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string raw in path.Split(';'))
            {
                string dir = raw.Trim().Trim('"');
                if (dir.Length == 0 || dir.IndexOfAny(Path.GetInvalidPathChars()) >= 0) continue;
                candidates.Add(Path.Combine(dir, "claude.exe"));
                candidates.Add(Path.Combine(dir, "claude.cmd"));
            }
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            candidates.Add(Path.Combine(appData, @"npm\claude.cmd"));
            foreach (string c in candidates) if (File.Exists(c)) return c;
            return null;
        }
    }
}
