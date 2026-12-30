using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EndlessRunner.Tests
{
    /// <summary>Measures the finished animation on every runner.</summary>
    public sealed class MotionTests
    {
        [UnityTest] public IEnumerator PlantedFeetDoNotSlideOnAnyRunner()
        {
            var log = new List<string>();
#if UNITY_EDITOR
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:CharacterData"))
            {
                var data = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterData>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid)); var go = Object.Instantiate(data.prefab); var a = go.GetComponent<CharacterVisual>().Animator; var feet = new Transform[2]; var ball = new Vector3[2];
                foreach (var t in go.GetComponentsInChildren<Transform>()) { int i = t.name == "FootL" ? 0 : t.name == "FootR" ? 1 : -1; if (i >= 0) { feet[i] = t; ball[i] = t.InverseTransformPoint(new Vector3(t.position.x, 0f, t.position.z + 0.165f)); } }
                Assert.IsNotNull(feet[0], data.id); a.enabled = false; a.enabled = true;
                foreach (float v in new[] { 11f, 12.5f, 18f, 20f, 26f })
                {
                    CharacterVisual.Gait(v, out float blend, out float rate); a.SetFloat(CharacterVisual.SpeedParameter, blend); a.SetFloat(CharacterVisual.RateParameter, rate); a.Play("Run", 0, 0f); a.Update(0f); const float dt = 1f / 480f; var last = new Vector3[2]; var slips = new List<float>(); int air = 0, n = 480; float lowest = 1f;
                    for (int f = 0; f < n; f++)
                    {
                        a.Update(dt); bool any = false;
                        for (int i = 0; i < 2; i++) { var p = feet[i].TransformPoint(ball[i]); lowest = Mathf.Min(lowest, p.y); if (f > 0 && p.y < 0.012f && last[i].y < 0.012f) { slips.Add(Mathf.Abs((p.z - last[i].z) / dt + v)); any = true; } last[i] = p; }
                        if (!any) air++;
                    }
                    slips.Sort(); Assert.Greater(slips.Count, 20, data.id + " never touches the ground at " + v); float median = slips[slips.Count / 2], p80 = slips[slips.Count * 4 / 5]; log.Add($"{data.id} {v} m/s: slip median {median:0.00} p80 {p80:0.00} m/s, airborne {100 * air / n}%, lowest {lowest:0.000}");
                    Assert.Less(median, v * 0.08f, log[log.Count - 1]); Assert.Greater(lowest, -0.03f, log[log.Count - 1]);
                }
                Object.DestroyImmediate(go);
            }
#endif
            foreach (var l in log) if (l.StartsWith("younis") || l.StartsWith("guardian")) Debug.Log("ANIM " + l);
            Assert.GreaterOrEqual(log.Count, 60); yield return null;
        }

        [Test] public void PlaybackFollowsTheGroundSpeed()
        {
            CharacterVisual.Gait(18f, out float b, out float r); Assert.AreEqual(18f, b); Assert.AreEqual(1f, r); CharacterVisual.Gait(6f, out b, out r); Assert.AreEqual(8f, b); Assert.AreEqual(0.75f, r, 1e-4f); CharacterVisual.Gait(100f, out b, out r); Assert.AreEqual(1.25f, r);
        }
    }
}
