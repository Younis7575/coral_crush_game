using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EndlessRunner.EditorTools
{
    /// <summary>Generates every asset, prefab and the playable scene. Safe to run repeatedly: assets keep their GUIDs.</summary>
    public static class GameSceneBuilder
    {
        public const string Root = "Assets/_Game/", ScenePath = Root + "Scenes/CoralRush.unity";
        private static Material world, hero, particle, particleAdd, dust, sky, flora, bubbleFx, film, raysMat, solid, flowMat, laneMat; private static GameCatalog catalog;

        /// <summary>Asks first, because hand-made changes in generated assets would be lost.</summary>
        [MenuItem("Coral Rush/Build Game Scene")]
        public static void Menu() { if (EditorUtility.DisplayDialog("Build game scene", "This writes the scene, prefabs, materials and data assets again. Changes made to them by hand will be lost.", "Build", "Cancel")) BuildAll(); }
        /// <summary>Batch mode entry point.</summary>
        public static void BuildAll()
        {
            foreach (var d in new[] { "Scenes", "ScriptableObjects", "Prefabs/World", "Prefabs/Obstacles", "Prefabs/Items", "Prefabs/Characters", "Prefabs/Boards", "Prefabs/Pals", "Prefabs/Life", "Materials", "Animations", "Settings" }) Directory.CreateDirectory(Root + d);
            AssetDatabase.Refresh(); ImportSettings(); Materials(); Pipelines(); var ui = Theme(); Data(); Scene(ui); Player(); AssetDatabase.SaveAssets(); Debug.Log("CORAL RUSH BUILD OK");
        }

        // ---------- helpers ----------
        private static T Asset<T>(string path, Func<T> make) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a == null) { a = make(); AssetDatabase.CreateAsset(a, path); } return a; }
        private static T SO<T>(string name, Action<T> f) where T : ScriptableObject { var a = Asset(Root + "ScriptableObjects/" + name + ".asset", ScriptableObject.CreateInstance<T>); f(a); EditorUtility.SetDirty(a); return a; }
        private static T Load<T>(string path) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a == null) throw new FileNotFoundException("Missing asset " + path); return a; }
        private static void Set(Object o, params object[] kv)
        {
            var s = new SerializedObject(o);
            for (int i = 0; i < kv.Length; i += 2)
            {
                var p = s.FindProperty((string)kv[i]); if (p == null) throw new Exception(o.GetType().Name + " has no field " + kv[i]); var v = kv[i + 1];
                if (v is Object[] arr) { p.arraySize = arr.Length; for (int j = 0; j < arr.Length; j++) p.GetArrayElementAtIndex(j).objectReferenceValue = arr[j]; }
                else if (v is int[] ia) { p.arraySize = ia.Length; for (int j = 0; j < ia.Length; j++) p.GetArrayElementAtIndex(j).intValue = ia[j]; }
                else if (v is Object || v == null) p.objectReferenceValue = (Object)v; else if (v is bool b) p.boolValue = b; else if (v is int n) p.intValue = n; else if (v is float f) p.floatValue = f; else if (v is Enum e) p.intValue = Convert.ToInt32(e); else throw new Exception("Unsupported " + v.GetType());
            }
            s.ApplyModifiedPropertiesWithoutUndo();
        }
        private static Color C(string h) => UITheme.Hex(h);

        // ---------- import ----------
        private static void ImportSettings()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Root + "Art" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); var m = (ModelImporter)AssetImporter.GetAtPath(p); bool ch = p.Contains("/Characters/"), an = p.EndsWith("CR_Animations.fbx");
                m.materialImportMode = ModelImporterMaterialImportMode.None; m.importCameras = m.importLights = false; m.isReadable = false; m.importBlendShapes = false; m.animationType = ch ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None; m.importAnimation = an;
                if (ch) { m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; m.optimizeGameObjects = false; m.skinWeights = ModelImporterSkinWeights.Standard; }
                if (an)
                {
                    m.animationCompression = ModelImporterAnimationCompression.Optimal; m.animationRotationError = 0.05f; m.animationPositionError = 0.05f; m.SaveAndReimport(); var clips = m.defaultClipAnimations;
                    foreach (var c in clips) { c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1); c.loopTime = c.name.StartsWith("Run") || c.name is "Idle" or "Fall" or "Hoverboard" or "Jetpack" or "Swim"; }
                    m.clipAnimations = clips;
                }
                m.SaveAndReimport();
            }
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Art", Root + "UI/Sprites" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); if (!(AssetImporter.GetAtPath(p) is TextureImporter t)) continue; bool spr = p.Contains("/Sprites/"); string n = Path.GetFileNameWithoutExtension(p);
                t.textureType = spr ? TextureImporterType.Sprite : TextureImporterType.Default; bool pic = spr && (n.StartsWith("pic_") || n.StartsWith("char_") || n.StartsWith("skin_") || n.StartsWith("world_")), tile = n is "CR_Caustics" or "CR_Grain"; t.mipmapEnabled = tile || pic || spr && (n.StartsWith("ic_") || n == "fx_bubble"); t.textureCompression = pic || tile ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed; t.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.alphaIsTransparency = spr;
                if (spr) { t.spriteImportMode = SpriteImportMode.Single; int b = n == "ui_round" ? 46 : n == "ui_soft" ? 22 : n == "ui_shadow" ? 80 : n == "ui_frame" ? 38 : n is "ui_gloss" or "ui_shade" ? 46 : n == "ui_halo" ? 74 : 0; t.spriteBorder = new Vector4(b, b, b, b); var ts = new TextureImporterSettings(); t.ReadTextureSettings(ts); ts.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(ts); } else t.filterMode = tile ? FilterMode.Bilinear : FilterMode.Point;
                t.SaveAndReimport();
            }
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); var a = (AudioImporter)AssetImporter.GetAtPath(p); bool mus = p.Contains("/Music/"); var s = a.defaultSampleSettings; s.loadType = mus ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = mus ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = 0.6f; a.defaultSampleSettings = s; a.forceToMono = !mus; a.SaveAndReimport();
            }
        }

        private static void Materials()
        {
            var sh = Shader.Find("CoralRush/World"); Material Mk(string n, Shader s) { var m = Asset(Root + "Materials/" + n + ".mat", () => new Material(s)); m.shader = s; return m; }
            world = Mk("CR_World", sh); world.SetTexture("_BaseMap", Load<Texture2D>(Root + "Art/CR_World.png")); world.SetTexture("_GlowMap", Load<Texture2D>(Root + "Art/CR_World_Glow.png")); world.enableInstancing = true;
            hero = Mk("CR_Character", sh); hero.SetTexture("_BaseMap", Load<Texture2D>(Root + "Art/Characters/CR_Palette.png")); hero.SetTexture("_GlowMap", Load<Texture2D>(Root + "Art/Characters/CR_Glow.png")); hero.SetFloat("_GlowDay", 0.7f); hero.SetFloat("_GlowNight", 1.3f); hero.SetFloat("_Rim", 0.55f); hero.SetColor("_Tint", new Color(1.14f, 1.12f, 1.12f)); hero.SetFloat("_Gloss", 0.12f);
            sky = Mk("CR_Sky", Shader.Find("CoralRush/Sky"));
            flora = Moving("CR_Flora", new Vector4(0, 0, 0, 1)); film = Mk("CR_Shield", Shader.Find("CoralRush/Bubble")); film.SetColor("_Color", new Color(0.35f, 0.8f, 1f, 0.75f)); flowMat = Mk("CR_Flow", Shader.Find("CoralRush/Flow")); laneMat = Mk("CR_LaneWarning", flowMat.shader); laneMat.SetColor("_Tint", new Color(1f, 0.16f, 0.12f)); laneMat.SetFloat("_Lane", 1); EditorUtility.SetDirty(laneMat); solid = Moving("CR_Obstacle", Vector4.zero); solid.SetFloat("_Rim", 0.55f); solid.SetColor("_Tint", new Color(1.12f, 1.1f, 1.12f)); raysMat = Mk("CR_Rays", Shader.Find("CoralRush/Rays")); EditorUtility.SetDirty(film);
            particle = Mk("CR_Particle", Shader.Find("Universal Render Pipeline/Particles/Unlit")); particleAdd = Mk("CR_ParticleAdd", particle.shader); dust = Mk("CR_Dust", particle.shader); bubbleFx = Mk("CR_Bubbles", particle.shader);
            foreach (var m in new[] { particle, particleAdd, dust, bubbleFx })
            {
                bool add = m == particleAdd; m.SetTexture("_BaseMap", Load<Texture2D>(Root + "UI/Sprites/" + (m == particle ? "ui_circle" : m == bubbleFx ? "fx_bubble" : "ui_glow") + ".png")); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", add ? 2 : 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; EditorUtility.SetDirty(m);
            }
            foreach (var m in new[] { world, hero, sky }) EditorUtility.SetDirty(m);
        }

        /// <summary>World material whose vertices move: tail, pulse, wings, sway.</summary>
        private static Material Moving(string n, Vector4 motion) { var m = Asset(Root + "Materials/" + n + ".mat", () => new Material(world)); m.CopyPropertiesFromMaterial(world); m.shader = world.shader; m.enableInstancing = true; m.SetVector("_Motion", motion); EditorUtility.SetDirty(m); return m; }
        private static Material Outfit(string n) { if (n == "Original") return hero; var m = Asset(Root + "Materials/CR_Skin_" + n + ".mat", () => new Material(hero)); m.CopyPropertiesFromMaterial(hero); m.SetTexture("_BaseMap", Load<Texture2D>(Root + "Art/Characters/CR_Palette_" + n + ".png")); m.SetTexture("_GlowMap", Load<Texture2D>(Root + "Art/Characters/CR_Glow_" + n + ".png")); EditorUtility.SetDirty(m); return m; }
        private static Sprite Pic(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "UI/Sprites/" + n + ".png");

        private static void Pipelines()
        {
            var post = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); var names = new[] { "Low", "Medium", "High" }; var made = new UniversalRenderPipelineAsset[3];
            for (int i = 0; i < 3; i++)
            {
                var rd = Asset(Root + "Settings/Renderer_" + names[i] + ".asset", ScriptableObject.CreateInstance<UniversalRendererData>); rd.postProcessData = post; EditorUtility.SetDirty(rd); var a = made[i] = Asset(Root + "Settings/URP_" + names[i] + ".asset", () => UniversalRenderPipelineAsset.Create(rd));
                a.renderScale = new[] { 0.75f, 0.9f, 1f }[i]; a.msaaSampleCount = new[] { 1, 2, 4 }[i]; a.supportsHDR = i > 0; a.shadowDistance = new[] { 25f, 38f, 60f }[i]; a.shadowCascadeCount = 1; a.useSRPBatcher = true;
                Set(a, "m_MainLightShadowsSupported", i > 0, "m_MainLightShadowmapResolution", i == 2 ? 2048 : 1024, "m_SoftShadowsSupported", i == 2, "m_AdditionalLightsRenderingMode", 0); EditorUtility.SetDirty(a);
            }
            GraphicsSettings.defaultRenderPipeline = made[1]; var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var l = q.FindProperty("m_QualitySettings"); if (l.arraySize < 3) l.arraySize = 3; while (l.arraySize > 3) l.DeleteArrayElementAtIndex(l.arraySize - 1);
            for (int i = 0; i < 3; i++) { var e = l.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = names[i]; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = made[i]; e.FindPropertyRelative("vSyncCount").intValue = 0; e.FindPropertyRelative("skinWeights").intValue = 2; e.FindPropertyRelative("excludedTargetPlatforms").arraySize = 0; }
            q.FindProperty("m_CurrentQuality").intValue = 1; var per = q.FindProperty("m_PerPlatformDefaultQuality"); for (int i = 0; i < per.arraySize; i++) per.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 1; q.ApplyModifiedPropertiesWithoutUndo();
        }

        private static UITheme Theme()
        {
            string p = Root + "UI/Fonts/CR_Font.asset"; var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
            if (f == null)
            {
                f = TMP_FontAsset.CreateFontAsset(Load<Font>(Root + "UI/Fonts/Inter-SemiBold.ttf"), 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic); f.name = "CR_Font"; AssetDatabase.CreateAsset(f, p);
                f.material.name = "CR_Font Material"; AssetDatabase.AddObjectToAsset(f.material, f); f.atlasTexture.name = "CR_Font Atlas"; AssetDatabase.AddObjectToAsset(f.atlasTexture, f);
                f.TryAddCharacters(new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()) + "\u2019\u2013\u2026", out var missing); if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("Font misses " + missing); f.atlasPopulationMode = AtlasPopulationMode.Static; EditorUtility.SetDirty(f); EditorUtility.SetDirty(f.atlasTexture);
            }
            AssetDatabase.DeleteAsset(Root + "ScriptableObjects/UITheme.asset");
            return SO<UITheme>("UITheme", t => { t.font = f; t.sprites = AssetDatabase.FindAssets("t:Sprite", new[] { Root + "UI/Sprites" }).Select(g => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g))).ToArray(); });
        }

        // ---------- prefabs ----------
        private static GameObject Model(string path, Material m, Transform parent, bool shadows = true)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Root + "Art/" + path + ".fbx"), parent); foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { { var ms = new Material[Mathf.Max(1, r.sharedMaterials.Length)]; for (int i = 0; i < ms.Length; i++) ms[i] = i == 1 ? flora : m; r.sharedMaterials = ms; } r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; } return g;
        }
        private static GameObject Prefab(string path, Action<GameObject> build) { var g = new GameObject(Path.GetFileName(path)); build(g); var p = PrefabUtility.SaveAsPrefabAsset(g, Root + "Prefabs/" + path + ".prefab"); Object.DestroyImmediate(g); return p; }
        private static GameObject Obs(string name, CellType t, params Obstacle.Box[] b) => Prefab("Obstacles/" + (t == CellType.MovingVehicle ? "Moving_" : "") + name, g => { Model("Props/" + name, solid, g.transform); g.AddComponent<Obstacle>().Configure(t, b, null); });

        /// <summary>One state per clip. Running, landing and stumbling blend between clips by the real ground speed.</summary>
        private static AnimatorController Controller()
        {
            string p = Root + "Animations/Runner.controller"; var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(p); if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(p);
            foreach (var x in c.parameters.ToArray()) c.RemoveParameter(x); foreach (var n in new[] { "Speed", "Rate" }) c.AddParameter(new AnimatorControllerParameter { name = n, type = AnimatorControllerParameterType.Float, defaultFloat = n == "Speed" ? 11f : 1f });
            var sm = c.layers[0].stateMachine; foreach (var s in sm.states.ToArray()) sm.RemoveState(s.state); foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p).OfType<BlendTree>().ToArray()) Object.DestroyImmediate(o, true);
            var clips = AssetDatabase.LoadAllAssetsAtPath(Root + "Art/Characters/CR_Animations.fbx").OfType<AnimationClip>().Where(a => !a.name.StartsWith("__")).ToDictionary(a => a.name); int i = 0;
            AnimatorState State(string n, Motion m) { var s = sm.AddState(n, new Vector3(300 + i % 3 * 220, i++ / 3 * 60)); s.motion = m; s.writeDefaultValues = true; return s; }
            foreach (var set in new[] { "Run", "Land", "Stumble" })
            {
                var t = new BlendTree { name = set, blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(t, c);
                foreach (var k in clips.Keys.Where(k => k.StartsWith(set)).OrderBy(k => int.Parse(k.Substring(set.Length)))) t.AddChild(clips[k], int.Parse(k.Substring(set.Length)));
                var s = State(set, t); s.speedParameter = "Rate"; s.speedParameterActive = true;
            }
            foreach (var k in clips.Keys.Where(k => !char.IsDigit(k[k.Length - 1])).OrderBy(k => k)) { var s = State(k, clips[k]); if (k == "Idle") sm.defaultState = s; }
            EditorUtility.SetDirty(c); return c;
        }

        private static void Data()
        {
            var cfg = SO<GameplayConfig>("GameplayConfig", _ => { }); var eco = SO<EconomyConfig>("EconomyConfig", _ => { }); var ctl = Controller(); const Currency Co = Currency.Coins, Ge = Currency.Gems; const Rarity Cm = Rarity.Common, Ra = Rarity.Rare, Ep = Rarity.Epic, Le = Rarity.Legendary;
            var levels = new Dictionary<string, int> { ["guardian"] = 4, ["knight"] = 7, ["tariq"] = 5, ["koko"] = 9, ["skin_royal"] = 6, ["trail_neon"] = 5, ["comet"] = 5, ["orbit"] = 8, ["pal_ray"] = 4, ["pal_lantern"] = 7 };
            var perks = new Dictionary<string, (Perk, string)>
            {
                ["younis"] = (Perk.Flow, "The Rush meter fills 30% faster"), ["explorer"] = (Perk.Treasure, "Finds pearls more often"), ["neon"] = (Perk.NightEyes, "Sees further in the dark"), ["ninja"] = (Perk.Daring, "Close calls give 50% more points"), ["guardian"] = (Perk.Steady, "The first stumble of a run is forgiven"), ["knight"] = (Perk.Armoured, "Starts every run with a shield"),
                ["pearl"] = (Perk.Lustre, "Every pearl counts twice"), ["zaya"] = (Perk.Charger, "Power-ups last 15% longer"), ["rio"] = (Perk.Rider, "Boards last 25% longer"), ["nova"] = (Perk.Rhythm, "Coin streaks give double points"), ["tariq"] = (Perk.Engineer, "The jetpack flies 35% longer"), ["koko"] = (Perk.Tide, "Ocean currents last 25% longer"),
            };
            void Item(ShopItem i, string id, string n, string tag, Rarity ra, Currency cur, int price, string pic) { i.id = id; i.displayName = n; i.tagline = tag; i.rarity = ra; i.currency = cur; i.price = price; i.portrait = Pic(pic); i.unlockLevel = levels.TryGetValue(id, out int lv) ? lv : 1; }
            CharacterData Ch(string id, string file, string n, string tag, Rarity ra, Currency cur, int price, string col) => SO<CharacterData>("Character_" + file, c => { Item(c, id, n, tag, ra, cur, price, "char_" + file.ToLowerInvariant()); c.accent = C(col); (c.perk, c.perkText) = perks[id]; c.prefab = Prefab("Characters/" + file, g => { var m = Model("Characters/CR_" + file, hero, g.transform); var old = m.GetComponent<Animator>(); if (old != null) Object.DestroyImmediate(old); var rig = m.transform.Find("Rig"); /* clip paths are relative to the armature */ var a = rig.gameObject.AddComponent<Animator>(); a.runtimeAnimatorController = ctl; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; Set(g.AddComponent<CharacterVisual>(), "animator", a); }); });
            HoverboardData Bd(int i, string id, string n, string tag, Rarity ra, int price, string col) => SO<HoverboardData>("Board_" + n.Replace(" ", ""), b => { Item(b, id, n, tag, ra, Co, price, "pic_board_" + i); b.trail = C(col); b.prefab = Prefab("Boards/" + n.Replace(" ", ""), g => Model("Props/Board_" + i, world, g.transform)); });
            SkinData Sk(string key, string n, string tag, Rarity ra, Currency cur, int price, string col) => SO<SkinData>("Skin_" + key, x => { Item(x, "skin_" + key.ToLowerInvariant(), n, tag, ra, cur, price, "skin_" + key.ToLowerInvariant()); x.accent = C(col); x.material = Outfit(key); });
            TrailData Tr(string key, string n, string tag, Rarity ra, Currency cur, int price, string a, string b, float rate, float size) => SO<TrailData>("Trail_" + key, x => { Item(x, "trail_" + key, n, tag, ra, cur, price, "pic_trail_" + key); x.colorA = C(a); x.colorB = C(b); x.rate = rate; x.size = size; });
            ConsumableData Us(string id, string n, string tag, int price, string icon, string col) => SO<ConsumableData>("Item_" + id, x => { Item(x, id, n, tag, Cm, Co, price, "pic_" + id); x.icon = icon; x.color = C(col); });
            BundleData Bu(string id, string n, string tag, Rarity ra, Currency cur, int price, bool once, int coins, params (string id, int n)[] items) => SO<BundleData>("Bundle_" + id, x => { Item(x, "bundle_" + id, n, tag, ra, cur, price, "pic_bundle_" + id); x.icon = "ic_bundle"; x.color = C("FFC62E"); x.oneTime = once; x.coins = coins; x.items = items.Select(e => new BundleData.Entry { itemId = e.id, count = e.n }).ToArray(); });
            UpgradeData Up(string id, string n, string d, string icon, string col, string unit, float[] v, float cost = 1f) => SO<UpgradeData>("Upgrade_" + id, u => { u.id = id; u.displayName = n; u.description = d; u.icon = icon; u.color = C(col); u.unit = unit; u.values = v; u.costs = new[] { 400, 900, 1800, 3500, 6500, 11000 }.Select(x => (int)(x * cost)).ToArray(); });
            MissionData Go(string id, GoalPeriod per, StatType s, string d, int target, int reward, int gems = 0, int xp = 40) => SO<MissionData>("Goal_" + id, m => { m.id = id; m.period = per; m.stat = s; m.description = d; m.target = target; m.reward = reward; m.gems = gems; m.xp = xp; }); const GoalPeriod Da = GoalPeriod.Daily, We = GoalPeriod.Weekly, Li = GoalPeriod.Lifetime;
            Obstacle.Box Bx(float z, float hw, float len, float bot, float top, bool rp = false) => new Obstacle.Box { z = z, halfWidth = hw, length = len, bottom = bot, top = top, ramp = rp }; var veh = Bx(0, 1.05f, 9f, 0, 2.6f); var car = Bx(0, 0.95f, 4.2f, 0, 1.45f); var jump = Bx(0.05f, 0.95f, 0.5f, 0, 0.9f); var slide = Bx(0.1f, 1f, 0.4f, 1.02f, 2.4f); var block = Bx(0.1f, 0.95f, 1.4f, 0, 2.5f); var ramp = new[] { Bx(0, 1.05f, 5f, 0, 2.6f, true), Bx(5f, 1.05f, 9f, 0, 2.6f) };
            var swim = Moving("CR_Swim", new Vector4(0.16f, 0, 0, 0)); var shoal = Moving("CR_Shoal", new Vector4(0.05f, 0, 0, 0)); var pulse = Moving("CR_Pulse", new Vector4(0, 0.07f, 0, 0)); var wings = Moving("CR_Wings", new Vector4(0, 0, 0.13f, 0)); var made = new Dictionary<string, GameObject>();
            GameObject Li_(string n) { if (made.TryGetValue(n, out var done)) return done; return made[n] = Prefab("Life/" + n, g => { bool jelly = n.StartsWith("Jelly"), manta = n.StartsWith("Manta"), big = manta || n is "Shark" or "Turtle"; Model("Props/Life_" + n, jelly ? pulse : manta ? wings : n is "Shark" or "Angler" ? swim : n is "Turtle" or "Seahorse" ? world : shoal, g.transform, false); var c = g.AddComponent<Creature>(); c.speed = jelly ? 0.35f : n == "Shark" ? 3.4f : big ? 2.2f : n == "Seahorse" ? 0.4f : 1.8f; c.minSide = n == "Shark" ? 9 : manta ? 8.5f : jelly ? 5.5f : 6.2f; c.maxSide = big ? 17 : 13; c.minHeight = manta ? 6 : n == "Seahorse" ? 1.6f : jelly ? 3f : 2f; c.maxHeight = big ? 10 : jelly ? 9 : 7; c.bob = jelly ? 0.6f : 0.3f; c.turn = big ? 40 : 70; }); }
            CompanionData Pa(string id, string kind, string n, string tag, Rarity ra, Currency cur, int price, string col, float bob, float rate) => SO<CompanionData>("Pal_" + kind, x =>
            {
                Item(x, "pal_" + id, n, tag, ra, cur, price, "pic_pal_" + kind.ToLowerInvariant()); x.accent = C(col); x.bob = bob; x.bobRate = rate;
                x.prefab = Prefab("Pals/" + kind, g => { var m = Model("Props/Life_" + kind, kind.StartsWith("Jelly") ? pulse : kind.StartsWith("Manta") ? wings : kind is "Angler" ? swim : kind is "Turtle" or "Seahorse" ? world : shoal, g.transform, false); var bo = new Bounds(); bool first = true; foreach (var r in m.GetComponentsInChildren<Renderer>()) { if (first) bo = r.bounds; else bo.Encapsulate(r.bounds); first = false; } float k = 0.55f / Mathf.Max(bo.size.x, bo.size.y, bo.size.z); m.transform.localScale *= k; m.transform.localPosition = -bo.center * k; });
            });
            ThemeConfig Th(string key, string n, string tag, int lv, string top, string hor, string bot, string fog, float f0, float f1, string sun, float inten, Vector3 rot, string aS, string aE, string aG, float glow, float surface, float caus, float rays, string rayC, params string[] life) => SO<ThemeConfig>("World_" + key, t =>
            {
                t.id = key.ToLowerInvariant(); t.displayName = n; t.tagline = tag; t.unlockLevel = lv; t.portrait = Pic("world_" + t.id); t.music = Load<AudioClip>(Root + "Audio/Music/" + key + ".ogg"); t.skyTop = C(top); t.skyHorizon = C(hor); t.skyBottom = C(bot); t.fogColor = C(fog); t.fogStart = f0; t.fogEnd = f1; t.sunColor = C(sun); t.sunIntensity = inten; t.sunRotation = rot; t.ambientSky = C(aS); t.ambientEquator = C(aE); t.ambientGround = C(aG); t.glow = glow; t.surface = surface; t.caustics = caus; t.rays = rays; t.rayColor = C(rayC); (t.trait, t.traitText) = key switch { "Reef" => (WorldTrait.Bubbles, "Bubbles throw you high over the reef"), "City" => (WorldTrait.Falling, "Old pillars fall onto the road"), "Cave" => (WorldTrait.Crystals, "3 crystals turn obstacles into coins"), _ => (WorldTrait.Darkness, "Lanterns push back the dark") }; t.uiHue = key switch { "Reef" => -0.045f, "Cave" => 0.13f, "Abyss" => 0.045f, _ => 0f }; t.uiBrightness = key == "Abyss" ? 0.86f : 1f;
                t.segments = Enumerable.Range(1, 6).Select(i => Prefab("World/" + key + "_" + i, g => Model("Environments/Env_" + key + "_" + i, world, g.transform))).ToArray(); t.creatures = life.Select(Li_).ToArray();
                PrefabSet Ps(CellType c, string kind, int count, params Obstacle.Box[] b) => new PrefabSet { type = c, prefabs = Enumerable.Range(1, count).Select(i => Obs(kind + "_" + key + (count > 1 ? i.ToString() : ""), c, b)).ToArray() };
                t.obstacles = new[] { Ps(CellType.JumpBarrier, "Jump", 2, jump), Ps(CellType.SlideBarrier, "Slide", 2, slide), Ps(CellType.Block, "Block", 2, block), Ps(CellType.Vehicle, "Long", 2, veh), Ps(CellType.MovingVehicle, "Move", 2, car), Ps(CellType.RampVehicle, "Ramp", 1, ramp) };
            });
            Prefab("Items/Coin", g => Model("Props/Item_Coin", world, g.transform, false)); Prefab("Items/Gem", g => Model("Props/Item_Gem", world, g.transform, false));
            var pn = new[] { "Magnet", "Jetpack", "Boots", "X2", "Shield", "Boost" }; for (int i = 0; i < pn.Length; i++) { int k = i; Prefab("Items/Pickup_" + pn[i], g => { var m = Model("Props/Pick_" + pn[k], world, g.transform); m.transform.localScale = Vector3.one * 1.15f; var holder = new GameObject("Spin").transform; holder.SetParent(g.transform, false); m.transform.SetParent(holder, false); g.AddComponent<PowerUpPickup>().Configure((PowerUpType)k, holder); }); }
            var sn = new[] { "Ring", "Bubble", "Crystal", "Lantern", "Pearl" }; for (int i = 0; i < sn.Length; i++) { int k = i; Prefab("Items/Special_" + sn[i], g => { var h = new GameObject("Spin").transform; h.SetParent(g.transform, false); Model("Props/Sp_" + sn[k], world, h, k == 1); g.AddComponent<TrackSpecial>().Configure((SpecialKind)k, h); }); }
            catalog = SO<GameCatalog>("GameCatalog", c =>
            {
                c.gameplay = cfg; c.economy = eco;
                c.characters = new[] { Ch("younis", "Younis", "Younis", "Full-stack speedster", Cm, Co, 0, "FF9138"), Ch("explorer", "Explorer", "Coral Explorer", "Guide of the shining reef", Cm, Co, 0, "FF6F5E"), Ch("neon", "Neon", "Neon Diver", "Lights up the deepest night", Ra, Co, 1500, "4DFCFF"), Ch("ninja", "Ninja", "Aqua Ninja", "Silent as the current", Ra, Co, 3000, "1FB5AD"), Ch("guardian", "Guardian", "Ocean Guardian", "Keeper of the sunken city", Ep, Co, 5000, "2FA58A"), Ch("knight", "Knight", "Deep Sea Knight", "Armour forged in the abyss", Ep, Co, 8000, "8398BB"), Ch("pearl", "Pearl", "Pearl Hero", "Legendary light of the ocean", Le, Ge, 150, "F6F0FF"),
                    Ch("zaya", "Zaya", "Zaya", "Fearless courier", Cm, Co, 1200, "7A48C9"), Ch("rio", "Rio", "Rio", "Sunrise surfer", Cm, Co, 2500, "1FB5AD"), Ch("nova", "Nova", "Nova", "Synthwave DJ", Ra, Co, 6000, "45D6EE"), Ch("tariq", "Tariq", "Tariq", "Submarine inventor", Ra, Co, 12000, "FFC13B"), Ch("koko", "Koko", "Koko", "Dance queen of the tides", Ep, Co, 20000, "FF7FB0") };
                c.skins = new[] { Sk("Original", "Original", "The colours each hero was made for", Cm, Co, 0, "FF6F5E"), Sk("Midnight", "Midnight", "Deep blue with violet accents", Ra, Co, 2000, "7F6BFF"), Sk("Sunset", "Sunset", "Warm evening colours", Ra, Co, 3500, "FF7A45"), Sk("Royal", "Royal", "Purple and gold for champions", Ep, Co, 7500, "9B5FE0"), Sk("Lumen", "Living Light", "Glows in dark water", Le, Ge, 80, "39FFD0") };
                c.trails = new[] { Tr("bubbles", "Bubbles", "A cheerful stream of air", Cm, Co, 0, "E8FDFF", "7FEBFF", 16, 0.22f), Tr("petals", "Coral Petals", "Pink drops of the reef", Ra, Co, 1500, "FF8AD0", "FF5468", 22, 0.24f), Tr("gold", "Golden Wake", "Leaves treasure in the water", Ep, Co, 4000, "FFE27A", "FFB52E", 26, 0.22f), Tr("neon", "Neon Wake", "Electric colours of the abyss", Ep, Co, 6000, "3DFFD0", "8A5CFF", 30, 0.24f), Tr("pearl", "Pearl Dust", "Soft light for legends", Le, Ge, 60, "FFFFFF", "E3C8FF", 34, 0.26f) };
                c.boards = new[] { Bd(1, "tide", "Tide Rider", "30 s of protection from one crash", Cm, 0, "45D6EE"), Bd(2, "sunset", "Sunset Fin", "Classic surf shape", Cm, 1800, "FF9138"), Bd(3, "pulse", "Pulse Deck", "Hums with the music", Ra, 4500, "FF62B8"), Bd(4, "comet", "Comet", "Golden wings and a bright tail", Ep, 9000, "FFCB45"), Bd(5, "orbit", "Orbit One", "Technology from the deep", Le, 16000, "A77BFF") };
                c.companions = new[] { Pa("sunny", "Clown", "Sunny Bunch", "Small, brave and always together", Cm, Co, 900, "FF9138", 0.07f, 4.5f), Pa("puff", "Puff", "Rosie", "Curious about every new corner", Cm, Co, 1600, "FF7FB0", 0.09f, 3f), Pa("shelly", "Turtle", "Shelly", "Never in a hurry, never late", Ra, Co, 2800, "2FA58A", 0.08f, 2f), Pa("pip", "Seahorse", "Pip", "A tiny knight of the reef", Ra, Co, 3600, "FFB52E", 0.12f, 3.4f), Pa("mira", "JellyPink", "Mira", "Dances through the current", Ep, Co, 5500, "FF8AD0", 0.14f, 2.2f), Pa("ray", "MantaGlow", "Ray", "Draws light into the dark", Ep, Co, 9000, "3DFFD0", 0.1f, 2f), Pa("lantern", "Angler", "Lantern", "Knows the way in the deepest night", Le, Ge, 90, "8A5CFF", 0.08f, 2.4f) };
                c.consumables = new[] { Us(ItemId.Revive, "Revive", "Continue a run after a crash. Each revive in a run costs twice as many.", 500, "ic_heart", "FF5FC0"), Us(ItemId.BoardCharge, "Board charge", "Double tap in a run to ride for 30 seconds.", 300, "ic_board", "35D9F5"), Us(ItemId.HeadStart, "Head start", "Tap at the start of a run for an 8 second boost.", 400, "ic_bolt", "FF8F2A") };
                c.bundles = new[] { Bu("starter", "Starter pack", "3 board charges, 2 revives and 1 head start. One per player.", Ra, Co, 1200, true, 0, (ItemId.BoardCharge, 3), (ItemId.Revive, 2), (ItemId.HeadStart, 1)), Bu("diver", "Diver pack", "5 board charges, 5 revives and 5 head starts.", Ep, Ge, 60, false, 0, (ItemId.BoardCharge, 5), (ItemId.Revive, 5), (ItemId.HeadStart, 5)), Bu("treasure", "Treasure chest", "Exchange gems for 3,000 coins.", Ep, Ge, 40, false, 3000) };
                c.upgrades = new[] { Up("magnet", "Coin Magnet", "Magnet lasts longer", "ic_magnet", "FF5468", "s", new[] { 8f, 10, 12, 14, 17, 20, 24 }), Up(UpgradeId.MagnetRange, "Magnet Range", "Magnet reaches further", "ic_range", "35D9F5", "m", new[] { 12f, 14, 16, 18, 21, 24, 28 }, 0.8f), Up("jetpack", "Jetpack", "Jetpack flies longer", "ic_jet", "23C4B8", "s", new[] { 6f, 7, 8, 9.5f, 11, 13, 15 }), Up("boots", "Spring Boots", "Boots last longer", "ic_boot", "FFC62E", "s", new[] { 8f, 10, 12, 14, 17, 20, 24 }), Up("double", "Double Score", "Double score lasts longer", "ic_x2", "8450F5", "s", new[] { 8f, 10, 12, 14, 17, 20, 24 }), Up("shield", "Shield", "Shield waits longer for a crash", "ic_shield", "2388F2", "s", new[] { 10f, 12, 14, 17, 20, 24, 30 }), Up("boost", "Boost", "Boost lasts longer", "ic_bolt", "FF8F2A", "s", new[] { 3f, 3.5f, 4, 4.5f, 5, 5.5f, 6 }), Up(UpgradeId.StartBoost, "Starting Boost", "Begin every run with a boost", "ic_run", "45C93C", "s", new[] { 0f, 2, 3, 4, 5, 6, 7 }, 1.5f) };
                c.themes = new[] {
                    Th("Reef", "Coral Reef", "Warm light and dancing fish", 1, "8FF0FF", "2FB4D6", "0B5C86", "2FA8CC", 42, 150, "FFF0CC", 1.0f, new Vector3(48, -32, 0), "78BFD6", "4F93AE", "5C7F88", 0.15f, 0.8f, 0.9f, 0.55f, "BFF6FF", "Clown", "Tang", "Gold", "Turtle", "JellyPink", "Puff", "Manta", "Seahorse"),
                    Th("City", "Sunken City", "Palaces that forgot the sun", 3, "4FC0E8", "1C6FA6", "0A2F5C", "1D6C9E", 38, 140, "D6F1FF", 1.15f, new Vector3(44, 34, 0), "6FB0D8", "4C82AE", "46688A", 0.5f, 0.55f, 0.8f, 0.5f, "A8E4FF", "Shark", "Tang", "Manta", "JellyBlue", "Gold", "Turtle"),
                    Th("Cave", "Crystal Cave", "Where the rocks sing", 6, "3A1E78", "4A2596", "140A38", "3A1F7C", 32, 125, "E0C4FF", 0.8f, new Vector3(56, -20, 0), "8A68DA", "6547AE", "443280", 0.8f, 0.1f, 0.35f, 0.18f, "D08BFF", "JellyViolet", "JellyPink", "Glow", "MantaGlow"),
                    Th("Abyss", "Deep Abyss", "Only the brave come this far", 10, "0E3A6E", "0A2550", "030A1C", "0A2348", 28, 120, "9FCEFF", 0.65f, new Vector3(52, 26, 0), "4C78BC", "38588F", "24365E", 1f, 0.12f, 0.15f, 0.2f, "5FB8FF", "Angler", "JellyBlue", "JellyViolet", "Glow", "Shark", "MantaGlow") };
                c.missions = new[] { Go("d_coins", Da, StatType.Coins, "Collect {0} coins", 250, 250), Go("d_coins2", Da, StatType.Coins, "Collect {0} coins", 500, 400, 1, 60), Go("d_jump", Da, StatType.Jumps, "Jump {0} times", 40, 200), Go("d_slide", Da, StatType.Slides, "Slide {0} times", 30, 200), Go("d_dist", Da, StatType.Distance, "Travel {0} m", 3000, 300, 1, 60), Go("d_power", Da, StatType.PowerUps, "Use {0} power-ups", 6, 250), Go("d_runs", Da, StatType.Runs, "Start {0} runs", 5, 200), Go("d_board", Da, StatType.BoardsUsed, "Ride {0} hoverboards", 2, 300), Go("d_lane", Da, StatType.LaneSwitches, "Change lanes {0} times", 100, 200), Go("d_gems", Da, StatType.Gems, "Find {0} gems", 5, 250, 2), Go("d_clean", Da, StatType.CleanDistance, "Swim {0} m without a bump", 1000, 350, 1, 60), Go("d_combo", Da, StatType.Combo, "Collect {0} coins in a row", 30, 250), Go("d_close", Da, StatType.CloseCalls, "Dodge at the last moment {0} times", 12, 300, 1, 60), Go("d_rings", Da, StatType.Rings, "Swim through {0} rings", 25, 300, 1, 60), Go("d_pearl", Da, StatType.Pearls, "Find {0} pearls", 3, 250, 1, 50),
                    Go("w_coins", We, StatType.Coins, "Collect {0} coins", 4000, 1500, 5, 200), Go("w_dist", We, StatType.Distance, "Travel {0} m", 25000, 1800, 5, 250), Go("w_power", We, StatType.PowerUps, "Use {0} power-ups", 40, 1200, 4, 200), Go("w_jump", We, StatType.Jumps, "Jump {0} times", 300, 1000, 3, 150), Go("w_slide", We, StatType.Slides, "Slide {0} times", 200, 1000, 3, 150), Go("w_gems", We, StatType.Gems, "Find {0} gems", 30, 1200, 8, 200), Go("w_clean", We, StatType.CleanDistance, "Swim {0} m without a bump", 2500, 1500, 6, 250), Go("w_runs", We, StatType.Runs, "Start {0} runs", 25, 1000, 3, 150), Go("w_escape", We, StatType.Escapes, "Escape the shark {0} times", 8, 1500, 5, 250), Go("w_flow", We, StatType.Flows, "Start {0} Ocean Rushes", 12, 1400, 5, 200), Go("w_rings", We, StatType.Rings, "Swim through {0} rings", 200, 1400, 5, 200) };
                c.achievements = new[] { Go("a_coins", Li, StatType.Coins, "Collect {0} coins in total", 5000, 1500, 10, 200), Go("a_coins2", Li, StatType.Coins, "Collect {0} coins in total", 50000, 6000, 40, 800), Go("a_dist", Li, StatType.Distance, "Travel {0} m in total", 50000, 2500, 15, 300), Go("a_dist2", Li, StatType.Distance, "Travel {0} m in total", 300000, 8000, 50, 1000), Go("a_jump", Li, StatType.Jumps, "Jump {0} times in total", 1000, 1500, 10, 200), Go("a_slide", Li, StatType.Slides, "Slide {0} times in total", 750, 1500, 10, 200), Go("a_power", Li, StatType.PowerUps, "Use {0} power-ups in total", 100, 2000, 10, 200), Go("a_runs", Li, StatType.Runs, "Start {0} runs in total", 100, 2000, 15, 300), Go("a_gems", Li, StatType.Gems, "Find {0} gems in total", 200, 2000, 25, 400), Go("a_clean", Li, StatType.CleanDistance, "Swim {0} m without a bump", 4000, 3000, 20, 500), Go("a_combo", Li, StatType.Combo, "Collect {0} coins in a row", 100, 2500, 15, 400), Go("a_board", Li, StatType.BoardsUsed, "Ride {0} hoverboards in total", 50, 1500, 10, 200), Go("a_close", Li, StatType.CloseCalls, "Dodge at the last moment {0} times", 500, 2500, 15, 400), Go("a_rings", Li, StatType.Rings, "Swim through {0} rings", 1000, 2500, 15, 400), Go("a_escape", Li, StatType.Escapes, "Escape the shark {0} times", 50, 3000, 20, 500), Go("a_pearl", Li, StatType.Pearls, "Find {0} pearls", 100, 3000, 25, 500) };
            });
        }

        // ---------- scene ----------
        private static ParticleSystem Fx(Transform parent, string n, Material m, Color a, Color b, float life, float speed, float size, float gravity, float radius, ParticleSystemShapeType shape, float rate = 0, bool local = false, float stretch = 0)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var x = p.main; x.playOnAwake = false; x.loop = rate > 0; x.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life); x.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed); x.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size); x.startColor = new ParticleSystem.MinMaxGradient(a, b); x.gravityModifier = gravity; x.maxParticles = 160; x.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            var e = p.emission; e.rateOverTime = rate; var s = p.shape; s.shapeType = shape; s.radius = radius; if (shape == ParticleSystemShapeType.Cone) s.angle = 14; var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; if (stretch > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = stretch; r.velocityScale = 0.05f; } return p;
        }

        private static GameObject ShieldBubble(Transform parent) { var h = new GameObject("Shield"); h.transform.SetParent(parent, false); h.transform.localPosition = new Vector3(0, 0.9f, 0); Model("Props/Fx_Sphere", film, h.transform, false).transform.localScale = new Vector3(0.95f, 1.12f, 0.95f); return h; }
        /// <summary>Slanted light shafts that repeat every 40 m.</summary>
        private static Mesh RayMesh()
        {
            var rng = new System.Random(4); float R(float a, float b) => a + (b - a) * (float)rng.NextDouble(); var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < 9; i++) { float x = (i % 2 == 0 ? 1 : -1) * R(2.5f, 15), z = i * 4.4f + R(0, 3), w = R(0.9f, 2.4f), lean = R(3, 6); int n = v.Count; v.AddRange(new[] { new Vector3(x - w, -1, z), new Vector3(x + w, -1, z), new Vector3(x + w * 0.6f + lean, 17, z + 4), new Vector3(x - w * 0.6f + lean, 17, z + 4) }); u.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }); t.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 }); }
            var m = Asset(Root + "Settings/SunRays.asset", () => new Mesh()); m.Clear(); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); EditorUtility.SetDirty(m); return m;
        }

        private static void Scene(UITheme uiTheme)
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); GameObject P(string p) => Load<GameObject>(Root + "Prefabs/" + p + ".prefab"); Object[] Ps(params string[] n) => n.Select(x => (Object)P(x)).ToArray();
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.72f; sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.3f; RenderSettings.sun = sun; RenderSettings.skybox = sky;
            var cg = new GameObject("Main Camera") { tag = "MainCamera" }; var cam = cg.AddComponent<Camera>(); cam.nearClipPlane = 0.2f; cam.farClipPlane = 230; cg.AddComponent<AudioListener>(); var rig = cg.AddComponent<CameraRig>(); cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var prof = Asset(Root + "Settings/PostProfile.asset", ScriptableObject.CreateInstance<VolumeProfile>); T Fxp<T>() where T : VolumeComponent { if (!prof.TryGet(out T t)) { t = prof.Add<T>(true); AssetDatabase.AddObjectToAsset(t, prof); } return t; }
            var bl = Fxp<Bloom>(); bl.threshold.Override(1.0f); bl.intensity.Override(0.55f); bl.scatter.Override(0.6f); var vg = Fxp<Vignette>(); vg.intensity.Override(0.2f); vg.smoothness.Override(0.5f); var ca = Fxp<ColorAdjustments>(); ca.saturation.Override(10); ca.contrast.Override(7); EditorUtility.SetDirty(prof); foreach (var c in prof.components) EditorUtility.SetDirty(c); var vol = new GameObject("Post").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;

            var pg = new GameObject("Player"); var player = pg.AddComponent<PlayerController>(); var vis = new GameObject("Visual").transform; vis.SetParent(pg.transform, false); var board = new GameObject("Board").transform; board.SetParent(vis, false); board.localPosition = new Vector3(0, -0.12f, 0);
            GameObject Gear(string n, Vector3 at) { var h = new GameObject(n); h.transform.SetParent(vis, false); h.transform.localPosition = at; Model("Props/" + n, world, h.transform); return h; }
            Set(player, "visualRoot", vis, "boardRoot", board, "jetpackModel", Gear("Gear_Jetpack", new Vector3(0, 1.08f, -0.24f)), "bootsModel", Gear("Gear_Boot", new Vector3(-0.105f, 0.34f, 0.03f)), "bootsModelRight", Gear("Gear_Boot", new Vector3(0.105f, 0.34f, 0.03f)), "magnetModel", Gear("Gear_Magnet", new Vector3(0.40f, 0.66f, 0.05f)), "shieldModel", ShieldBubble(vis));
            var ch = new GameObject("Chaser"); var chaser = ch.AddComponent<ChaserController>(); var dm = new GameObject("Model").transform; dm.SetParent(ch.transform, false); Model("Props/Chaser_Shark", Moving("CR_Swim", new Vector4(0.16f, 0, 0, 0)), dm); dm.localScale = Vector3.one * 0.8f; Set(chaser, "model", dm);

            var hg = new GameObject("SharkHunt"); var hunt = hg.AddComponent<SharkHunt>(); var hs = new Object[3]; var hw = new Object[3];
            for (int i = 0; i < 3; i++) { var s = new GameObject("Shark" + i).transform; s.SetParent(hg.transform, false); Model("Props/Life_Shark", Moving("CR_Hunter", new Vector4(0.2f, 0, 0, 0)), s); s.gameObject.SetActive(false); hs[i] = s; var w = new GameObject("Lane" + i).transform; w.SetParent(hg.transform, false); Model("Props/Fx_Lane", laneMat, w, false); w.gameObject.SetActive(false); hw[i] = w; }
            Set(hunt, "sharks", hs, "warnings", hw); hg.SetActive(false); var tg = new GameObject("CurrentTunnel"); var tunnel = tg.AddComponent<CurrentTunnel>(); var tr = Model("Props/Fx_Tunnel", flowMat, tg.transform, false).GetComponentInChildren<Renderer>(); tr.enabled = false; tr.receiveShadows = false; Set(tunnel, "tunnel", tr);
            var sys = new GameObject("Systems"); var pal = new GameObject("Companion").AddComponent<CompanionSwimmer>(); var pool = new GameObject("Pool").AddComponent<ObjectPool>(); var input = sys.AddComponent<InputReader>(); Set(input, "config", catalog.gameplay); var track = sys.AddComponent<TrackSpawner>(); Set(track, "pool", pool, "coinPrefab", P("Items/Coin"), "gemPrefab", P("Items/Gem"), "pickupPrefabs", Ps("Items/Pickup_Magnet", "Items/Pickup_Jetpack", "Items/Pickup_Boots", "Items/Pickup_X2", "Items/Pickup_Shield", "Items/Pickup_Boost"), "specialPrefabs", Ps("Items/Special_Ring", "Items/Special_Bubble", "Items/Special_Crystal", "Items/Special_Lantern", "Items/Special_Pearl"), "pickupWeights", new[] { 26, 12, 18, 18, 16, 10 });
            var life = sys.AddComponent<AmbientLife>(); Set(life, "pool", pool); var rayRoot = new GameObject("SunRays").transform; var rayMesh = RayMesh(); for (int i = 0; i < 4; i++) { var rg = new GameObject("Rays" + i); rg.transform.SetParent(rayRoot, false); rg.transform.localPosition = new Vector3(0, 0, i * 40); rg.AddComponent<MeshFilter>().sharedMesh = rayMesh; var rr = rg.AddComponent<MeshRenderer>(); rr.sharedMaterial = raysMat; rr.shadowCastingMode = ShadowCastingMode.Off; rr.receiveShadows = false; }
            var themes = sys.AddComponent<ThemeDirector>(); Set(themes, "sun", sun, "sky", sky, "causticMap", Load<Texture2D>(Root + "Art/CR_Caustics.png"), "grainMap", Load<Texture2D>(Root + "Art/CR_Grain.png"), "rays", rayRoot);

            var vg2 = new GameObject("Vfx"); var vfx = vg2.AddComponent<VfxManager>(); var t0 = vg2.transform; Color W(string h, float al = 1) { var c = C(h); c.a = al; return c; } const ParticleSystemShapeType Sp = ParticleSystemShapeType.Sphere, He = ParticleSystemShapeType.Hemisphere, Co = ParticleSystemShapeType.Cone;
            var fx = new (VfxId id, ParticleSystem p, int n)[] { (VfxId.Coin, Fx(t0, "Coin", particleAdd, W("FFE27A"), W("FFB52E"), 0.45f, 3.4f, 0.34f, 0.3f, 0.15f, Sp), 7), (VfxId.PowerUp, Fx(t0, "PowerUp", particleAdd, W("7FF5FF"), W("FF8AD0"), 0.9f, 6.5f, 0.55f, 0.1f, 0.4f, Sp), 34), (VfxId.BoardOn, Fx(t0, "BoardOn", particleAdd, W("45D6EE"), W("FFFFFF"), 0.6f, 5, 0.45f, 0, 0.5f, He), 24), (VfxId.BoardBreak, Fx(t0, "BoardBreak", particle, W("23C4B8"), W("FFCB45"), 1f, 8, 0.3f, 2.2f, 0.4f, Sp), 34), (VfxId.Land, Fx(t0, "Land", dust, W("FFFFFF", 0.55f), W("E8DCD0", 0.4f), 0.5f, 2.6f, 0.8f, -0.05f, 0.3f, He), 9), (VfxId.Step, Fx(t0, "Step", dust, W("FFFFFF", 0.4f), W("E8DCD0", 0.3f), 0.4f, 0.9f, 0.5f, -0.05f, 0.08f, He), 2), (VfxId.Crash, Fx(t0, "Crash", particle, W("FFFFFF"), W("FF6F5E"), 0.8f, 7, 0.42f, 1.2f, 0.3f, Sp), 32), (VfxId.Gem, Fx(t0, "Gem", particleAdd, W("FF8AD0"), W("FFFFFF"), 0.7f, 5, 0.42f, 0.2f, 0.2f, Sp), 16), (VfxId.ShieldBreak, Fx(t0, "ShieldBreak", bubbleFx, W("BFF6FF"), W("5FB8FF"), 0.9f, 7, 0.5f, -0.1f, 0.8f, Sp), 40), (VfxId.Celebrate, Fx(t0, "Celebrate", particle, W("FF6F5E"), W("FFCB45"), 1.4f, 7, 0.22f, 1.3f, 0.6f, He), 46) };
            var vs = new SerializedObject(vfx); var va = vs.FindProperty("entries"); va.arraySize = fx.Length; for (int i = 0; i < fx.Length; i++) { var e = va.GetArrayElementAtIndex(i); e.FindPropertyRelative("id").intValue = (int)fx[i].id; e.FindPropertyRelative("system").objectReferenceValue = fx[i].p; e.FindPropertyRelative("count").intValue = fx[i].n; } vs.ApplyModifiedPropertiesWithoutUndo();
            var jet = Fx(vis, "JetFlames", particleAdd, W("FFD25E"), W("FF6F3C"), 0.35f, 7, 0.42f, 0, 0.12f, Co, 70); jet.transform.localPosition = new Vector3(0, 0.75f, -0.45f); jet.transform.localRotation = Quaternion.Euler(125, 0, 0); var trail = Fx(vis, "BoardTrail", particleAdd, Color.cyan, Color.white, 0.55f, 0.5f, 0.42f, 0, 0.18f, Co, 45); trail.transform.localPosition = new Vector3(0, -0.1f, -0.8f); trail.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var lines = Fx(cg.transform, "SpeedLines", particleAdd, W("FFFFFF", 0.32f), W("BFF4FF", 0.2f), 0.5f, 34, 0.05f, 0, 5.2f, ParticleSystemShapeType.Circle, 26, true, 26); lines.transform.localPosition = new Vector3(0, 0, 19); lines.transform.localRotation = Quaternion.Euler(0, 180, 0); var lsh = lines.shape; lsh.radiusThickness = 0.25f; lsh.arcMode = ParticleSystemShapeMultiModeValue.Random; var lv = lines.velocityOverLifetime; lv.enabled = true; lv.space = ParticleSystemSimulationSpace.Local; lv.z = 34; var lm = lines.main; lm.startSpeed = 0.01f; var run = Fx(vis, "RunTrail", bubbleFx, W("E8FDFF"), W("7FEBFF"), 1.3f, 0.7f, 0.22f, -0.06f, 0.22f, Sp, 16); run.transform.localPosition = new Vector3(0, 0.7f, -0.25f); var bst = Fx(vis, "BoostTrail", particleAdd, W("FFD25E"), W("35D9F5"), 0.4f, 9, 0.5f, 0, 0.3f, Co, 80, false, 3); bst.transform.localPosition = new Vector3(0, 0.8f, -0.4f); bst.transform.localRotation = Quaternion.Euler(0, 180, 0);
            ParticleSystem Water(string n, Material m, Color a, Color b, float lifeTime, float size, float rise, float rate) { var w = Fx(cg.transform, n, m, a, b, lifeTime, 0.3f, size, rise, 1, ParticleSystemShapeType.Box, rate); w.transform.localPosition = new Vector3(0, 0, 17); var sh = w.shape; sh.scale = new Vector3(20, 11, 30); var mn = w.main; mn.playOnAwake = true; mn.maxParticles = 260; mn.prewarm = true; return w; }
            Set(vfx, "jetFlames", jet, "speedLines", lines, "boardTrail", trail, "runTrail", run, "boostTrail", bst, "water", new Object[] { Water("Bubbles", bubbleFx, W("FFFFFF", 0.8f), W("BFF6FF", 0.5f), 4.5f, 0.24f, -0.05f, 16), Water("Plankton", dust, W("FFFFFF", 0.55f), W("9FF5E0", 0.35f), 5, 0.09f, 0, 40) });

            var audio = new GameObject("Audio").AddComponent<AudioManager>(); var aso = new SerializedObject(audio); var ae = aso.FindProperty("entries"); var ids = (SoundId[])Enum.GetValues(typeof(SoundId)); ae.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++) { var clips = ids[i] == SoundId.Footstep ? new[] { "Footstep1", "Footstep2", "Footstep3" } : new[] { ids[i].ToString() }; var e = ae.GetArrayElementAtIndex(i); e.FindPropertyRelative("id").intValue = (int)ids[i]; e.FindPropertyRelative("volume").floatValue = ids[i] switch { SoundId.Footstep => 0.22f, SoundId.Coin => 0.42f, SoundId.LaneChange => 0.3f, SoundId.Land => 0.4f, SoundId.Slide => 0.5f, SoundId.Jump => 0.5f, SoundId.Click => 0.5f, SoundId.Ring => 0.55f, SoundId.CloseCall => 0.5f, SoundId.Warning => 0.6f, SoundId.Pillar => 0.45f, _ => 0.75f }; e.FindPropertyRelative("pitchJitter").floatValue = ids[i] is SoundId.Coin or SoundId.Combo or SoundId.Reward or SoundId.Ring or SoundId.Crystal or SoundId.CloseCall ? 0 : 0.05f; var cp = e.FindPropertyRelative("clips"); cp.arraySize = clips.Length; for (int j = 0; j < clips.Length; j++) cp.GetArrayElementAtIndex(j).objectReferenceValue = Load<AudioClip>(Root + "Audio/Sfx/" + clips[j] + ".wav"); }
            aso.ApplyModifiedPropertiesWithoutUndo(); Set(audio, "menuMusic", Load<AudioClip>(Root + "Audio/Music/Menu.ogg"));
            var quality = sys.AddComponent<QualityManager>(); var qs = new SerializedObject(quality); qs.FindProperty("view").objectReferenceValue = cam; qs.FindProperty("vfx").objectReferenceValue = vfx; qs.FindProperty("life").objectReferenceValue = life; qs.FindProperty("themes").objectReferenceValue = themes; var qt = qs.FindProperty("tiers"); qt.arraySize = 3; for (int i = 0; i < 3; i++) { qt.GetArrayElementAtIndex(i).FindPropertyRelative("postProcessing").boolValue = i > 0; qt.GetArrayElementAtIndex(i).FindPropertyRelative("particleDensity").floatValue = new[] { 0.5f, 0.8f, 1f }[i]; qt.GetArrayElementAtIndex(i).FindPropertyRelative("animals").intValue = new[] { 4, 8, 12 }[i]; qt.GetArrayElementAtIndex(i).FindPropertyRelative("sunRays").boolValue = i > 0; } qs.ApplyModifiedPropertiesWithoutUndo();
            var gm = sys.AddComponent<GameManager>(); Set(gm, "catalog", catalog, "input", input, "player", player, "companion", pal, "track", track, "chaser", chaser, "hunt", hunt, "tunnel", tunnel, "cameraRig", rig, "themes", themes, "life", life, "vfx", vfx, "audioManager", audio, "quality", quality);
            var ug = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); var cv = ug.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1; var cs = ug.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1080, 1920); cs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; Set(ug.AddComponent<UIManager>(), "game", gm, "theme", uiTheme);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)); EditorSceneManager.SaveScene(sc, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void Player()
        {
            PlayerSettings.companyName = "Coral Rush Studio"; PlayerSettings.productName = "Coral Rush"; PlayerSettings.bundleVersion = "3.0.0"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; var a = NamedBuildTarget.Android; PlayerSettings.SetApplicationIdentifier(a, "com.coralrush.runner"); var ico = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/Icon/AppIcon.png"); if (ico != null) { var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Unknown, IconKind.Any); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, Enumerable.Repeat(ico, Mathf.Max(1, sizes.Length)).ToArray(), IconKind.Any); } PlayerSettings.SetScriptingBackend(a, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(a, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36; PlayerSettings.Android.bundleVersionCode = 4; PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); ps.FindProperty("activeInputHandler").intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
