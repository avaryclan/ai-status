namespace AiStatus
{
    /// <summary>The interface language: English unless the user picks Russian.</summary>
    public static class Lang
    {
        public const string Key = "lang";

        public static bool Russian;

        /// <summary>Both wordings stand side by side in the code; this picks the current one.</summary>
        public static string T(string en, string ru)
        {
            return Russian ? ru : en;
        }

        /// <summary>How the language is written in the settings file.</summary>
        public static string Code
        {
            get { return Russian ? "ru" : "en"; }
            set { Russian = value == "ru"; }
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
