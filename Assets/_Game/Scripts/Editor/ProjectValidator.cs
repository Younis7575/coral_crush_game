using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>Finds missing scripts, unassigned references and animation paths that do not match the rig.</summary>
    public static class ProjectValidator
    {
        [MenuItem("Coral Rush/Validate Project")]
        public static void Menu() { var p = Validate(); foreach (var x in p) Debug.LogError(x); Debug.Log("Validation finished with " + p.Count + " problem(s)."); }

        /// <summary>Returns every problem found.</summary>
        public static List<string> Validate()
        {
            var bad = new List<string>(); var scene = EditorSceneManager.OpenScene(GameSceneBuilder.ScenePath, OpenSceneMode.Single);
            foreach (var r in scene.GetRootGameObjects()) Check(r, "scene", bad);
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { GameSceneBuilder.Root + "Prefabs" })) { string p = AssetDatabase.GUIDToAssetPath(g); Check(AssetDatabase.LoadAssetAtPath<GameObject>(p), p, bad); }
            foreach (var g in AssetDatabase.FindAssets("t:ScriptableObject", new[] { GameSceneBuilder.Root + "ScriptableObjects" })) { string p = AssetDatabase.GUIDToAssetPath(g); Refs(AssetDatabase.LoadAssetAtPath<ScriptableObject>(p), p, bad); }
            var clips = AssetDatabase.LoadAllAssetsAtPath(GameSceneBuilder.Root + "Art/Characters/CR_Animations.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray(); if (clips.Length != 25) bad.Add("Expected 25 clips, found " + clips.Length);
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { GameSceneBuilder.Root + "Prefabs/Characters" }))
            {
                var a = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponentInChildren<Animator>();
                foreach (var c in clips) { var miss = AnimationUtility.GetCurveBindings(c).Select(b => b.path).Distinct().Where(p => a.transform.Find(p) == null).ToArray(); if (miss.Length > 0) { bad.Add(a.transform.root.name + "/" + c.name + " cannot bind " + string.Join(",", miss.Take(3))); break; } }
            }
            return bad;
        }
        private static void Check(GameObject g, string where, List<string> bad)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) { if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) bad.Add(where + ": missing script on " + t.name); foreach (var r in t.GetComponents<Renderer>()) if (r.sharedMaterials.Any(m => m == null) && !(r is ParticleSystemRenderer)) bad.Add(where + ": missing material on " + t.name); foreach (var m in t.GetComponents<MonoBehaviour>()) if (m != null && m.GetType().Namespace == "EndlessRunner") Refs(m, where + "/" + t.name, bad); }
        }
        private static void Refs(Object o, string where, List<string> bad)
        {
            var p = new SerializedObject(o).GetIterator(); while (p.NextVisible(true)) if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null && p.name != "icon" && p.name != "portrait" && p.name != "m_Script") bad.Add(where + ": " + o.GetType().Name + "." + p.propertyPath + " is not assigned");
        }
    }
}
