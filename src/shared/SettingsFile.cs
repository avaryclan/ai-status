using System;
using System.IO;

namespace AiStatus
{
    /// <summary>
    /// The language and the theme in settings.ini. The installer sets them too, so this part is shared;
    /// the rest of the file belongs to the program (see Settings).
    /// </summary>
    public static class SettingsFile
    {
        /// <summary>Missing file or lines mean the defaults: English, the theme of the system.</summary>
        public static void LoadLook(string path)
        {
            string[] lines = new string[0];
            try
            {
                if (File.Exists(path)) lines = File.ReadAllLines(path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Lang.Code = Find(lines, Lang.Key);
            Theme.Code = Find(lines, Theme.Key);
        }

        public static string[] LookLines
        {
            get { return new[] { Lang.Key + "=" + Lang.Code, Theme.Key + "=" + Theme.Code }; }
        }

        /// <summary>Writes the language and the theme and leaves the other lines as they are.</summary>
        public static void SaveLook(string path)
        {
            string[] lines = File.Exists(path) ? File.ReadAllLines(path) : new string[0];
            string[] others = Array.FindAll(lines, delegate(string line)
            {
                return !IsFor(line, Lang.Key) && !IsFor(line, Theme.Key);
            });
            string[] look = LookLines;
            string[] all = new string[look.Length + others.Length];
            look.CopyTo(all, 0);
            others.CopyTo(all, look.Length);
            File.WriteAllLines(path, all);
        }

        static bool IsFor(string line, string key)
        {
            return line.StartsWith(key + "=", StringComparison.Ordinal);
        }

        static string Find(string[] lines, string key)
        {
            string line = Array.Find(lines, delegate(string l) { return IsFor(l, key); });
            return line == null ? "" : line.Substring(key.Length + 1);
        }
    }
}
