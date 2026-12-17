using System;
using System.IO;

namespace AiStatus
{
    /// <summary>The interface language: English unless the user picks Russian.</summary>
    public static class Lang
    {
        const string Key = "lang=";

        public static bool Russian;

        /// <summary>Both wordings stand side by side in the code; this picks the current one.</summary>
        public static string T(string en, string ru)
        {
            return Russian ? ru : en;
        }

        public static string SettingsLine
        {
            get { return Key + (Russian ? "ru" : "en"); }
        }

        /// <summary>Takes the language from the program's settings file; English when there is none.</summary>
        public static void Load(string settingsPath)
        {
            Russian = false;
            try
            {
                if (File.Exists(settingsPath))
                    Russian = Array.IndexOf(File.ReadAllLines(settingsPath), Key + "ru") >= 0;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>For the installer: sets the language and leaves the other settings as they are.</summary>
        public static void Save(string settingsPath)
        {
            string[] lines = File.Exists(settingsPath) ? File.ReadAllLines(settingsPath) : new string[0];
            int i = Array.FindIndex(lines, delegate(string line) { return line.StartsWith(Key, StringComparison.Ordinal); });
            if (i < 0)
            {
                i = lines.Length;
                Array.Resize(ref lines, i + 1);
            }
            lines[i] = SettingsLine;
            File.WriteAllLines(settingsPath, lines);
        }
    }

    /// <summary>A message that is kept for a while and must follow a change of the language.</summary>
    public class Phrase
    {
        readonly string en, ru;

        public Phrase(string en, string ru)
        {
            this.en = en;
            this.ru = ru;
        }

        public override string ToString()
        {
            return Lang.T(en, ru);
        }
    }
}
