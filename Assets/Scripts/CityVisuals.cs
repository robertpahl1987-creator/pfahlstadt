using UnityEngine;

namespace Pfahlstadt
{
    /// Großstadt der Unterwelt: Häuser mit Stockwerken, Leuchtreklamen, Markisen, Autos, Straßen.
    /// Jedes Gebäude wächst mit seiner Stufe: mehr Etagen, größere Schilder, ab Stufe 5 Neon,
    /// ab 10 Dachaufbauten (Wassertank, Antennen), ab 15 Goldverzierungen, ab 20 Werbetafel auf dem Dach.
    public static class City
    {
        // Farben
        public static readonly Color Asphalt = new Color(0.17f, 0.17f, 0.19f);
        public static readonly Color Sidewalk = new Color(0.52f, 0.51f, 0.49f);
        public static readonly Color Brick = new Color(0.52f, 0.25f, 0.19f);
        public static readonly Color DarkBrick = new Color(0.34f, 0.18f, 0.15f);
        public static readonly Color Cream = new Color(0.86f, 0.8f, 0.68f);
        public static readonly Color Concrete = new Color(0.6f, 0.6f, 0.6f);
        public static readonly Color Iron = new Color(0.12f, 0.12f, 0.13f);
        public static readonly Color Gold = new Color(0.95f, 0.75f, 0.3f);
        public static readonly Color WinWarm = new Color(1f, 0.78f, 0.45f);

        static Font font;
        static Font Font
        {
            get
            {
                if (font == null)
                {
                    try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                    if (font == null) try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
                }
                return font;
            }
        }

        static GameObject P(PrimitiveType t, Transform r, Vector3 p, Vector3 s, Material m, Vector3 e = default)
            => e == default ? Visuals.Prim(t, r, p, s, m) : Visuals.Prim(t, r, p, s, m, e);
        static Material L(Color c, float g = 0.15f, float metal = 0f) => MatLib.Lit(c, g, metal);
        static Material G(Color c, float i = 2f) => MatLib.Glow(c, i);

        static Transform Root(string name, Transform parent)
        {
            var r = new GameObject(name).transform;
            r.SetParent(parent, false);
            return r;
        }

        /// Leuchtschrift (Neon). Liegt auf der Fassade, Vorderseite zeigt nach +z.
        public static void Sign(Transform r, Vector3 pos, string text, Color col, float size, bool box = true)
        {
            if (box) P(PrimitiveType.Cube, r, pos + new Vector3(0, 0, -0.06f), new Vector3(text.Length * size * 0.62f + 0.5f, size * 1.25f, 0.12f), L(new Color(0.08f, 0.08f, 0.09f), 0.5f));
            var f = Font;
            if (f != null)
            {
                var go = new GameObject("Schrift " + text);
                go.transform.SetParent(r, false);
                go.transform.localPosition = pos + new Vector3(0, 0, 0.02f);
                go.transform.localRotation = Quaternion.Euler(0, 180, 0);   // TextMesh schaut nach -z, Fassade nach +z
                var tm = go.AddComponent<TextMesh>();
                tm.text = text; tm.font = f; tm.fontSize = 64; tm.characterSize = size * 0.1f;
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = col;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = f.material;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else P(PrimitiveType.Cube, r, pos, new Vector3(text.Length * size * 0.55f, size * 0.25f, 0.05f), G(col, 2.5f));
            // Leuchtrohr unter der Schrift
            P(PrimitiveType.Cube, r, pos + new Vector3(0, -size * 0.62f, 0.03f), new Vector3(text.Length * size * 0.6f, 0.05f, 0.05f), G(col, 3f));
        }

        /// Stadthaus: Erdgeschoss mit Schaufenstern, Etagen mit Fenstern, Gesims, Dachkante.
        /// Gibt die Gesamthöhe zurück. Vorderseite zeigt nach +z.
        public static float Block(Transform r, Vector3 p, float w, float d, int floors, Color facade, Color trim, int seed, bool shopFront = true)
        {
            var fm = L(facade, 0.12f);
            var tm = L(trim, 0.2f);
            var lit = G(WinWarm, 1.5f);
            var dark = L(new Color(0.1f, 0.12f, 0.15f), 0.85f);
            float gh = 3.2f, fh = 2.7f, h = gh + fh * (floors - 1);
            P(PrimitiveType.Cube, r, p + new Vector3(0, h / 2f, 0), new Vector3(w, h, d), fm);
            // Erdgeschoss
            if (shopFront)
            {
                P(PrimitiveType.Cube, r, p + new Vector3(-w * 0.22f, 1.35f, d / 2f + 0.02f), new Vector3(w * 0.38f, 1.7f, 0.06f), lit);
                P(PrimitiveType.Cube, r, p + new Vector3(w * 0.3f, 1.35f, d / 2f + 0.02f), new Vector3(w * 0.25f, 1.7f, 0.06f), lit);
            }
            P(PrimitiveType.Cube, r, p + new Vector3(w * 0.06f, 1.1f, d / 2f + 0.03f), new Vector3(0.95f, 2.2f, 0.08f), L(new Color(0.2f, 0.12f, 0.08f), 0.4f));
            P(PrimitiveType.Cube, r, p + new Vector3(0, gh, 0), new Vector3(w + 0.2f, 0.22f, d + 0.2f), tm);
            // Etagen
            int cols = Mathf.Max(2, Mathf.RoundToInt(w / 1.5f));
            var rnd = new System.Random(seed);
            for (int f = 1; f < floors; f++)
            {
                float y = p.y + gh + fh * (f - 0.5f);
                for (int c = 0; c < cols; c++)
                {
                    float x = p.x + Mathf.Lerp(-w * 0.38f, w * 0.38f, cols == 1 ? 0.5f : c / (float)(cols - 1));
                    bool on = rnd.NextDouble() < 0.55;
                    P(PrimitiveType.Cube, r, new Vector3(x, y, p.z + d / 2f + 0.02f), new Vector3(0.7f, 1.3f, 0.05f), on ? lit : dark);
                    P(PrimitiveType.Cube, r, new Vector3(x, y - 0.72f, p.z + d / 2f + 0.06f), new Vector3(0.85f, 0.1f, 0.14f), tm);
                    // Seitenfenster
                    if (c == 0 || c == cols - 1)
                    {
                        float sx = c == 0 ? -w / 2f - 0.02f : w / 2f + 0.02f;
                        P(PrimitiveType.Cube, r, new Vector3(p.x + sx, y, p.z), new Vector3(0.05f, 1.3f, 0.7f), rnd.NextDouble() < 0.5 ? lit : dark);
                    }
                }
                P(PrimitiveType.Cube, r, p + new Vector3(0, gh + fh * f - 0.05f, 0), new Vector3(w + 0.08f, 0.12f, d + 0.08f), tm);
            }
            // Dachkante
            P(PrimitiveType.Cube, r, p + new Vector3(0, h + 0.25f, 0), new Vector3(w + 0.3f, 0.5f, d + 0.3f), tm);
            P(PrimitiveType.Cube, r, p + new Vector3(0, h + 0.05f, 0), new Vector3(w - 0.3f, 0.1f, d - 0.3f), L(new Color(0.22f, 0.22f, 0.24f), 0.2f));
            return h;
        }

        /// Markise über dem Eingang (gestreift)
        static void Awning(Transform r, Vector3 p, float w, Color a, Color b)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.5f));
            for (int i = 0; i < n; i++)
            {
                var s = P(PrimitiveType.Cube, r, p + new Vector3(-w / 2f + w * (i + 0.5f) / n, 0, 0.45f), new Vector3(w / n + 0.01f, 0.06f, 1.1f), L(i % 2 == 0 ? a : b, 0.2f));
                s.transform.localRotation = Quaternion.Euler(-22, 0, 0);
            }
        }

        /// Dachaufbauten je nach Stufe
        static void Roof(Transform r, Vector3 p, float w, float d, float h, int level, string billboard, Color signCol)
        {
            if (level >= 10)
            {
                // Holz-Wassertank auf Stelzen (typisch für Großstadtdächer)
                var wood = L(new Color(0.45f, 0.32f, 0.2f), 0.1f);
                var t = p + new Vector3(-w * 0.25f, h, -d * 0.2f);
                for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, r, t + new Vector3((i & 1) * 1.2f - 0.6f, 0.7f, (i >> 1) * 1.2f - 0.6f), new Vector3(0.12f, 1.4f, 0.12f), L(Iron));
                P(PrimitiveType.Cylinder, r, t + new Vector3(0, 2.2f, 0), new Vector3(1.6f, 0.8f, 1.6f), wood);
                Visuals.MeshObj(Visuals.Cone, r, t + new Vector3(0, 3.0f, 0), new Vector3(1.8f, 0.7f, 1.8f), L(Iron, 0.3f));
                P(PrimitiveType.Cylinder, r, p + new Vector3(w * 0.3f, h + 1.5f, -d * 0.3f), new Vector3(0.06f, 1.5f, 0.06f), L(Iron, 0.4f, 0.6f));
            }
            if (level >= 15)
                P(PrimitiveType.Cube, r, p + new Vector3(0, h + 0.55f, 0), new Vector3(w + 0.35f, 0.12f, d + 0.35f), L(Gold, 0.7f, 0.9f));
            if (level >= 20 && !string.IsNullOrEmpty(billboard))
            {
                var bp = p + new Vector3(w * 0.1f, h + 2.6f, d * 0.2f);
                for (int i = -1; i <= 1; i += 2) P(PrimitiveType.Cube, r, bp + new Vector3(i * w * 0.35f, -1.3f, -0.2f), new Vector3(0.12f, 2.6f, 0.12f), L(Iron));
                Sign(r, bp, billboard, signCol, 1.1f);
            }
        }

        static int Floors(int level, int min, int max) => Mathf.Clamp(min + (level - 1) / 3, min, max);

        // ================= Gebäude =================

        public static GameObject Building(BType t, int level, Transform parent)
        {
            var r = Root(t.ToString(), parent);
            int L1 = Mathf.Max(1, level);
            float neon = L1 >= 5 ? 1.25f : 1f;
            int seed = (int)t * 97 + L1 * 13;
            float h;
            switch (t)
            {
                case BType.Treibholzsammler:   // Wettbüro
                    h = Block(r, new Vector3(0, 0, -0.6f), 6.2f, 5f, Floors(L1, 1, 5), new Color(0.2f, 0.33f, 0.25f), Cream, seed);
                    Sign(r, new Vector3(0, 2.75f, 1.98f), "WETTEN", new Color(0.4f, 1f, 0.5f), 0.55f * neon);
                    // Hufeisen aus Neon
                    P(PrimitiveType.Cylinder, r, new Vector3(2.2f, h - 0.6f, 1.95f), new Vector3(0.9f, 0.04f, 0.9f), G(Gold, 2.5f), new Vector3(90, 0, 0));
                    Roof(r, new Vector3(0, 0, -0.6f), 6.2f, 5f, h, L1, "PFERDE", new Color(0.4f, 1f, 0.5f));
                    break;

                case BType.Muschelzucht:   // Restaurant
                    h = Block(r, new Vector3(0, 0, -1f), 6.4f, 4.6f, Floors(L1, 1, 4), Cream, new Color(0.35f, 0.25f, 0.18f), seed);
                    Awning(r, new Vector3(0, 2.75f, 1.35f), 6.2f, new Color(0.75f, 0.12f, 0.1f), new Color(0.95f, 0.93f, 0.88f));
                    Sign(r, new Vector3(0, 3.8f, 1.35f), "RISTORANTE", new Color(1f, 0.45f, 0.35f), 0.4f * neon, false);
                    // Tische mit Schirmen vor der Tür
                    int tables = Mathf.Clamp(1 + L1 / 4, 1, 4);
                    for (int i = 0; i < tables; i++)
                    {
                        var tp = new Vector3(-2.4f + i * 1.6f, 0, 2.8f);
                        P(PrimitiveType.Cylinder, r, tp + new Vector3(0, 0.38f, 0), new Vector3(0.7f, 0.03f, 0.7f), L(Color.white, 0.4f));
                        P(PrimitiveType.Cylinder, r, tp + new Vector3(0, 0.19f, 0), new Vector3(0.06f, 0.19f, 0.06f), L(Iron));
                        P(PrimitiveType.Cylinder, r, tp + new Vector3(0, 1.1f, 0), new Vector3(0.04f, 0.7f, 0.04f), L(Iron));
                        Visuals.MeshObj(Visuals.Cone, r, tp + new Vector3(0, 1.8f, 0), new Vector3(1.6f, 0.4f, 1.6f), L(i % 2 == 0 ? new Color(0.15f, 0.45f, 0.2f) : new Color(0.75f, 0.12f, 0.1f), 0.2f));
                    }
                    Roof(r, new Vector3(0, 0, -1f), 6.4f, 4.6f, h, L1, "PASTA", new Color(1f, 0.45f, 0.35f));
                    break;

                case BType.Regenfaenger:   // Tankstelle
                    {
                        // Dach über den Zapfsäulen, unten beleuchtet
                        float cw = 6.6f;
                        for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, r, new Vector3((i & 1) * 5f - 2.5f, 2f, (i >> 1) * 3.4f + 0.4f), new Vector3(0.25f, 4f, 0.25f), L(Color.white, 0.4f));
                        P(PrimitiveType.Cube, r, new Vector3(0, 4.15f, 2.1f), new Vector3(cw, 0.45f, 4.6f), L(new Color(0.85f, 0.15f, 0.12f), 0.35f));
                        P(PrimitiveType.Cube, r, new Vector3(0, 3.9f, 2.1f), new Vector3(cw - 0.3f, 0.05f, 4.3f), G(new Color(1f, 0.97f, 0.9f), 1.4f));
                        int pumps = Mathf.Clamp(1 + L1 / 5, 1, 4);
                        for (int i = 0; i < pumps; i++)
                        {
                            var pp = new Vector3(-2.2f + i * 1.45f, 0, 2.1f);
                            P(PrimitiveType.Cube, r, pp + new Vector3(0, 0.75f, 0), new Vector3(0.5f, 1.5f, 0.4f), L(new Color(0.9f, 0.8f, 0.2f), 0.4f));
                            P(PrimitiveType.Sphere, r, pp + new Vector3(0, 1.65f, 0), new Vector3(0.42f, 0.42f, 0.42f), G(new Color(1f, 0.95f, 0.7f), 1.5f));
                        }
                        Block(r, new Vector3(0, 0, -2.4f), 4.2f, 2.6f, 1, Cream, new Color(0.85f, 0.15f, 0.12f), seed);
                        Sign(r, new Vector3(0, 4.65f, 4.42f), "BENZIN", new Color(1f, 0.9f, 0.3f), 0.42f * neon, false);
                        if (L1 >= 10) { P(PrimitiveType.Cube, r, new Vector3(3.6f, 3.5f, 4.2f), new Vector3(0.25f, 7f, 0.25f), L(Iron)); P(PrimitiveType.Cylinder, r, new Vector3(3.6f, 7.4f, 4.2f), new Vector3(1.6f, 0.15f, 1.6f), G(new Color(0.85f, 0.15f, 0.12f), 2f), new Vector3(90, 0, 0)); }
                    }
                    break;

                case BType.Wracktaucher:   // Schmugglerhafen
                    h = Block(r, new Vector3(1.2f, 0, -1.2f), 4f, 4f, Floors(L1, 1, 3), new Color(0.35f, 0.33f, 0.3f), new Color(0.22f, 0.22f, 0.23f), seed, false);
                    P(PrimitiveType.Cube, r, new Vector3(1.2f, 1.6f, 0.82f), new Vector3(3f, 3.2f, 0.06f), L(new Color(0.42f, 0.42f, 0.44f), 0.3f, 0.5f));
                    // Container und Kisten
                    Color[] cc = { new Color(0.15f, 0.35f, 0.6f), new Color(0.7f, 0.25f, 0.15f), new Color(0.25f, 0.5f, 0.3f) };
                    int cont = Mathf.Clamp(1 + L1 / 6, 1, 3);
                    for (int i = 0; i < cont; i++) P(PrimitiveType.Cube, r, new Vector3(-2.3f, 1.25f + i * 2.45f * (i == 2 ? 1 : 0), -2f + (i == 1 ? 2.6f : 0f)), new Vector3(2.4f, 2.4f, 2.4f), L(cc[i], 0.3f, 0.3f), new Vector3(0, i * 6f, 0));
                    for (int i = 0; i < 2 + L1 / 3 && i < 8; i++) P(PrimitiveType.Cube, r, new Vector3(-0.6f + (i % 4) * 0.75f, 0.3f + (i / 4) * 0.6f, 2.6f), new Vector3(0.6f, 0.6f, 0.6f), L(new Color(0.55f, 0.42f, 0.25f), 0.1f), new Vector3(0, i * 17f, 0));
                    Sign(r, new Vector3(1.2f, h - 0.6f, 0.85f), "IMPORT", new Color(0.5f, 0.8f, 1f), 0.35f * neon);
                    break;

                case BType.Unterkunft:   // Mietshaus mit Feuertreppe
                    {
                        int fl = Floors(L1, 2, 7);
                        h = Block(r, new Vector3(0, 0, -0.6f), 6f, 5f, fl, Brick, Cream, seed, false);
                        var iron = L(Iron, 0.3f, 0.5f);
                        for (int f = 1; f < fl; f++)
                        {
                            float y = 3.2f + 2.7f * f - 2.7f;
                            P(PrimitiveType.Cube, r, new Vector3(1.4f, y, 2.4f), new Vector3(2.4f, 0.06f, 1f), iron);
                            P(PrimitiveType.Cube, r, new Vector3(1.4f, y + 0.5f, 2.9f), new Vector3(2.4f, 0.05f, 0.05f), iron);
                            var st = P(PrimitiveType.Cube, r, new Vector3(1.4f, y + 1.35f, 2.4f), new Vector3(0.08f, 0.05f, 3.2f), iron);
                            st.transform.localRotation = Quaternion.Euler(-58, 0, 0);
                        }
                        Roof(r, new Vector3(0, 0, -0.6f), 6f, 5f, h, L1, "ZIMMER FREI", new Color(1f, 0.6f, 0.3f));
                    }
                    break;

                case BType.Heilerhuette:   // Hinterhof-Doktor
                    h = Block(r, new Vector3(0, 0, -0.8f), 4.6f, 4.4f, Floors(L1, 1, 3), new Color(0.82f, 0.82f, 0.78f), new Color(0.4f, 0.4f, 0.42f), seed, false);
                    P(PrimitiveType.Cube, r, new Vector3(-1.4f, 2.6f, 1.5f), new Vector3(0.8f, 0.25f, 0.06f), G(new Color(1f, 0.2f, 0.2f), 2.5f));
                    P(PrimitiveType.Cube, r, new Vector3(-1.4f, 2.6f, 1.5f), new Vector3(0.25f, 0.8f, 0.06f), G(new Color(1f, 0.2f, 0.2f), 2.5f));
                    Sign(r, new Vector3(1f, 2.6f, 1.48f), "PRAXIS", new Color(0.9f, 0.95f, 1f), 0.3f, false);
                    break;

                case BType.Raeucherei:   // Kühlhaus
                    h = Block(r, new Vector3(0, 0, -0.8f), 6f, 4.6f, Floors(L1, 1, 3), new Color(0.88f, 0.9f, 0.92f), new Color(0.3f, 0.45f, 0.6f), seed, false);
                    for (int i = 0; i < 2 + L1 / 6; i++) P(PrimitiveType.Cube, r, new Vector3(-2f + i * 1.5f, h + 0.5f, -1.2f), new Vector3(1.1f, 0.9f, 1.1f), L(new Color(0.6f, 0.62f, 0.65f), 0.4f, 0.6f));
                    P(PrimitiveType.Cube, r, new Vector3(0, 0.55f, 2.2f), new Vector3(4f, 1.1f, 1.4f), L(Concrete, 0.1f));   // Laderampe
                    Sign(r, new Vector3(0, 2.6f, 1.52f), "KÜHLHAUS", new Color(0.55f, 0.85f, 1f), 0.35f * neon);
                    break;

                case BType.Kueche:   // Bar
                    h = Block(r, new Vector3(0, 0, -0.8f), 6.2f, 4.6f, Floors(L1, 1, 4), new Color(0.13f, 0.12f, 0.14f), new Color(0.5f, 0.2f, 0.45f), seed);
                    Sign(r, new Vector3(0, 2.8f, 1.55f), "BAR", new Color(1f, 0.35f, 0.9f), 0.8f * neon);
                    // Neon-Cocktailglas
                    var neonC = G(new Color(0.4f, 0.9f, 1f), 3f);
                    Visuals.MeshObj(Visuals.Cone, r, new Vector3(2.3f, 4.2f, 1.55f), new Vector3(0.9f, 0.6f, 0.05f), neonC).transform.localRotation = Quaternion.Euler(180, 0, 0);
                    P(PrimitiveType.Cube, r, new Vector3(2.3f, 3.6f, 1.55f), new Vector3(0.06f, 0.6f, 0.05f), neonC);
                    Roof(r, new Vector3(0, 0, -0.8f), 6.2f, 4.6f, h, L1, "JAZZ", new Color(1f, 0.35f, 0.9f));
                    break;

                case BType.Kaserne:   // Trainingshalle
                    {
                        float hw = 6.6f, hd = 5.6f;
                        P(PrimitiveType.Cube, r, new Vector3(0, 1.6f, -0.4f), new Vector3(hw, 3.2f, hd), L(DarkBrick, 0.1f));
                        // Tonnendach
                        var roof = P(PrimitiveType.Cylinder, r, new Vector3(0, 3.2f, -0.4f), new Vector3(hw * 0.98f, hd / 2f, hw * 0.6f), L(new Color(0.35f, 0.38f, 0.36f), 0.3f, 0.4f));
                        roof.transform.localRotation = Quaternion.Euler(90, 0, 0);
                        P(PrimitiveType.Cube, r, new Vector3(0, 1.4f, 2.42f), new Vector3(2.4f, 2.8f, 0.06f), L(new Color(0.3f, 0.3f, 0.32f), 0.3f, 0.5f));
                        Sign(r, new Vector3(0, 3.6f, 2.45f), "TRAINING", new Color(1f, 0.8f, 0.3f), 0.35f * neon);
                        if (L1 >= 10) P(PrimitiveType.Cube, r, new Vector3(0, 3.1f, -0.4f), new Vector3(hw + 0.4f, 0.15f, hd + 0.4f), L(Gold, 0.7f, 0.9f));
                    }
                    break;

                case BType.Wachturm:   // Späherposten
                    {
                        float th = 6f + 0.25f * L1;
                        var iron = L(Iron, 0.3f, 0.5f);
                        for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, r, new Vector3((i & 1) * 2.2f - 1.1f, th / 2f, (i >> 1) * 2.2f - 1.1f), new Vector3(0.22f, th, 0.22f), iron);
                        for (int k = 1; k < 4; k++) P(PrimitiveType.Cube, r, new Vector3(0, th * k / 4f, 1.1f), new Vector3(2.3f, 0.08f, 0.08f), iron, new Vector3(0, 0, k % 2 == 0 ? 25 : -25));
                        P(PrimitiveType.Cube, r, new Vector3(0, th + 1f, 0), new Vector3(2.8f, 2f, 2.8f), L(DarkBrick, 0.1f));
                        P(PrimitiveType.Cube, r, new Vector3(0, th + 1.2f, 1.42f), new Vector3(2.2f, 0.7f, 0.05f), G(WinWarm, 1.2f));
                        Visuals.MeshObj(Visuals.Prism, r, new Vector3(0, th + 2f, 0), new Vector3(3.3f, 1.1f, 3.3f), L(Iron, 0.2f));
                        // Suchscheinwerfer
                        P(PrimitiveType.Cylinder, r, new Vector3(1.5f, th + 2.4f, 1.2f), new Vector3(0.5f, 0.3f, 0.5f), L(Iron, 0.5f, 0.7f), new Vector3(60, 0, 0));
                        P(PrimitiveType.Cylinder, r, new Vector3(1.5f, th + 2.55f, 1.45f), new Vector3(0.42f, 0.05f, 0.42f), G(new Color(1f, 0.97f, 0.85f), 3f), new Vector3(60, 0, 0));
                    }
                    break;

                case BType.Lager:   // Lagerhalle mit Sägezahndach
                    {
                        float hw = 6.6f, hd = 5.4f;
                        P(PrimitiveType.Cube, r, new Vector3(0, 1.8f, -0.4f), new Vector3(hw, 3.6f, hd), L(new Color(0.45f, 0.42f, 0.38f), 0.1f));
                        int teeth = 3;
                        for (int i = 0; i < teeth; i++)
                            Visuals.MeshObj(Visuals.Prism, r, new Vector3(0, 3.6f, -0.4f - hd / 2f + hd * (i + 0.5f) / teeth), new Vector3(hw, 1.2f, hd / teeth), L(new Color(0.3f, 0.32f, 0.34f), 0.3f, 0.4f)).transform.localRotation = Quaternion.Euler(0, 90, 0);
                        int doors = Mathf.Clamp(1 + L1 / 7, 1, 3);
                        for (int i = 0; i < doors; i++) P(PrimitiveType.Cube, r, new Vector3(-hw / 2f + hw * (i + 0.5f) / doors, 1.4f, 2.32f), new Vector3(hw / doors - 0.6f, 2.8f, 0.06f), L(new Color(0.55f, 0.5f, 0.2f), 0.3f, 0.4f));
                        Sign(r, new Vector3(0, 3.3f, 2.36f), "LAGER", Color.white, 0.32f, false);
                    }
                    break;

                case BType.Harpunierhof:   // Schießstand
                    h = Block(r, new Vector3(0, 0, -1.2f), 6.2f, 3.6f, Floors(L1, 1, 2), Concrete, new Color(0.25f, 0.25f, 0.27f), seed, false);
                    for (int i = 0; i < 3; i++)
                    {
                        var tp = new Vector3(-2.2f + i * 2.2f, 0, 2.6f);
                        P(PrimitiveType.Cube, r, tp + new Vector3(0, 0.6f, 0), new Vector3(0.08f, 1.2f, 0.08f), L(Iron));
                        P(PrimitiveType.Cylinder, r, tp + new Vector3(0, 1.5f, 0), new Vector3(0.9f, 0.03f, 0.9f), L(Color.white, 0.2f), new Vector3(90, 0, 0));
                        P(PrimitiveType.Cylinder, r, tp + new Vector3(0, 1.5f, 0.03f), new Vector3(0.55f, 0.03f, 0.55f), L(new Color(0.8f, 0.1f, 0.1f), 0.2f), new Vector3(90, 0, 0));
                        P(PrimitiveType.Cylinder, r, tp + new Vector3(0, 1.5f, 0.06f), new Vector3(0.2f, 0.03f, 0.2f), L(Color.white, 0.2f), new Vector3(90, 0, 0));
                    }
                    Sign(r, new Vector3(0, h - 0.6f, 0.62f), "SCHIESSSTAND", new Color(1f, 0.85f, 0.3f), 0.3f * neon);
                    break;

                case BType.Wachstube:   // Türsteher-Club
                    h = Block(r, new Vector3(0, 0, -0.8f), 6.2f, 4.6f, Floors(L1, 1, 4), new Color(0.1f, 0.1f, 0.12f), new Color(0.6f, 0.1f, 0.2f), seed, false);
                    P(PrimitiveType.Cube, r, new Vector3(0.37f, 0.02f, 2.6f), new Vector3(1.2f, 0.04f, 2.6f), L(new Color(0.65f, 0.05f, 0.08f), 0.2f));   // roter Teppich
                    for (int i = 0; i < 4; i++)
                    {
                        var pp = new Vector3(i < 2 ? -0.5f : 1.25f, 0, 2f + (i % 2) * 1.4f);
                        P(PrimitiveType.Cylinder, r, pp + new Vector3(0, 0.5f, 0), new Vector3(0.08f, 0.5f, 0.08f), L(Gold, 0.7f, 0.9f));
                        P(PrimitiveType.Sphere, r, pp + new Vector3(0, 1.02f, 0), Vector3.one * 0.14f, L(Gold, 0.7f, 0.9f));
                    }
                    P(PrimitiveType.Cube, r, new Vector3(-0.5f, 0.85f, 2.7f), new Vector3(0.05f, 0.05f, 1.4f), L(new Color(0.6f, 0.05f, 0.1f), 0.5f));
                    P(PrimitiveType.Cube, r, new Vector3(1.25f, 0.85f, 2.7f), new Vector3(0.05f, 0.05f, 1.4f), L(new Color(0.6f, 0.05f, 0.1f), 0.5f));
                    Sign(r, new Vector3(0, 2.8f, 1.55f), "CLUB", new Color(1f, 0.3f, 0.55f), 0.7f * neon);
                    Roof(r, new Vector3(0, 0, -0.8f), 6.2f, 4.6f, h, L1, "VIP", new Color(1f, 0.3f, 0.55f));
                    break;

                case BType.Enterhalle:   // Boxclub
                    h = Block(r, new Vector3(0, 0, -0.8f), 6.4f, 4.6f, Floors(L1, 1, 4), Brick, new Color(0.25f, 0.25f, 0.27f), seed);
                    Sign(r, new Vector3(0, 2.8f, 1.55f), "BOXCLUB", new Color(1f, 0.25f, 0.2f), 0.5f * neon);
                    // Boxhandschuhe als Schild
                    P(PrimitiveType.Sphere, r, new Vector3(2.5f, 4.2f, 1.6f), new Vector3(0.5f, 0.6f, 0.4f), L(new Color(0.75f, 0.08f, 0.08f), 0.6f));
                    P(PrimitiveType.Sphere, r, new Vector3(2.9f, 4.0f, 1.6f), new Vector3(0.5f, 0.6f, 0.4f), L(new Color(0.75f, 0.08f, 0.08f), 0.6f));
                    Roof(r, new Vector3(0, 0, -0.8f), 6.4f, 4.6f, h, L1, "FIGHT NIGHT", new Color(1f, 0.25f, 0.2f));
                    break;

                case BType.Schleuderplatz:   // Schrottplatz
                    {
                        var fence = L(new Color(0.4f, 0.4f, 0.42f), 0.3f, 0.5f);
                        for (int i = 0; i < 4; i++)
                        {
                            bool x = i < 2; float sgn = i % 2 == 0 ? -1 : 1;
                            P(PrimitiveType.Cube, r, x ? new Vector3(0, 1f, sgn * 3.6f) : new Vector3(sgn * 3.6f, 1f, 0), x ? new Vector3(7.2f, 2f, 0.05f) : new Vector3(0.05f, 2f, 7.2f), fence);
                        }
                        int wrecks = Mathf.Clamp(2 + L1 / 3, 2, 7);
                        for (int i = 0; i < wrecks; i++)
                        {
                            var c = Car(r, new Vector3(-2f + (i % 3) * 2f, (i / 3) * 1.3f, -1.5f + (i % 2) * 2.4f), i * 37f, new Color(0.45f + 0.08f * (i % 3), 0.3f, 0.22f), false);
                            c.localScale = Vector3.one * 0.85f;
                        }
                        // Kran mit Magnet
                        P(PrimitiveType.Cube, r, new Vector3(2.8f, 3.5f, -2.8f), new Vector3(0.3f, 7f, 0.3f), L(new Color(0.85f, 0.65f, 0.1f), 0.3f));
                        P(PrimitiveType.Cube, r, new Vector3(1.2f, 6.9f, -1.2f), new Vector3(0.25f, 0.25f, 4.6f), L(new Color(0.85f, 0.65f, 0.1f), 0.3f), new Vector3(0, 45, 0));
                        P(PrimitiveType.Cylinder, r, new Vector3(-0.2f, 5f, 0.2f), new Vector3(1f, 0.2f, 1f), L(Iron, 0.5f, 0.8f));
                    }
                    break;

                case BType.Wattlaeuferhuette:   // Kurierdienst
                    h = Block(r, new Vector3(0.8f, 0, -1f), 4.6f, 4.4f, Floors(L1, 1, 3), new Color(0.3f, 0.36f, 0.45f), Cream, seed);
                    Sign(r, new Vector3(0.8f, 2.8f, 1.25f), "KURIER", new Color(1f, 0.85f, 0.3f), 0.42f * neon);
                    for (int i = 0; i < Mathf.Clamp(1 + L1 / 4, 1, 4); i++) Motorbike(r, new Vector3(-2.8f + (i % 2) * 0.9f, 0, 2.6f - (i / 2) * 1.8f), 90f);
                    break;

                case BType.Lazarett:   // Privatklinik
                    h = Block(r, new Vector3(0, 0, -0.8f), 6.4f, 4.6f, Floors(L1, 2, 6), new Color(0.92f, 0.93f, 0.95f), new Color(0.3f, 0.55f, 0.75f), seed, false);
                    P(PrimitiveType.Cube, r, new Vector3(0, 1.4f, 1.52f), new Vector3(2.6f, 2.8f, 0.05f), G(new Color(0.8f, 0.92f, 1f), 1.2f));
                    Sign(r, new Vector3(0, h - 0.7f, 1.55f), "KLINIK", new Color(0.4f, 0.7f, 1f), 0.45f * neon);
                    Car(r, new Vector3(-2.2f, 0, 3f), 90f, Color.white, true);
                    break;

                case BType.Akademie:   // Büro des Consigliere: klassisch mit Säulen
                    {
                        int fl = Floors(L1, 2, 5);
                        h = Block(r, new Vector3(0, 0, -1.2f), 6.4f, 4.2f, fl, new Color(0.78f, 0.74f, 0.64f), new Color(0.55f, 0.5f, 0.42f), seed, false);
                        var stone = L(new Color(0.88f, 0.86f, 0.8f), 0.25f);
                        for (int i = 0; i < 4; i++) P(PrimitiveType.Cylinder, r, new Vector3(-2.4f + i * 1.6f, 1.6f, 1.6f), new Vector3(0.4f, 1.6f, 0.4f), stone);
                        P(PrimitiveType.Cube, r, new Vector3(0, 3.3f, 1.4f), new Vector3(6f, 0.35f, 1.2f), stone);
                        Visuals.MeshObj(Visuals.Prism, r, new Vector3(0, 3.48f, 1.4f), new Vector3(6.2f, 0.9f, 1.2f), stone);
                        P(PrimitiveType.Cube, r, new Vector3(0, 0.12f, 1.6f), new Vector3(6.4f, 0.24f, 1.6f), stone);
                        Sign(r, new Vector3(0, 2.6f, 0.9f), "CONSIGLIERE", Gold, 0.25f, false);
                        Roof(r, new Vector3(0, 0, -1.2f), 6.4f, 4.2f, h, L1, "", Gold);
                    }
                    break;

                case BType.Werft:   // Autowerkstatt
                    {
                        h = Block(r, new Vector3(0, 0, -1f), 6.6f, 4.4f, Floors(L1, 1, 3), new Color(0.55f, 0.55f, 0.52f), new Color(0.2f, 0.3f, 0.5f), seed, false);
                        int bays = Mathf.Clamp(1 + L1 / 7, 1, 3);
                        for (int i = 0; i < bays; i++)
                        {
                            float x = -3.3f + 6.6f * (i + 0.5f) / bays;
                            P(PrimitiveType.Cube, r, new Vector3(x, 1.3f, 1.23f), new Vector3(6.6f / bays - 0.4f, 2.6f, 0.06f), G(new Color(0.9f, 0.9f, 0.85f), 0.9f));
                        }
                        Sign(r, new Vector3(0, 3.1f, 1.25f), "GARAGE", new Color(0.4f, 0.7f, 1f), 0.4f * neon);
                        Car(r, new Vector3(-1.6f, 0, 3f), 0f, new Color(0.08f, 0.08f, 0.09f), false);
                        if (L1 >= 6) Car(r, new Vector3(1.6f, 0, 3f), 0f, new Color(0.45f, 0.05f, 0.08f), false);
                    }
                    break;

                case BType.Wahrzeichen:   // Goldene Statue
                    {
                        var stone = L(new Color(0.75f, 0.73f, 0.68f), 0.2f);
                        float s = 1f + 0.04f * L1;
                        P(PrimitiveType.Cube, r, new Vector3(0, 0.6f, 0), new Vector3(4f, 1.2f, 4f), stone);
                        P(PrimitiveType.Cube, r, new Vector3(0, 1.9f * s, 0), new Vector3(2.4f, 1.6f * s, 2.4f), stone);
                        var gold = L(Gold, 0.85f, 1f);
                        var fig = Root("Figur", r);
                        fig.localPosition = new Vector3(0, 2.7f * s, 0);
                        fig.localScale = Vector3.one * (1.3f + 0.08f * L1);
                        P(PrimitiveType.Capsule, fig, new Vector3(0, 1.3f, 0), new Vector3(0.7f, 0.9f, 0.5f), gold);
                        P(PrimitiveType.Sphere, fig, new Vector3(0, 2.45f, 0), Vector3.one * 0.45f, gold);
                        P(PrimitiveType.Cylinder, fig, new Vector3(0, 2.7f, 0), new Vector3(0.7f, 0.03f, 0.7f), gold);   // Hutkrempe
                        P(PrimitiveType.Cylinder, fig, new Vector3(0, 2.85f, 0), new Vector3(0.42f, 0.15f, 0.42f), gold);
                        P(PrimitiveType.Capsule, fig, new Vector3(0.55f, 2.1f, 0.1f), new Vector3(0.22f, 0.55f, 0.22f), gold, new Vector3(0, 0, -150));   // erhobener Arm
                        P(PrimitiveType.Capsule, fig, new Vector3(-0.45f, 1.3f, 0), new Vector3(0.22f, 0.5f, 0.22f), gold, new Vector3(0, 0, 10));
                        P(PrimitiveType.Capsule, fig, new Vector3(0.18f, 0.35f, 0), new Vector3(0.28f, 0.45f, 0.28f), gold);
                        P(PrimitiveType.Capsule, fig, new Vector3(-0.18f, 0.35f, 0), new Vector3(0.28f, 0.45f, 0.28f), gold);
                        // Scheinwerfer auf die Statue
                        for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, r, new Vector3((i & 1) * 3.6f - 1.8f, 1.25f, (i >> 1) * 3.6f - 1.8f), new Vector3(0.3f, 0.15f, 0.3f), G(new Color(1f, 0.95f, 0.8f), 3f));
                    }
                    break;

                case BType.Damm:   // Anwaltskanzlei: elegantes Bürohaus
                    h = Block(r, new Vector3(0, 0, -0.6f), 6.8f, 5f, Floors(L1, 2, 8), new Color(0.32f, 0.3f, 0.28f), new Color(0.75f, 0.68f, 0.5f), seed);
                    Sign(r, new Vector3(0, 2.75f, 1.98f), "ANWÄLTE", Gold, 0.4f, true);
                    Roof(r, new Vector3(0, 0, -0.6f), 6.8f, 5f, h, L1, "RECHT & ORDNUNG", Gold);
                    break;

                default:
                    h = Block(r, new Vector3(0, 0, -0.8f), 6f, 4.6f, Floors(L1, 1, 4), Brick, Cream, seed);
                    Roof(r, new Vector3(0, 0, -0.8f), 6f, 4.6f, h, L1, "", Color.white);
                    break;
            }
            return r.gameObject;
        }

        // ================= Haus des Bosses =================

        /// Villa → Prachtvilla → Stadtpalast → Turm der Familie. lamp: Laterne am Eingang, beam: Dachscheinwerfer, lampMat: Leuchtschrift
        public static GameObject Villa(int level, Transform parent, out Light lamp, out Transform beamPivot, out Material lampMat)
        {
            var r = Root("Haus des Bosses", parent);
            var stone = L(new Color(0.85f, 0.82f, 0.74f), 0.25f);
            var trimC = new Color(0.62f, 0.56f, 0.45f);
            var roofM = L(new Color(0.42f, 0.2f, 0.16f), 0.15f);
            var gold = L(Gold, 0.8f, 1f);
            int L1 = Mathf.Max(1, level);

            // Garten mit Hecken und Zaun
            P(PrimitiveType.Cylinder, r, new Vector3(0, 0.05f, 0), new Vector3(18.5f, 0.05f, 18.5f), L(new Color(0.22f, 0.4f, 0.2f), 0.05f));
            var hedge = L(new Color(0.12f, 0.3f, 0.14f), 0.05f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 0f)) < 12f) continue;   // Einfahrt
                P(PrimitiveType.Cube, r, new Vector3(Mathf.Sin(a) * 8.9f, 0.6f, Mathf.Cos(a) * 8.9f), new Vector3(2.4f, 1.2f, 0.8f), hedge, new Vector3(0, a * Mathf.Rad2Deg, 0));
            }
            // Einfahrt mit Brunnen
            P(PrimitiveType.Cube, r, new Vector3(0, 0.08f, 6.5f), new Vector3(3f, 0.06f, 5f), L(new Color(0.6f, 0.58f, 0.54f), 0.2f));
            P(PrimitiveType.Cylinder, r, new Vector3(0, 0.35f, 6.2f), new Vector3(2.6f, 0.35f, 2.6f), stone);
            P(PrimitiveType.Cylinder, r, new Vector3(0, 0.62f, 6.2f), new Vector3(2.2f, 0.05f, 2.2f), MatLib.Water(new Color(0.2f, 0.45f, 0.6f, 0.85f)));
            P(PrimitiveType.Cylinder, r, new Vector3(0, 1.2f, 6.2f), new Vector3(0.3f, 0.6f, 0.3f), stone);

            float h;
            if (L1 < 5)
            {
                // Stadtvilla mit Walmdach
                h = Block(r, new Vector3(0, 0, -1f), 8f, 6f, 2, new Color(0.82f, 0.78f, 0.68f), trimC, 11, false);
                Visuals.MeshObj(Visuals.Prism, r, new Vector3(0, h + 0.5f, -1f), new Vector3(8.6f, 2.2f, 6.6f), roofM);
            }
            else if (L1 < 10)
            {
                // Prachtvilla mit Säulenportikus und Seitenflügeln
                h = Block(r, new Vector3(0, 0, -1.2f), 9f, 6.4f, 3, new Color(0.86f, 0.82f, 0.72f), trimC, 12, false);
                Block(r, new Vector3(-6f, 0, -1.6f), 3.4f, 5f, 2, new Color(0.82f, 0.78f, 0.68f), trimC, 13, false);
                Block(r, new Vector3(6f, 0, -1.6f), 3.4f, 5f, 2, new Color(0.82f, 0.78f, 0.68f), trimC, 14, false);
                Visuals.MeshObj(Visuals.Prism, r, new Vector3(0, h + 0.5f, -1.2f), new Vector3(9.6f, 2.4f, 7f), roofM);
                for (int i = 0; i < 6; i++) P(PrimitiveType.Cylinder, r, new Vector3(-3.2f + i * 1.28f, 2.3f, 2.6f), new Vector3(0.45f, 2.3f, 0.45f), stone);
                P(PrimitiveType.Cube, r, new Vector3(0, 4.8f, 2.4f), new Vector3(8.4f, 0.5f, 1.6f), stone);
                Visuals.MeshObj(Visuals.Prism, r, new Vector3(0, 5.05f, 2.4f), new Vector3(8.6f, 1.4f, 1.6f), stone);
            }
            else if (L1 < 15)
            {
                // Stadtpalast: mehrere Etagen, Kuppel mit Gold
                h = Block(r, new Vector3(0, 0, -1.4f), 10f, 7f, 5, new Color(0.84f, 0.8f, 0.7f), trimC, 15, false);
                Block(r, new Vector3(-6.6f, 0, -2f), 3.4f, 5.4f, 3, new Color(0.82f, 0.78f, 0.68f), trimC, 16, false);
                Block(r, new Vector3(6.6f, 0, -2f), 3.4f, 5.4f, 3, new Color(0.82f, 0.78f, 0.68f), trimC, 17, false);
                for (int i = 0; i < 6; i++) P(PrimitiveType.Cylinder, r, new Vector3(-3.5f + i * 1.4f, 2.6f, 2.5f), new Vector3(0.5f, 2.6f, 0.5f), stone);
                P(PrimitiveType.Cube, r, new Vector3(0, 5.4f, 2.3f), new Vector3(9f, 0.5f, 1.8f), stone);
                P(PrimitiveType.Sphere, r, new Vector3(0, h + 1.2f, -1.4f), new Vector3(5f, 4.4f, 5f), L(new Color(0.3f, 0.42f, 0.38f), 0.5f, 0.5f));
                P(PrimitiveType.Cylinder, r, new Vector3(0, h + 3.8f, -1.4f), new Vector3(0.3f, 0.8f, 0.3f), gold);
            }
            else
            {
                // Turm der Familie: Hochhaus im Art-déco-Stil mit Goldspitze
                int fl = 8 + (L1 - 15);
                h = Block(r, new Vector3(0, 0, -1.4f), 9f, 7f, fl, new Color(0.3f, 0.29f, 0.3f), Gold, 18);
                float h2 = h + Block(r, new Vector3(0, h, -1.4f), 6.4f, 5f, 4, new Color(0.3f, 0.29f, 0.3f), Gold, 19, false);
                float h3 = h2 + Block(r, new Vector3(0, h2, -1.4f), 3.6f, 3f, 3, new Color(0.3f, 0.29f, 0.3f), Gold, 20, false);
                Visuals.MeshObj(Visuals.Cone, r, new Vector3(0, h3 + 2.5f, -1.4f), new Vector3(2.4f, 5f, 2.4f), gold);
                h = h3;
                for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, r, new Vector3((i & 1) * 9.2f - 4.6f, h * 0.5f, (i >> 1) * 7.2f - 5f), new Vector3(0.2f, h * 0.98f, 0.2f), gold);
            }
            if (L1 >= 3) { Car(r, new Vector3(-1.2f, 0.1f, 4f), 90f, new Color(0.05f, 0.05f, 0.06f), false); }
            if (L1 >= 8) { Car(r, new Vector3(1.2f, 0.1f, 4f), -90f, new Color(0.45f, 0.04f, 0.06f), false); }

            // Leuchtschrift über dem Eingang
            lampMat = new Material(MatLib.Glow(Gold, 3f));
            float signY = Mathf.Min(h - 0.8f, 6.2f);
            P(PrimitiveType.Cube, r, new Vector3(0, signY, (L1 >= 15 ? 2.15f : L1 >= 10 ? 2.15f : L1 >= 5 ? 2f : 2.05f)), new Vector3(3.2f, 0.12f, 0.08f), lampMat);
            Sign(r, new Vector3(0, signY + 0.55f, L1 >= 5 ? 2.05f : 2.08f), "FAMIGLIA", Gold, 0.5f, false);

            var lg = new GameObject("Laterne");
            lg.transform.SetParent(r, false);
            lg.transform.localPosition = new Vector3(0, 3.5f, 4.5f);
            lamp = lg.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.82f, 0.55f);
            lamp.range = 28f;
            lamp.intensity = 2f;
            lamp.shadows = LightShadows.None;

            // Suchscheinwerfer auf dem Dach (nachts)
            beamPivot = Root("Scheinwerfer", r);
            beamPivot.localPosition = new Vector3(0, h + 1f, -1.4f);
            var beamMat = MatLib.Beam();
            for (int k = 0; k < 2; k++)
            {
                var side = Root("Seite", beamPivot);
                side.localRotation = Quaternion.Euler(-35f, k * 180f, 0);
                var b = Visuals.MeshObj(Visuals.Cone, side, new Vector3(0, 0, 50f), new Vector3(5f, 50f, 5f), beamMat);
                b.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                b.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return r.gameObject;
        }

        /// Wachposten auf der Reviermauer: Kabine mit Scheinwerfer
        public static GameObject GuardPost(Transform parent, int level)
        {
            var r = Root("Wachposten", parent);
            float h = 4f + 0.2f * level;
            var conc = L(Concrete, 0.12f);
            P(PrimitiveType.Cube, r, new Vector3(0, h / 2f, 0), new Vector3(2.6f, h, 2.6f), conc);
            P(PrimitiveType.Cube, r, new Vector3(0, h + 0.9f, 0), new Vector3(3f, 1.8f, 3f), L(DarkBrick, 0.1f));
            P(PrimitiveType.Cube, r, new Vector3(0, h + 1f, 1.52f), new Vector3(2.4f, 0.8f, 0.04f), G(WinWarm, 1.2f));
            P(PrimitiveType.Cube, r, new Vector3(0, h + 1.9f, 0), new Vector3(3.4f, 0.2f, 3.4f), L(Iron, 0.3f));
            P(PrimitiveType.Cylinder, r, new Vector3(1.2f, h + 2.3f, 1.2f), new Vector3(0.5f, 0.3f, 0.5f), L(Iron, 0.5f, 0.7f), new Vector3(60, 45, 0));
            P(PrimitiveType.Cylinder, r, new Vector3(1.35f, h + 2.42f, 1.35f), new Vector3(0.42f, 0.05f, 0.42f), G(new Color(1f, 0.97f, 0.85f), 3f), new Vector3(60, 45, 0));
            return r.gameObject;
        }

        // ================= Fahrzeuge =================

        /// Limousine im Stil der 1930er: lange Haube, Kotflügel, Weißwandreifen. Front nach +z.
        public static Transform Car(Transform parent, Vector3 pos, float rotY, Color col, bool ambulance)
        {
            var r = Root(ambulance ? "Krankenwagen" : "Auto", parent);
            r.localPosition = pos;
            r.localRotation = Quaternion.Euler(0, rotY, 0);
            var body = L(col, 0.75f, 0.3f);
            var chrome = L(new Color(0.85f, 0.85f, 0.88f), 0.9f, 1f);
            var glass = L(new Color(0.1f, 0.14f, 0.18f), 0.95f);
            var tyre = L(new Color(0.06f, 0.06f, 0.06f), 0.3f);
            P(PrimitiveType.Cube, r, new Vector3(0, 0.55f, 0), new Vector3(1.55f, 0.55f, 4.2f), body);                       // Unterbau
            P(PrimitiveType.Cube, r, new Vector3(0, 0.95f, -0.45f), new Vector3(1.4f, 0.65f, 1.9f), body);                    // Kabine
            P(PrimitiveType.Cube, r, new Vector3(0, 1.0f, 0.52f), new Vector3(1.3f, 0.5f, 0.05f), glass, new Vector3(-20, 0, 0));
            P(PrimitiveType.Cube, r, new Vector3(0, 1.0f, -1.42f), new Vector3(1.3f, 0.45f, 0.05f), glass, new Vector3(20, 0, 0));
            P(PrimitiveType.Cube, r, new Vector3(0.71f, 1.0f, -0.45f), new Vector3(0.04f, 0.45f, 1.6f), glass);
            P(PrimitiveType.Cube, r, new Vector3(-0.71f, 1.0f, -0.45f), new Vector3(0.04f, 0.45f, 1.6f), glass);
            P(PrimitiveType.Cube, r, new Vector3(0, 0.62f, 2.12f), new Vector3(0.9f, 0.45f, 0.06f), chrome);                // Kühlergrill
            P(PrimitiveType.Cube, r, new Vector3(0, 0.33f, 2.15f), new Vector3(1.6f, 0.12f, 0.1f), chrome);                 // Stoßstange
            P(PrimitiveType.Cube, r, new Vector3(0, 0.33f, -2.15f), new Vector3(1.6f, 0.12f, 0.1f), chrome);
            for (int s = -1; s <= 1; s += 2)
            {
                P(PrimitiveType.Sphere, r, new Vector3(0.6f * s, 0.8f, 2.05f), new Vector3(0.28f, 0.28f, 0.2f), G(new Color(1f, 0.95f, 0.8f), 1.5f));   // Scheinwerfer
                P(PrimitiveType.Cube, r, new Vector3(0.65f * s, 0.55f, -2.13f), new Vector3(0.22f, 0.12f, 0.04f), G(new Color(1f, 0.15f, 0.1f), 1.5f));
                for (int k = -1; k <= 1; k += 2)
                {
                    var w = new Vector3(0.78f * s, 0.36f, 1.35f * k);
                    P(PrimitiveType.Sphere, r, w + new Vector3(0, 0.12f, 0), new Vector3(0.45f, 0.42f, 1.1f), body);              // Kotflügel
                    P(PrimitiveType.Cylinder, r, w, new Vector3(0.72f, 0.12f, 0.72f), tyre, new Vector3(0, 0, 90));
                    P(PrimitiveType.Cylinder, r, w + new Vector3(0.07f * s, 0, 0), new Vector3(0.42f, 0.04f, 0.42f), chrome, new Vector3(0, 0, 90));
                }
            }
            if (ambulance)
            {
                P(PrimitiveType.Cube, r, new Vector3(0, 1.3f, -1f), new Vector3(1.5f, 1.1f, 2.4f), L(Color.white, 0.5f));
                P(PrimitiveType.Cube, r, new Vector3(0.76f, 1.4f, -1f), new Vector3(0.02f, 0.5f, 0.15f), G(new Color(1f, 0.15f, 0.15f), 2f));
                P(PrimitiveType.Cube, r, new Vector3(0.76f, 1.4f, -1f), new Vector3(0.02f, 0.15f, 0.5f), G(new Color(1f, 0.15f, 0.15f), 2f));
            }
            return r;
        }

        public static void Motorbike(Transform parent, Vector3 pos, float rotY)
        {
            var r = Root("Motorrad", parent);
            r.localPosition = pos; r.localRotation = Quaternion.Euler(0, rotY, 0);
            var tyre = L(new Color(0.06f, 0.06f, 0.06f), 0.3f);
            var body = L(new Color(0.15f, 0.15f, 0.16f), 0.7f, 0.5f);
            P(PrimitiveType.Cylinder, r, new Vector3(0, 0.33f, 0.6f), new Vector3(0.62f, 0.06f, 0.62f), tyre, new Vector3(0, 0, 90));
            P(PrimitiveType.Cylinder, r, new Vector3(0, 0.33f, -0.6f), new Vector3(0.62f, 0.06f, 0.62f), tyre, new Vector3(0, 0, 90));
            P(PrimitiveType.Capsule, r, new Vector3(0, 0.6f, 0), new Vector3(0.3f, 0.55f, 0.3f), body, new Vector3(90, 0, 0));
            P(PrimitiveType.Cube, r, new Vector3(0, 0.85f, -0.25f), new Vector3(0.3f, 0.1f, 0.6f), L(new Color(0.3f, 0.2f, 0.12f), 0.3f));
            P(PrimitiveType.Cube, r, new Vector3(0, 1f, 0.55f), new Vector3(0.7f, 0.05f, 0.05f), L(new Color(0.8f, 0.8f, 0.82f), 0.9f, 1f));
        }

        /// Polizeiwagen mit Blaulicht (light: Material, das blinkt)
        public static Transform PoliceCar(Transform parent, Material red, Material blue)
        {
            var c = Car(parent, Vector3.zero, 0f, new Color(0.08f, 0.08f, 0.1f), false);
            c.name = "Polizei";
            P(PrimitiveType.Cube, c, new Vector3(0, 0.85f, 0.7f), new Vector3(1.58f, 0.18f, 0.9f), L(Color.white, 0.6f));
            P(PrimitiveType.Cube, c, new Vector3(-0.3f, 1.35f, -0.45f), new Vector3(0.45f, 0.18f, 0.3f), red);
            P(PrimitiveType.Cube, c, new Vector3(0.3f, 1.35f, -0.45f), new Vector3(0.45f, 0.18f, 0.3f), blue);
            return c;
        }

        /// Straßenlaterne
        public static void Lamp(Transform parent, Vector3 pos)
        {
            var iron = L(Iron, 0.4f, 0.5f);
            P(PrimitiveType.Cylinder, parent, pos + new Vector3(0, 2.2f, 0), new Vector3(0.14f, 2.2f, 0.14f), iron);
            P(PrimitiveType.Cylinder, parent, pos + new Vector3(0, 0.15f, 0), new Vector3(0.35f, 0.15f, 0.35f), iron);
            P(PrimitiveType.Sphere, parent, pos + new Vector3(0, 4.6f, 0), new Vector3(0.5f, 0.6f, 0.5f), G(WinWarm, 2.2f));
            Visuals.MeshObj(Visuals.Cone, parent, pos + new Vector3(0, 4.95f, 0), new Vector3(0.65f, 0.35f, 0.65f), iron);
        }
    }
}
