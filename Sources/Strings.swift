import Foundation

/// Interface language: Azerbaijani on an Azerbaijani Mac, English everywhere else, or whatever was picked in the menu.
var interfaceIsAzerbaijani: Bool {
    get { (UserDefaults.standard.string(forKey: "ui") ?? (Locale.preferredLanguages.first?.hasPrefix("az") == true ? "az" : "en")) == "az" }
    set { UserDefaults.standard.set(newValue ? "az" : "en", forKey: "ui") }
}
func L(_ az: String, _ en: String) -> String { interfaceIsAzerbaijani ? az : en }
