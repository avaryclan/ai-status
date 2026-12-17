/// The interface language: English unless the user picks Russian. Changed only on the main thread, by `Model`.
enum Lang {
    static var russian = false
}

/// Both wordings stand side by side in the code; this picks the current one.
func tr(_ en: String, _ ru: String) -> String {
    Lang.russian ? ru : en
}

/// A message that is kept for a while and must follow a change of the language.
public struct Phrase: Equatable, Sendable {
    let en: String
    let ru: String

    init(_ en: String, _ ru: String) {
        self.en = en
        self.ru = ru
    }

    var text: String { tr(en, ru) }
}
