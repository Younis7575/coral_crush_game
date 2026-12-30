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
        public Color deep = Hex("041230"), navy = Hex("0A2350"), panelTop = Hex("15468C"), panelBottom = Hex("081C46"), cardTop = Hex("1C5AA8"), cardBottom = Hex("0B2A5E"), line = Hex("3FB4FF"), text = Hex("F4FBFF"), muted = Hex("93BBE0"),
            blue = Hex("2388F2"), aqua = Hex("35D9F5"), green = Hex("45C93C"), gold = Hex("FFC62E"), orange = Hex("FF8F2A"), purple = Hex("8450F5"), coral = Hex("FF5468"), pink = Hex("FF62C0"), grey = Hex("4E6A92");
        /// <summary>Finds a sprite by file name, or null.</summary>
        public Sprite Find(string n) { for (int i = 0; i < sprites.Length; i++) if (sprites[i] != null && sprites[i].name == n) return sprites[i]; return null; }
        public Sprite Get(string n) { var s = Find(n); if (s == null) Debug.LogWarning("Missing UI sprite " + n); return s; }
        public Color Of(Rarity r) => r == Rarity.Legendary ? gold : r == Rarity.Epic ? purple : r == Rarity.Rare ? aqua : line;
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        public static string IconFor(PowerUpType t) => t switch { PowerUpType.CoinMagnet => "ic_magnet", PowerUpType.Jetpack => "ic_jet", PowerUpType.HighJumpBoots => "ic_boot", PowerUpType.ScoreMultiplier => "ic_x2", PowerUpType.Shield => "ic_shield", _ => "ic_bolt" };
        public Color ColorOf(PowerUpType t) => t switch { PowerUpType.CoinMagnet => coral, PowerUpType.Jetpack => aqua, PowerUpType.HighJumpBoots => gold, PowerUpType.ScoreMultiplier => purple, PowerUpType.Shield => blue, _ => orange };
    }
}
