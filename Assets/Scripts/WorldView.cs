using System.Collections.Generic;
using UnityEngine;

namespace Pfahlstadt
{
    /// Baut und animiert die 3D-Welt: Stadtviertel, Straßen, Gebäude, Polizei, Wetter, Licht.
    public class WorldView : MonoBehaviour
    {
        public static WorldView I { get; private set; }
        public const float RingRadius = 20f;
        const int MaxVillagers = 30;

        readonly Transform[] plotRoots = new Transform[Colony.PlotCount];
        readonly GameObject[] visuals = new GameObject[Colony.PlotCount];
        readonly GameObject[] scaffolds = new GameObject[Colony.PlotCount];
        readonly Transform[] ghosts = new Transform[Colony.PlotCount];
        readonly int[] shownType = new int[Colony.PlotCount];
        readonly int[] shownLevel = new int[Colony.PlotCount];
        readonly bool[] shownBuilding = new bool[Colony.PlotCount];
        readonly List<Villager> villagers = new List<Villager>();
        readonly List<Transform> police = new List<Transform>();
        readonly List<Transform> traffic = new List<Transform>();
        Material sirenRed, sirenBlue;
        public const float Ground = 0.15f;

        Transform envRoot, infraRoot, villagerRoot, selRoot, water, waterMark;
        Light sun, lamp;
        Transform beam;
        Material lampMat, sky, selMat;
        ParticleSystem rain;
        float shownDeck = -1f, stormBlend;

        public const float Ring2Radius = 34f, Ring3Radius = 47f;
        static float Area => Colony.I != null && Colony.I.S != null ? Colony.I.AreaRadius : 45f;
        public static float WallRadius => Area + 3f;
        public static float DamRadius => Area + 20f;

        static float PlotAngle(int i)
        {
            if (i < Defs.Inner) return (i - 1) * Mathf.PI * 2f / 12f;
            if (i < Defs.Ring3) return (i - Defs.Inner + 0.5f) * Mathf.PI * 2f / 12f;
            if (i < Defs.Wall) return (i - Defs.Ring3 + 0.5f) * Mathf.PI * 2f / 18f;
            if (i == Defs.Wall || i == Defs.Dam) return Mathf.PI;
            return (i - Defs.Towers + 0.5f) * Mathf.PI * 2f / 8f;
        }

        static float PlotRadius(int i)
        {
            if (i == 0) return 0f;
            if (i < Defs.Inner) return RingRadius;
            if (i < Defs.Ring3) return Ring2Radius;
            if (i < Defs.Wall) return Ring3Radius;
            return i == Defs.Dam ? DamRadius : WallRadius;
        }

        public static Vector3 PlotPos(int i)
        {
            if (i == 0) return Vector3.zero;
            float a = PlotAngle(i);
            return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * PlotRadius(i);
        }

        /// Warft-Plätze (äußerer Ring) erscheinen erst, wenn das Gelände groß genug ist
        public static bool PlotVisible(Colony c, int i)
        {
            if (i >= Defs.Ring3 && i < Defs.Wall) return c.S.plots[i].type >= 0 || c.BuiltCount >= Colony.Ring3Needed(i) - 2;
            return true;
        }

        public static Vector3 LabelPos(int i)
        {
            return PlotPos(i) + Vector3.up * (Ground + (i == 0 ? 16f : 9f));
        }

        void Awake() { I = this; }

        void Start()
        {
            for (int i = 0; i < Colony.PlotCount; i++) shownType[i] = -99;
            BuildEnvironment();
            BuildPlotRoots();
            GraphicsQuality.I.OnChanged += ApplyQuality;
            ApplyQuality();
        }

        void OnDestroy()
        {
            if (GraphicsQuality.I != null) GraphicsQuality.I.OnChanged -= ApplyQuality;
        }

        // ---------------- Aufbau ----------------

        void BuildEnvironment()
        {
            var rng = new System.Random(4711);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            envRoot = new GameObject("Umgebung").transform;

            // Licht
            var sg = new GameObject("Sonne");
            sun = sg.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.006f;
            sky = MatLib.Sky();
            if (sky != null)
            {
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.035f);
                if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 1.1f);
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.55f, 0.62f, 0.7f));
                if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.35f, 0.4f, 0.42f));
                RenderSettings.skybox = sky;
            }

            // Asphalt, Platz in der Mitte, ferne Hochhäuser
            Visuals.Prim(PrimitiveType.Plane, envRoot, Vector3.zero, new Vector3(70, 1, 70), MatLib.Lit(City.Asphalt, 0.45f));
            Visuals.Prim(PrimitiveType.Cylinder, envRoot, new Vector3(0, 0.04f, 0), new Vector3(24f, 0.04f, 24f), MatLib.Lit(new Color(0.45f, 0.42f, 0.38f), 0.2f));
            for (int i = 0; i < 70; i++)
            {
                float a = R(0, Mathf.PI * 2f), d = R(120f, 260f);
                var c = new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d);
                float h = R(18f, 80f) * (d < 160 ? 0.7f : 1f), w = R(12f, 26f), dd = R(12f, 26f);
                var col = Color.Lerp(new Color(0.18f, 0.17f, 0.19f), new Color(0.42f, 0.3f, 0.26f), R(0, 1));
                var b = Visuals.Prim(PrimitiveType.Cube, envRoot, c + Vector3.up * h / 2f, new Vector3(w, h, dd), MatLib.Lit(col, 0.2f));
                b.transform.rotation = Quaternion.LookRotation(-c.normalized);
                // Fensterbänder
                int bands = Mathf.Clamp((int)(h / 7f), 2, 10);
                for (int k = 0; k < bands; k++)
                    if (R(0, 1) < 0.6f)
                        Visuals.Prim(PrimitiveType.Cube, b.transform, new Vector3(R(-0.25f, 0.25f), (k + 0.5f) / bands - 0.5f, 0.505f), new Vector3(R(0.2f, 0.7f), 0.35f / bands, 0.01f), MatLib.Glow(City.WinWarm, 0.6f + 0.4f * (k % 3)));
                if (h > 55f) Visuals.Prim(PrimitiveType.Cylinder, envRoot, c + Vector3.up * (h + 4f), new Vector3(0.4f, 4f, 0.4f), MatLib.Lit(City.Iron));
            }
            StaticBatchingUtility.Combine(envRoot.gameObject);

            // Polizei und Verkehr auf der Ringstraße
            sirenRed = new Material(MatLib.Glow(new Color(1f, 0.1f, 0.1f), 3f));
            sirenBlue = new Material(MatLib.Glow(new Color(0.15f, 0.3f, 1f), 3f));
            var cars = new GameObject("Verkehr").transform;
            for (int i = 0; i < 8; i++) { var pc = City.PoliceCar(cars, sirenRed, sirenBlue); pc.gameObject.SetActive(false); police.Add(pc); }
            Color[] carCols = { new Color(0.05f, 0.05f, 0.06f), new Color(0.4f, 0.05f, 0.07f), new Color(0.75f, 0.7f, 0.6f), new Color(0.1f, 0.2f, 0.35f), new Color(0.15f, 0.3f, 0.2f) };
            for (int i = 0; i < 6; i++) traffic.Add(City.Car(cars, Vector3.zero, 0, carCols[i % carCols.Length], false));

            // Regen
            rain = Visuals.NewPS("Regen", null, Vector3.zero, MatLib.Particle(false));
            rain.transform.rotation = Quaternion.Euler(90, 0, 0);   // Box emittiert nach unten
            var m = rain.main;
            m.startLifetime = 1.6f;
            m.startSpeed = 18f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            m.startColor = new Color(0.75f, 0.82f, 0.9f, 0.55f);
            m.maxParticles = 5000;
            var sh = rain.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(90f, 90f, 1f);
            var vol = rain.velocityOverLifetime; vol.enabled = true; vol.space = ParticleSystemSimulationSpace.World;
            vol.x = new ParticleSystem.MinMaxCurve(0f); vol.y = new ParticleSystem.MinMaxCurve(0f); vol.z = new ParticleSystem.MinMaxCurve(0f);
            var rr = rain.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.Stretch;
            rr.velocityScale = 0.06f;
            rr.lengthScale = 1f;
            rain.Play();


            villagerRoot = new GameObject("Gangster").transform;

            // Auswahlrahmen
            selRoot = new GameObject("Auswahl").transform;
            selMat = new Material(MatLib.Glow(new Color(0.3f, 0.85f, 1f), 2f));
            for (int i = 0; i < 4; i++)
            {
                var bar = Visuals.Prim(PrimitiveType.Cube, selRoot, Vector3.zero, Vector3.one, selMat);
                bar.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void BuildPlotRoots()
        {
            for (int i = 0; i < Colony.PlotCount; i++)
            {
                var go = new GameObject(i == 0 ? "Platz 0 (Turm)" : $"Platz {i}");
                var p = PlotPos(i);
                go.transform.position = p;
                if (i > 0) go.transform.rotation = Quaternion.LookRotation(-p.normalized);   // Front (+z) zur Mitte
                var col = go.AddComponent<BoxCollider>();
                col.size = i == 0 ? new Vector3(10f, 16f, 10f) : i >= Defs.Wall ? new Vector3(6f, 6f, 6f) : new Vector3(8f, 6f, 8f);
                col.center = new Vector3(0, i == 0 ? 7f : 2.5f, 0);
                go.AddComponent<PlotMarker>().Index = i;
                plotRoots[i] = go.transform;
            }
        }

        /// Straßen, Bürgersteige, Grundstücke und Laternen – wird neu gebaut, wenn das Revier wächst.
        void BuildInfra(float deck)
        {
            shownBuilt = Colony.I.BuiltCount;
            shownWall = Colony.I.Levels(BType.Festungsmauer);
            shownDam = Colony.I.Levels(BType.Damm);
            if (infraRoot != null) Destroy(infraRoot.gameObject);
            infraRoot = new GameObject("Straßen").transform;
            var road = MatLib.Lit(new Color(0.13f, 0.13f, 0.15f), 0.55f);
            var walk = MatLib.Lit(City.Sidewalk, 0.15f);
            var curb = MatLib.Lit(new Color(0.68f, 0.67f, 0.64f), 0.15f);
            var line = MatLib.Lit(new Color(0.9f, 0.85f, 0.55f), 0.3f);
            float A = Colony.I.AreaRadius;

            // Ringstraßen zwischen den Grundstücks-Ringen
            foreach (float rr in new[] { 13.5f, 27f, 40.5f })
            {
                if (rr > A + 4f) continue;
                int seg = Mathf.RoundToInt(rr * 1.6f);
                for (int k = 0; k < seg; k++)
                {
                    float a = (k + 0.5f) * Mathf.PI * 2f / seg;
                    var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * rr;
                    float len = 2f * Mathf.PI * rr / seg + 0.15f;
                    var g = Visuals.Prim(PrimitiveType.Cube, infraRoot, p + Vector3.up * 0.06f, new Vector3(len, 0.1f, 5.5f), road);
                    g.transform.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 90f, 0);
                    if (k % 2 == 0)
                    {
                        var l = Visuals.Prim(PrimitiveType.Cube, infraRoot, p + Vector3.up * 0.12f, new Vector3(len * 0.5f, 0.02f, 0.14f), line);
                        l.transform.rotation = g.transform.rotation;
                    }
                }
            }

            // Grundstücke mit Bürgersteig und Zufahrt zur Mitte
            for (int i = 1; i < Defs.Wall; i++)
            {
                if (!PlotVisible(Colony.I, i)) { plotRoots[i].gameObject.SetActive(false); continue; }
                plotRoots[i].gameObject.SetActive(true);
                var root = new GameObject("Grundstück").transform;
                root.SetParent(infraRoot, false);
                root.position = PlotPos(i);
                root.rotation = plotRoots[i].rotation;
                Visuals.Prim(PrimitiveType.Cube, root, new Vector3(0, Ground / 2f, 0), new Vector3(8.6f, Ground, 8.6f), walk);
                Visuals.Prim(PrimitiveType.Cube, root, new Vector3(0, Ground / 2f + 0.01f, 4.3f), new Vector3(8.6f, Ground + 0.02f, 0.25f), curb);
                City.Lamp(root, new Vector3(3.9f, Ground, 4f));
                float stub = Mathf.Max(0f, PlotRadius(i) - 4.3f - (i < Defs.Inner ? 16.2f : i < Defs.Ring3 ? 29.7f : 43.2f));
                if (stub > 0.5f) Visuals.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.06f, 4.3f + stub / 2f), new Vector3(3.2f, 0.1f, stub), road);
            }
            // Zufahrt vom Platz nach Süden (Tor)
            Visuals.Prim(PrimitiveType.Cube, infraRoot, new Vector3(0, 0.06f, -(WallRadius + 13.5f) / 2f), new Vector3(6f, 0.1f, WallRadius - 13.5f + 8f), road);
            BuildDefenses(deck);

            StaticBatchingUtility.Combine(infraRoot.gameObject);

            for (int i = 0; i < Colony.PlotCount; i++)
            {
                var p = PlotPos(i); p.y = Ground;
                plotRoots[i].position = p;
            }
            shownDeck = deck;
        }

        int shownBuilt = -1, shownWall = -1, shownDam = -1;

        /// Reviermauer mit Tor (Süden): Bauzaun → Backstein → Beton mit Stacheldraht. Außen die Ringstraße der Polizei.
        void BuildDefenses(float deck)
        {
            var c = Colony.I;
            int wall = c.Levels(BType.Festungsmauer);
            // äußere Ringstraße (hier fährt die Polizei Streife)
            {
                float R = WallRadius + 7f;
                var road = MatLib.Lit(new Color(0.13f, 0.13f, 0.15f), 0.55f);
                int seg = 80;
                for (int k = 0; k < seg; k++)
                {
                    float a = (k + 0.5f) * Mathf.PI * 2f / seg;
                    var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * R;
                    var g = Visuals.Prim(PrimitiveType.Cube, infraRoot, p + Vector3.up * 0.06f, new Vector3(2f * Mathf.PI * R / seg + 0.2f, 0.1f, 7f), road);
                    g.transform.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 90f, 0);
                    if (k % 4 == 0) City.Lamp(infraRoot, new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (R + 4.2f));
                }
            }
            if (wall > 0)
            {
                float R = WallRadius, h = wall <= 6 ? 2.2f : 2.8f + 0.12f * wall;
                Color col = wall <= 6 ? new Color(0.5f, 0.5f, 0.52f) : wall <= 13 ? City.Brick : City.Concrete;
                var m = MatLib.Lit(col, wall <= 6 ? 0.4f : 0.12f, wall <= 6 ? 0.5f : 0f);
                var post = MatLib.Lit(City.Iron, 0.4f, 0.5f);
                int seg = 72;
                for (int k = 0; k < seg; k++)
                {
                    float a = (k + 0.5f) * Mathf.PI * 2f / seg;
                    if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 180f)) < 5f) continue;   // Tor im Süden
                    var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * R;
                    float len = 2f * Mathf.PI * R / seg + 0.1f;
                    var rot = Quaternion.Euler(0, a * Mathf.Rad2Deg + 90f, 0);
                    var g = Visuals.Prim(PrimitiveType.Cube, infraRoot, p + Vector3.up * (h / 2f), new Vector3(len, h, wall <= 6 ? 0.06f : 0.7f), m);
                    g.transform.rotation = rot;
                    if (k % 2 == 0) { var ps = Visuals.Prim(PrimitiveType.Cube, infraRoot, p + Vector3.up * (h / 2f + 0.1f), new Vector3(0.25f, h + 0.2f, wall <= 6 ? 0.25f : 0.85f), wall <= 6 ? post : m); ps.transform.rotation = rot; }
                    if (wall >= 14)
                    {
                        var wire = Visuals.Prim(PrimitiveType.Cylinder, infraRoot, p + Vector3.up * (h + 0.3f), new Vector3(0.3f, len / 2f, 0.3f), MatLib.Lit(new Color(0.35f, 0.35f, 0.37f), 0.6f, 0.8f));
                        wire.transform.rotation = rot * Quaternion.Euler(0, 0, 90);
                    }
                }
                // Tor mit Pfeilern und Eisengitter
                var gate = new Vector3(0, 0, -R);
                var pillar = MatLib.Lit(wall <= 6 ? City.Concrete : col, 0.15f);
                Visuals.Prim(PrimitiveType.Cube, infraRoot, gate + new Vector3(-3.2f, h / 2f + 0.5f, 0), new Vector3(1.2f, h + 1f, 1.2f), pillar);
                Visuals.Prim(PrimitiveType.Cube, infraRoot, gate + new Vector3(3.2f, h / 2f + 0.5f, 0), new Vector3(1.2f, h + 1f, 1.2f), pillar);
                Visuals.Prim(PrimitiveType.Sphere, infraRoot, gate + new Vector3(-3.2f, h + 1.3f, 0), Vector3.one * 0.6f, MatLib.Glow(City.WinWarm, 2f));
                Visuals.Prim(PrimitiveType.Sphere, infraRoot, gate + new Vector3(3.2f, h + 1.3f, 0), Vector3.one * 0.6f, MatLib.Glow(City.WinWarm, 2f));
                for (int k = 0; k < 9; k++) Visuals.Prim(PrimitiveType.Cylinder, infraRoot, gate + new Vector3(-2.4f + k * 0.6f, h / 2f, 0), new Vector3(0.08f, h / 2f, 0.08f), post);
                Visuals.Prim(PrimitiveType.Cube, infraRoot, gate + new Vector3(0, h - 0.1f, 0), new Vector3(5.4f, 0.15f, 0.12f), post);
            }
            for (int i = Defs.Wall; i < Colony.PlotCount; i++)
            {
                bool show = i == Defs.Wall || i == Defs.Dam || wall > 0;
                plotRoots[i].gameObject.SetActive(show);
            }
        }

        // ---------------- Aktualisierung ----------------

        void Update()
        {
            var c = Colony.I;
            if (c == null || c.S == null) return;

            if (!Mathf.Approximately(c.DeckHeight, shownDeck) || c.BuiltCount != shownBuilt
                || c.Levels(BType.Festungsmauer) != shownWall || c.Levels(BType.Damm) != shownDam) BuildInfra(c.DeckHeight);

            for (int i = 0; i < Colony.PlotCount; i++)
            {
                var p = c.S.plots[i];
                bool building = p.buildLeft > 0f;
                if (p.type != shownType[i] || p.level != shownLevel[i] || building != shownBuilding[i]) RefreshPlot(i);
                if (building && ghosts[i] != null)
                {
                    float prog = 1f - p.buildLeft / Mathf.Max(0.01f, p.buildTotal);
                    var s = ghosts[i].localScale;
                    s.y = Mathf.Max(0.05f, prog * 2.6f);
                    ghosts[i].localScale = s;
                    ghosts[i].localPosition = new Vector3(0, s.y / 2f, 0);
                }
            }

            stormBlend = Mathf.MoveTowards(stormBlend, c.Storm ? 1f : 0f, Time.deltaTime * 0.25f);
            UpdateWater(c);
            UpdateLighting(c);
            UpdateBeacon(c);
            UpdateRain(c);
            UpdateSelection();
            SyncVillagers(c);
        }

        void RefreshPlot(int i)
        {
            var p = Colony.I.S.plots[i];
            shownType[i] = p.type;
            shownLevel[i] = p.level;
            shownBuilding[i] = p.buildLeft > 0f;
            if (visuals[i] != null) Destroy(visuals[i]);
            if (scaffolds[i] != null) Destroy(scaffolds[i]);
            ghosts[i] = null;
            var root = plotRoots[i];

            if (i == 0)
                visuals[0] = City.Villa(Mathf.Max(1, p.level), root, out lamp, out beam, out lampMat);
            else if (p.type >= 0 && p.level > 0 && (i < Defs.Wall || i == Defs.Dam))
                visuals[i] = City.Building((BType)p.type, p.level, root);
            else if (p.type == (int)BType.Abwehrturm && p.level > 0)
                visuals[i] = City.GuardPost(root, p.level);

            if (shownBuilding[i])
                scaffolds[i] = Visuals.Scaffold(root, i == 0 ? 4.5f : 3f, p.level == 0, out ghosts[i]);
        }

        /// Statt Wasser: Polizei. Je höher die Fahndung, desto mehr Streifenwagen mit Blaulicht, bei Großrazzia alle.
        void UpdateWater(Colony c)
        {
            float heat = Mathf.Clamp01(c.WaterLevel / 5f);
            int want = Mathf.Clamp(Mathf.RoundToInt(heat * 5f) + (c.Storm ? 3 : 0), 0, police.Count);
            float R = WallRadius + 7f, t = Time.time;
            for (int i = 0; i < police.Count; i++)
            {
                var pc = police[i];
                bool on = i < want;
                if (pc.gameObject.activeSelf != on) pc.gameObject.SetActive(on);
                if (!on) continue;
                float a = t * (0.06f + 0.012f * (i % 3)) + i * Mathf.PI * 2f / police.Count;
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (R + (i % 2 == 0 ? -1.6f : 1.6f));
                pc.position = p + Vector3.up * 0.1f;
                pc.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)));
            }
            for (int i = 0; i < traffic.Count; i++)
            {
                float a = -t * (0.05f + 0.01f * i) + i * 1.1f;
                var p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (R + (i % 2 == 0 ? 1.6f : -1.6f));
                traffic[i].position = p + Vector3.up * 0.1f;
                traffic[i].rotation = Quaternion.LookRotation(new Vector3(-Mathf.Cos(a), 0, Mathf.Sin(a)));
            }
            bool phase = Mathf.Repeat(t * 3f, 1f) < 0.5f;
            if (sirenRed.HasProperty("_EmissionColor"))
            {
                sirenRed.SetColor("_EmissionColor", new Color(1f, 0.1f, 0.1f) * (phase ? 4f : 0.2f));
                sirenBlue.SetColor("_EmissionColor", new Color(0.15f, 0.3f, 1f) * (phase ? 0.2f : 4f));
            }
        }

        void UpdateLighting(Colony c)
        {
            float t = c.S.dayTime;
            float day = Mathf.Clamp01(Mathf.Sin((t - 0.25f) * Mathf.PI * 2f) * 1.4f + 0.15f);
            float gloom = 1f - 0.55f * stormBlend;

            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(22f, 55f, day), -40f + t * 90f, 0);
            sun.intensity = Mathf.Lerp(0.22f, 1.15f, day) * gloom;
            sun.color = Color.Lerp(new Color(0.55f, 0.65f, 1f), new Color(1f, 0.95f, 0.86f), day);

            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.08f, 0.1f, 0.2f), new Color(0.62f, 0.7f, 0.8f), day) * gloom;
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.07f, 0.08f, 0.14f), new Color(0.55f, 0.58f, 0.6f), day) * gloom;
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.04f, 0.04f, 0.07f), new Color(0.38f, 0.36f, 0.32f), day) * gloom;

            var fog = Color.Lerp(new Color(0.07f, 0.09f, 0.15f), new Color(0.7f, 0.76f, 0.82f), day);
            fog = Color.Lerp(fog, new Color(0.45f, 0.5f, 0.55f) * Mathf.Lerp(0.3f, 1f, day), stormBlend);
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = Mathf.Lerp(0.006f, 0.028f, stormBlend);
            if (sky != null && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", Mathf.Lerp(0.12f, 1.2f, day) * gloom);
            var cam = CameraRig.I != null ? CameraRig.I.Cam : null;
            if (cam != null) cam.backgroundColor = fog;
        }

        void UpdateBeacon(Colony c)
        {
            bool burn = c.BeaconBurning;
            float flick = Mathf.PerlinNoise(Time.time * 2.5f, 0.7f);
            if (lamp != null) lamp.intensity = Mathf.Lerp(lamp.intensity, burn ? 1.8f + flick : 0f, Time.deltaTime * 4f);
            if (lampMat != null && lampMat.HasProperty("_EmissionColor"))
                lampMat.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.45f) * (burn ? 2.5f + flick : 0.05f));
            if (beam != null)
            {
                float t = c.S.dayTime;
                bool dark = t < 0.27f || t > 0.73f || stormBlend > 0.3f;
                beam.gameObject.SetActive(burn && dark);
                beam.Rotate(0f, 35f * Time.deltaTime, 0f, Space.Self);
            }
        }

        void UpdateRain(Colony c)
        {
            if (rain == null) return;
            var target = CameraRig.I != null ? CameraRig.I.Target : Vector3.zero;
            rain.transform.position = target + Vector3.up * 24f;
            float night = c.S.dayTime < 0.25f || c.S.dayTime > 0.75f ? 0.15f : 0f;   // nachts Nieselregen
            float amount = Mathf.Max(night, stormBlend);
            var em = rain.emission;
            em.rateOverTime = 1800f * amount * GraphicsQuality.I.ParticleMul;
            var vol = rain.velocityOverLifetime;
            vol.x = new ParticleSystem.MinMaxCurve(Mathf.Lerp(1f, 12f, stormBlend));
        }

        void UpdateSelection()
        {
            int s = GameUI.I != null ? GameUI.I.Selected : -1;
            selRoot.gameObject.SetActive(s >= 0);
            if (s < 0) return;
            float half = s == 0 ? 9.7f : 4.15f;
            selRoot.position = plotRoots[s].position + Vector3.up * 0.06f;
            selRoot.rotation = plotRoots[s].rotation;
            for (int i = 0; i < 4; i++)
            {
                var bar = selRoot.GetChild(i);
                bool alongX = i < 2;
                float sign = i % 2 == 0 ? -1f : 1f;
                bar.localPosition = alongX ? new Vector3(0, 0, sign * half) : new Vector3(sign * half, 0, 0);
                bar.localScale = alongX ? new Vector3(half * 2f + 0.25f, 0.1f, 0.25f) : new Vector3(0.25f, 0.1f, half * 2f + 0.25f);
            }
            if (selMat.HasProperty("_EmissionColor"))
                selMat.SetColor("_EmissionColor", new Color(0.3f, 0.85f, 1f) * (1.2f + 0.8f * Mathf.Sin(Time.time * 4f)));
        }

        void SyncVillagers(Colony c)
        {
            int want = Mathf.Min(c.S.survivors, MaxVillagers);
            while (villagers.Count < want) villagers.Add(Villager.Create(villagerRoot));
            while (villagers.Count > want)
            {
                var v = villagers[villagers.Count - 1];
                villagers.RemoveAt(villagers.Count - 1);
                Destroy(v.gameObject);
            }
            for (int i = 0; i < villagers.Count; i++) villagers[i].SetSick(i < c.S.sick);
        }

        void ApplyQuality()
        {
            int t = (int)GraphicsQuality.I.Tier;
            if (sun != null) sun.shadows = t == 0 ? LightShadows.None : t == 1 ? LightShadows.Hard : LightShadows.Soft;
            if (rain != null) { var m = rain.main; m.maxParticles = Mathf.RoundToInt(5000 * GraphicsQuality.I.ParticleMul); }
        }
    }
}
