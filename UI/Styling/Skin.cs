using System;
using UnityEngine;
using UnityEngine.UI;

namespace PopupLib.UI.Styling
{
    /// <summary>
    /// Everything that decides how a window looks. The default instance is sampled from the game's own
    /// message box the first time it is needed; anything the sampler cannot find keeps the built-in value.
    /// Mods can adjust the result through <see cref="Customize"/>, or give a single window its own copy.
    /// </summary>
    public sealed class Skin
    {
        // Canvas
        public Vector2 ReferenceResolution = new Vector2(1920, 1080);
        public float MatchWidthOrHeight = 0.5f;

        // Text
        public Font Font;
        public int TitleSize = 44;
        public int BodySize = 30;
        public int SmallSize = 24;
        public int ButtonSize = 30;
        public Color TitleColor = Color.white;
        public Color TextColor = Color.white;
        public Color MutedColor = new Color(1f, 1f, 1f, 0.6f);
        public Color LinkColor = new Color(0.45f, 0.78f, 1f, 1f);
        public Color LinkHoverColor = new Color(0.75f, 0.9f, 1f, 1f);

        // Window frame
        public Color BackdropColor = new Color(0f, 0f, 0f, 0.6f);
        public Sprite PanelSprite;
        public Image.Type PanelImageType = Image.Type.Sliced;
        public Color PanelColor = new Color(0.1f, 0.09f, 0.16f, 0.98f);
        public float PanelWidth = 1000f;
        public float PanelPadding = 40f;
        public float Spacing = 20f;
        public Color SeparatorColor = new Color(1f, 1f, 1f, 0.15f);

        // Buttons
        public Sprite ButtonSprite;
        public Image.Type ButtonImageType = Image.Type.Sliced;
        public Color ButtonColor = new Color(1f, 0.46f, 0.67f, 1f);
        public Color ButtonTextColor = Color.white;
        public Selectable.Transition ButtonTransition = Selectable.Transition.ColorTint;
        public ColorBlock ButtonColors = DefaultButtonColors();
        public SpriteState ButtonSpriteState;
        public float ButtonHeight = 90f;
        public float ButtonMinWidth = 260f;

        // Inputs and toggles
        public Color InputColor = new Color(0f, 0f, 0f, 0.35f);
        public Color InputTextColor = Color.white;
        public Color InputPlaceholderColor = new Color(1f, 1f, 1f, 0.4f);
        public float InputHeight = 80f;
        public Color CheckBoxColor = new Color(0f, 0f, 0f, 0.35f);
        public Color CheckMarkColor = new Color(1f, 0.46f, 0.67f, 1f);

        // Animation
        public float FadeSeconds = 0.12f;

        private static Skin current;
        private static float retryAt;

        /// <summary>True when values were read from one of the game's own message boxes.</summary>
        public bool SampledFromGame { get; internal set; }

        /// <summary>Raised once after the sampler has run and before the skin is used. Edit the instance in place.</summary>
        public static event Action<Skin> Customize;

        /// <summary>The shared skin. Created lazily; recreated after <see cref="Invalidate"/>.</summary>
        public static Skin Current
        {
            get
            {
                // Without a native box to read (title screen, loading) the fallback is only kept for a few seconds.
                if (current != null && (current.SampledFromGame || Time.realtimeSinceStartup < retryAt))
                    return current;

                var skin = SkinSampler.Sample();
                try { Customize?.Invoke(skin); }
                catch (Exception e) { Log.Error("Skin.Customize handler", e); }
                retryAt = Time.realtimeSinceStartup + 5f;
                current = skin;
                return current;
            }
        }

        /// <summary>Forces a re-sample next time a skin is requested (scene change, language change).</summary>
        public static void Invalidate() { current = null; }

        public Skin Clone() => (Skin)MemberwiseClone();

        /// <summary>Hard-coded look used when nothing could be sampled.</summary>
        public static Skin CreateFallback()
        {
            var skin = new Skin();
            skin.Font = FindBuiltinFont();
            return skin;
        }

        internal static ColorBlock DefaultButtonColors()
        {
            var c = ColorBlock.defaultColorBlock;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1f, 1f, 1f, 1f);
            c.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            c.selectedColor = Color.white;
            c.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            c.colorMultiplier = 1f;
            c.fadeDuration = 0.08f;
            return c;
        }

        internal static Font FindBuiltinFont()
        {
            // The built-in font was renamed between Unity versions.
            foreach (string name in new[] { "LegacyRuntime.ttf", "Arial.ttf" })
            {
                try
                {
                    var f = Resources.GetBuiltinResource<Font>(name);
                    if (f != null) return f;
                }
                catch { }
            }
            return null;
        }
    }
}
