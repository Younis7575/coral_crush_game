using System;
using TMPro;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Shared design tokens: font, colours and sprites.</summary>
    [CreateAssetMenu(menuName = "Coral Rush/UI Theme")]
    public sealed class UITheme : ScriptableObject
    {
        public TMP_FontAsset font;
        public Sprite[] sprites;
        public Color ink = Hex("241A4A"), card = Hex("FFFFFF"), cardAlt = Hex("EEEAFB"), muted = Hex("6E668F"),
            coral = Hex("FF6F5E"), coralDeep = Hex("E5484D"), turquoise = Hex("23C4B8"), teal = Hex("0E7F8C"), gold = Hex("FFCB45"), orange = Hex("FF9138"), purple = Hex("7A48C9"), purpleDeep = Hex("44248A"), cyan = Hex("45D6EE");
        /// <summary>Finds a sprite by file name.</summary>
        public Sprite Get(string n) { for (int i = 0; i < sprites.Length; i++) if (sprites[i] != null && sprites[i].name == n) return sprites[i]; Debug.LogWarning("Missing UI sprite " + n); return null; }
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        public static string IconFor(PowerUpType t) => t == PowerUpType.CoinMagnet ? "ic_magnet" : t == PowerUpType.Jetpack ? "ic_jet" : t == PowerUpType.HighJumpBoots ? "ic_boot" : "ic_x2";
    }
}
