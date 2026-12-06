using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace HamSmartAbilities {
    // Korean is the source language. Each catalog in src/i18n maps a Korean string to its translation
    // and is embedded as HamSmartAbilities.<CODE>.json. Unknown languages fall back to English.
    internal static class SmartText {
        static readonly Dictionary<string, Dictionary<string, string>> catalogs = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

        internal static string Code(string gameCode) {
            string code = (gameCode ?? "").ToUpperInvariant();
            switch (code) {
                case "KO": return "KR";
                case "JA": return "JP";
                case "ZH": case "ZH-CN": return "CN";
                case "ZH-TW": case "TW": return "ZHTW";
                case "PT-BR": case "BR": return "PTBR";
                case "VI": return "VN";
            }
            return code;
        }

        static Dictionary<string, string> Catalog(string code) {
            if (code == "KR") return null;
            if (catalogs.TryGetValue(code, out var table)) return table;
            var assembly = typeof(SmartText).Assembly;
            try {
                using (var stream = assembly.GetManifestResourceStream("HamSmartAbilities." + code + ".json")) {
                    if (stream != null)
                        using (var reader = new StreamReader(stream, Encoding.UTF8))
                            table = JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd());
                }
            } catch (Exception e) { Plugin.Warn("Catalog " + code + " failed: " + e.Message); }
            if (table == null && code != "EN") table = Catalog("EN");
            return catalogs[code] = table;
        }

        internal static string In(string code, string korean) {
            var table = Catalog(code);
            return table != null && table.TryGetValue(korean, out var text) && !string.IsNullOrEmpty(text) ? text : korean;
        }

        internal static string T(string korean) => In(Code(Lang.langCode), korean);
        internal static string T(string korean, params object[] args) => string.Format(T(korean), args);
    }
}
