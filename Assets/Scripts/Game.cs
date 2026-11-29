using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Fort
{
    public enum GameState { Title, Play, Over }

    public class Cannon
    {
        public int level, tile, type;
        public Transform root, turret, barrelRoot, vis, badge; public TextMeshPro badgeText; public SpriteRenderer badgeDisc;
        public Transform[] barrels;
        public float cd, kick, pop, drop = 1f, retarget;
        public Enemy target;
    }

    public class Enemy
    {
        public int kind; // 0 buggy, 1 brute, 2 bike
        public Transform t, vis;
        public Transform[] wheels;
        public Vector3 pos, vel;
        public float hp, maxHp, speed, flash, wob, age;
        public int reward, damage, bombs, taps, tile = -1; public float hitFloatT; public float bombCd, scale = 1f, jumpT, kickT, punch, hitT, boardDps, phase, throwT;
        public bool boarded, kicked; public Vector3 jumpFrom, kickVel; public Transform legL, legR, armL, armR, head;
        public bool dead;
        public Material mat; public Color baseCol;
        public float radius;
    }

    public class Bomb
    {
        public int tile; public float t, dur; public Vector3 from; public Transform stick, ring, fill; public bool wasOccupied, botDecided;
    }

    public class Shot
    {
        public Transform t; public Enemy target; public Vector3 pos, lastTargetPos; public float dmg, life; public int level, type; public MeshRenderer mr;
    }

    public class Prop { public Transform t; public float speedMul = 1f; }

    /// Builds the whole game at start and runs it: a fortress on a rolling flatbed crosses the desert,
    /// you build and merge cannons on its deck while raiders try to ram it.
    public class Game : MonoBehaviour
    {
        [SerializeField] Material litTemplate;
        [SerializeField] Shader fxShader, skyShader;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Material fontOutline;
        [SerializeField] AudioClip music;

        public static Game I;
        public static float clock;
        public static float simSpeed = 1f;
        public const float Tile = 1.6f, DeckY = 1.32f, RoadLen = 140f, TownEvery = 220f;
        public const int Cols = 3, Rows = 4, MaxLevel = 7;
        public static readonly float[] Dmg = { 0, 1f, 2.4f, 5.76f, 13.8f, 33.2f, 79.6f, 191f };
        public static readonly string[] WName = { "CANNON", "GATLING", "CROSSBOW" };
        public static readonly string[] WVs = { "vs OGRES", "vs GOBLINS", "vs BATS" };
        public static readonly Color[] WCol = { Hex("#ff7a2a"), Hex("#3fa9ff"), Hex("#45d46a") };
        static readonly float[] WBase = { 3f, 0.45f, 1.6f };
        static readonly float[] WRate = { 0.85f, 0.17f, 0.6f };
        static readonly float[] WSpeed = { 26f, 48f, 52f };
        // damage multiplier [weapon, enemy kind]: goblin, ogre, bat, ogre chief
        static readonly float[,] Eff = { { 0.6f, 2.5f, 0f, 2.5f }, { 2.0f, 0.25f, 1.0f, 0.25f }, { 1.0f, 0.6f, 3.0f, 0.6f } };
        public static float WDmg(int type, int level) => WBase[type] * Mathf.Pow(2.4f, level - 1);
        public const int WavesPerTown = 3;
        public int wave; readonly List<int> waveQueue = new List<int>(); float waveSpawnT, breakT, minionT; bool inBreak; int waveTotal, minionK;
        float dropT; public float dropEvery = 4f; int crafted, cpWave;
        RectTransform[] cardRt = new RectTransform[3]; Image[] cardImg = new Image[3]; TextMeshProUGUI[] cardCost = new TextMeshProUGUI[3]; float[] cardPunch = new float[3];
        RectTransform dropFill; TextMeshProUGUI incomingText; GameObject incomingGo; int pressCard = -1;
        Material[] typeMats, shotMats; Material batMat, batEye, wingMat;
        public int CraftCost => 8 + crafted * 3;

        public GameState state;
        public float distance, speed = 7f, hull = 100f, hullMax = 100f, best;
        public int scrap, bought, kills, merges, town, maxLevel = 1;
        public bool bot; public float botDelay = 0.45f; float botPunchT;
        public string lastEvent = "";
        public int Cost => CraftCost;

        public Camera cam;
        Transform world, fortRoot, fortVis, deckRoot, flagT;
        Material[] levelMats; Material ironMat, darkMat, woodMat, woodLight, woodDark, tileMat, tileHi, tileOk, tileBad, rubberMat, sandMat, roadMat, dashMat, cactusMat, rockMat, mesaMat, mesaTop, adobeMat, adobeRoof, raiderMat, bruteMat, bikeMat, headMat, scarfMat, lampMat, spikeMat, flagMat, shotMat, ringMat, skyMat, puffMat, debrisMat, glowMat, shadowMat, hpBgMat, hpFgMat;
        Material chassisMat; Color chassisCol; Material goblinSkin, ogreSkin, chiefSkin, clothMat, eyeMat; int boardHintsLeft = 3; public int kicks; Material bombRingMat, bombFillMat, stickMat, bossMat;
        readonly List<Bomb> bombs = new List<Bomb>();
        public int dodges, bombHits; int bombHintsLeft = 3;
        public Enemy boss; float bossHpFor; public bool bossActive; float bossBombT, bossShotT;
        RectTransform bossFill; GameObject bossBar; Material badgeMat; Transform guideGlow; float guideT;
        bool hasCp, cpBoss; float cpDist, cpNext; string cpDeck; int cpScrap, cpBought, cpTown;
        RectTransform newRunBtn; Image hintBg;
        ParticleSystem puffPs, debrisPs, glowPs, dustPs;
        Sfx sfx;
        readonly Cannon[] grid = new Cannon[Cols * Rows];
        readonly Renderer[] tilePads = new Renderer[Cols * Rows];
        readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<Shot> shots = new List<Shot>();
        readonly Queue<Shot> shotPool = new Queue<Shot>();
        readonly List<Prop> props = new List<Prop>();
        readonly List<Transform> fortWheels = new List<Transform>();
        readonly List<(Transform t, float life, float age, float size)> rings = new List<(Transform, float, float, float)>();
        float spawnT, stateT, shake, hullFlash, overT, townBannerD;
        float nextTownAt = TownEvery;
        Vector3 camBase, camLook;

        // input / drag
        bool pointerWasDown; Vector2 pressPos, lastPointer; Vector3 dragRaw; int pressTile = -1; Cannon dragging; Vector3 dragPos; bool dragMoved; bool pressOnButton;
        // bot
        float botT; Cannon botDrag; int botFrom, botTo; float botDragT; Vector3 botStart;

        // UI
        Canvas canvas; RectTransform canvasRt; CanvasScaler uiScaler;
        GameObject hud, titleScreen, overScreen;
        TextMeshProUGUI distText, scrapText, townText, hintText, bannerText, bannerSub, buildText, titleTap, titleBest, overTitle, overDist, overBest, overTap, overStats;
        RectTransform townFill, hullFill, buildBtn, scrapPill; Image buildImg, hullImg;
        float townW = 380f, hullW = 640f, bannerT = -1f, scrapPunch, buildPunch, hullShown = 1f;
        readonly List<(TextMeshProUGUI t, Vector3 world, float age, float life)> floats = new List<(TextMeshProUGUI, Vector3, float, float)>();
        readonly Queue<TextMeshProUGUI> floatPool = new Queue<TextMeshProUGUI>();
        bool hintDone;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static Color HDR(string h, float k) { var c = Hex(h); return new Color(c.r * k, c.g * k, c.b * k, c.a); }

        public static readonly Color[] LevelCols =
        {
            Hex("#ffffff"), Hex("#c98a4b"), Hex("#4fb3ff"), Hex("#3fd17a"), Hex("#b06bff"), Hex("#ff5a6e"), Hex("#ffc93a"), Hex("#ff7ae0"),
        };

        Material Lit(string name, Color c, float smooth = 0.3f, float metal = 0f)
        {
            var m = new Material(litTemplate) { name = name };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            return m;
        }

        Material Fx(string name, Color c, float soft, bool additive, bool vc = true)
        {
            var m = new Material(fxShader) { name = name };
            m.SetColor("_Color", c); m.SetFloat("_Soft", soft); m.SetFloat("_UseVC", vc ? 1f : 0f);
            m.SetFloat("_Add", additive ? 1f : 0f);
            m.SetFloat("_Src", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            m.SetFloat("_Dst", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.renderQueue = 3000;
            return m;
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            UIKit.Font = font; UIKit.Outline = fontOutline;
            try { best = PlayerPrefs.GetFloat("fort_best", 0f); } catch { best = 0f; }

            levelMats = new Material[LevelCols.Length];
            for (int i = 0; i < LevelCols.Length; i++) levelMats[i] = Lit("Lv" + i, LevelCols[i], 0.55f, i == 6 ? 0.5f : 0.15f);
            ironMat = Lit("Iron", Hex("#4b5262"), 0.55f, 0.4f);
            darkMat = Lit("Dark", Hex("#2a2d36"), 0.5f, 0.3f);
            woodMat = Lit("Wood", Hex("#9a5f34"), 0.2f);
            woodLight = Lit("WoodLight", Hex("#d6a064"), 0.2f);
            woodDark = Lit("WoodDark", Hex("#6d3f22"), 0.2f);
            tileMat = Lit("Tile", Hex("#c48b55"), 0.2f);
            tileHi = Lit("TileHi", Hex("#ffe08a"), 0.3f);
            tileOk = Lit("TileOk", Hex("#7dff9a"), 0.3f);
            tileBad = Lit("TileBad", Hex("#ff9a7a"), 0.3f);
            rubberMat = Lit("Rubber", Hex("#24212a"), 0.15f);
            sandMat = Lit("Sand", Hex("#f0b877"), 0.05f);
            roadMat = Lit("Road", Hex("#c98f5c"), 0.05f);
            dashMat = Lit("Dash", Hex("#fbe3bd"), 0.05f);
            cactusMat = Lit("Cactus", Hex("#3fa35a"), 0.25f);
            rockMat = Lit("Rock", Hex("#c46f4a"), 0.1f);
            mesaMat = Lit("Mesa", Hex("#d77a52"), 0.05f);
            mesaTop = Lit("MesaTop", Hex("#e8a06a"), 0.05f);
            adobeMat = Lit("Adobe", Hex("#f2c99a"), 0.1f);
            adobeRoof = Lit("AdobeRoof", Hex("#a8573a"), 0.1f);
            raiderMat = Lit("Raider", Hex("#7b3fe0"), 0.45f, 0.1f);
            bruteMat = Lit("Brute", Hex("#3c3f4f"), 0.5f, 0.35f);
            bikeMat = Lit("Bike", Hex("#e0337b"), 0.5f, 0.1f);
            headMat = Lit("Head", Hex("#ffcf9e"), 0.3f);
            scarfMat = Lit("Scarf", Hex("#ff3b4e"), 0.3f);
            lampMat = Lit("Lamp", Hex("#fff3a0"), 0.9f); lampMat.EnableKeyword("_EMISSION"); lampMat.SetColor("_EmissionColor", HDR("#ffe680", 2.2f));
            spikeMat = Lit("Spike", Hex("#d9dce6"), 0.8f, 0.8f);
            flagMat = Lit("Flag", Hex("#ff4f5e"), 0.2f);
            chassisCol = Hex("#8a5530"); chassisMat = Lit("Chassis", chassisCol, 0.2f);
            shotMat = Fx("Shot", HDR("#ffd36b", 2.2f), 1f, true, false);
            ringMat = Fx("Ring", new Color(1f, 1f, 1f, 0.9f), 2f, true, false);
            puffMat = Fx("Puff", Color.white, 3f, false);
            debrisMat = Fx("Debris", Color.white, 1f, false);
            glowMat = Fx("Glow", HDR("#ffffff", 1.6f), 1f, true);
            shadowMat = Fx("Shadow", new Color(0.35f, 0.15f, 0.05f, 0.35f), 3f, false, false);
            hpBgMat = Fx("HpBg", new Color(0.1f, 0.05f, 0.1f, 0.75f), 0f, false, false);
            hpFgMat = Fx("HpFg", Hex("#ff4e5e"), 0f, false, false);
            skyMat = new Material(skyShader) { name = "Sky" };
            badgeMat = Fx("Badge", Color.white, 1f, false, false);
            typeMats = new Material[3]; shotMats = new Material[3];
            for (int i = 0; i < 3; i++) { typeMats[i] = Lit("Weapon" + i, WCol[i], 0.5f, 0.15f); shotMats[i] = Fx("Shot" + i, new Color(WCol[i].r * 2.2f, WCol[i].g * 2.2f, WCol[i].b * 2.2f, 1f), 1f, true, false); }
            shotMats[1] = Fx("Shot1", HDR("#fff2a0", 2.4f), 1f, true, false);
            batMat = Lit("Bat", Hex("#4a2a6a"), 0.4f); wingMat = Lit("Wing", Hex("#6a3a8a"), 0.3f);
            batEye = Lit("BatEye", Hex("#ff3030"), 0.8f); batEye.EnableKeyword("_EMISSION"); batEye.SetColor("_EmissionColor", HDR("#ff2020", 2.5f));
            bombRingMat = Fx("BombRing", Hex("#ff2a2a"), 2f, false, false);
            bombFillMat = Fx("BombFill", new Color(1f, 0.15f, 0.1f, 0.45f), 1f, false, false);
            stickMat = Lit("Dynamite", Hex("#e8282e"), 0.4f);
            bossMat = Lit("Boss", Hex("#2b2230"), 0.5f, 0.4f);
            goblinSkin = Lit("GoblinSkin", Hex("#6fcf4a"), 0.35f); ogreSkin = Lit("OgreSkin", Hex("#9a8ad6"), 0.3f); chiefSkin = Lit("ChiefSkin", Hex("#d0583f"), 0.3f);
            clothMat = Lit("Cloth", Hex("#7a4a2a"), 0.2f); eyeMat = Lit("Eye", Hex("#fffbe8"), 0.6f);

            SetupWorld();
            BuildFort();
            sfx = gameObject.AddComponent<Sfx>();
            sfx.Init(music);
            BuildUI();
            ResetRun();
            ShowTitle();
        }

        // ------------------------------------------------------------------ world

        void SetupWorld()
        {
            cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#ffd2a1");
            cam.fieldOfView = 58f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 260f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.renderShadows = true;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) { urp.shadowDistance = 45f; }
            camBase = new Vector3(0f, 13.2f, -12.2f); camLook = new Vector3(0f, 0f, 5.5f);

            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
            var lg = new GameObject("Sun");
            var sun = lg.AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = Hex("#fff0d6"); sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.6f; sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.3f;
            lg.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#bcd6ff");
            RenderSettings.ambientEquatorColor = Hex("#ffd9b8");
            RenderSettings.ambientGroundColor = Hex("#d99a6a");
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(Hex("#b8a8c8") * 0.6f);
            sh.AddDirectionalLight(Vector3.up, Hex("#bfd8ff"), 0.5f);
            sh.AddDirectionalLight(Vector3.back, Hex("#ffd2b0"), 0.4f);
            RenderSettings.ambientProbe = sh;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Hex("#ffd2a1");
            RenderSettings.fogStartDistance = 45f; RenderSettings.fogEndDistance = 150f;

            var vgo = new GameObject("PostFX");
            var vol = vgo.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 10;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = prof.Add<Bloom>(true);
            bloom.intensity.Override(0.6f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.6f);
            var vig = prof.Add<Vignette>(true);
            vig.intensity.Override(0.24f); vig.smoothness.Override(0.5f);
            var ton = prof.Add<Tonemapping>(true); ton.mode.Override(TonemappingMode.Neutral);
            var ca = prof.Add<ColorAdjustments>(true); ca.saturation.Override(22f); ca.postExposure.Override(0.0f); ca.contrast.Override(16f);
            vol.sharedProfile = prof;

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            world = new GameObject("World").transform;
            MeshKit.Obj("Sky", world, MeshKit.Quad, skyMat, new Vector3(0, 30f, 150f), new Vector3(420f, 150f, 1f));
            skyMat.SetColor("_Horizon", Hex("#ffd2a1")); skyMat.SetColor("_Top", Hex("#3d7fe0")); skyMat.SetColor("_Mid", Hex("#8cc0ff"));
            skyMat.SetColor("_Sun", Hex("#fff1c8")); skyMat.SetVector("_SunPos", new Vector4(0.62f, 0.3f, 0, 0));
            MeshKit.Obj("Sand", world, MeshKit.Cube, sandMat, new Vector3(0, -0.5f, 60f), new Vector3(400f, 1f, 400f), false).GetComponent<MeshRenderer>().receiveShadows = true;
            MeshKit.Obj("Road", world, MeshKit.Cube, roadMat, new Vector3(0, -0.49f, 60f), new Vector3(9f, 1f, 400f), false).GetComponent<MeshRenderer>().receiveShadows = true;

            var rng = new System.Random(7);
            float R() => (float)rng.NextDouble();
            // road dashes and wheel ruts
            for (int i = 0; i < 28; i++)
            {
                var d = MeshKit.Obj("Dash", world, MeshKit.Cube, dashMat, new Vector3(0, 0.02f, -20f + i * 5f), new Vector3(0.35f, 0.04f, 2.2f));
                props.Add(new Prop { t = d.transform });
            }
            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var e = MeshKit.Obj("Edge", world, MeshKit.Cube, rockMat, new Vector3(side * (4.9f + R() * 0.4f), 0.05f, -20f + i * 7.7f), new Vector3(0.4f + R() * 0.4f, 0.12f + R() * 0.12f, 0.5f + R() * 0.5f));
                e.transform.rotation = Quaternion.Euler(0, R() * 60f, 0);
                props.Add(new Prop { t = e.transform });
            }
            // cacti and rocks
            for (int i = 0; i < 46; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (6.5f + R() * 16f);
                float z = -20f + R() * RoadLen;
                var root = new GameObject("Deco").transform; root.SetParent(world, false); root.position = new Vector3(x, 0, z);
                if (R() < 0.55f) BuildCactus(root, 0.8f + R() * 0.7f, rng);
                else
                {
                    var r = MeshKit.Obj("Rock", root, MeshKit.Block, rockMat, new Vector3(0, 0.3f, 0), new Vector3(1.2f + R() * 1.6f, 0.7f + R() * 1.0f, 1.1f + R() * 1.4f), true);
                    r.transform.rotation = Quaternion.Euler(0, R() * 90f, R() * 10f);
                }
                props.Add(new Prop { t = root });
            }
            // far mesas
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var root = new GameObject("Mesa").transform; root.SetParent(world, false);
                root.position = new Vector3(side * (34f + R() * 30f), 0, -10f + i * 11f + R() * 6f);
                float w = 10f + R() * 14f, h = 7f + R() * 10f, dpt = 8f + R() * 10f;
                MeshKit.Obj("Body", root, MeshKit.Block, mesaMat, new Vector3(0, h * 0.5f, 0), new Vector3(w, h, dpt), false);
                MeshKit.Obj("Top", root, MeshKit.Block, mesaTop, new Vector3(0, h + 0.3f, 0), new Vector3(w * 1.04f, 0.9f, dpt * 1.04f), false);
                MeshKit.Obj("Band", root, MeshKit.Block, rockMat, new Vector3(0, h * 0.35f, 0), new Vector3(w * 1.02f, h * 0.12f, dpt * 1.02f), false);
                props.Add(new Prop { t = root, speedMul = 0.6f });
            }

            puffPs = MakePs("Puff", puffMat, -0.05f, 900, true);
            debrisPs = MakePs("Debris", debrisMat, 1.4f, 900, false);
            glowPs = MakePs("Glow", glowMat, 0.3f, 700, false);
            dustPs = MakePs("Dust", puffMat, -0.02f, 400, true);
            guideGlow = MeshKit.Obj("Guide", world, MeshKit.Quad, Fx("GuideMat", HDR("#5dff7a", 1.25f), 1f, true, false), Vector3.zero, Vector3.one).transform;
            guideGlow.gameObject.SetActive(false);
        }

        void BuildCactus(Transform root, float s, System.Random rng)
        {
            float h = 2.2f * s;
            MeshKit.Obj("Trunk", root, MeshKit.Cylinder, cactusMat, new Vector3(0, h * 0.5f, 0), new Vector3(0.55f * s, h * 0.5f, 0.55f * s), true);
            MeshKit.Obj("Cap", root, MeshKit.Sphere, cactusMat, new Vector3(0, h, 0), new Vector3(0.55f * s, 0.55f * s, 0.55f * s), true);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                float ay = h * (0.4f + (float)rng.NextDouble() * 0.25f);
                MeshKit.Obj("ArmH", root, MeshKit.Cylinder, cactusMat, new Vector3(side * 0.45f * s, ay, 0), new Vector3(0.36f * s, 0.25f * s, 0.36f * s), true).transform.localRotation = Quaternion.Euler(0, 0, 90);
                MeshKit.Obj("ArmV", root, MeshKit.Cylinder, cactusMat, new Vector3(side * 0.7f * s, ay + 0.4f * s, 0), new Vector3(0.36f * s, 0.42f * s, 0.36f * s), true);
                MeshKit.Obj("ArmCap", root, MeshKit.Sphere, cactusMat, new Vector3(side * 0.7f * s, ay + 0.82f * s, 0), new Vector3(0.36f * s, 0.36f * s, 0.36f * s), true);
            }
        }

        ParticleSystem MakePs(string name, Material mat, float gravity, int max, bool grow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.6f; main.startSpeed = 0f; main.startSize = 0.3f; main.gravityModifier = gravity; main.maxParticles = max;
            var em = ps.emission; em.enabled = false;
            var shp = ps.shape; shp.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(grow ? 0.7f : 1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, grow ? AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.7f) : AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            if (!grow) { var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.dampen = 0.04f; lv.limit = 40f; }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.sortingFudge = grow ? 0 : -10;
            ps.Play();
            return ps;
        }

        void Emit(ParticleSystem ps, Vector3 p, Vector3 v, Color c, float size, float life)
        {
            var e = new ParticleSystem.EmitParams { position = p, velocity = v, startColor = c, startSize = size, startLifetime = life, applyShapeToPosition = false };
            ps.Emit(e, 1);
        }

        // ------------------------------------------------------------------ fort

        public static Vector3 TilePos(int i) { int c = i % Cols, r = i / Cols; return new Vector3((c - 1) * Tile, DeckY, (r - 1.5f) * Tile); }

        void BuildFort()
        {
            fortRoot = new GameObject("Fort").transform; fortRoot.SetParent(world, false);
            fortVis = new GameObject("Vis").transform; fortVis.SetParent(fortRoot, false);
            MeshKit.Obj("Shadow", fortRoot, MeshKit.Quad, shadowMat, new Vector3(0, 0.03f, 0.2f), new Vector3(7.5f, 10.5f, 1f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            MeshKit.Obj("Chassis", fortVis, MeshKit.Block, chassisMat, new Vector3(0, 0.95f, 0.1f), new Vector3(5.6f, 0.75f, 7.6f), true);
            MeshKit.Obj("Beam", fortVis, MeshKit.Block, darkMat, new Vector3(0, 0.55f, 0.1f), new Vector3(4.6f, 0.4f, 7.2f), true);
            // deck boards
            for (int i = 0; i < 9; i++)
                MeshKit.Obj("Board", fortVis, MeshKit.Block, i % 2 == 0 ? woodLight : woodMat, new Vector3(-2.4f + i * 0.6f, 1.22f, 0.1f), new Vector3(0.58f, 0.12f, 7.3f), true);
            // walls with crenellations
            for (int side = -1; side <= 1; side += 2)
            {
                MeshKit.Obj("WallS", fortVis, MeshKit.Block, woodDark, new Vector3(side * 2.75f, 1.55f, 0.1f), new Vector3(0.3f, 0.55f, 7.6f), true);
                for (int k = 0; k < 6; k++) MeshKit.Obj("Cren", fortVis, MeshKit.Block, woodDark, new Vector3(side * 2.75f, 1.98f, -3.3f + k * 1.36f), new Vector3(0.34f, 0.35f, 0.6f), true);
            }
            MeshKit.Obj("WallB", fortVis, MeshKit.Block, woodDark, new Vector3(0, 1.55f, -3.65f), new Vector3(5.8f, 0.55f, 0.3f), true);
            for (int k = 0; k < 5; k++) MeshKit.Obj("CrenB", fortVis, MeshKit.Block, woodDark, new Vector3(-2.3f + k * 1.15f, 1.98f, -3.65f), new Vector3(0.55f, 0.35f, 0.34f), true);
            // front plow with spikes
            var plow = MeshKit.Obj("Plow", fortVis, MeshKit.Block, ironMat, new Vector3(0, 0.85f, 4.15f), new Vector3(5.4f, 1.1f, 0.6f), true);
            plow.transform.localRotation = Quaternion.Euler(-25f, 0, 0);
            for (int k = 0; k < 5; k++)
            {
                var sp = MeshKit.Obj("Spike", fortVis, MeshKit.Cylinder, spikeMat, new Vector3(-2.2f + k * 1.1f, 0.9f, 4.75f), new Vector3(0.18f, 0.55f, 0.18f), true);
                sp.transform.localRotation = Quaternion.Euler(80f, 0, 0);
                MeshKit.Obj("Tip", fortVis, MeshKit.Sphere, spikeMat, new Vector3(-2.2f + k * 1.1f, 0.98f, 5.28f), new Vector3(0.14f, 0.14f, 0.24f), true);
            }
            // wheels
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 3; k++)
                {
                    var w = new GameObject("Wheel").transform; w.SetParent(fortVis, false);
                    w.localPosition = new Vector3(side * 3.0f, 0.78f, -2.6f + k * 2.6f);
                    var tire = MeshKit.Obj("Tire", w, MeshKit.Cylinder, rubberMat, Vector3.zero, new Vector3(1.56f, 0.22f, 1.56f), true);
                    tire.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    var hub = MeshKit.Obj("Hub", w, MeshKit.Cylinder, woodLight, new Vector3(side * 0.06f, 0, 0), new Vector3(0.9f, 0.2f, 0.9f), true);
                    hub.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    for (int s = 0; s < 3; s++)
                    {
                        var spoke = MeshKit.Obj("Spoke", w, MeshKit.Cube, woodDark, new Vector3(side * 0.18f, 0, 0), new Vector3(0.08f, 1.3f, 0.14f), false);
                        spoke.transform.localRotation = Quaternion.Euler(s * 60f, 0, 0);
                    }
                    fortWheels.Add(w);
                }
            // flag
            MeshKit.Obj("Pole", fortVis, MeshKit.Cylinder, woodDark, new Vector3(-2.75f, 2.9f, -3.65f), new Vector3(0.1f, 1.4f, 0.1f), true);
            flagT = MeshKit.Obj("Flag", fortVis, MeshKit.Cube, flagMat, new Vector3(-2.75f + 0.55f, 3.9f, -3.65f), new Vector3(1.1f, 0.65f, 0.04f), true).transform;
            // tile pads
            deckRoot = new GameObject("Deck").transform; deckRoot.SetParent(fortRoot, false);
            for (int i = 0; i < grid.Length; i++)
            {
                var pad = MeshKit.Obj("Pad" + i, deckRoot, MeshKit.Block, tileMat, TilePos(i) - new Vector3(0, 0.02f, 0), new Vector3(Tile * 0.86f, 0.1f, Tile * 0.86f), false);
                pad.GetComponent<MeshRenderer>().receiveShadows = true;
                tilePads[i] = pad.GetComponent<MeshRenderer>();
            }
        }

        static float CannonScale(int l) => 1.0f + l * 0.07f;

        Cannon MakeCannon(int type, int level, int tile)
        {
            var c = new Cannon { type = type, level = level, tile = tile };
            c.root = new GameObject(WName[type]).transform; c.root.SetParent(deckRoot, false);
            c.root.localPosition = TilePos(tile);
            BuildCannonVis(c);
            return c;
        }

        void BuildCannonVis(Cannon c)
        {
            if (c.vis) Destroy(c.vis.gameObject);
            int l = c.level, ty = c.type;
            float s = CannonScale(l);
            c.vis = new GameObject("Vis").transform; c.vis.SetParent(c.root, false);
            c.vis.localScale = Vector3.one * s;
            MeshKit.Obj("Base", c.vis, MeshKit.Cylinder, darkMat, new Vector3(0, 0.12f, 0), new Vector3(1.05f, 0.12f, 1.05f), true);
            c.turret = new GameObject("Turret").transform; c.turret.SetParent(c.vis, false); c.turret.localPosition = new Vector3(0, 0.25f, 0);
            var mat = typeMats[ty];
            c.barrelRoot = new GameObject("Barrels").transform; c.barrelRoot.SetParent(c.turret, false); c.barrelRoot.localPosition = new Vector3(0, 0.35f, 0.25f);
            if (ty == 0)
            {
                MeshKit.Obj("Body", c.turret, MeshKit.Block, mat, new Vector3(0, 0.3f, -0.05f), new Vector3(0.85f, 0.55f, 0.9f), true);
                MeshKit.Obj("Dome", c.turret, MeshKit.Sphere, mat, new Vector3(0, 0.55f, -0.12f), new Vector3(0.62f, 0.42f, 0.62f), true);
                int n = l <= 2 ? 1 : l <= 4 ? 2 : 3;
                c.barrels = new Transform[n];
                for (int k = 0; k < n; k++)
                {
                    float x = n == 1 ? 0 : (k - (n - 1) * 0.5f) * 0.3f;
                    var b = new GameObject("Barrel").transform; b.SetParent(c.barrelRoot, false); b.localPosition = new Vector3(x, n == 3 && k == 1 ? 0.12f : 0f, 0);
                    float len = 0.55f + l * 0.05f, rad = 0.24f + l * 0.015f;
                    MeshKit.Obj("Tube", b, MeshKit.Cylinder, darkMat, new Vector3(0, 0, len * 0.5f), new Vector3(rad, len * 0.5f, rad), true).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    MeshKit.Obj("Muzzle", b, MeshKit.Cylinder, ironMat, new Vector3(0, 0, len), new Vector3(rad * 1.35f, 0.07f, rad * 1.35f), true).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    c.barrels[k] = b;
                }
            }
            else if (ty == 1)
            {
                MeshKit.Obj("Body", c.turret, MeshKit.Block, mat, new Vector3(0, 0.28f, -0.1f), new Vector3(0.75f, 0.45f, 0.75f), true);
                MeshKit.Obj("Drum", c.turret, MeshKit.Cylinder, ironMat, new Vector3(0, 0.35f, 0.15f), new Vector3(0.42f, 0.12f, 0.42f), true).transform.localRotation = Quaternion.Euler(90, 0, 0);
                int n = l <= 2 ? 4 : l <= 4 ? 6 : 8;
                c.barrels = new Transform[1];
                var spin = new GameObject("Spin").transform; spin.SetParent(c.barrelRoot, false);
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2f / n;
                    var p = new Vector3(Mathf.Cos(a) * 0.14f, Mathf.Sin(a) * 0.14f, 0);
                    MeshKit.Obj("Tube", spin, MeshKit.Cylinder, darkMat, p + new Vector3(0, 0, 0.42f + l * 0.03f), new Vector3(0.07f, 0.42f + l * 0.03f, 0.07f), true).transform.localRotation = Quaternion.Euler(90, 0, 0);
                }
                c.barrels[0] = spin;
            }
            else
            {
                MeshKit.Obj("Body", c.turret, MeshKit.Block, mat, new Vector3(0, 0.25f, -0.15f), new Vector3(0.6f, 0.4f, 0.8f), true);
                int n = l <= 2 ? 1 : l <= 4 ? 2 : 3;
                c.barrels = new Transform[n];
                for (int k = 0; k < n; k++)
                {
                    var b = new GameObject("Bow").transform; b.SetParent(c.barrelRoot, false); b.localPosition = new Vector3(0, k * 0.2f, 0);
                    MeshKit.Obj("Rail", b, MeshKit.Block, woodDark, new Vector3(0, 0, 0.25f), new Vector3(0.12f, 0.1f, 0.9f), true);
                    var arm = MeshKit.Obj("Arm", b, MeshKit.Block, mat, new Vector3(0, 0.02f, 0.55f), new Vector3(1.2f + l * 0.06f, 0.08f, 0.12f), true);
                    MeshKit.Obj("Bolt", b, MeshKit.Cylinder, spikeMat, new Vector3(0, 0.08f, 0.4f), new Vector3(0.05f, 0.35f, 0.05f), false).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    c.barrels[k] = b;
                }
            }
            if (l >= 3) MeshKit.Obj("Band", c.turret, MeshKit.Block, ironMat, new Vector3(0, 0.3f, -0.05f), new Vector3(0.9f, 0.12f, 0.95f), true);
            if (l >= 5) for (int k = -1; k <= 1; k += 2) MeshKit.Obj("Fin", c.turret, MeshKit.Block, levelMats[6], new Vector3(k * 0.48f, 0.42f, -0.25f), new Vector3(0.12f, 0.45f, 0.5f), true);
            if (c.badge) Destroy(c.badge.gameObject);
            c.badge = new GameObject("Badge").transform; c.badge.SetParent(c.root, false); c.badge.localPosition = new Vector3(0, 1.3f + l * 0.07f, -0.45f);
            var disc = MeshKit.Obj("Disc", c.badge, MeshKit.Quad, badgeMat, Vector3.zero, Vector3.one * 0.8f);
            var mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", Color.Lerp(WCol[ty], Color.black, 0.2f)); disc.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            var ring = MeshKit.Obj("Edge", c.badge, MeshKit.Quad, badgeMat, new Vector3(0, 0, 0.01f), Vector3.one * 0.95f);
            var mpb2 = new MaterialPropertyBlock(); mpb2.SetColor("_Color", new Color(0.18f, 0.08f, 0.04f, 0.95f)); ring.GetComponent<MeshRenderer>().SetPropertyBlock(mpb2);
            var tgo = new GameObject("Num"); tgo.transform.SetParent(c.badge, false); tgo.transform.localPosition = new Vector3(0, 0.02f, -0.02f);
            var tm = tgo.AddComponent<TextMeshPro>();
            tm.font = font; if (fontOutline) tm.fontSharedMaterial = fontOutline;
            tm.text = l.ToString(); tm.fontSize = 6f; tm.alignment = TextAlignmentOptions.Center; tm.color = Color.white;
            tm.textWrappingMode = TextWrappingModes.NoWrap; tm.rectTransform.sizeDelta = new Vector2(1.6f, 1.2f);
            c.badgeText = tm;
        }

        // ------------------------------------------------------------------ run

        void ResetRun()
        {
            foreach (var e in enemies) if (e.t) Destroy(e.t.gameObject);
            enemies.Clear();
            foreach (var s in shots) { s.t.gameObject.SetActive(false); shotPool.Enqueue(s); }
            shots.Clear();
            for (int i = 0; i < grid.Length; i++) { if (grid[i] != null) Destroy(grid[i].root.gameObject); grid[i] = null; }
            distance = 0f; hull = hullMax; scrap = 16; bought = 0; crafted = 0; kills = 0; merges = 0; town = 0; maxLevel = 1;
            nextTownAt = TownEvery; spawnT = 0.8f; hullShown = 1f;
            dragging = null; botDrag = null; hasCp = false; ClearBombs(); bossActive = false; boss = null; bossHpFor = 0f; bombHintsLeft = 3; boardHintsLeft = 3; kicks = 0; dodges = 0; bombHits = 0;
            wave = 0; waveQueue.Clear(); inBreak = true; breakT = 2.2f; dropT = 2.5f;
            grid[10] = MakeCannon(1, 1, 10);
            grid[9] = MakeCannon(0, 1, 9);
            UpdateHud(true);
        }

        public void StartGame()
        {
            state = GameState.Play; stateT = 0f;
            titleScreen.SetActive(false); overScreen.SetActive(false); hud.SetActive(true);
            sfx.StartJingle(); sfx.Music(true);
            Banner("ROLL OUT!", "Free weapon crates drop on your deck", 1.8f);
        }

        void ShowTitle()
        {
            state = GameState.Title; stateT = 0f;
            titleScreen.SetActive(true); overScreen.SetActive(false); hud.SetActive(false);
            titleBest.text = best > 0 ? "BEST  " + Mathf.FloorToInt(best) + " m" : "";
        }

        void GameOver()
        {
            state = GameState.Over; stateT = 0f; overT = 0f;
            ClearBombs();
            bool rec = distance > best;
            if (rec) { best = distance; try { PlayerPrefs.SetFloat("fort_best", best); PlayerPrefs.Save(); } catch { } }
            sfx.Fail(); sfx.Boom(true);
            for (int k = 0; k < 40; k++) Emit(puffPs, fortRoot.position + new Vector3(Random.Range(-2.5f, 2.5f), 1.5f, Random.Range(-3f, 3f)), Random.insideUnitSphere * 3f + Vector3.up * 3f, Color.Lerp(Hex("#5a4a44"), Hex("#ffb070"), Random.value), Random.Range(1f, 2.4f), Random.Range(0.8f, 1.6f));
            for (int k = 0; k < 50; k++) Emit(debrisPs, fortRoot.position + new Vector3(Random.Range(-2.5f, 2.5f), 1.5f, Random.Range(-3f, 3f)), Random.insideUnitSphere * 9f + Vector3.up * 8f, Color.Lerp(Hex("#6d3f22"), Hex("#d6a064"), Random.value), Random.Range(0.2f, 0.5f), Random.Range(0.8f, 1.5f));
            shake = 1.2f;
            overScreen.SetActive(true); hud.SetActive(true);
            overDist.text = Mathf.FloorToInt(distance) + " m";
            overBest.text = rec ? "NEW BEST!" : "BEST  " + Mathf.FloorToInt(best) + " m";
            overStats.text = "TOWNS " + town + "   RAIDERS " + kills + "   TOP CANNON LV" + maxLevel;
            overTap.text = !hasCp ? "TAP TO ROLL AGAIN" : cpBoss ? "TAP TO RETRY THE OGRE CHIEF" : "TAP TO GO ON FROM TOWN " + cpTown;
            newRunBtn.gameObject.SetActive(hasCp);
            lastEvent = "over d=" + distance.ToString("0");
            sfx.Music(false);
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            float dt = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            dt = Mathf.Min(dt, 1f / 20f) * simSpeed;
            clock += dt; stateT += dt;

            bool down = PointerDown(out var pos);
            if (down) lastPointer = pos; else pos = lastPointer;
            bool pressed = down && !pointerWasDown, released = !down && pointerWasDown;
            pointerWasDown = down;
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame && state != GameState.Title) { ResetRun(); StartGame(); }

            float roll = state == GameState.Over ? Mathf.Max(0f, speed * (1f - stateT * 0.8f)) : speed;
            if (state == GameState.Title) roll = speed * 0.9f;
            ScrollWorld(roll * dt, dt);

            switch (state)
            {
                case GameState.Title:
                    if (pressed || (kb != null && kb.spaceKey.wasPressedThisFrame)) { pointerWasDown = true; StartGame(); }
                    break;
                case GameState.Play:
                    distance += speed * dt;
                    HandleInput(down, pressed, released, pos);
                    if (kb != null && kb.bKey.wasPressedThisFrame) BuyAny();
                    if (bot) BotUpdate(dt);
                    UpdateBotDrag(dt);
                    SpawnUpdate(dt);
                    DropUpdate(dt);
                    UpdateBoss(dt);
                    UpdateBombs(dt);
                    if (hull <= 0f) GameOver();
                    break;
                case GameState.Over:
                    overT += dt;
                    if (overT > 1.0f && (pressed || (bot && overT > 3f) || (kb != null && kb.spaceKey.wasPressedThisFrame)))
                    {
                        pointerWasDown = true;
                        bool fresh = !hasCp || (pressed && newRunBtn.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(newRunBtn, pos, null));
                        if (fresh) { ResetRun(); StartGame(); }
                        else ContinueFromCheckpoint();
                    }
                    break;
            }

            UpdateCannons(dt);
            UpdateShots(dt);
            UpdateEnemies(dt);
            UpdateFortVis(dt);
            UpdateGuide(dt);
            UpdateRings(dt);
            UpdateCamera(dt);
            UpdateHud(false);
            UpdateUI(dt);
        }

        static bool PointerDown(out Vector2 p)
        {
            bool down = false; p = default;
            var ts = Touchscreen.current;
            if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasPressedThisFrame)) { p = ts.primaryTouch.position.ReadValue(); down = true; }
            var m = Mouse.current;
            if (!down && m != null && (m.leftButton.isPressed || m.leftButton.wasPressedThisFrame)) { p = m.position.ReadValue(); down = true; }
            var pt = Pointer.current;
            if (!down && pt != null && (pt.press.isPressed || pt.press.wasPressedThisFrame)) { p = pt.position.ReadValue(); down = true; }
            return down;
        }

        bool DeckPoint(Vector2 screen, out Vector3 local)
        {
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, new Vector3(0, DeckY + 0.3f, 0));
            local = default;
            if (!plane.Raycast(ray, out float d)) return false;
            local = fortRoot.InverseTransformPoint(ray.GetPoint(d));
            return true;
        }

        int TileAt(Vector3 local, float slack = 0.5f)
        {
            int c = Mathf.RoundToInt(local.x / Tile + 1f), r = Mathf.RoundToInt(local.z / Tile + 1.5f);
            if (c < 0 || c >= Cols || r < 0 || r >= Rows) return -1;
            var tp = TilePos(r * Cols + c);
            if (Mathf.Abs(local.x - tp.x) > Tile * slack + 0.2f || Mathf.Abs(local.z - tp.z) > Tile * slack + 0.2f) return -1;
            return r * Cols + c;
        }

        bool OverButton(Vector2 screen) => CardAt(screen) >= 0;
        int CardAt(Vector2 screen)
        {
            for (int i = 0; i < 3; i++) if (cardRt[i] != null && RectTransformUtility.RectangleContainsScreenPoint(cardRt[i], screen, null)) return i;
            return -1;
        }

        void HandleInput(bool down, bool pressed, bool released, Vector2 pos)
        {
            if (bot) return;
            if (pressed)
            {
                pressPos = pos; dragMoved = false; pressTile = -1; pressOnButton = false; pressCard = CardAt(pos);
                if (pressCard >= 0) { pressOnButton = true; cardPunch[pressCard] = 1f; }
                else if (DeckPoint(pos, out var lp))
                {
                    pressTile = TileAt(lp, 0.62f);
                    if (pressTile >= 0 && grid[pressTile] != null && botDrag?.tile != pressTile && grid[pressTile].drop >= 1f) { dragging = grid[pressTile]; dragPos = lp; sfx.Lift(); }
                }
            }
            if (down && dragging != null)
            {
                if ((pos - pressPos).magnitude > Screen.height * 0.012f) dragMoved = true;
                if (DeckPoint(pos, out var lp)) { dragRaw = lp; dragPos = new Vector3(Mathf.Clamp(lp.x, -3.4f, 3.4f), DeckY, Mathf.Clamp(lp.z, -4.2f, 4.4f)); }
            }
            if (released)
            {
                if (pressOnButton) { if (CardAt(pos) == pressCard) Craft(pressCard); pressOnButton = false; pressCard = -1; }
                else if (dragging != null)
                {
                    int to = TileAt(dragPos, 0.62f);
                    if (dragMoved && (Mathf.Abs(dragRaw.x) > 3.0f || dragRaw.z < -3.9f || dragRaw.z > 4.3f)) Recycle(dragging);
                    else if (dragMoved && to >= 0 && to != dragging.tile) DropOn(dragging, to);
                    else SnapBack(dragging);
                    dragging = null;
                }
                pressTile = -1;
            }
        }

        public void Recycle(Cannon c)
        {
            if (c == null || grid[c.tile] != c) return;
            int value = 3 + 4 * (c.level - 1) * c.level / 2 + c.level * 2;
            grid[c.tile] = null;
            var wp = c.root.position;
            Destroy(c.root.gameObject);
            scrap += value; scrapPunch = 1f;
            for (int k = 0; k < 14; k++) Emit(glowPs, wp + Vector3.up * 0.6f, Random.insideUnitSphere * 4f + Vector3.up * 2f, HDR("#ffd84a", 2f), 0.15f, 0.5f);
            Float(wp + Vector3.up * 1.8f, "RECYCLED  +" + value, Hex("#ffe27a"), 54f, 0.9f);
            sfx.Scrap(value);
            lastEvent = "recycle " + WName[c.type] + c.level;
        }

        void SnapBack(Cannon c) { c.root.localPosition = TilePos(c.tile); c.pop = 0.5f; }

        void DropOn(Cannon c, int to)
        {
            var other = grid[to];
            if (other == null)
            {
                grid[c.tile] = null; c.tile = to; grid[to] = c; c.root.localPosition = TilePos(to); c.pop = 0.6f; sfx.Buy();
            }
            else if (other.level == c.level && other.type == c.type && c.level < MaxLevel)
            {
                grid[c.tile] = null; Destroy(c.root.gameObject);
                other.level++; merges++;
                BuildCannonVis(other); other.pop = 1.4f;
                maxLevel = Mathf.Max(maxLevel, other.level);
                var wp = other.root.position + Vector3.up * 0.6f;
                var col = WCol[other.type];
                Ring(wp, 3.2f, 0.45f, new Color(col.r * 2f, col.g * 2f, col.b * 2f, 1f));
                for (int k = 0; k < 26; k++) Emit(glowPs, wp, Random.insideUnitSphere * 5f + Vector3.up * 3f, Color.Lerp(col * 2f, Color.white * 2f, Random.value * 0.5f), Random.Range(0.1f, 0.22f), Random.Range(0.4f, 0.8f));
                Float(wp + Vector3.up * 1.2f, WName[other.type] + " " + other.level + "!", col, 76f, 1.2f);
                Float(wp + Vector3.up * 0.2f, "POWER x2.4", Color.white, 50f, 1.2f);
                sfx.Merge(other.level); shake = Mathf.Max(shake, 0.25f);
                lastEvent = "merge to " + other.level;
            }
            else if (other.level == c.level && other.type != c.type)
            {
                Float(other.root.position + Vector3.up * 2f, "ONLY THE SAME WEAPON MERGES", Color.white, 46f, 1.0f);
                int from = c.tile;
                grid[from] = other; other.tile = from; other.root.localPosition = TilePos(from); other.pop = 0.5f;
                grid[to] = c; c.tile = to; c.root.localPosition = TilePos(to); c.pop = 0.5f; sfx.Buy();
            }
            else
            {
                int from = c.tile;
                grid[from] = other; other.tile = from; other.root.localPosition = TilePos(from); other.pop = 0.5f;
                grid[to] = c; c.tile = to; c.root.localPosition = TilePos(to); c.pop = 0.5f; sfx.Buy();
            }
        }

        int FreeTile()
        {
            // prefer the front rows, centre first
            int[] order = { 10, 9, 11, 7, 6, 8, 4, 3, 5, 1, 0, 2 };
            foreach (var i in order) if (grid[i] == null) return i;
            return -1;
        }

        public void BuyAny() => Craft(Random.Range(0, 3));

        public bool Craft(int type)
        {
            int tile = FreeTile();
            if (tile < 0) { sfx.Denied(); cardPunch[type] = 1f; Float(fortRoot.position + Vector3.up * 3f, "DECK FULL: MERGE!", Color.white, 56f, 1f); return false; }
            if (scrap < CraftCost) { sfx.Denied(); cardPunch[type] = 1f; Float(fortRoot.position + Vector3.up * 3f, "NEED " + CraftCost + " SCRAP", Hex("#ff8a7a"), 54f, 0.8f); return false; }
            scrap -= CraftCost; crafted++; bought = crafted;
            var c = MakeCannon(type, 1, tile); grid[tile] = c; c.drop = 0f; c.pop = 0.8f;
            scrapPunch = 0.6f;
            lastEvent = "craft " + WName[type];
            return true;
        }

        void DropUpdate(float dt)
        {
            dropT -= dt;
            if (dropFill) dropFill.sizeDelta = new Vector2(1000f * Mathf.Clamp01(1f - dropT / dropEvery), 14);
            if (dropT > 0f) return;
            var free = new List<int>();
            for (int i = 0; i < grid.Length; i++) if (grid[i] == null) free.Add(i);
            if (free.Count == 0) { dropT = 0.4f; return; }
            int tile = free[Random.Range(0, free.Count)];
            int type = Random.Range(0, 3);
            var c = MakeCannon(type, 1, tile); grid[tile] = c; c.drop = 0f; c.pop = 0.8f;
            Float(fortRoot.TransformPoint(TilePos(tile)) + Vector3.up * 2.4f, "FREE " + WName[type], WCol[type], 46f, 0.9f);
            dropT = dropEvery;
            lastEvent = "drop " + WName[type];
        }

        public void ContinueFromCheckpoint()
        {
            foreach (var e in enemies) if (e.t) Destroy(e.t.gameObject);
            enemies.Clear();
            foreach (var s in shots) { s.t.gameObject.SetActive(false); shotPool.Enqueue(s); }
            shots.Clear();
            ClearBombs(); bossActive = false; boss = null;
            SetDeck(cpDeck);
            distance = cpDist; nextTownAt = cpNext; town = cpTown; scrap = cpScrap; bought = cpBought; crafted = cpBought;
            hull = hullMax; hullShown = 1f; dropT = 2f;
            waveQueue.Clear();
            if (cpBoss) { wave = WavesPerTown; inBreak = true; breakT = 2.0f; }
            else { wave = 0; inBreak = true; breakT = 2.2f; }
            StartGame();
            if (cpBoss) Banner("OGRE CHIEF AGAIN!", "Bring cannons: they crush armor", 1.8f); else Banner("BACK AT TOWN " + cpTown, "Your weapons are waiting", 1.8f);
            lastEvent = "continue " + cpTown;
        }

        string DeckString()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < grid.Length; i++) sb.Append(grid[i] == null ? '.' : (char)('a' + grid[i].type * 7 + grid[i].level - 1));
            return sb.ToString();
        }

        Cannon guideA, guideB;
        void UpdateGuide(float dt)
        {
            guideA = guideB = null;
            if (state == GameState.Play && dragging == null && botDrag == null && merges < 3)
            {
                for (int a = 0; a < grid.Length && guideA == null; a++)
                {
                    if (grid[a] == null || grid[a].drop < 1f) continue;
                    for (int b = a + 1; b < grid.Length; b++)
                        if (grid[b] != null && grid[b].drop >= 1f && grid[b].level == grid[a].level && grid[b].type == grid[a].type && grid[a].level < MaxLevel) { guideA = grid[a]; guideB = grid[b]; break; }
                }
            }
            if (guideA == null) { guideGlow.gameObject.SetActive(false); return; }
            guideGlow.gameObject.SetActive(true);
            guideT += dt;
            float k = Mathf.Repeat(guideT, 1.3f) / 1.0f;
            var from = guideA.root.position + Vector3.up * 1.0f; var to = guideB.root.position + Vector3.up * 1.0f;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
            guideGlow.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 1.2f;
            guideGlow.rotation = cam.transform.rotation;
            guideGlow.localScale = Vector3.one * (k > 1f ? 0f : 0.55f + Mathf.Sin(clock * 12f) * 0.08f);
            if (Random.value < dt * 30f && k <= 1f) Emit(glowPs, guideGlow.position, Vector3.zero, HDR("#5dff7a", 1.2f), 0.22f, 0.35f);
        }

        // ------------------------------------------------------------------ bot

        void BotUpdate(float dt)
        {
            if (botDrag != null) return;
            botT -= dt;
            if (botT > 0f) return;
            botT = botDelay;
            for (int a = 0; a < grid.Length; a++)
            {
                if (grid[a] == null || grid[a].drop < 1f) continue;
                for (int b = 0; b < grid.Length; b++)
                {
                    if (a == b || grid[b] == null || grid[b].drop < 1f) continue;
                    if (grid[a].level == grid[b].level && grid[a].type == grid[b].type && grid[a].level < MaxLevel)
                    {
                        int from = a / Cols < b / Cols ? a : b, to = from == a ? b : a;
                        botDrag = grid[from]; botFrom = from; botTo = to; botDragT = 0f; botStart = TilePos(from);
                        sfx.Lift();
                        return;
                    }
                }
            }
            if (FreeTile() < 0)
            {
                int need = NeededWeapon(); Cannon worst = null;
                foreach (var c in grid) if (c != null && c.type != need && (worst == null || c.level < worst.level)) worst = c;
                if (worst != null && worst.level <= 2) { Recycle(worst); return; }
            }
            if (scrap >= CraftCost && FreeTile() >= 0) Craft(botDelay > 2.2f ? Random.Range(0, 3) : NeededWeapon());
        }

        public int NeededWeapon()
        {
            float g = 0, o = 0, b = 0;
            foreach (var e in enemies) { if (e.dead || e.kicked) continue; if (e.kind == 0) g += 1; else if (e.kind == 1) o += 3; else if (e.kind == 2) b += 1.5f; else o += 8; }
            foreach (var k in waveQueue) { if (k == 0) g += 0.7f; else if (k == 1) o += 2f; else b += 1f; }
            float[] have = new float[3];
            foreach (var c in grid) if (c != null) have[c.type] += Mathf.Pow(2.4f, c.level - 1);
            float[] need = { o / (1f + have[0]), g / (1f + have[1]), b / (1f + have[2]) };
            int best = 0; for (int i = 1; i < 3; i++) if (need[i] > need[best]) best = i;
            return best;
        }

        void UpdateBotDrag(float dt)
        {
            if (botDrag == null) return;
            if (botDrag.root == null || grid[botFrom] != botDrag) { botDrag = null; return; }
            botDragT += dt / 0.42f;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(botDragT));
            var p = Vector3.Lerp(botStart, TilePos(botTo), k);
            botDrag.root.localPosition = p + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.9f + 0.4f);
            if (botDragT >= 1f)
            {
                var c = botDrag; botDrag = null;
                if (grid[botFrom] == c) DropOn(c, botTo); else SnapBack(c);
            }
        }

        // ------------------------------------------------------------------ spawning

        float TownScale() => 1f + 1.1f * town + 0.35f * town * town + 0.12f * town * town * town;
        public int AliveCount() { int n = 0; foreach (var e in enemies) if (!e.dead && !e.kicked) n++; return n; }

        List<int> BuildWave(int t, int w)
        {
            int g, o, b;
            if (w == 0) { g = 6 + 2 * t; b = t >= 1 ? 2 + t : 0; o = t >= 2 ? t - 1 : 0; }
            else if (w == 1) { g = 4 + 2 * t; b = 4 + t; o = t >= 1 ? t : 0; }
            else { g = 4 + t; o = 3 + t; b = t; }
            var q = new List<int>();
            for (int i = 0; i < g; i++) q.Add(0);
            for (int i = 0; i < b; i++) q.Add(2);
            for (int i = 0; i < o; i++) q.Add(1);
            var rng = new System.Random(t * 97 + w * 13 + 5);
            for (int i = q.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int tmp = q[i]; q[i] = q[j]; q[j] = tmp; }
            return q;
        }

        string WaveText(List<int> q)
        {
            int g = 0, o = 0, b = 0;
            foreach (var k in q) { if (k == 0) g++; else if (k == 1) o++; else b++; }
            var s = "";
            if (g > 0) s += "<color=#7dff5a>" + g + " GOBLINS</color>   ";
            if (b > 0) s += "<color=#d08cff>" + b + " BATS</color>   ";
            if (o > 0) s += "<color=#b9a8ff>" + o + " OGRES</color>";
            return s.Trim();
        }

        void StartWave()
        {
            waveQueue.Clear(); waveQueue.AddRange(BuildWave(town, wave));
            waveTotal = waveQueue.Count; inBreak = false; waveSpawnT = 0.6f;
            int g = 0, o = 0, b = 0; foreach (var k in waveQueue) { if (k == 0) g++; else if (k == 1) o++; else b++; }
            string tip = o >= 2 && o * 3 >= g ? "Ogres! CANNONS crush their armor" : b >= g ? "Bats! CROSSBOWS shoot them down" : "Goblins! GATLINGS shred them";
            Banner("WAVE " + (wave + 1) + " / " + WavesPerTown, tip, 2.2f);
            lastEvent = "wave " + (wave + 1);
        }

        void SpawnUpdate(float dt)
        {
            if (bossActive)
            {
                minionT -= dt;
                if (minionT <= 0f) { int[] cyc = { 0, 2, 0, 1 }; SpawnEnemy(cyc[minionK++ % cyc.Length]); minionT = Mathf.Lerp(2.6f, 1.5f, Mathf.Clamp01(town / 8f)); }
                return;
            }
            if (inBreak)
            {
                breakT -= dt;
                if (breakT <= 0f) { if (wave >= WavesPerTown) StartBoss(); else StartWave(); }
                return;
            }
            if (waveQueue.Count > 0)
            {
                waveSpawnT -= dt;
                if (waveSpawnT <= 0f)
                {
                    int k = waveQueue[0]; waveQueue.RemoveAt(0);
                    SpawnEnemy(k);
                    waveSpawnT = (k == 1 ? 1.5f : k == 2 ? 0.8f : 0.75f) * Mathf.Lerp(1.15f, 0.75f, Mathf.Clamp01(town / 8f));
                }
                return;
            }
            if (AliveCount() == 0)
            {
                wave++;
                inBreak = true; breakT = 2.4f;
                if (wave >= WavesPerTown) Banner("ALL WAVES CLEARED!", "Here comes the ogre chief", 1.8f);
                else Banner("WAVE CLEARED!", "Merge and craft before the next one", 1.6f);
                sfx.Town();
            }
        }

        public void SpawnEnemy(int kind)
        {
            var e = new Enemy { kind = kind };
            float s = TownScale();
            e.pos = new Vector3(Random.Range(-6.5f, 6.5f), 0f, Random.Range(36f, 46f));
            switch (kind)
            {
                case 1: e.maxHp = 70f * s; e.speed = 2.0f; e.reward = 10 + 3 * town; e.damage = 14; e.radius = 1.4f; break;
                case 2: e.maxHp = 9f * s; e.speed = 5.5f; e.reward = 3 + town; e.damage = 6; e.radius = 0.8f; break;
                default: e.maxHp = 12f * s; e.speed = 4.2f; e.reward = 3 + town; e.damage = 6; e.radius = 0.9f; break;
            }
            e.hp = e.maxHp; e.wob = Random.value * 10f; e.phase = Random.value * 6f;
            BuildEnemyVis(e);
            enemies.Add(e);
        }

        Transform Limb(Transform parent, Vector3 pivot, Vector3 offset, Vector3 scale, Material m)
        {
            var p = new GameObject("Pivot").transform; p.SetParent(parent, false); p.localPosition = pivot;
            MeshKit.Obj("L", p, MeshKit.Cylinder, m, offset, scale, true);
            return p;
        }

        void BuildBat(Enemy e)
        {
            e.t = new GameObject("Bat").transform; e.t.SetParent(world, false);
            e.vis = new GameObject("Vis").transform; e.vis.SetParent(e.t, false);
            e.scale = 1.3f; e.vis.localScale = Vector3.one * e.scale;
            e.mat = new Material(batMat); e.baseCol = e.mat.GetColor("_BaseColor");
            MeshKit.Obj("Shadow", e.t, MeshKit.Quad, shadowMat, new Vector3(0, 0.03f, 0), new Vector3(1.1f, 0.8f, 1f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            MeshKit.Obj("Body", e.vis, MeshKit.Sphere, e.mat, Vector3.zero, new Vector3(0.5f, 0.45f, 0.6f), true);
            e.head = new GameObject("Head").transform; e.head.SetParent(e.vis, false); e.head.localPosition = new Vector3(0, 0.12f, 0.3f);
            MeshKit.Obj("Skull", e.head, MeshKit.Sphere, e.mat, Vector3.zero, Vector3.one * 0.36f, true);
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Obj("Ear", e.head, MeshKit.Sphere, e.mat, new Vector3(s * 0.12f, 0.2f, 0), new Vector3(0.1f, 0.22f, 0.06f), false);
                MeshKit.Obj("Eye", e.head, MeshKit.Sphere, batEye, new Vector3(s * 0.08f, 0.04f, 0.15f), Vector3.one * 0.08f, false);
            }
            e.armL = new GameObject("WingL").transform; e.armL.SetParent(e.vis, false); e.armL.localPosition = new Vector3(-0.2f, 0.05f, 0);
            MeshKit.Obj("W", e.armL, MeshKit.Block, wingMat, new Vector3(-0.45f, 0, 0), new Vector3(0.9f, 0.05f, 0.55f), true);
            e.armR = new GameObject("WingR").transform; e.armR.SetParent(e.vis, false); e.armR.localPosition = new Vector3(0.2f, 0.05f, 0);
            MeshKit.Obj("W", e.armR, MeshKit.Block, wingMat, new Vector3(0.45f, 0, 0), new Vector3(0.9f, 0.05f, 0.55f), true);
            e.wheels = new Transform[0];
            var bar = new GameObject("Hp").transform; bar.SetParent(e.t, false); bar.localPosition = new Vector3(0, 4.0f, 0);
            MeshKit.Obj("Bg", bar, MeshKit.Quad, hpBgMat, Vector3.zero, new Vector3(e.radius * 1.4f, 0.2f, 1f));
            MeshKit.Obj("Fg", bar, MeshKit.Quad, hpFgMat, new Vector3(0, 0, -0.01f), new Vector3(e.radius * 1.3f, 0.12f, 1f));
            bar.gameObject.SetActive(false);
            e.t.position = e.pos;
        }

        void BuildEnemyVis(Enemy e)
        {
            if (e.kind == 2) { BuildBat(e); return; }
            string nm = e.kind == 1 ? "Ogre" : e.kind == 2 ? "Bomber" : e.kind == 3 ? "OgreChief" : "Goblin";
            e.t = new GameObject(nm).transform; e.t.SetParent(world, false);
            e.vis = new GameObject("Vis").transform; e.vis.SetParent(e.t, false);
            float sc = e.kind == 1 ? 1.9f : e.kind == 2 ? 1.15f : e.kind == 3 ? 3.0f : 1.25f;
            e.vis.localScale = Vector3.one * sc; e.scale = sc;
            Material skin = e.kind == 1 ? ogreSkin : e.kind == 3 ? chiefSkin : goblinSkin;
            e.mat = new Material(skin); e.baseCol = e.mat.GetColor("_BaseColor");
            Material cloth = e.kind == 2 ? scarfMat : e.kind == 3 ? darkMat : clothMat;
            MeshKit.Obj("Shadow", e.t, MeshKit.Quad, shadowMat, new Vector3(0, 0.03f, 0), new Vector3(0.9f * sc, 0.9f * sc, 1f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            e.legL = Limb(e.vis, new Vector3(-0.15f, 0.55f, 0), new Vector3(0, -0.27f, 0), new Vector3(0.17f, 0.28f, 0.17f), darkMat);
            e.legR = Limb(e.vis, new Vector3(0.15f, 0.55f, 0), new Vector3(0, -0.27f, 0), new Vector3(0.17f, 0.28f, 0.17f), darkMat);
            MeshKit.Obj("Torso", e.vis, MeshKit.Block, cloth, new Vector3(0, 0.86f, 0), new Vector3(0.52f, 0.6f, 0.36f), true);
            MeshKit.Obj("Belly", e.vis, MeshKit.Sphere, e.mat, new Vector3(0, 0.8f, 0.12f), new Vector3(0.4f, 0.42f, 0.22f), true);
            MeshKit.Obj("Belt", e.vis, MeshKit.Block, darkMat, new Vector3(0, 0.6f, 0), new Vector3(0.54f, 0.1f, 0.38f), true);
            e.head = new GameObject("Head").transform; e.head.SetParent(e.vis, false); e.head.localPosition = new Vector3(0, 1.36f, 0);
            MeshKit.Obj("Skull", e.head, MeshKit.Sphere, e.mat, Vector3.zero, new Vector3(0.5f, 0.46f, 0.48f), true);
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = MeshKit.Obj("Ear", e.head, MeshKit.Sphere, e.mat, new Vector3(s * 0.3f, 0.06f, -0.02f), new Vector3(0.3f, 0.12f, 0.08f), true);
                ear.transform.localRotation = Quaternion.Euler(0, 0, s * 20f);
                MeshKit.Obj("Eye", e.head, MeshKit.Sphere, eyeMat, new Vector3(s * 0.11f, 0.05f, 0.2f), Vector3.one * 0.12f, false);
                MeshKit.Obj("Pupil", e.head, MeshKit.Sphere, darkMat, new Vector3(s * 0.11f, 0.05f, 0.26f), Vector3.one * 0.06f, false);
            }
            MeshKit.Obj("Nose", e.head, MeshKit.Sphere, e.mat, new Vector3(0, -0.04f, 0.25f), new Vector3(0.12f, 0.1f, 0.14f), false);
            if (e.kind == 3)
                for (int k = 0; k < 5; k++) MeshKit.Obj("Crown", e.head, MeshKit.Sphere, levelMats[6], new Vector3(-0.2f + k * 0.1f, 0.26f, 0), Vector3.one * 0.1f, false);
            else if (e.kind == 1) { MeshKit.Obj("Tusk", e.head, MeshKit.Sphere, eyeMat, new Vector3(-0.1f, -0.14f, 0.2f), new Vector3(0.05f, 0.12f, 0.05f), false); MeshKit.Obj("Tusk", e.head, MeshKit.Sphere, eyeMat, new Vector3(0.1f, -0.14f, 0.2f), new Vector3(0.05f, 0.12f, 0.05f), false); }
            else MeshKit.Obj("Bandana", e.head, MeshKit.Block, scarfMat, new Vector3(0, 0.16f, 0), new Vector3(0.52f, 0.1f, 0.5f), false);
            e.armL = Limb(e.vis, new Vector3(-0.34f, 1.12f, 0), new Vector3(0, -0.25f, 0), new Vector3(0.14f, 0.26f, 0.14f), e.mat);
            e.armR = Limb(e.vis, new Vector3(0.34f, 1.12f, 0), new Vector3(0, -0.25f, 0), new Vector3(0.14f, 0.26f, 0.14f), e.mat);
            if (e.kind == 0)
            {
                var sp = MeshKit.Obj("Spear", e.armR, MeshKit.Cylinder, woodDark, new Vector3(0, -0.5f, 0.15f), new Vector3(0.05f, 0.55f, 0.05f), false);
                sp.transform.localRotation = Quaternion.Euler(70, 0, 0);
                MeshKit.Obj("Tip", e.armR, MeshKit.Sphere, spikeMat, new Vector3(0, -0.32f, 0.66f), new Vector3(0.08f, 0.08f, 0.18f), false);
            }
            else if (e.kind == 1 || e.kind == 3)
            {
                MeshKit.Obj("Club", e.armR, MeshKit.Cylinder, woodMat, new Vector3(0, -0.6f, 0.1f), new Vector3(0.1f, 0.3f, 0.1f), false);
                MeshKit.Obj("ClubHead", e.armR, MeshKit.Sphere, woodDark, new Vector3(0, -0.92f, 0.12f), new Vector3(0.24f, 0.3f, 0.24f), false);
            }
            else MeshKit.Obj("Dyn", e.armR, MeshKit.Cylinder, stickMat, new Vector3(0, -0.55f, 0.05f), new Vector3(0.1f, 0.12f, 0.1f), false);
            e.wheels = new Transform[0];
            var bar = new GameObject("Hp").transform; bar.SetParent(e.t, false); bar.localPosition = new Vector3(0, 1.9f * sc + 0.2f, 0);
            MeshKit.Obj("Bg", bar, MeshKit.Quad, hpBgMat, Vector3.zero, new Vector3(e.radius * 1.4f, 0.2f, 1f));
            MeshKit.Obj("Fg", bar, MeshKit.Quad, hpFgMat, new Vector3(0, 0, -0.01f), new Vector3(e.radius * 1.3f, 0.12f, 1f));
            bar.gameObject.SetActive(false);
            if (e.kind == 3) Destroy(bar.gameObject);
            e.t.position = e.pos;
        }

        Transform Wheel(Transform parent, Vector3 p, float d)
        {
            var w = new GameObject("W").transform; w.SetParent(parent, false); w.localPosition = p;
            var tire = MeshKit.Obj("Tire", w, MeshKit.Cylinder, rubberMat, Vector3.zero, new Vector3(d, 0.12f, d), true);
            tire.transform.localRotation = Quaternion.Euler(0, 0, 90);
            MeshKit.Obj("Hub", w, MeshKit.Cube, spikeMat, Vector3.zero, new Vector3(0.26f, d * 0.4f, d * 0.4f), false);
            return w;
        }

        static Vector3 ClosestOnFort(Vector3 p)
        {
            return new Vector3(Mathf.Clamp(p.x, -2.9f, 2.9f), 0f, Mathf.Clamp(p.z, -3.6f, 4.6f));
        }

        void UpdateEnemies(float dt)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                e.age += dt;
                if (e.kicked)
                {
                    e.kickVel += Vector3.up * -22f * dt;
                    e.pos += e.kickVel * dt;
                    e.t.position = e.pos;
                    e.t.Rotate(new Vector3(400f, 0, 250f) * dt, Space.Self);
                    if (e.age - e.kickT > 1.3f) { Destroy(e.t.gameObject); enemies.RemoveAt(i); }
                    continue;
                }
                if (e.boarded)
                {
                    if (e.jumpT < 1f)
                    {
                        e.jumpT = Mathf.Min(1f, e.jumpT + dt / 0.45f);
                        var p = Vector3.Lerp(e.jumpFrom, TilePos(e.tile) + new Vector3(0.35f, 0, -0.3f), e.jumpT) + Vector3.up * Mathf.Sin(e.jumpT * Mathf.PI) * 1.6f;
                        e.t.localPosition = p;
                        if (e.jumpT >= 1f) { sfx.Hit(); shake = Mathf.Max(shake, e.kind == 1 ? 0.35f : 0.15f); for (int k = 0; k < 8; k++) Emit(puffPs, e.t.position, new Vector3(Random.Range(-2f, 2f), 0.8f, Random.Range(-2f, 2f)), new Color(0.95f, 0.82f, 0.65f, 0.8f), 0.6f, 0.4f); }
                    }
                    else if (state == GameState.Play)
                    {
                        hull -= e.boardDps * dt;
                        hullFlash = Mathf.Max(hullFlash, 0.25f);
                        e.hitT -= dt;
                        if (e.hitT <= 0f) { e.hitT = 0.7f; Emit(glowPs, e.t.position + Vector3.up * 0.8f, Random.insideUnitSphere * 3f, HDR("#ffd27a", 2f), 0.15f, 0.25f); sfx.Tick(); }
                    }
                    var cam2 = cam.transform.position; var look = cam2 - e.t.position; look.y = 0;
                    e.t.rotation = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.back);
                    float sw = Mathf.Sin(e.age * 10f);
                    e.armR.localRotation = Quaternion.Euler(-110f + sw * 50f, 0, 0);
                    e.armL.localRotation = Quaternion.Euler(-60f - sw * 30f, 0, 0);
                    e.legL.localRotation = e.legR.localRotation = Quaternion.identity;
                    e.punch = Mathf.Max(0f, e.punch - dt * 5f);
                    e.vis.localScale = new Vector3(1f + e.punch * 0.3f, 1f - e.punch * 0.3f, 1f + e.punch * 0.3f) * e.scale;
                    e.vis.localPosition = new Vector3(0, Mathf.Abs(sw) * 0.05f, 0);
                    continue;
                }
                if (state == GameState.Play || state == GameState.Over)
                {
                    if (e.kind == 3) UpdateBossMove(e, dt);
                    else
                    {
                        var target = new Vector3(Mathf.Clamp(e.pos.x, -2.6f, 2.6f), 0f, 4.7f);
                        var to = target - e.pos; to.y = 0;
                        float dist = to.magnitude;
                        var d = dist > 0.01f ? to / dist : Vector3.back;
                        // run on the ground toward the fort while the ground scrolls under everything at fort speed
                        float disc = speed * speed * (d.z * d.z - 1f) + e.speed * e.speed;
                        float s = disc >= 0f ? -speed * d.z + Mathf.Sqrt(disc) : speed * Mathf.Max(0f, -d.z);
                        var vf = d * s;
                        if (state == GameState.Over) vf = new Vector3(0, 0, -speed);
                        e.vel = Vector3.Lerp(e.vel, vf, 1f - Mathf.Exp(-dt * 5f));
                        e.pos += e.vel * dt;
                        if (state == GameState.Play && (dist < 0.35f || (e.pos.z < 5.0f && Mathf.Abs(e.pos.x) < 3.2f))) { Ram(e); continue; }
                        if (state == GameState.Play && e.bombs > 0 && dist < 15f && e.pos.z > 3f)
                        {
                            e.bombCd -= dt;
                            if (e.bombCd <= 0f) { ThrowBomb(e.pos + Vector3.up * 1.6f); e.bombs--; e.bombCd = 1.4f; e.throwT = 0.4f; }
                        }
                    }
                }
                e.t.position = e.pos;
                // face where they run on the ground (fort-frame velocity plus the ground scroll)
                var g = e.vel + new Vector3(0, 0, speed); g.y = 0;
                if (e.kind == 3) g = Vector3.back;
                if (g.sqrMagnitude > 0.2f) e.t.rotation = Quaternion.Slerp(e.t.rotation, Quaternion.LookRotation(g), 1f - Mathf.Exp(-dt * 10f));
                float runSp = e.kind == 3 ? 3f : Mathf.Max(2f, g.magnitude);
                e.phase += dt * runSp * 2.6f / Mathf.Max(0.8f, e.scale * 0.6f);
                float a = Mathf.Sin(e.phase);
                if (e.kind == 2)
                {
                    float f = Mathf.Sin(e.age * 16f + e.wob);
                    e.armL.localRotation = Quaternion.Euler(0, 0, 25f + f * 45f); e.armR.localRotation = Quaternion.Euler(0, 0, -25f - f * 45f);
                    e.vis.localPosition = new Vector3(0, 3f + Mathf.Sin(e.age * 3f + e.wob) * 0.3f, 0);
                    e.vis.localScale = Vector3.one * e.scale;
                    goto afterAnim;
                }
                e.legL.localRotation = Quaternion.Euler(a * 45f, 0, 0);
                e.legR.localRotation = Quaternion.Euler(-a * 45f, 0, 0);
                e.throwT = Mathf.Max(0f, e.throwT - dt);
                e.armL.localRotation = Quaternion.Euler(-a * 35f, 0, 0);
                e.armR.localRotation = e.throwT > 0f ? Quaternion.Euler(-160f, 0, 0) : Quaternion.Euler(a * 35f - (e.kind == 0 ? 30f : 0f), 0, 0);
                e.vis.localPosition = new Vector3(0, Mathf.Abs(Mathf.Cos(e.phase)) * 0.12f * e.scale, 0);
                e.vis.localScale = Vector3.one * e.scale;
                afterAnim:
                if (e.flash > 0f) { e.flash -= dt * 6f; e.mat.SetColor("_BaseColor", Color.Lerp(e.baseCol, Color.white, Mathf.Clamp01(e.flash) * (e.kind == 3 ? 0.35f : 1f))); }
                var bar = e.t.Find("Hp");
                if (bar)
                {
                    bool show = e.hp < e.maxHp;
                    if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
                    if (show)
                    {
                        bar.rotation = cam.transform.rotation;
                        var fg = bar.GetChild(1);
                        float k = Mathf.Clamp01(e.hp / e.maxHp);
                        fg.localScale = new Vector3(e.radius * 1.3f * k, 0.12f, 1f);
                        fg.localPosition = new Vector3(-e.radius * 1.3f * (1f - k) * 0.5f, 0, -0.01f);
                    }
                }
                if (Random.value < dt * 6f) Emit(dustPs, e.pos + new Vector3(Random.Range(-0.3f, 0.3f), 0.15f, 0), new Vector3(0, 0.4f, -speed * 0.6f), new Color(0.95f, 0.78f, 0.58f, 0.5f), Random.Range(0.4f, 0.8f) * Mathf.Min(2f, e.scale), 0.6f);
                if (e.pos.z < -30f || Mathf.Abs(e.pos.x) > 40f) { Destroy(e.t.gameObject); enemies.RemoveAt(i); }
            }
        }

        Enemy BoarderAt(int tile) { foreach (var e in enemies) if (e.boarded && !e.kicked && e.tile == tile) return e; return null; }
        public int BoardedCount() { int n = 0; foreach (var e in enemies) if (e.boarded && !e.kicked) n++; return n; }

        void Board(Enemy e)
        {
            // pick a tile: a cannon in the front rows first, then any tile without a boarder
            int best = -1; float bestScore = -1e9f;
            for (int t = 0; t < grid.Length; t++)
            {
                if (BoarderAt(t) != null) continue;
                var tp = TilePos(t);
                float score = (grid[t] != null ? 6f : 0f) - Vector3.Distance(new Vector3(tp.x, 0, tp.z), new Vector3(e.pos.x, 0, 4.5f)) + Random.value * 1.5f;
                if (score > bestScore) { bestScore = score; best = t; }
            }
            if (best < 0) { Ram(e); return; }
            e.boarded = true; e.tile = best; e.jumpT = 0f;
            e.t.SetParent(deckRoot, true);
            e.jumpFrom = e.t.localPosition;
            e.hitT = 0.5f;
            if (boardHintsLeft > 0) boardHintsLeft--;
            lastEvent = "board " + best;
        }

        public bool PunchBoarder(Enemy e)
        {
            if (e == null || !e.boarded || e.kicked) return false;
            e.taps--; e.punch = 1f;
            var wp = e.t.position + Vector3.up * 0.9f * e.scale;
            for (int k = 0; k < 10; k++) Emit(glowPs, wp, Random.insideUnitSphere * 5f, HDR("#ffe680", 2.4f), 0.16f, 0.3f);
            Ring(wp, 1.6f, 0.25f, new Color(1f, 1f, 1f, 0.9f));
            sfx.Hit(); shake = Mathf.Max(shake, 0.12f);
            if (e.taps > 0) { Float(wp + Vector3.up * 0.6f, "POW! " + e.taps + " MORE", Color.white, 54f, 0.6f); return true; }
            Float(wp + Vector3.up * 0.6f, "KICKED OFF!  +" + e.reward, Hex("#ffe27a"), 58f, 0.9f);
            e.kicked = true; e.boarded = false; e.kickT = e.age;
            e.t.SetParent(world, true);
            e.pos = e.t.position;
            float side = e.pos.x >= 0f ? 1f : -1f;
            e.kickVel = new Vector3(side * Random.Range(5f, 8f), Random.Range(8f, 10f), Random.Range(-4f, 2f));
            scrap += e.reward; scrapPunch = 1f; kills++; kicks++;
            sfx.Scrap(e.reward);
            lastEvent = "kick " + e.tile;
            return true;
        }

        void Ram(Enemy e)
        {
            hull -= e.damage; hullFlash = 1f; shake = Mathf.Max(shake, e.kind == 1 ? 0.9f : 0.5f);
            sfx.Hit(); sfx.Boom(e.kind == 1);
            Explode(e.pos + Vector3.up * 0.8f, e.kind == 1 ? 1.6f : 1f, e.baseCol);
            Float(e.pos + Vector3.up * 2f, "-" + e.damage, Hex("#ff5a5a"), 70f, 0.9f);
            KillEnemy(e, false);
            lastEvent = "ram " + e.damage;
        }

        void KillEnemy(Enemy e, bool reward)
        {
            e.dead = true;
            enemies.Remove(e);
            if (e.t) Destroy(e.t.gameObject);
            if (reward)
            {
                kills++;
                scrap += e.reward; scrapPunch = 1f;
                sfx.Scrap(e.reward);
                Float(e.pos + Vector3.up * 1.8f, "+" + e.reward, Hex("#ffe27a"), e.kind == 1 ? 76f : 58f, 0.9f);
            }
        }

        void Explode(Vector3 p, float big, Color col)
        {
            for (int k = 0; k < 10 * big; k++) Emit(puffPs, p + Random.insideUnitSphere * 0.5f * big, Random.insideUnitSphere * 2.5f * big + Vector3.up * 1.5f + Vector3.back * speed * 0.5f, Color.Lerp(Hex("#5b4b48"), Hex("#ffcf9a"), Random.value), Random.Range(0.8f, 1.6f) * big, Random.Range(0.5f, 1.0f));
            for (int k = 0; k < 14 * big; k++) Emit(glowPs, p, Random.insideUnitSphere * 7f * big + Vector3.up * 2f, Color.Lerp(HDR("#ffb040", 2.4f), HDR("#ffe680", 2.6f), Random.value), Random.Range(0.12f, 0.3f) * big, Random.Range(0.3f, 0.6f));
            for (int k = 0; k < 12 * big; k++) Emit(debrisPs, p, Random.insideUnitSphere * 6f * big + Vector3.up * 6f + Vector3.back * speed * 0.6f, Random.value < 0.5f ? col : Hex("#30323d"), Random.Range(0.15f, 0.35f) * big, Random.Range(0.7f, 1.2f));
            Ring(p, 2.4f * big, 0.3f, HDR("#ffd080", 1.8f));
        }

        float HpScale() => 1f + distance / 200f + Mathf.Pow(distance / 800f, 2f);

        // ------------------------------------------------------------------ dynamite

        int PickBombTile()
        {
            var occ = new List<int>(); var free = new List<int>();
            for (int i = 0; i < grid.Length; i++)
            {
                bool targeted = false;
                foreach (var b in bombs) if (b.tile == i) { targeted = true; break; }
                if (targeted) continue;
                if (grid[i] != null && grid[i] != dragging && grid[i] != botDrag) occ.Add(i); else if (grid[i] == null) free.Add(i);
            }
            if (occ.Count > 0 && (Random.value < 0.75f || free.Count == 0)) return occ[Random.Range(0, occ.Count)];
            if (free.Count > 0) return free[Random.Range(0, free.Count)];
            return -1;
        }

        int SafeFreeTile()
        {
            int[] order = { 10, 9, 11, 7, 6, 8, 4, 3, 5, 1, 0, 2 };
            foreach (var i in order)
            {
                if (grid[i] != null) continue;
                bool targeted = false;
                foreach (var b in bombs) if (b.tile == i) { targeted = true; break; }
                if (!targeted) return i;
            }
            return -1;
        }

        public void ThrowBomb(Vector3 from)
        {
            int tile = PickBombTile();
            if (tile < 0) return;
            var b = new Bomb { tile = tile, from = from, dur = Mathf.Lerp(2.0f, 1.45f, Mathf.Clamp01(distance / 2000f)), wasOccupied = grid[tile] != null };
            b.ring = MeshKit.Obj("BombRing", deckRoot, MeshKit.Quad, bombRingMat, TilePos(tile) + Vector3.up * 0.1f, Vector3.one * Tile * 0.95f).transform;
            b.ring.localRotation = Quaternion.Euler(90, 0, 0);
            b.fill = MeshKit.Obj("BombFill", deckRoot, MeshKit.Quad, bombFillMat, TilePos(tile) + Vector3.up * 0.12f, Vector3.zero).transform;
            b.fill.localRotation = Quaternion.Euler(90, 0, 0);
            b.stick = new GameObject("Dynamite").transform; b.stick.SetParent(world, false);
            MeshKit.Obj("Stick", b.stick, MeshKit.Cylinder, stickMat, Vector3.zero, new Vector3(0.26f, 0.32f, 0.26f), true);
            MeshKit.Obj("Band", b.stick, MeshKit.Cylinder, darkMat, Vector3.zero, new Vector3(0.28f, 0.06f, 0.28f), false);
            b.stick.position = from;
            bombs.Add(b);
            sfx.Lift();
            lastEvent = "bomb " + tile;
        }

        void UpdateBombs(float dt)
        {
            for (int i = bombs.Count - 1; i >= 0; i--)
            {
                var b = bombs[i];
                b.t += dt;
                float k = Mathf.Clamp01(b.t / b.dur);
                b.ring.localScale = Vector3.one * Tile * 0.95f * (1f + Mathf.Sin(clock * 16f) * 0.06f);
                b.fill.localScale = Vector3.one * Tile * 0.9f * k;
                var target = deckRoot.TransformPoint(TilePos(b.tile)) + Vector3.up * 0.35f;
                b.stick.position = Vector3.Lerp(b.from, target, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 4.5f;
                b.stick.rotation = Quaternion.Euler(clock * 400f, 0, clock * 260f);
                if (Random.value < 0.8f) Emit(glowPs, b.stick.position + Vector3.up * 0.3f, Random.insideUnitSphere * 1.5f, HDR("#ffcf5a", 2.2f), 0.12f, 0.2f);
                if (b.t >= b.dur) { bombs.RemoveAt(i); LandBomb(b, target); }
            }
        }

        void LandBomb(Bomb b, Vector3 wp)
        {
            Explode(wp, 0.85f, Hex("#ff4a3a"));
            sfx.Boom(false); shake = Mathf.Max(shake, 0.35f);
            var c = grid[b.tile];
            if (c != null && c != dragging && c != botDrag)
            {
                bombHits++;
                if (c.level <= 1) { grid[b.tile] = null; Destroy(c.root.gameObject); Float(wp + Vector3.up * 1.6f, "CANNON LOST!", Hex("#ff5a4a"), 64f, 1.1f); }
                else { c.level--; BuildCannonVis(c); c.pop = 1f; Float(wp + Vector3.up * 1.6f, "-1 LEVEL!", Hex("#ff5a4a"), 70f, 1.0f); }
                hullFlash = 0.5f;
                lastEvent = "bomb hit " + b.tile;
            }
            else if (b.wasOccupied) { dodges++; Float(wp + Vector3.up * 1.6f, "DODGED!", Hex("#7dff9a"), 70f, 0.9f); lastEvent = "dodged " + b.tile; }
            if (bombHintsLeft > 0) bombHintsLeft--;
            Destroy(b.ring.gameObject); Destroy(b.fill.gameObject); Destroy(b.stick.gameObject);
        }

        void ClearBombs()
        {
            foreach (var b in bombs) { if (b.ring) Destroy(b.ring.gameObject); if (b.fill) Destroy(b.fill.gameObject); if (b.stick) Destroy(b.stick.gameObject); }
            bombs.Clear();
        }

        // ------------------------------------------------------------------ boss

        public void StartBoss()
        {
            bossActive = true;
            var e = new Enemy { kind = 3 };
            bool retry = hasCp && cpBoss && cpTown == town && bossHpFor > 0f;
            e.maxHp = e.hp = retry ? bossHpFor : 420f * TownScale() * (1f + 0.3f * town);
            bossHpFor = e.maxHp;
            e.speed = 1.1f; e.reward = 30 + (town + 1) * 25; e.damage = 30; e.radius = 2.6f;
            e.pos = new Vector3(0, 0, 42f); e.wob = 0f;
            BuildEnemyVis(e);
            enemies.Add(e); boss = e;
            bossShotT = 5f; minionT = 3f; minionK = 0;
            if (!retry) { hasCp = true; cpBoss = true; cpDist = distance; cpNext = distance + 25f; cpDeck = DeckString(); cpScrap = scrap; cpBought = crafted; cpTown = town; }
            Banner("OGRE CHIEF!", "Armored: only CANNONS hurt it. Stop it before it reaches you", 2.6f);
            sfx.Hit(); shake = Mathf.Max(shake, 0.4f);
            lastEvent = "boss " + (town + 1);
        }

        void UpdateBossMove(Enemy e, float dt)
        {
            var want = state == GameState.Over ? new Vector3(e.pos.x, 0, 60f) : new Vector3(Mathf.Sin(e.age * 0.4f) * 1.5f, 0f, 6.8f);
            var to = want - e.pos;
            var v = Vector3.ClampMagnitude(to * 1.5f, e.speed);
            e.vel = Vector3.Lerp(e.vel, v, 1f - Mathf.Exp(-dt * 2f));
            e.pos += e.vel * dt;
        }

        void UpdateBoss(float dt)
        {
            if (!bossActive || boss == null || boss.dead) return;
            bossShotT -= dt;
            bool close = boss.pos.z < 8f;
            if (bossShotT <= 0f)
            {
                bossShotT = close ? 1.8f : 5f;
                var from = boss.pos + new Vector3(0, 3.5f, 0); var to = new Vector3(Random.Range(-1.5f, 1.5f), 1.2f, 4.4f);
                int dmg = close ? 12 + town * 3 : 4 + town;
                if (!close) for (int k = 0; k < 14; k++) Emit(glowPs, Vector3.Lerp(from, to, k / 13f), Random.insideUnitSphere * 0.3f, HDR("#ff7a3a", 2.4f), 0.35f, 0.25f);
                hull -= dmg; hullFlash = 1f; shake = Mathf.Max(shake, close ? 0.9f : 0.5f);
                Explode(to, close ? 1.4f : 0.9f, Hex("#ff7a3a")); sfx.Hit();
                Float(to + Vector3.up * 1.5f, (close ? "SMASH! -" : "-") + dmg, Hex("#ff5a5a"), close ? 80f : 70f, 0.9f);
            }
        }

        void BossDefeated(Enemy e)
        {
            for (int k = 0; k < 3; k++) Explode(e.pos + new Vector3(Random.Range(-1.5f, 1.5f), 1f + k * 0.6f, Random.Range(-1.5f, 1.5f)), 2.0f, e.baseCol);
            sfx.Boom(true); shake = 1.1f;
            KillEnemy(e, true);
            bossActive = false; boss = null; bossHpFor = 0f;
            ClearBombs();
            for (int k = enemies.Count - 1; k >= 0; k--) { var o = enemies[k]; Explode(o.pos + Vector3.up * 0.7f, 0.8f, o.baseCol); KillEnemy(o, true); }
            ReachTown();
        }

        // ------------------------------------------------------------------ cannons & shots

        Enemy FindTarget(Vector3 from, float range, int type)
        {
            Enemy bestE = null; float bestD = float.MaxValue;
            foreach (var e in enemies)
            {
                if (e.dead || e.hp <= 0f || e.boarded || e.kicked) continue;
                if (type == 0 && e.kind == 2) continue;
                float d = (e.pos - from).sqrMagnitude;
                if (d > range * range) continue;
                float eff = Eff[type, e.kind];
                float k = d - (e.pos.z < 8f ? 60f : 0f) - eff * 120f;
                if (k < bestD) { bestD = k; bestE = e; }
            }
            return bestE;
        }

        void UpdateCannons(float dt)
        {
            for (int i = 0; i < grid.Length; i++)
            {
                var c = grid[i];
                if (c == null) continue;
                bool held = c == dragging, botHeld = c == botDrag;
                if (held) c.root.localPosition = Vector3.Lerp(c.root.localPosition, dragPos + Vector3.up * 0.8f, 1f - Mathf.Exp(-dt * 22f));
                else if (!botHeld) c.root.localPosition = Vector3.Lerp(c.root.localPosition, TilePos(c.tile), 1f - Mathf.Exp(-dt * 18f));
                if (c.drop < 1f)
                {
                    c.drop = Mathf.Min(1f, c.drop + dt * 2.6f);
                    float y = (1f - c.drop) * (1f - c.drop) * 7f;
                    c.vis.localPosition = new Vector3(0, y, 0);
                    if (c.drop >= 1f) { Ring(c.root.position + Vector3.up * 0.1f, 2f, 0.3f, new Color(1, 1, 1, 0.8f)); for (int k = 0; k < 10; k++) Emit(puffPs, c.root.position + Vector3.up * 0.2f, new Vector3(Random.Range(-2f, 2f), 0.6f, Random.Range(-2f, 2f)), new Color(0.95f, 0.82f, 0.65f, 0.8f), 0.7f, 0.5f); sfx.Buy(); }
                }
                c.pop = Mathf.Max(0f, c.pop - dt * 3f);
                float s = CannonScale(c.level);
                float popS = 1f + Mathf.Sin(c.pop * Mathf.PI * 2.5f) * 0.18f * c.pop;
                c.vis.localScale = Vector3.one * s * popS;
                c.kick = Mathf.Max(0f, c.kick - dt * (c.type == 1 ? 3f : 6f));
                if (c.badge) { c.badge.rotation = cam.transform.rotation; c.badge.localScale = Vector3.one * (1f + c.pop * 0.35f + (c == guideA || c == guideB ? Mathf.Max(0f, Mathf.Sin(clock * 9f)) * 0.25f : 0f)); }
                if (c.type == 1) { c.barrelRoot.localPosition = new Vector3(0, 0.35f, 0.25f); if (c.barrels[0]) c.barrels[0].Rotate(0, 0, dt * 900f * c.kick, Space.Self); }
                else c.barrelRoot.localPosition = new Vector3(0, 0.35f, 0.25f - c.kick * 0.25f);

                if (state != GameState.Play || held || botHeld || c.drop < 1f) continue;
                if (c.target == null || c.target.dead || c.target.kicked || (c.target.pos - c.root.position).sqrMagnitude > 26f * 26f || (c.type == 0 && c.target.kind == 2)) c.target = FindTarget(c.root.position, 24f, c.type);
                c.retarget -= dt;
                if (c.retarget <= 0f) { c.retarget = 0.4f; var better = FindTarget(c.root.position, 24f, c.type); if (better != null) c.target = better; }
                if (c.target != null)
                {
                    var tp = c.target.pos + Vector3.up * (c.target.kind == 2 ? 3f : 0f);
                    var dir = tp - c.root.position; dir.y = 0;
                    var want = Quaternion.LookRotation(dir);
                    c.turret.rotation = Quaternion.RotateTowards(c.turret.rotation, want, dt * 540f);
                    c.cd -= dt;
                    if (c.cd <= 0f && Quaternion.Angle(c.turret.rotation, want) < 25f)
                    {
                        c.cd = WRate[c.type] * Mathf.Pow(0.93f, c.level - 1);
                        FireShot(c);
                    }
                }
                else c.turret.localRotation = Quaternion.RotateTowards(c.turret.localRotation, Quaternion.identity, dt * 180f);
            }
        }

        void FireShot(Cannon c)
        {
            c.kick = 1f;
            int n = c.type == 1 ? 1 : c.barrels.Length;
            float dmgEach = WDmg(c.type, c.level) / n;
            for (int k = 0; k < n; k++)
            {
                var b = c.barrels[k];
                Vector3 muzzle = c.type == 1 ? b.TransformPoint(new Vector3(0, 0, 0.9f)) : b.TransformPoint(new Vector3(0, 0, c.type == 0 ? 0.75f + c.level * 0.05f : 0.8f));
                Shot s;
                if (shotPool.Count > 0) s = shotPool.Dequeue();
                else { s = new Shot { t = MeshKit.Obj("Shot", world, MeshKit.Quad, shotMats[0], Vector3.zero, Vector3.one).transform }; s.mr = s.t.GetComponent<MeshRenderer>(); }
                s.t.gameObject.SetActive(true);
                s.mr.sharedMaterial = shotMats[c.type];
                s.pos = muzzle; s.target = c.target; s.lastTargetPos = c.target.pos; s.dmg = dmgEach; s.life = 0f; s.level = c.level; s.type = c.type;
                float size = c.type == 0 ? 0.42f + c.level * 0.07f : c.type == 1 ? 0.2f + c.level * 0.02f : 0.28f + c.level * 0.03f;
                s.t.localScale = new Vector3(size, size, 1f);
                shots.Add(s);
                Emit(glowPs, muzzle, (muzzle - c.root.position).normalized * 3f, c.type == 1 ? HDR("#fff2a0", 2.5f) : HDR("#ffd27a", 2.5f), c.type == 1 ? 0.3f : 0.55f + c.level * 0.06f, 0.08f);
                if (c.type == 0) for (int q = 0; q < 2; q++) Emit(puffPs, muzzle, (muzzle - c.root.position).normalized * 2.5f + Random.insideUnitSphere * 0.6f, new Color(1f, 0.93f, 0.82f, 0.75f), 0.45f + c.level * 0.05f, 0.4f);
            }
            if (c.type == 1) { if (Random.value < 0.5f) sfx.Tick(); } else sfx.Cannon(c.type == 0 ? c.level + 2 : 1);
        }

        void UpdateShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                s.life += dt;
                bool alive = s.target != null && !s.target.dead && !s.target.kicked;
                Vector3 tp = alive ? s.target.pos + Vector3.up * (s.target.kind == 2 ? 3f : s.target.kind == 3 ? 3f : 0.8f) : s.lastTargetPos;
                if (alive) s.lastTargetPos = tp;
                var to = tp - s.pos;
                float step = WSpeed[s.type] * dt;
                bool arrive = to.magnitude <= step + 0.3f;
                s.pos += to.normalized * Mathf.Min(step, to.magnitude);
                s.t.position = s.pos + (s.type == 0 ? Vector3.up * Mathf.Sin(Mathf.Clamp01(s.life * 2.5f) * Mathf.PI) * 0.6f : Vector3.zero);
                s.t.rotation = cam.transform.rotation;
                if (s.type != 1 && Random.value < 0.6f) Emit(glowPs, s.t.position, Vector3.zero, s.type == 0 ? HDR("#ffb050", 1.4f) : HDR("#7dff9a", 1.4f), 0.16f + s.level * 0.03f, 0.18f);
                if (arrive || s.life > 1.5f)
                {
                    if (alive) HitEnemy(s.target, s.dmg, s.level, s.type);
                    s.t.gameObject.SetActive(false); shots.RemoveAt(i); shotPool.Enqueue(s);
                }
            }
        }

        void HitEnemy(Enemy e, float dmg, int level, int type)
        {
            float mult = Eff[type, e.kind];
            e.hp -= dmg * mult; e.flash = 1f;
            var hp = e.pos + Vector3.up * (e.kind == 2 ? 3f : 0.8f);
            for (int k = 0; k < (type == 1 ? 1 : 4); k++) Emit(glowPs, hp, Random.insideUnitSphere * 4f, HDR(mult >= 1.5f ? "#ffd27a" : "#c0c0c0", 2f), 0.12f, 0.25f);
            if (clock - e.hitFloatT > 0.9f)
            {
                e.hitFloatT = clock;
                if (mult >= 2f) Float(hp + Vector3.up * 1.2f, "x" + mult.ToString("0.#") + "!", Hex("#7dff9a"), 50f, 0.6f);
                else if (mult <= 0.3f) Float(hp + Vector3.up * 1.2f, "WEAK!", Hex("#c8c8c8"), 46f, 0.6f);
            }
            if (e.kind != 3 && type == 0) e.vel += new Vector3(0, 0, 1.5f);
            if (e.hp <= 0f && e.kind == 3) { BossDefeated(e); return; }
            if (e.hp <= 0f)
            {
                Explode(hp, e.kind == 1 ? 1.5f : e.kind == 2 ? 0.7f : 1f, e.baseCol);
                sfx.Boom(e.kind == 1);
                shake = Mathf.Max(shake, e.kind == 1 ? 0.45f : 0.12f);
                KillEnemy(e, true);
            }
        }

        // ------------------------------------------------------------------ world motion & fx

        void ScrollWorld(float dz, float dt)
        {
            foreach (var p in props)
            {
                var pos = p.t.position;
                pos.z -= dz * p.speedMul;
                float len = p.speedMul < 1f ? 154f : RoadLen;
                if (pos.z < -24f) pos.z += len;
                p.t.position = pos;
            }
            foreach (var w in fortWheels) w.Rotate(Vector3.right, dz / 0.78f * Mathf.Rad2Deg, Space.Self);
            if (dz > 0f)
                for (int s = -1; s <= 1; s += 2)
                    if (Random.value < dt * 16f) Emit(dustPs, new Vector3(s * 3f + Random.Range(-0.3f, 0.3f), 0.25f, -3.4f), new Vector3(s * 0.6f, 0.6f, -dz / dt * 0.6f), new Color(0.97f, 0.8f, 0.6f, 0.65f), Random.Range(0.8f, 1.5f), 1.0f);
            // town buildings roll past
            for (int i = townProps.Count - 1; i >= 0; i--)
            {
                var t = townProps[i];
                t.position += Vector3.back * dz;
                if (t.position.z < -30f) { Destroy(t.gameObject); townProps.RemoveAt(i); }
            }
        }

        readonly List<Transform> townProps = new List<Transform>();

        void ReachTown()
        {
            town++;
            nextTownAt = distance + TownEvery;
            hull = hullMax;
            wave = 0; waveQueue.Clear(); inBreak = true; breakT = 3.2f;
            int bonus = 10 + town * 8;
            scrap += bonus; scrapPunch = 1f;
            sfx.Town();
            Banner("TOWN " + town + " FREED!", "+" + bonus + " scrap   hull repaired   checkpoint", 2.4f);
            hasCp = true; cpBoss = false; cpDist = distance; cpNext = nextTownAt; cpDeck = DeckString(); cpScrap = scrap; cpBought = crafted; cpTown = town;
            lastEvent = "town " + town;
            // a little adobe town beside the road, then an arch over it
            var rng = new System.Random(town * 31);
            for (int k = 0; k < 6; k++)
            {
                float side = k % 2 == 0 ? -1f : 1f;
                var h = new GameObject("House").transform; h.SetParent(world, false);
                h.position = new Vector3(side * (7.5f + (float)rng.NextDouble() * 5f), 0, 30f + k * 4.5f);
                float w = 3f + (float)rng.NextDouble() * 2f, hh = 2.2f + (float)rng.NextDouble() * 2.2f;
                MeshKit.Obj("Wall", h, MeshKit.Block, adobeMat, new Vector3(0, hh * 0.5f, 0), new Vector3(w, hh, w), true);
                MeshKit.Obj("Roof", h, MeshKit.Block, adobeRoof, new Vector3(0, hh + 0.15f, 0), new Vector3(w * 1.08f, 0.3f, w * 1.08f), true);
                MeshKit.Obj("Door", h, MeshKit.Block, woodDark, new Vector3(-side * w * 0.5f, 0.6f, 0), new Vector3(0.1f, 1.2f, 0.8f), false);
                townProps.Add(h);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var post = new GameObject("TownPost").transform; post.SetParent(world, false); post.position = new Vector3(s * 5.6f, 0, 24f);
                MeshKit.Obj("Pole", post, MeshKit.Cylinder, woodDark, new Vector3(0, 2.4f, 0), new Vector3(0.35f, 2.4f, 0.35f), true);
                MeshKit.Obj("Sign", post, MeshKit.Block, adobeMat, new Vector3(-s * 0.9f, 3.6f, 0), new Vector3(2.2f, 0.9f, 0.2f), true);
                MeshKit.Obj("Flag", post, MeshKit.Cube, flagMat, new Vector3(-s * 0.5f, 4.6f, 0), new Vector3(1.0f, 0.55f, 0.05f), true);
                townProps.Add(post);
            }
        }

        void UpdateFortVis(float dt)
        {
            hullFlash = Mathf.Max(0f, hullFlash - dt * 3f);
            chassisMat.SetColor("_BaseColor", Color.Lerp(chassisCol, Hex("#ff3030"), hullFlash * 0.8f));
            float bob = Mathf.Sin(clock * 9f) * 0.025f + Mathf.Sin(clock * 3.3f) * 0.02f;
            fortVis.localPosition = new Vector3(0, bob, 0);
            fortVis.localRotation = Quaternion.Euler(Mathf.Sin(clock * 2.1f) * 0.6f, 0, Mathf.Sin(clock * 1.7f) * 0.8f);
            deckRoot.localPosition = fortVis.localPosition; deckRoot.localRotation = fortVis.localRotation;
            if (flagT) flagT.localRotation = Quaternion.Euler(0, Mathf.Sin(clock * 7f) * 14f, 0);
            // tile highlights
            int hover = -1;
            Cannon held = dragging ?? botDrag;
            if (held != null) hover = dragging != null ? TileAt(dragPos, 0.62f) : botTo;
            bool canBuy = state == GameState.Play && scrap >= Cost;
            for (int i = 0; i < grid.Length; i++)
            {
                Material m = tileMat;
                bool bombed = false; foreach (var bb in bombs) if (bb.tile == i) { bombed = true; break; }
                if (held != null && i == hover && i != held.tile)
                {
                    var o = grid[i];
                    m = o == null ? tileHi : o.level == held.level ? tileOk : tileBad;
                }
                else if (held != null && grid[i] != null && grid[i] != held && grid[i].level == held.level) m = (Mathf.Sin(clock * 12f) > 0f) ? tileOk : tileMat;
                else if (held == null && canBuy && bought == 0 && grid[i] == null) m = (Mathf.Sin(clock * 5f + i) > 0.2f) ? tileHi : tileMat;
                if (bombed) m = tileBad;
                if (tilePads[i].sharedMaterial != m) tilePads[i].sharedMaterial = m;
            }
        }

        void Ring(Vector3 p, float size, float life, Color c)
        {
            var go = MeshKit.Obj("Ring", world, MeshKit.Quad, ringMat, p, Vector3.zero);
            var mr = go.GetComponent<MeshRenderer>();
            var mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", c); mr.SetPropertyBlock(mpb);
            rings.Add((go.transform, life, 0f, size));
        }

        void UpdateRings(float dt)
        {
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i];
                r.age += dt;
                float k = r.age / r.life;
                if (k >= 1f) { Destroy(r.t.gameObject); rings.RemoveAt(i); continue; }
                r.t.localScale = Vector3.one * r.size * Mathf.Lerp(0.3f, 1f, 1f - (1f - k) * (1f - k));
                r.t.rotation = cam.transform.rotation;
                rings[i] = r;
            }
        }

        void UpdateCamera(float dt)
        {
            shake = Mathf.Max(0f, shake - dt * 2.2f);
            var sh = new Vector3(Mathf.PerlinNoise(clock * 25f, 0f) - 0.5f, Mathf.PerlinNoise(0f, clock * 25f) - 0.5f, 0f) * shake * 0.9f;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            // wider screens: pull back less so the road ahead does not fill everything
            float pull = Mathf.Lerp(1f, 0.82f, Mathf.Clamp01((aspect - 0.6f) / 1.2f));
            var basePos = new Vector3(0, camBase.y * pull, camBase.z * pull);
            if (state == GameState.Title) basePos = new Vector3(Mathf.Sin(clock * 0.3f) * 1.5f, basePos.y + 1.5f, basePos.z - 1f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, basePos, 1f - Mathf.Exp(-dt * 3f)) + sh;
            cam.transform.LookAt(camLook + sh * 0.5f);
        }

        // ------------------------------------------------------------------ UI

        void BuildUI()
        {
            var cgo = new GameObject("Canvas");
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0f;
            uiScaler = scaler;
            cgo.AddComponent<GraphicRaycaster>();
            canvasRt = (RectTransform)cgo.transform;
            var panel = new Color(0.22f, 0.1f, 0.06f, 0.62f);
            var topL = Vector2.up; var topR = Vector2.one; var topC = new Vector2(0.5f, 1f); var botC = new Vector2(0.5f, 0f);

            hud = new GameObject("HUD", typeof(RectTransform)); hud.transform.SetParent(cgo.transform, false); UIKit.Stretch((RectTransform)hud.transform);
            var dpill = UIKit.Img("DistPill", hud.transform, UIKit.Rounded, panel, topL, new Vector2(230, -100), new Vector2(400, 150));
            distText = UIKit.Text("Dist", dpill.transform, "0 m", 74, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(380, 90));
            var tbar = UIKit.Img("TownBar", dpill.transform, UIKit.Rounded, new Color(0, 0, 0, 0.35f), new Vector2(0.5f, 0.5f), new Vector2(0, -42), new Vector2(townW, 30));
            townFill = UIKit.Img("Fill", tbar.transform, UIKit.Rounded, Hex("#ffcf4a"), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0, 30)).rectTransform;
            townFill.pivot = new Vector2(0f, 0.5f);
            townText = UIKit.Text("Town", tbar.transform, "TOWN 1", 28, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(townW, 30));

            var spill = UIKit.Img("ScrapPill", hud.transform, UIKit.Rounded, panel, topR, new Vector2(-200, -100), new Vector2(340, 110));
            scrapPill = spill.rectTransform;
            var gear = UIKit.Img("Gear", spill.transform, UIKit.Circle, Hex("#ffd24a"), new Vector2(0f, 0.5f), new Vector2(62, 0), new Vector2(68, 68));
            UIKit.Img("GearHole", gear.transform, UIKit.Circle, Hex("#9a5a20"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
            for (int k = 0; k < 8; k++)
            {
                var tooth = UIKit.Img("Tooth", gear.transform, null, Hex("#ffd24a"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 86));
                tooth.rectTransform.localRotation = Quaternion.Euler(0, 0, k * 22.5f);
                tooth.transform.SetAsFirstSibling();
            }
            scrapText = UIKit.Text("Scrap", spill.transform, "0", 66, Hex("#ffe27a"), new Vector2(0.5f, 0.5f), new Vector2(36, 2), new Vector2(240, 100));

            var hbar = UIKit.Img("HullBar", hud.transform, UIKit.Rounded, panel, topC, new Vector2(0, -230), new Vector2(hullW + 24, 56));
            var hfillBg = UIKit.Img("HullBg", hbar.transform, UIKit.Rounded, new Color(0, 0, 0, 0.35f), new Vector2(0f, 0.5f), new Vector2(12 + hullW * 0.5f, 0), new Vector2(hullW, 36));
            hullImg = UIKit.Img("HullFill", hbar.transform, UIKit.Rounded, Hex("#5ee07a"), new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(hullW, 36));
            hullFill = hullImg.rectTransform; hullFill.pivot = new Vector2(0f, 0.5f);
            UIKit.Text("HullLabel", hbar.transform, "FORT HULL", 30, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(hullW, 40));
            var bbar = UIKit.Img("BossBar", hud.transform, UIKit.Rounded, new Color(0.25f, 0.04f, 0.06f, 0.8f), topC, new Vector2(0, -292), new Vector2(hullW + 24, 52));
            bossBar = bbar.gameObject;
            bossFill = UIKit.Img("BossFill", bbar.transform, UIKit.Rounded, Hex("#ff3b4e"), new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(hullW, 30)).rectTransform;
            bossFill.pivot = new Vector2(0f, 0.5f);
            UIKit.Text("BossLabel", bbar.transform, "OGRE CHIEF", 30, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(hullW, 40));
            bossBar.SetActive(false);

            for (int i = 0; i < 3; i++)
            {
                var wcard = UIKit.Img("Card" + i, hud.transform, UIKit.Rounded, WCol[i], botC, new Vector2(-350 + i * 350, 135), new Vector2(330, 200));
                cardImg[i] = wcard; cardRt[i] = wcard.rectTransform;
                UIKit.Img("Shine", wcard.transform, UIKit.Rounded, new Color(1, 1, 1, 0.22f), new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(300, 44));
                UIKit.Text("Name", wcard.transform, WName[i], 52, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 44), new Vector2(320, 70));
                UIKit.Text("Vs", wcard.transform, WVs[i], 34, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(320, 50));
                cardCost[i] = UIKit.Text("Cost", wcard.transform, "8", 40, Hex("#fff2b0"), new Vector2(0.5f, 0.5f), new Vector2(0, -56), new Vector2(320, 56));
            }
            var dbar = UIKit.Img("DropBar", hud.transform, UIKit.Rounded, new Color(0.15f, 0.07f, 0.03f, 0.7f), botC, new Vector2(0, 262), new Vector2(1010, 26));
            dropFill = UIKit.Img("DropFill", dbar.transform, UIKit.Rounded, Hex("#ffd84a"), new Vector2(0f, 0.5f), new Vector2(5, 0), new Vector2(0, 14)).rectTransform;
            dropFill.pivot = new Vector2(0f, 0.5f);
            UIKit.Text("DropLabel", dbar.transform, "FREE WEAPON CRATE", 22, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(1000, 26));
            hintBg = UIKit.Img("HintBg", hud.transform, UIKit.Rounded, new Color(0.12f, 0.3f, 0.12f, 0.8f), botC, new Vector2(0, 322), new Vector2(1040, 78));
            hintText = UIKit.Text("Hint", hintBg.transform, "", 34, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(1020, 70));
            var inc = UIKit.Img("Incoming", hud.transform, UIKit.Rounded, new Color(0.22f, 0.1f, 0.06f, 0.62f), topC, new Vector2(0, -292), new Vector2(hullW + 24, 52));
            incomingGo = inc.gameObject;
            incomingText = UIKit.Text("IncomingText", inc.transform, "", 32, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(hullW + 10, 48));
            incomingText.richText = true;

            bannerText = UIKit.Text("Banner", cgo.transform, "", 130, Hex("#ffd84a"), new Vector2(0.5f, 0.5f), new Vector2(0, 560), new Vector2(1060, 170));
            bannerSub = UIKit.Text("BannerSub", cgo.transform, "", 52, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 455), new Vector2(1060, 80));

            // title
            titleScreen = new GameObject("Title", typeof(RectTransform)); titleScreen.transform.SetParent(cgo.transform, false); UIKit.Stretch((RectTransform)titleScreen.transform);
            UIKit.Img("Shade", titleScreen.transform, UIKit.VGrad, new Color(0.25f, 0.08f, 0.02f, 0.5f), topC, new Vector2(0, -420), new Vector2(1600, 840));
            var t1 = UIKit.Text("Logo1", titleScreen.transform, "ROLLING", 180, Hex("#ffd84a"), topC, new Vector2(0, -250), new Vector2(1060, 210));
            var t2 = UIKit.Text("Logo2", titleScreen.transform, "FORT", 250, Hex("#ff7a3a"), topC, new Vector2(0, -460), new Vector2(1060, 260));
            t1.rectTransform.localRotation = Quaternion.Euler(0, 0, 3); t2.rectTransform.localRotation = Quaternion.Euler(0, 0, -3);
            UIKit.Text("Sub", titleScreen.transform, "Merge weapons. Counter the horde. Free the towns.", 58, Color.white, topC, new Vector2(0, -640), new Vector2(1060, 80));
            titleTap = UIKit.Text("Tap", titleScreen.transform, "TAP TO ROLL", 90, Color.white, botC, new Vector2(0, 330), new Vector2(1060, 120));
            titleBest = UIKit.Text("Best", titleScreen.transform, "", 46, Hex("#ffe27a"), botC, new Vector2(0, 225), new Vector2(1060, 70));

            // game over
            overScreen = new GameObject("Over", typeof(RectTransform)); overScreen.transform.SetParent(cgo.transform, false); UIKit.Stretch((RectTransform)overScreen.transform);
            var dim = UIKit.Img("Dim", overScreen.transform, null, new Color(0.12f, 0.04f, 0.02f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000));
            var card = UIKit.Img("Card", overScreen.transform, UIKit.Rounded, new Color(0.25f, 0.11f, 0.06f, 0.92f), new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(900, 760));
            overTitle = UIKit.Text("OverTitle", card.transform, "FORT WRECKED", 104, Hex("#ff7a5a"), new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(880, 140));
            UIKit.Text("Rolled", card.transform, "YOU ROLLED", 46, new Color(1, 1, 1, 0.85f), new Vector2(0.5f, 1f), new Vector2(0, -215), new Vector2(880, 70));
            overDist = UIKit.Text("OverDist", card.transform, "0 m", 170, Hex("#ffd84a"), new Vector2(0.5f, 1f), new Vector2(0, -330), new Vector2(880, 190));
            overBest = UIKit.Text("OverBest", card.transform, "", 56, Color.white, new Vector2(0.5f, 1f), new Vector2(0, -455), new Vector2(880, 80));
            overStats = UIKit.Text("OverStats", card.transform, "", 36, new Color(1, 1, 1, 0.85f), new Vector2(0.5f, 1f), new Vector2(0, -535), new Vector2(880, 60));
            overTap = UIKit.Text("OverTap", card.transform, "TAP TO ROLL AGAIN", 66, Color.white, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(880, 90));
            var nb = UIKit.Img("NewRun", overScreen.transform, UIKit.Rounded, Hex("#6b4a3a"), new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(440, 110));
            newRunBtn = nb.rectTransform;
            UIKit.Text("NewRunLabel", nb.transform, "NEW RUN", 56, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(440, 100));
            overScreen.SetActive(false);

            for (int i = 0; i < 24; i++)
            {
                var ft = UIKit.Text("Float", cgo.transform, "", 60, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 100));
                ft.gameObject.SetActive(false);
                floatPool.Enqueue(ft);
            }
        }

        void Banner(string a, string b, float t) { bannerText.text = a; bannerSub.text = b; bannerT = t; }

        public void Float(Vector3 world, string text, Color c, float size, float life)
        {
            TextMeshProUGUI t;
            if (floatPool.Count > 0) t = floatPool.Dequeue();
            else if (floats.Count > 0) { t = floats[0].t; floats.RemoveAt(0); }
            else return;
            t.gameObject.SetActive(true); t.text = text; t.color = c; t.fontSize = size;
            floats.Add((t, world, 0f, life));
        }

        int shownScrap = -1, shownCost = -1, shownDist = -1;
        void UpdateHud(bool force)
        {
            if (distText == null) return;
            int d = Mathf.FloorToInt(distance);
            if (force || d != shownDist) { shownDist = d; distText.text = d + " m"; }
            if (force || scrap != shownScrap) { shownScrap = scrap; scrapText.text = scrap.ToString(); }
            if (force || Cost != shownCost) { shownCost = Cost; for (int i = 0; i < 3; i++) if (cardCost[i]) cardCost[i].text = Cost.ToString(); }
            float into = Mathf.Clamp01((wave + (inBreak || waveTotal == 0 ? 0f : 1f - (waveQueue.Count + AliveCount()) / (float)waveTotal)) / (WavesPerTown + 1f)); if (bossActive) into = 0.9f;
            townFill.sizeDelta = new Vector2(townW * Mathf.Clamp01(into), 30);
            townText.text = bossActive ? "BEAT THE OGRE CHIEF!" : "TOWN " + (town + 1) + "   WAVE " + Mathf.Min(WavesPerTown, wave + 1) + "/" + WavesPerTown;
            if (bossBar != null) { bossBar.SetActive(bossActive && boss != null && state == GameState.Play); if (bossActive && boss != null) bossFill.sizeDelta = new Vector2(hullW * Mathf.Clamp01(boss.hp / boss.maxHp), 30); }
        }

        void UpdateUI(float dt)
        {
            // narrower than 9:16: scale by width so nothing clips; wider: scale by height
            uiScaler.matchWidthOrHeight = (float)Screen.width / Mathf.Max(1, Screen.height) < 0.5625f ? 0f : 1f;
            float hk = Mathf.Clamp01(hull / hullMax);
            hullShown = Mathf.Lerp(hullShown, hk, 1f - Mathf.Exp(-dt * 8f));
            hullFill.sizeDelta = new Vector2(hullW * hullShown, 36);
            hullImg.color = Color.Lerp(Hex("#ff4a4a"), Hex("#5ee07a"), Mathf.Clamp01((hullShown - 0.2f) / 0.5f));
            if (hk < 0.3f && state == GameState.Play) hullImg.color = Color.Lerp(hullImg.color, Color.white, Mathf.Max(0f, Mathf.Sin(clock * 14f)) * 0.5f);

            scrapPunch = Mathf.Max(0f, scrapPunch - dt * 4f);
            scrapPill.localScale = Vector3.one * (1f + scrapPunch * 0.12f);
            bool afford = scrap >= Cost && FreeTile() >= 0;
            for (int i = 0; i < 3; i++)
            {
                cardPunch[i] = Mathf.Max(0f, cardPunch[i] - dt * 5f);
                cardImg[i].color = afford ? WCol[i] : Color.Lerp(WCol[i], new Color(0.35f, 0.3f, 0.3f), 0.65f);
                cardRt[i].localScale = Vector3.one * (1f - cardPunch[i] * 0.08f);
            }
            if (incomingGo != null)
            {
                bool showInc = state == GameState.Play && !bossActive;
                incomingGo.SetActive(showInc);
                if (showInc)
                {
                    var rest = new List<int>(waveQueue); foreach (var e in enemies) if (!e.dead && !e.kicked) rest.Add(e.kind);
                    incomingText.text = inBreak ? (wave >= WavesPerTown ? "<color=#ff8a6a>OGRE CHIEF COMING</color>" : "NEXT:  " + WaveText(BuildWave(town, wave))) : (rest.Count > 0 ? "INCOMING:  " + WaveText(rest) : "");
                }
            }
            string hint = null;
            if (state == GameState.Play)
            {
                bool bombOnCannon = false; foreach (var bb in bombs) if (grid[bb.tile] != null) { bombOnCannon = true; break; }
                if (guideA != null) hint = "MERGE: DRAG ONTO THE SAME WEAPON WITH THE SAME NUMBER";
                else if (crafted == 0 && scrap >= Cost && state == GameState.Play && stateT > 6f) hint = "TAP A WEAPON CARD TO CRAFT IT";
                else if (FreeTile() < 0) hint = "DECK FULL: MERGE, OR DRAG A WEAPON OFF THE DECK TO RECYCLE IT";
            }
            if (hint != null && hintText.text != hint) hintText.text = hint;
            hintBg.gameObject.SetActive(hint != null);
            if (hintBg.gameObject.activeSelf) hintBg.rectTransform.localScale = Vector3.one * (1f + Mathf.Max(0f, Mathf.Sin(clock * 5f)) * 0.03f);

            if (bannerT > 0f)
            {
                bannerT -= dt;
                float a = Mathf.Clamp01(bannerT / 0.35f);
                float pop = 1f + Mathf.Max(0f, 1f - (2.0f - bannerT) * 4f) * 0.3f;
                bannerText.alpha = a; bannerSub.alpha = a;
                bannerText.rectTransform.localScale = Vector3.one * pop;
            }
            else { bannerText.alpha = 0f; bannerSub.alpha = 0f; }

            if (state == GameState.Title) { titleTap.alpha = 0.6f + Mathf.Sin(clock * 4f) * 0.4f; titleTap.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(clock * 4f) * 0.04f); }
            if (state == GameState.Over) { overTap.alpha = overT > 1f ? 0.6f + Mathf.Sin(clock * 4f) * 0.4f : 0f; overScreen.transform.localScale = Vector3.one * (1f + Mathf.Max(0f, 0.25f - overT) * 1.2f); }

            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i];
                f.age += dt;
                if (f.age >= f.life) { f.t.gameObject.SetActive(false); floatPool.Enqueue(f.t); floats.RemoveAt(i); continue; }
                var sp = cam.WorldToScreenPoint(f.world + Vector3.up * f.age * 1.6f);
                if (sp.z < 0) { f.t.alpha = 0; floats[i] = f; continue; }
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out var lp);
                f.t.rectTransform.anchoredPosition = lp;
                float k = f.age / f.life;
                f.t.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                f.t.rectTransform.localScale = Vector3.one * (k < 0.12f ? Mathf.Lerp(0.5f, 1.2f, k / 0.12f) : Mathf.Lerp(1.2f, 1f, Mathf.Clamp01((k - 0.12f) / 0.2f)));
                floats[i] = f;
            }
        }

        // ------------------------------------------------------------------ test hooks

        public string StateLine()
        {
            var lv = new System.Text.StringBuilder();
            for (int i = 0; i < grid.Length; i++) lv.Append(grid[i] == null ? "." : grid[i].level.ToString());
            return "state=" + state + " d=" + distance.ToString("0") + " hull=" + hull.ToString("0") + " scrap=" + scrap + " cost=" + Cost + " deck=" + DeckString() + " wave=" + wave + (inBreak ? "b" : "") + " q=" + waveQueue.Count + " enemies=" + enemies.Count + " kills=" + kills + " merges=" + merges + " town=" + town + " maxLv=" + maxLevel + " boarded=" + BoardedCount() + " kicks=" + kicks + " bombs=" + bombs.Count + " dodges=" + dodges + " hits=" + bombHits + " boss=" + (boss != null ? boss.hp.ToString("0") + "/" + boss.maxHp.ToString("0") : "-") + " last='" + lastEvent + "' fps=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("0");
        }

        public void TestMerge(int from, int to) { if (grid[from] != null && grid[to] != null) DropOn(grid[from], to); }
        public void Give(int n) { scrap += n; }
        public void SetWave(int t, int w)
        {
            foreach (var e in enemies) if (e.t) Destroy(e.t.gameObject);
            enemies.Clear(); bossActive = false; boss = null; bossHpFor = 0f;
            town = t; wave = w; waveQueue.Clear(); inBreak = true; breakT = 0.8f; distance = 220f * t + 60f * w + 20f;
        }
        public void Jump(float d) { distance = d; nextTownAt = (Mathf.Floor(d / TownEvery) + 1) * TownEvery; town = Mathf.FloorToInt(d / TownEvery); }
        public void SetDeck(string levels)
        {
            botDrag = null; dragging = null;
            for (int i = 0; i < grid.Length; i++) { if (grid[i] != null) Destroy(grid[i].root.gameObject); grid[i] = null; }
            for (int i = 0; i < Mathf.Min(levels.Length, grid.Length); i++)
            {
                char ch = levels[i];
                int ty = -1, l = 0;
                if (ch >= '1' && ch <= '7') { ty = 0; l = ch - '0'; }
                else if (ch >= 'a' && ch <= 'u') { int k = ch - 'a'; ty = k / 7; l = k % 7 + 1; }
                if (ty >= 0) { grid[i] = MakeCannon(ty, l, i); maxLevel = Mathf.Max(maxLevel, l); }
            }
        }
    }
}
