using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Pfahlstadt
{
    /// Dritter Teil des Spielstands: Unterwelt-Funktionen
    [Serializable]
    public class SaveData3
    {
        public int story;                 // erledigte Story-Aufträge
        public float bribeLeft;           // Bestechung läuft noch (Sekunden)
        public int jailed; public float jailT;   // Gangster im Knast, Zeit bis zur nächsten Freilassung
        public float arrestT;
        public float moleT = 1500f, guardLeft;   // Verräter-Ereignis, Schutz durch Spitzeljagd
        public string wheelDay = "";
        public int wheelSpins;
    }

    public class StoryDef
    {
        public string Title, Text; public Func<Colony, bool> Done; public float[] Res; public int Item = -1, ItemN, Medals;
    }

    /// Unterwelt: Rang und Story, Bestechung, Knast und Kaution, Verräter, Tag- und Nachtgeschäfte, Glücksrad.
    public partial class Colony
    {
        const string SaveKey3 = "pfahlstadt_save3_v1";
        public SaveData3 S3;

        public static readonly string[] Ranks = { "Laufbursche", "Handlanger", "Soldato", "Capo", "Unterboss", "Consigliere", "Boss", "Pate der Stadt" };
        public string Rank => Ranks[Mathf.Clamp(S3 == null ? 0 : S3.story / 2, 0, Ranks.Length - 1)];

        public static readonly StoryDef[] Story =
        {
            new StoryDef { Title = "Der erste Laden", Text = "Jeder fängt klein an. Bau ein zweites Wettbüro, damit Geld in die Kasse kommt.", Done = c => c.CountType(BType.Treibholzsammler) >= 2, Res = new float[] { 200, 100, 0, 0 } },
            new StoryDef { Title = "Eine Tür für den Boss", Text = "Bau das Haus des Bosses auf Stufe 3 aus. Ohne Tarnung findet uns die Polizei.", Done = c => c.TowerLevel >= 3, Res = new float[] { 300, 150, 100, 30 }, Item = 1, ItemN = 2 },
            new StoryDef { Title = "Eigene Leute", Text = "Ein Boss braucht Kämpfer. Bau einen Boxclub und bilde 10 Kämpfer aus.", Done = c => c.Levels(BType.Enterhalle) >= 1 && c.TroopTotal >= 10, Res = new float[] { 250, 200, 100, 50 } },
            new StoryDef { Title = "Ärger mit der Konkurrenz", Text = "Eine Rivalenbande macht sich breit. Zeig ihnen, wer hier das Sagen hat (Rivalenbande Stufe 2 besiegen).", Done = c => c.S2.botLevel > 2, Res = new float[] { 300, 200, 150, 80 }, Medals = 2 },
            new StoryDef { Title = "Anwälte statt Ärger", Text = "Die Polizei schaut genauer hin. Bau eine Anwaltskanzlei.", Done = c => c.Levels(BType.Damm) >= 1, Res = new float[] { 400, 200, 200, 60 }, Item = 2, ItemN = 2 },
            new StoryDef { Title = "Das Revier wächst", Text = "Stell 12 Gebäude in deinem Revier fertig.", Done = c => c.CountBuilt() >= 12, Res = new float[] { 500, 300, 200, 100 } },
            new StoryDef { Title = "Ein Viertel für die Familie", Text = "Erobere dein erstes Viertel auf der Stadtkarte.", Done = c => c.S2.terr.Exists(t => t.owner == 1), Res = new float[] { 600, 400, 300, 150 }, Medals = 3 },
            new StoryDef { Title = "Ein Wort mit dem Consigliere", Text = "Bau das Büro des Consigliere und erforsche etwas.", Done = c => c.Levels(BType.Akademie) >= 1 && Array.Exists(c.S2.tech, x => x > 0), Res = new float[] { 600, 400, 300, 200 }, Item = 3, ItemN = 1 },
            new StoryDef { Title = "Ein Name in der Stadt", Text = "Bring das Haus des Bosses auf Stufe 8.", Done = c => c.TowerLevel >= 8, Res = new float[] { 1000, 600, 400, 300 }, Medals = 5 },
            new StoryDef { Title = "Die Straßen gehören uns", Text = "Besiege eine Rivalenbande der Stufe 10.", Done = c => c.S2.botLevel > 10, Res = new float[] { 1500, 800, 600, 400 }, Item = 3, ItemN = 2 },
            new StoryDef { Title = "Der Palast", Text = "Bring das Haus des Bosses auf Stufe 10 – aus der Villa wird ein Stadtpalast.", Done = c => c.TowerLevel >= 10, Res = new float[] { 2500, 1200, 1000, 600 }, Medals = 8 },
            new StoryDef { Title = "Pate der Stadt", Text = "Haus des Bosses Stufe 15: Der Turm der Familie überragt die Stadt.", Done = c => c.TowerLevel >= 15, Res = new float[] { 5000, 3000, 2000, 1500 }, Item = 4, ItemN = 3, Medals = 15 },
        };
        public StoryDef CurrentStory => S3 != null && S3.story < Story.Length ? Story[S3.story] : null;

        public int CountType(BType t) { int n = 0; foreach (var p in S.plots) if (p.type == (int)t && p.level > 0) n++; return n; }

        void EnsureMafia()
        {
            if (S3 != null) return;
            string j = PlayerPrefs.GetString(SaveKey3, "");
            if (!string.IsNullOrEmpty(j)) { try { S3 = JsonUtility.FromJson<SaveData3>(j); } catch (Exception) { S3 = null; } }
            if (S3 == null) S3 = new SaveData3();
        }
        void SaveMafia() { if (S3 != null) PlayerPrefs.SetString(SaveKey3, JsonUtility.ToJson(S3)); }
        void ResetMafia() { S3 = new SaveData3(); SaveMafia(); }

        // ---------- Story ----------
        public bool StoryReady => CurrentStory != null && CurrentStory.Done(this);
        public void ClaimStory()
        {
            var st = CurrentStory;
            if (st == null || !st.Done(this)) return;
            for (int i = 0; i < 4; i++) AddRes(i, st.Res[i]);
            if (st.Item >= 0) S2.items[st.Item] += st.ItemN;
            S2.medals += st.Medals;
            string before = Rank;
            S3.story++;
            Msg($"Auftrag erledigt: {st.Title}!");
            if (Rank != before) Msg($"Aufstieg! Du bist jetzt {Rank}.");
            Save();
        }

        // ---------- Bestechung ----------
        public float BribeCost => 150f + 80f * TowerLevel;
        public const float BribeTime = 600f, BribeDrop = 1.2f;
        public bool Bribed => S3 != null && S3.bribeLeft > 0f;
        public string Bribe()
        {
            if (Bribed) return "Die Polizei ist schon geschmiert.";
            if (S.res[0] < BribeCost) return "Nicht genug Bargeld.";
            S.res[0] -= BribeCost;
            S3.bribeLeft = BribeTime;
            Msg($"Bestechung: Die Fahndung ist 10 Minuten lang deutlich niedriger.");
            return null;
        }

        // ---------- Knast & Kaution ----------
        public float BailCost => 60f + 25f * TowerLevel;
        public string Bail()
        {
            if (S3.jailed <= 0) return "Niemand sitzt ein.";
            float cost = BailCost * S3.jailed;
            if (S.res[0] < cost) return "Nicht genug Bargeld für die Kaution.";
            S.res[0] -= cost;
            S.survivors += S3.jailed;
            Msg($"Kaution bezahlt: {S3.jailed} Gangster sind wieder frei.");
            S3.jailed = 0;
            return null;
        }

        // ---------- Verräter ----------
        public float GuardCost => 100f + 40f * TowerLevel;
        public string HuntMoles()
        {
            if (S3.guardLeft > 0) return "Deine Leute sind schon wachsam.";
            if (S.res[0] < GuardCost) return "Nicht genug Bargeld.";
            S.res[0] -= GuardCost;
            S3.guardLeft = 1800f;
            Msg("Spitzeljagd: 30 Minuten lang hat kein Verräter eine Chance.");
            return null;
        }

        // ---------- Tag und Nacht ----------
        public bool Night => S.dayTime < 0.25f || S.dayTime > 0.75f;
        /// Nachts laufen Wettbüro und Schmuggel besser, tagsüber Restaurant und Tankstelle
        float DayNightMul(BType t)
        {
            if (Night && (t == BType.Treibholzsammler || t == BType.Wracktaucher)) return 1.25f;
            if (!Night && (t == BType.Muschelzucht || t == BType.Regenfaenger)) return 1.15f;
            return 1f;
        }

        // ---------- Glücksrad (täglich gratis, ohne Einsatz) ----------
        public static readonly string[] WheelNames = { "300 Bargeld", "200 Essen", "200 Benzin", "60 Waffen", "1 Beschleuniger 5 Min.", "1 Beschleuniger 15 Min.", "2 Abzeichen", "Jackpot: 1000 Bargeld" };
        static readonly float[] WheelW = { 22, 18, 18, 14, 12, 8, 6, 2 };
        string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public int WheelLeft { get { if (S3.wheelDay != Today) return 1 + (Levels(BType.Wachstube) >= 5 ? 1 : 0); return Mathf.Max(0, 1 + (Levels(BType.Wachstube) >= 5 ? 1 : 0) - S3.wheelSpins); } }
        public int SpinWheel()
        {
            if (WheelLeft <= 0) return -1;
            if (S3.wheelDay != Today) { S3.wheelDay = Today; S3.wheelSpins = 0; }
            S3.wheelSpins++;
            float tot = 0; foreach (var w in WheelW) tot += w;
            float r = Random.value * tot; int k = 0;
            for (; k < WheelW.Length - 1; k++) { r -= WheelW[k]; if (r < 0) break; }
            switch (k)
            {
                case 0: AddRes(0, 300); break;
                case 1: AddRes(1, 200); break;
                case 2: AddRes(2, 200); break;
                case 3: AddRes(3, 60); break;
                case 4: S2.items[1]++; break;
                case 5: S2.items[2]++; break;
                case 6: S2.medals += 2; break;
                default: AddRes(0, 1000); break;
            }
            Msg("Glücksrad: " + WheelNames[k]);
            Save();
            return k;
        }

        // ---------- Takt ----------
        void MafiaTick(float dt)
        {
            if (S3 == null) return;
            if (S3.bribeLeft > 0f) { S3.bribeLeft -= dt; if (S3.bribeLeft <= 0f) { S3.bribeLeft = 0f; Msg("Die Bestechung ist vorbei – die Polizei schaut wieder hin."); } }
            if (S3.guardLeft > 0f) S3.guardLeft -= dt;

            // Razzia in deinen Betrieben: Bei Großrazzia und zu wenig Tarnung werden Gangster festgenommen
            if (Storm && Freeboard < 0f && S.survivors > 3)
            {
                S3.arrestT -= dt;
                if (S3.arrestT <= 0f && S3.jailed < Mathf.Max(1, S.survivors / 3))
                {
                    S3.arrestT = 20f;
                    S.survivors--; if (S.sick > S.survivors) S.sick = S.survivors;
                    S3.jailed++;
                    Msg("Festnahme! Ein Gangster sitzt im Knast. (Kaution im Reiter „Unterwelt“)");
                }
            }
            else S3.arrestT = Mathf.Max(S3.arrestT, 5f);
            if (S3.jailed > 0)
            {
                S3.jailT += dt;
                if (S3.jailT >= 600f) { S3.jailT = 0f; S3.jailed--; S.survivors++; Msg("Ein Gangster hat seine Strafe abgesessen und ist wieder da."); }
            }
            else S3.jailT = 0f;

            // Verräter in den eigenen Reihen
            S3.moleT -= dt;
            if (S3.moleT <= 0f)
            {
                S3.moleT = Random.Range(1500f, 2700f);
                float protect = 0.12f * Levels(BType.Wachturm);
                if (S3.guardLeft > 0f) Msg("Ein Verräter wollte Geld beiseiteschaffen – deine Leute haben ihn erwischt!");
                else if (Random.value < protect) Msg("Deine Späher haben einen Verräter enttarnt, bevor er Schaden anrichten konnte.");
                else
                {
                    float cash = Mathf.Floor(S.res[0] * 0.08f), guns = Mathf.Floor(S.res[3] * 0.08f);
                    S.res[0] -= cash; S.res[3] -= guns;
                    Msg($"Verrat! Ein Maulwurf hat {cash:0} Bargeld und {guns:0} Waffen an die Konkurrenz gegeben. (Schutz: Späherposten oder Spitzeljagd)");
                }
            }
        }
    }
}
