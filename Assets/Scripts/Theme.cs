using System.Text.RegularExpressions;

namespace Pfahlstadt
{
    /// Übersetzt Texte vom Server (Berichte, Hilfe, Ortsnamen) in die Mafia-Welt.
    /// Der Server ist mit der Web-Testversion geteilt und spricht noch "Pfahlstadt".
    public static class Theme
    {
        static readonly (string, string)[] Words =
        {
            ("Möwenbank", "Hafenviertel"),
            ("Krabbensand", "Klein-Italien"),
            ("Seehundsplate", "Altstadt"),
            ("Bernsteinriff", "Bahnhofsviertel"),
            ("Nebelhallig", "Fischmarkt"),
            ("Priel-Insel", "Theaterviertel"),
            ("Austernbank", "Schlachthof"),
            ("Sturmwarft", "Westend"),
            ("Robbeneck", "Ziegelei"),
            ("Muschelplate", "Brauereiviertel"),
            ("Tangfeld", "Chinatown"),
            ("Dünenhallig", "Speicherstadt"),
            ("Schlickwall", "Rotlichtgasse"),
            ("Wrackbucht", "Kanalufer"),
            ("Leuchtsand", "Goldküste"),
            ("Graue Plate", "Gaswerk"),
            ("Salzwiese", "Rennbahn"),
            ("Kormoranriff", "Nordbahnhof"),
            ("Allianzburg", "Familiensitz"),
            ("Allianzen", "Familien"),
            ("Allianz-", "Familien-"),
            ("Allianz", "Familie"),
            ("versenkt", "besiegt"),
            ("Gezeitenuhr (Wahrzeichen)", "Goldene Statue (Wahrzeichen)"),
            ("Gezeitenuhr", "Goldene Statue"),
            ("Gezeitenturm", "Haus des Bosses"),
            ("Gezeitenturm-Stufe", "Boss-Stufe"),
            ("Treibholzsammler", "Wettbüro"),
            ("Muschelzucht", "Restaurant"),
            ("Regenfänger", "Tankstelle"),
            ("Wracktaucher", "Schmugglerhafen"),
            ("Unterkunft", "Mietshaus"),
            ("Heilerhütte", "Hinterhof-Doktor"),
            ("Räucherei", "Kühlhaus"),
            ("Küche", "Bar"),
            ("Kaserne", "Trainingshalle"),
            ("Wachturm", "Späherposten"),
            ("Festungsmauer", "Reviermauer"),
            ("Abwehrtürme", "Wachposten"),
            ("Abwehrturm", "Wachposten"),
            ("Harpunierhof", "Schießstand"),
            ("Harpuniere", "Schützen"),
            ("Harpunier", "Schütze"),
            ("Wachstube", "Türsteher-Club"),
            ("Schildwachen", "Türsteher"),
            ("Schildwache", "Türsteher"),
            ("Enterhalle", "Boxclub"),
            ("Enterer", "Schläger"),
            ("Schleuderplatz", "Schrottplatz"),
            ("Schleuderer", "Brecher"),
            ("Wattläuferhütte", "Kurierdienst"),
            ("Wattläufer", "Kuriere"),
            ("Seefahrer-Akademie", "Büro des Consigliere"),
            ("Akademie", "Consigliere"),
            ("Werft", "Autowerkstatt"),
            ("Lazarett", "Privatklinik"),
            ("Kutter", "Limousinen"),
            ("Flotte", "Fuhrpark"),
            ("Sturmflut", "Großrazzia"),
            ("STURMFLUT", "GROSSRAZZIA"),
            ("Hochwasser", "Razzia"),
            ("Wattwanderungen", "Beutezüge"),
            ("Wattwanderung", "Beutezug"),
            ("Wattwandern", "Beutezug"),
            ("Wattwanderer", "Beutezügler"),
            ("Seekarte", "Stadtkarte"),
            ("Großer Leuchtturm", "Rathaus"),
            ("Leuchtturm", "Rathaus"),
            ("Leuchtfeuer", "Anwerbung"),
            ("Riesenkrake", "Pate"),
            ("Piratenschiffe", "Rivalenbanden"),
            ("Piratenschiff", "Rivalenbande"),
            ("Piratenüberfall", "Überfall"),
            ("Piraten", "Banditen"),
            ("Händlerschiff", "Hehler"),
            ("Inseln", "Viertel"),
            ("Insel", "Viertel"),
            ("Siedler", "Gangster"),
            ("Kriegerarten", "Kämpferarten"),
            ("Krieger", "Kämpfer"),
            ("Kapitäne", "Capos"),
            ("Kapitän", "Capo"),
            ("Altmetall", "Waffen"),
            ("Muscheln", "Essen"),
            ("Holz", "Bargeld"),
            ("Ebbe & Flut", "Familie & Macht"),
            ("Ebbe", "Ruhe"),
            ("Flut", "Razzia"),
            ("Gezeiten", "Lage"),
            ("Watt", "Hinterhöfe"),
            ("Damm", "Anwaltskanzlei"),
        };
        static Regex[] rx;

        public static string Map(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            if (rx == null)
            {
                rx = new Regex[Words.Length];
                for (int i = 0; i < Words.Length; i++) rx[i] = new Regex(@"(?<![\wäöüÄÖÜß])" + Regex.Escape(Words[i].Item1) + @"(?![\wäöüÄÖÜß])");
            }
            for (int i = 0; i < Words.Length; i++) s = rx[i].Replace(s, Words[i].Item2);
            return s;
        }
    }
}
