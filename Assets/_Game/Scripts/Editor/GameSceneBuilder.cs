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
        private static Material world, hero, particle, particleAdd, dust, sky; private static GameCatalog catalog;

        /// <summary>Menu entry and batch mode entry point.</summary>
        [MenuItem("Coral Rush/Build Game Scene")]
        public static void BuildAll()
        {
            foreach (var d in new[] { "Scenes", "ScriptableObjects", "Prefabs/World", "Prefabs/Obstacles", "Prefabs/Items", "Prefabs/Characters", "Prefabs/Boards", "Materials", "Animations", "Settings" }) Directory.CreateDirectory(Root + d);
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
                    m.animationCompression = ModelImporterAnimationCompression.Optimal; m.SaveAndReimport(); var clips = m.defaultClipAnimations;
                    foreach (var c in clips) { c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1); c.loopTime = c.name is "Idle" or "Run" or "Fall" or "Hoverboard" or "Jetpack"; if (c.name == "Run") c.events = new[] { new AnimationEvent { functionName = "Footstep", time = 0.02f }, new AnimationEvent { functionName = "Footstep", time = 0.52f } }; }
                    m.clipAnimations = clips;
                }
                m.SaveAndReimport();
            }
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Art", Root + "UI/Sprites" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); if (!(AssetImporter.GetAtPath(p) is TextureImporter t)) continue; bool spr = p.Contains("/Sprites/"); string n = Path.GetFileNameWithoutExtension(p);
                t.textureType = spr ? TextureImporterType.Sprite : TextureImporterType.Default; t.mipmapEnabled = spr && n.StartsWith("ic_"); t.textureCompression = TextureImporterCompression.Uncompressed; t.wrapMode = TextureWrapMode.Clamp; t.alphaIsTransparency = spr;
                if (spr) { t.spriteImportMode = SpriteImportMode.Single; int b = n == "ui_round" ? 46 : n == "ui_soft" ? 22 : n == "ui_shadow" ? 80 : 0; t.spriteBorder = new Vector4(b, b, b, b); var ts = new TextureImporterSettings(); t.ReadTextureSettings(ts); ts.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(ts); } else t.filterMode = FilterMode.Point;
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
            hero = Mk("CR_Character", sh); hero.SetTexture("_BaseMap", Load<Texture2D>(Root + "Art/Characters/CR_Palette.png")); hero.SetTexture("_GlowMap", Texture2D.blackTexture); hero.SetFloat("_Rim", 0.55f); hero.SetColor("_Tint", new Color(1.14f, 1.12f, 1.12f)); hero.SetFloat("_Gloss", 0.12f);
            sky = Mk("CR_Sky", Shader.Find("CoralRush/Sky"));
            particle = Mk("CR_Particle", Shader.Find("Universal Render Pipeline/Particles/Unlit")); particleAdd = Mk("CR_ParticleAdd", particle.shader); dust = Mk("CR_Dust", particle.shader);
            foreach (var m in new[] { particle, particleAdd, dust })
            {
                bool add = m == particleAdd; m.SetTexture("_BaseMap", Load<Texture2D>(Root + "UI/Sprites/" + (m == particle ? "ui_circle" : "ui_glow") + ".png")); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", add ? 2 : 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; EditorUtility.SetDirty(m);
            }
            foreach (var m in new[] { world, hero, sky }) EditorUtility.SetDirty(m);
        }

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
            return SO<UITheme>("UITheme", t => { t.font = f; t.sprites = AssetDatabase.FindAssets("t:Sprite", new[] { Root + "UI/Sprites" }).Select(g => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g))).ToArray(); });
        }

        // ---------- prefabs ----------
        private static GameObject Model(string path, Material m, Transform parent, bool shadows = true)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Root + "Art/" + path + ".fbx"), parent); foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; } return g;
        }
        private static GameObject Prefab(string path, Action<GameObject> build) { var g = new GameObject(Path.GetFileName(path)); build(g); var p = PrefabUtility.SaveAsPrefabAsset(g, Root + "Prefabs/" + path + ".prefab"); Object.DestroyImmediate(g); return p; }
        private static GameObject Obs(string name, CellType t, params Obstacle.Box[] b) => Prefab("Obstacles/" + (t == CellType.MovingVehicle ? "Moving_" : "") + name, g => { Model("Props/" + name, world, g.transform); g.AddComponent<Obstacle>().Configure(t, b, null); });

        private static AnimatorController Controller()
        {
            string p = Root + "Animations/Runner.controller"; var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(p); if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(p); foreach (var x in c.parameters.ToArray()) c.RemoveParameter(x); c.AddParameter(new AnimatorControllerParameter { name = "RunSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var sm = c.layers[0].stateMachine; foreach (var s in sm.states.ToArray()) sm.RemoveState(s.state); int i = 0;
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(Root + "Art/Characters/CR_Animations.fbx").OfType<AnimationClip>().Where(a => !a.name.StartsWith("__")))
            {
                var s = sm.AddState(clip.name, new Vector3(300 + i % 3 * 220, i++ / 3 * 60)); s.motion = clip; s.writeDefaultValues = true; if (clip.name == "Run") { s.speedParameter = "RunSpeed"; s.speedParameterActive = true; } if (clip.name == "Idle") sm.defaultState = s;
            }
            EditorUtility.SetDirty(c); return c;
        }

        private static void Data()
        {
            var cfg = SO<GameplayConfig>("GameplayConfig", _ => { }); var ctl = Controller();
            CharacterData Ch(string id, string n, string tag, int price, string col) => SO<CharacterData>("Character_" + n, c => { c.id = id; c.displayName = n; c.tagline = tag; c.price = price; c.accent = C(col); c.prefab = Prefab("Characters/" + n, g => { var m = Model("Characters/CR_" + n, hero, g.transform); var old = m.GetComponent<Animator>(); if (old != null) Object.DestroyImmediate(old); var rig = m.transform.Find("Rig"); /* clip paths are relative to the armature */ var a = rig.gameObject.AddComponent<Animator>(); a.runtimeAnimatorController = ctl; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; rig.gameObject.AddComponent<AnimationEventRelay>(); Set(g.AddComponent<CharacterVisual>(), "animator", a); }); });
            HoverboardData Bd(int i, string id, string n, int price, string col) => SO<HoverboardData>("Board_" + n.Replace(" ", ""), b => { b.id = id; b.displayName = n; b.price = price; b.trail = C(col); b.prefab = Prefab("Boards/" + n.Replace(" ", ""), g => Model("Props/Board_" + i, world, g.transform)); });
            UpgradeData Up(PowerUpType t, string n, string d, string col) => SO<UpgradeData>("Upgrade_" + t, u => { u.type = t; u.displayName = n; u.description = d; u.color = C(col); if (t == PowerUpType.Jetpack) u.durations = new[] { 6f, 7f, 8f, 9.5f, 11f, 13f, 15f }; });
            MissionData Go(string id, StatType s, string d, int target, int reward) => SO<MissionData>("Goal_" + id, m => { m.id = id; m.stat = s; m.description = d; m.target = target; m.reward = reward; });
            ThemeConfig Th(string key, string n, string top, string hor, string bot, string fog, string sun, float inten, Vector3 rot, string aS, string aE, string aG, float stars = 0, float clouds = 0.6f, float f0 = 55, float f1 = 160) => SO<ThemeConfig>("Theme_" + key, t =>
            {
                t.displayName = n; t.skyTop = C(top); t.skyHorizon = C(hor); t.skyBottom = C(bot); t.fogColor = C(fog); t.sunColor = C(sun); t.sunIntensity = inten; t.sunRotation = rot; t.ambientSky = C(aS); t.ambientEquator = C(aE); t.ambientGround = C(aG); t.stars = stars; t.clouds = clouds; t.fogStart = f0; t.fogEnd = f1;
                t.segments = Enumerable.Range(1, 3).Select(i => Prefab("World/" + key + "_" + i, g => Model("Environments/Env_" + key + "_" + i, world, g.transform))).ToArray();
            });
            Obstacle.Box Bx(float z, float hw, float len, float bot, float top, bool ramp = false) => new Obstacle.Box { z = z, halfWidth = hw, length = len, bottom = bot, top = top, ramp = ramp }; var veh = Bx(0, 1.05f, 9f, 0, 2.6f); var car = Bx(0, 0.95f, 4.2f, 0, 1.45f); var jump = Bx(0.05f, 0.95f, 0.5f, 0, 0.9f); var slide = Bx(0.1f, 1f, 0.4f, 1.02f, 2.4f); var block = Bx(0.1f, 0.95f, 1.4f, 0, 2.5f); var ramp = new[] { Bx(0, 1.05f, 5f, 0, 2.6f, true), Bx(5f, 1.05f, 9f, 0, 2.6f) };
            foreach (var n in new[] { "A", "B", "C" }) { Obs("Obs_Jump" + n, CellType.JumpBarrier, jump); Obs("Obs_Slide" + n, CellType.SlideBarrier, slide); Obs("Obs_Block" + n, CellType.Block, block); }
            foreach (var n in new[] { "BusCoral", "BusTurq", "Truck", "TruckPurple", "Tram" }) Obs("Veh_" + n, CellType.Vehicle, veh); foreach (var n in new[] { "BusTurq", "Truck" }) Obs("Veh_" + n, CellType.MovingVehicle, veh); foreach (var n in new[] { "Car", "CarBlue", "Taxi" }) Obs("Veh_" + n, CellType.MovingVehicle, car); foreach (var n in new[] { "RampA", "RampB" }) Obs("Veh_" + n, CellType.RampVehicle, ramp);
            Prefab("Items/Coin", g => Model("Props/Item_Coin", world, g.transform, false));
            var pn = new[] { "Magnet", "Jetpack", "Boots", "X2" }; for (int i = 0; i < 4; i++) { int k = i; Prefab("Items/Pickup_" + pn[i], g => { var m = Model("Props/Pick_" + pn[k], world, g.transform); m.transform.localScale = Vector3.one * 1.15f; var holder = new GameObject("Spin").transform; holder.SetParent(g.transform, false); m.transform.SetParent(holder, false); g.AddComponent<PowerUpPickup>().Configure((PowerUpType)k, holder); }); }
            catalog = SO<GameCatalog>("GameCatalog", c =>
            {
                c.gameplay = cfg; c.characters = new[] { Ch("younis", "Younis", "Full-stack speedster", 0, "FF9138"), Ch("zaya", "Zaya", "Fearless city courier", 1200, "7A48C9"), Ch("rio", "Rio", "Sunrise surfer", 2500, "1FB5AD"), Ch("nova", "Nova", "Synthwave DJ", 6000, "45D6EE"), Ch("tariq", "Tariq", "Rail yard inventor", 12000, "FFC13B"), Ch("koko", "Koko", "Street dance queen", 20000, "FF7FB0") };
                c.boards = new[] { Bd(1, "tide", "Tide Rider", 0, "45D6EE"), Bd(2, "sunset", "Sunset Fin", 1800, "FF9138"), Bd(3, "pulse", "Pulse Deck", 4500, "FF62B8"), Bd(4, "comet", "Comet", 9000, "FFCB45"), Bd(5, "orbit", "Orbit One", 16000, "A77BFF") };
                c.upgrades = new[] { Up(PowerUpType.CoinMagnet, "Coin Magnet", "Pulls in coins", "FF6F5E"), Up(PowerUpType.Jetpack, "Jetpack", "Fly over traffic", "23C4B8"), Up(PowerUpType.HighJumpBoots, "Spring Boots", "Jump onto roofs", "FFB52E"), Up(PowerUpType.ScoreMultiplier, "Double Score", "Twice the points", "7A48C9") };
                c.themes = new[] {
                    Th("Skyline", "Sunrise Skyline", "2F8FE0", "FFD9B0", "BFD8E6", "CFE6F0", "FFE6C4", 1.25f, new Vector3(42, -38, 0), "7FA6CC", "8C93B5", "6B6A85"),
                    Th("Downtown", "Coral Downtown", "3F7FD6", "FFB38A", "E0A58A", "FFCBA8", "FFD2A0", 1.3f, new Vector3(36, 40, 0), "8C8FBF", "A07E94", "705C70"),
                    Th("Coast", "Azure Coast", "1B86DE", "C9F2F5", "8FDDE3", "BDEBF2", "FFF3D6", 1.35f, new Vector3(52, -30, 0), "86B4D6", "93ABB8", "77807A", 0, 0.8f),
                    Th("Tropic", "Tropic Trail", "159FC4", "D8F7D0", "7CC79A", "BFEBD2", "FFF0C2", 1.3f, new Vector3(50, 34, 0), "7FB8B0", "8AA88C", "66805E", 0, 0.7f),
                    Th("Metro", "Metro Central", "5F7FB0", "DDE6F2", "A9B4C9", "CFD8E8", "FFF6E8", 0.75f, new Vector3(62, -18, 0), "A9B2CC", "A3A6BE", "8B8AA0", 0, 0, 45, 150),
                    Th("RailYard", "Golden Rail Yard", "5A78C8", "FFB46E", "D99A6C", "FFC58E", "FFC183", 1.35f, new Vector3(28, -46, 0), "9489B4", "A98484", "7A6260"),
                    Th("NeonCity", "Neon District", "140B3A", "7A2F9E", "2A1650", "4A2480", "B79BFF", 0.8f, new Vector3(48, 28, 0), "6A5BB0", "6B4A94", "3E3068", 1, 0.35f, 45, 150),
                    Th("Moonlight", "Moonlight Bay", "0B1B4A", "3F5FA8", "1B2C5C", "34508F", "B9CCFF", 0.9f, new Vector3(46, -32, 0), "5E74B4", "55609A", "363F68", 1, 0.45f, 50, 155) };
                c.missions = new[] { Go("coins100", StatType.Coins, "Collect {0} coins", 100, 200), Go("jumps20", StatType.Jumps, "Jump {0} times", 20, 200), Go("slides15", StatType.Slides, "Slide {0} times", 15, 200), Go("dist2000", StatType.Distance, "Travel {0} meters", 2000, 300), Go("power5", StatType.PowerUps, "Use {0} power-ups", 5, 300), Go("runs5", StatType.Runs, "Start {0} runs", 5, 250),
                    Go("coins500", StatType.Coins, "Collect {0} coins", 500, 500), Go("boards3", StatType.BoardsUsed, "Ride {0} hoverboards", 3, 400), Go("jumps75", StatType.Jumps, "Jump {0} times", 75, 450), Go("dist8000", StatType.Distance, "Travel {0} meters", 8000, 700), Go("slides60", StatType.Slides, "Slide {0} times", 60, 500), Go("power15", StatType.PowerUps, "Use {0} power-ups", 15, 700) };
                c.achievements = new[] { Go("a_coins", StatType.Coins, "Collect {0} coins in total", 5000, 1500), Go("a_dist", StatType.Distance, "Travel {0} meters in total", 50000, 2500), Go("a_jump", StatType.Jumps, "Jump {0} times in total", 1000, 1500), Go("a_slide", StatType.Slides, "Slide {0} times in total", 750, 1500), Go("a_power", StatType.PowerUps, "Use {0} power-ups in total", 100, 2000), Go("a_runs", StatType.Runs, "Start {0} runs in total", 100, 2000) };
            });
        }

        // ---------- scene ----------
        private static ParticleSystem Fx(Transform parent, string n, Material m, Color a, Color b, float life, float speed, float size, float gravity, float radius, ParticleSystemShapeType shape, float rate = 0, bool local = false, float stretch = 0)
        {
            var g = new GameObject(n); g.transform.SetParent(parent, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var x = p.main; x.playOnAwake = false; x.loop = rate > 0; x.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life); x.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed); x.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size); x.startColor = new ParticleSystem.MinMaxGradient(a, b); x.gravityModifier = gravity; x.maxParticles = 160; x.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            var e = p.emission; e.rateOverTime = rate; var s = p.shape; s.shapeType = shape; s.radius = radius; if (shape == ParticleSystemShapeType.Cone) s.angle = 14; var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; if (stretch > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = stretch; r.velocityScale = 0.05f; } return p;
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
            Set(player, "visualRoot", vis, "boardRoot", board, "jetpackModel", Gear("Gear_Jetpack", new Vector3(0, 1.08f, -0.24f)), "bootsModel", Gear("Gear_Boot", new Vector3(-0.105f, 0.34f, 0.03f)), "bootsModelRight", Gear("Gear_Boot", new Vector3(0.105f, 0.34f, 0.03f)), "magnetModel", Gear("Gear_Magnet", new Vector3(0.40f, 0.66f, 0.05f)));
            var ch = new GameObject("Chaser"); var chaser = ch.AddComponent<ChaserController>(); var dm = new GameObject("Model").transform; dm.SetParent(ch.transform, false); Model("Props/Drone", world, dm); dm.localScale = Vector3.one * 0.72f; Set(chaser, "model", dm);

            var sys = new GameObject("Systems"); var pool = new GameObject("Pool").AddComponent<ObjectPool>(); var input = sys.AddComponent<InputReader>(); Set(input, "config", catalog.gameplay); var track = sys.AddComponent<TrackSpawner>(); Set(track, "pool", pool, "coinPrefab", P("Items/Coin"), "pickupPrefabs", Ps("Items/Pickup_Magnet", "Items/Pickup_Jetpack", "Items/Pickup_Boots", "Items/Pickup_X2"));
            var sets = new (CellType t, Object[] p)[] { (CellType.JumpBarrier, Ps("Obstacles/Obs_JumpA", "Obstacles/Obs_JumpB", "Obstacles/Obs_JumpC")), (CellType.SlideBarrier, Ps("Obstacles/Obs_SlideA", "Obstacles/Obs_SlideB", "Obstacles/Obs_SlideC")), (CellType.Block, Ps("Obstacles/Obs_BlockA", "Obstacles/Obs_BlockB", "Obstacles/Obs_BlockC")), (CellType.Vehicle, Ps("Obstacles/Veh_BusCoral", "Obstacles/Veh_BusTurq", "Obstacles/Veh_Truck", "Obstacles/Veh_TruckPurple", "Obstacles/Veh_Tram")), (CellType.MovingVehicle, Ps("Obstacles/Moving_Veh_BusTurq", "Obstacles/Moving_Veh_Truck", "Obstacles/Moving_Veh_Car", "Obstacles/Moving_Veh_CarBlue", "Obstacles/Moving_Veh_Taxi")), (CellType.RampVehicle, Ps("Obstacles/Veh_RampA", "Obstacles/Veh_RampB")) };
            var so = new SerializedObject(track); var arr = so.FindProperty("obstacleSets"); arr.arraySize = sets.Length; for (int i = 0; i < sets.Length; i++) { var e = arr.GetArrayElementAtIndex(i); e.FindPropertyRelative("type").intValue = (int)sets[i].t; var pp = e.FindPropertyRelative("prefabs"); pp.arraySize = sets[i].p.Length; for (int j = 0; j < sets[i].p.Length; j++) pp.GetArrayElementAtIndex(j).objectReferenceValue = sets[i].p[j]; } so.ApplyModifiedPropertiesWithoutUndo();
            var themes = sys.AddComponent<ThemeDirector>(); Set(themes, "sun", sun, "sky", sky);

            var vg2 = new GameObject("Vfx"); var vfx = vg2.AddComponent<VfxManager>(); var t0 = vg2.transform; Color W(string h, float al = 1) { var c = C(h); c.a = al; return c; } const ParticleSystemShapeType Sp = ParticleSystemShapeType.Sphere, He = ParticleSystemShapeType.Hemisphere, Co = ParticleSystemShapeType.Cone;
            var fx = new (VfxId id, ParticleSystem p, int n)[] { (VfxId.Coin, Fx(t0, "Coin", particleAdd, W("FFE27A"), W("FFB52E"), 0.45f, 3.4f, 0.34f, 0.3f, 0.15f, Sp), 7), (VfxId.PowerUp, Fx(t0, "PowerUp", particleAdd, W("7FF5FF"), W("FF8AD0"), 0.9f, 6.5f, 0.55f, 0.1f, 0.4f, Sp), 34), (VfxId.BoardOn, Fx(t0, "BoardOn", particleAdd, W("45D6EE"), W("FFFFFF"), 0.6f, 5, 0.45f, 0, 0.5f, He), 24), (VfxId.BoardBreak, Fx(t0, "BoardBreak", particle, W("23C4B8"), W("FFCB45"), 1f, 8, 0.3f, 2.2f, 0.4f, Sp), 34), (VfxId.Land, Fx(t0, "Land", dust, W("FFFFFF", 0.55f), W("E8DCD0", 0.4f), 0.5f, 2.6f, 0.8f, -0.05f, 0.3f, He), 9), (VfxId.Step, Fx(t0, "Step", dust, W("FFFFFF", 0.4f), W("E8DCD0", 0.3f), 0.4f, 0.9f, 0.5f, -0.05f, 0.08f, He), 2), (VfxId.Crash, Fx(t0, "Crash", particle, W("FFFFFF"), W("FF6F5E"), 0.8f, 7, 0.42f, 1.2f, 0.3f, Sp), 32), (VfxId.Celebrate, Fx(t0, "Celebrate", particle, W("FF6F5E"), W("FFCB45"), 1.4f, 7, 0.22f, 1.3f, 0.6f, He), 46) };
            var vs = new SerializedObject(vfx); var va = vs.FindProperty("entries"); va.arraySize = fx.Length; for (int i = 0; i < fx.Length; i++) { var e = va.GetArrayElementAtIndex(i); e.FindPropertyRelative("id").intValue = (int)fx[i].id; e.FindPropertyRelative("system").objectReferenceValue = fx[i].p; e.FindPropertyRelative("count").intValue = fx[i].n; } vs.ApplyModifiedPropertiesWithoutUndo();
            var jet = Fx(vis, "JetFlames", particleAdd, W("FFD25E"), W("FF6F3C"), 0.35f, 7, 0.42f, 0, 0.12f, Co, 70); jet.transform.localPosition = new Vector3(0, 0.75f, -0.45f); jet.transform.localRotation = Quaternion.Euler(125, 0, 0); var trail = Fx(vis, "BoardTrail", particleAdd, Color.cyan, Color.white, 0.55f, 0.5f, 0.42f, 0, 0.18f, Co, 45); trail.transform.localPosition = new Vector3(0, -0.1f, -0.8f); trail.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var lines = Fx(cg.transform, "SpeedLines", particleAdd, W("FFFFFF", 0.32f), W("BFF4FF", 0.2f), 0.5f, 34, 0.05f, 0, 5.2f, ParticleSystemShapeType.Circle, 26, true, 26); lines.transform.localPosition = new Vector3(0, 0, 19); lines.transform.localRotation = Quaternion.Euler(0, 180, 0); var lsh = lines.shape; lsh.radiusThickness = 0.25f; lsh.arcMode = ParticleSystemShapeMultiModeValue.Random; var lv = lines.velocityOverLifetime; lv.enabled = true; lv.space = ParticleSystemSimulationSpace.Local; lv.z = 34; var lm = lines.main; lm.startSpeed = 0.01f; Set(vfx, "jetFlames", jet, "speedLines", lines, "boardTrail", trail);

            var audio = new GameObject("Audio").AddComponent<AudioManager>(); var aso = new SerializedObject(audio); var ae = aso.FindProperty("entries"); var ids = (SoundId[])Enum.GetValues(typeof(SoundId)); ae.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++) { var clips = ids[i] == SoundId.Footstep ? new[] { "Footstep1", "Footstep2", "Footstep3" } : new[] { ids[i].ToString() }; var e = ae.GetArrayElementAtIndex(i); e.FindPropertyRelative("id").intValue = (int)ids[i]; e.FindPropertyRelative("volume").floatValue = ids[i] switch { SoundId.Footstep => 0.22f, SoundId.Coin => 0.42f, SoundId.LaneChange => 0.3f, SoundId.Land => 0.4f, SoundId.Slide => 0.5f, SoundId.Jump => 0.5f, SoundId.Click => 0.5f, _ => 0.75f }; e.FindPropertyRelative("pitchJitter").floatValue = ids[i] is SoundId.Coin or SoundId.Combo or SoundId.Reward ? 0 : 0.05f; var cp = e.FindPropertyRelative("clips"); cp.arraySize = clips.Length; for (int j = 0; j < clips.Length; j++) cp.GetArrayElementAtIndex(j).objectReferenceValue = Load<AudioClip>(Root + "Audio/Sfx/" + clips[j] + ".wav"); }
            aso.ApplyModifiedPropertiesWithoutUndo(); Set(audio, "menuMusic", Load<AudioClip>(Root + "Audio/Music/MenuLoop.wav"), "runMusic", Load<AudioClip>(Root + "Audio/Music/RunLoop.wav"));
            var quality = sys.AddComponent<QualityManager>(); var qs = new SerializedObject(quality); qs.FindProperty("view").objectReferenceValue = cam; qs.FindProperty("vfx").objectReferenceValue = vfx; var qt = qs.FindProperty("tiers"); qt.arraySize = 3; for (int i = 0; i < 3; i++) { qt.GetArrayElementAtIndex(i).FindPropertyRelative("postProcessing").boolValue = i > 0; qt.GetArrayElementAtIndex(i).FindPropertyRelative("particleDensity").floatValue = new[] { 0.5f, 0.8f, 1f }[i]; } qs.ApplyModifiedPropertiesWithoutUndo();
            var gm = sys.AddComponent<GameManager>(); Set(gm, "catalog", catalog, "input", input, "player", player, "track", track, "chaser", chaser, "cameraRig", rig, "themes", themes, "vfx", vfx, "audioManager", audio, "quality", quality);
            var ug = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); var cv = ug.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1; var cs = ug.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1080, 1920); cs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; Set(ug.AddComponent<UIManager>(), "game", gm, "theme", uiTheme);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)); EditorSceneManager.SaveScene(sc, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void Player()
        {
            PlayerSettings.companyName = "Coral Rush Studio"; PlayerSettings.productName = "Coral Rush"; PlayerSettings.bundleVersion = "1.0.0"; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; var a = NamedBuildTarget.Android; PlayerSettings.SetApplicationIdentifier(a, "com.coralrush.runner"); var ico = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/Icon/AppIcon.png"); if (ico != null) { var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Unknown, IconKind.Any); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, Enumerable.Repeat(ico, Mathf.Max(1, sizes.Length)).ToArray(), IconKind.Any); } PlayerSettings.SetScriptingBackend(a, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(a, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36; PlayerSettings.Android.bundleVersionCode = 1; PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); ps.FindProperty("activeInputHandler").intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
