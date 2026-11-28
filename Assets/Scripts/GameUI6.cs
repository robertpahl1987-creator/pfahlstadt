using UnityEngine;

namespace Pfahlstadt
{
    /// Reiter „Unterwelt“ (unter Stadt): Rang und Story-Aufträge, Bestechung, Knast und Kaution, Spitzeljagd, Tag/Nacht, Glücksrad
    public partial class GameUI
    {
        string mafiaMsg = ""; int lastWheel = -1; float wheelAnim;

        float MafiaTab(Colony c, float y)
        {
            var s = c.S3;
            if (s == null) return Txt(y, "Lade …", stSmall);
            if (mafiaMsg != "") y = Txt(y, $"<color=#FFD27A>{mafiaMsg}</color>", stSmall);

            // Rang und Story
            y = Sub(y, $"Dein Rang: {c.Rank}");
            var job = c.CurrentStory;
            if (job == null) y = Txt(y, "Alle Aufträge erledigt. Du bist der Pate der Stadt!", stSmall);
            else
            {
                bool ready = job.Done(c);
                float h = Mathf.Max(110f, stSmall.CalcHeight(new GUIContent(job.Text), W - 24) + 80f);
                Card(y, h, ready ? txGood : null);
                GUI.Label(new Rect(12, y + 6, W - 24, 34), $"<b>Auftrag {s.story + 1}/{Colony.Story.Length}: {job.Title}</b>", stSmall);
                GUI.Label(new Rect(12, y + 38, W - 24, h - 40), job.Text + $"\n<size=15>Belohnung: {Res4(job.Res)}" + (job.Item >= 0 ? $"  {job.ItemN}× Beschleuniger {Items.Names[job.Item]}" : "") + (job.Medals > 0 ? $"  {job.Medals} Abzeichen" : "") + "</size>", stSmall);
                y += h + 6f;
                if (Btn(new Rect(0, y, W, 64), ready ? "<b>Belohnung abholen</b>" : "Noch nicht erledigt", ready)) c.ClaimStory();
                y += 72f;
            }

            // Fahndung und Bestechung
            y = Sub(y, "Polizei");
            y = Txt(y, $"Fahndung <b>{c.WaterLevel * 10f:0}</b> · Tarnung <b>{c.DeckHeight * 10f:0}</b>" + (c.Storm ? "  · <color=#FF7070>Großrazzia!</color>" : ""), stSmall);
            if (c.Bribed) y = Txt(y, $"<color=#8EF0A0>Geschmiert:</color> noch {Defs.Time(s.bribeLeft)} – die Fahndung ist um 12 niedriger.", stSmall);
            else
            {
                y = Txt(y, "Ein Umschlag für die richtigen Leute senkt die Fahndung 10 Minuten lang um 12.", stTiny);
                if (Btn(new Rect(0, y, W, 62), $"Bestechen ({c.BribeCost:0} Bargeld)", c.S.res[0] >= c.BribeCost)) mafiaMsg = c.Bribe() ?? "";
                y += 70f;
            }

            // Knast
            y = Sub(y, "Knast");
            if (s.jailed <= 0) y = Txt(y, "Niemand sitzt ein. Bei einer Großrazzia mit zu wenig Tarnung werden Gangster festgenommen.", stSmall);
            else
            {
                y = Txt(y, $"<b>{s.jailed}</b> Gangster im Knast. Der nächste kommt in {Defs.Time(600f - s.jailT)} frei.", stSmall);
                float cost = c.BailCost * s.jailed;
                if (Btn(new Rect(0, y, W, 62), $"Kaution für alle ({cost:0} Bargeld)", c.S.res[0] >= cost)) mafiaMsg = c.Bail() ?? "";
                y += 70f;
            }

            // Verräter
            y = Sub(y, "Verräter");
            y = Txt(y, $"Ab und zu verrät ein Maulwurf die Familie und schafft Geld und Waffen weg. Jede Stufe Späherposten enttarnt ihn mit 12 % Chance (jetzt {Mathf.Min(100, 12 * c.Levels(BType.Wachturm))} %).", stTiny);
            if (s.guardLeft > 0f) y = Txt(y, $"<color=#8EF0A0>Spitzeljagd läuft:</color> noch {Defs.Time(s.guardLeft)}", stSmall);
            else
            {
                if (Btn(new Rect(0, y, W, 62), $"Spitzeljagd: 30 Min. sicher ({c.GuardCost:0} Bargeld)", c.S.res[0] >= c.GuardCost)) mafiaMsg = c.HuntMoles() ?? "";
                y += 70f;
            }

            // Tag und Nacht
            y = Sub(y, c.Night ? "Nachtgeschäfte" : "Tagesgeschäfte");
            y = Txt(y, c.Night ? "Nachts: Wettbüro und Schmugglerhafen +25 %." : "Tagsüber: Restaurant und Tankstelle +15 %.", stSmall);

            // Glücksrad
            y = Sub(y, "Glücksrad (gratis)");
            y = Txt(y, "Jeden Tag ein Dreh umsonst – ohne Einsatz. Mit Türsteher-Club ab Stufe 5 gibt es einen zweiten.", stTiny);
            if (lastWheel >= 0) y = Txt(y, $"Gewonnen: <b>{Colony.WheelNames[lastWheel]}</b>", st);
            int left = c.WheelLeft;
            if (Btn(new Rect(0, y, W, 66), left > 0 ? $"<b>Drehen ({left} übrig)</b>" : "Heute schon gedreht", left > 0)) { lastWheel = c.SpinWheel(); wheelAnim = Time.time; }
            return y + 76f;
        }
    }
}
