using System;
using System.Reflection;
using System.Runtime.Versioning;
using Microsoft.Win32;

[assembly: AssemblyTitle("AI Status")]
[assembly: AssemblyProduct("AI Status")]
[assembly: AssemblyCompany(AiStatus.Product.Author)]
[assembly: AssemblyCopyright("© 2026 " + AiStatus.Product.Author + ". " + AiStatus.Product.LicenseName)]
[assembly: AssemblyVersion(AiStatus.Product.Version + ".0")]
[assembly: AssemblyFileVersion(AiStatus.Product.Version + ".0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

namespace AiStatus
{
    /// <summary>What the program and its installer have to agree on.</summary>
    public static class Product
    {
        public const string Version = "1.2.0";
        public const string Name = "AI Status";
        public const string Author = "Voroshilov Dmitriy";
        public const string AuthorEmail = "avaryclan@gmail.com";
        public const string LicenseName = "PolyForm Noncommercial License 1.0.0";
        public const string LicenseUrl = "https://polyformproject.org/licenses/noncommercial/1.0.0";
        public const string LicenseFile = "LICENSE.txt";
        public const string ExeName = "AIStatus.exe";
        public const string SettingsName = "settings.ini";
        public const string MutexName = "AIStatus.SingleInstance";
        public const string ExitEventName = "AIStatus.Exit";   // the installer asks the program to close
    }

    /// <summary>The per-user "Run" registry entry.</summary>
    public static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "AIStatus";

        public static bool IsOn(string exePath)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k != null && string.Equals(k.GetValue(RunName) as string, Quote(exePath),
                    StringComparison.OrdinalIgnoreCase);
        }

        public static void Set(string exePath, bool on)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue(RunName, Quote(exePath));
                else k.DeleteValue(RunName, false);
            }
        }

        static string Quote(string path)
        {
            return "\"" + path + "\"";
        }
    }
}
