using System;
using UnityEngine;
using UnityEngine.UI;

namespace PopupLib.UI.Styling
{
    /// <summary>
    /// Everything that decides how a window looks. The built-in values follow the game's own menus (purple
    /// panels, rounded corners, cyan highlight). Only the font and the canvas scaling are taken from the game;
    /// the <c>SampleGameSkin</c> preference lets the sampler copy colours and sprites too.
    /// Mods can adjust the result through <see cref="Customize"/>, or give a single window its own copy.
    /// </summary>
    public sealed class Skin
    {
        // Canvas
        public Vector2 ReferenceResolution = new Vector2(1920, 1080);
        public float MatchWidthOrHeight = 0.5f;

        // Text
        public Font Font;
        public int TitleSize = 40;
        public int BodySize = 30;
        public int SmallSize = 24;
        public int ButtonSize = 28;
        public Color TitleColor = Hex(0xBC7EFF);
        public Color TextColor = Hex(0xBC7EFF);
        public Color MutedColor = new Color(0.74f, 0.49f, 1f, 0.65f);
        public Color LinkColor = Hex(0xFD3CFF);
        public Color LinkHoverColor = Hex(0xFF9CFF);

        // Window frame
        public Color BackdropColor = new Color(0.14f, 0.012f, 0.24f, 0.78f);
        public Sprite PanelSprite;
        public Image.Type PanelImageType = Image.Type.Sliced;
        public Color PanelColor = Hex(0x583191);
        public float PanelWidth = 1000f;
        public float PanelPadding = 36f;
        public float Spacing = 20f;
        public Color SeparatorColor = new Color(0.42f, 0.26f, 0.85f, 0.55f);

        // Inset areas, such as the list and the content of a forum window
        public Sprite InsetSprite;
        public Color InsetColor = Hex(0x451578);
        public Color SideInsetColor = Hex(0x4D2A87);
        public float InsetPadding = 24f;

        // Scroll bars
        public float ScrollbarWidth = 14f;
        public Color ScrollbarTrackColor = Hex(0x390063);
        public Color ScrollbarHandleColor = Hex(0x7D00FF);

        // Buttons. Primary is the highlighted look (the cyan of a selected entry), Secondary the plain one.
        public Sprite ButtonSprite;
        public Image.Type ButtonImageType = Image.Type.Sliced;
        public Color ButtonColor = Hex(0x09EBFF);
        public Color ButtonTextColor = Hex(0x5657FF);
        public Color SecondaryButtonColor = Hex(0x4C1E85);
        public Color SecondaryButtonTextColor = Hex(0x8F63F0);
        public Selectable.Transition ButtonTransition = Selectable.Transition.ColorTint;
        public ColorBlock ButtonColors = DefaultButtonColors();
        public SpriteState ButtonSpriteState;
        public float ButtonHeight = 84f;
        public float ButtonMinWidth = 260f;

        // Inputs and toggles
        public Color InputColor = Hex(0x340A5C);
        public Color InputTextColor = Hex(0xDDB8FF);
        public Color InputPlaceholderColor = new Color(0.74f, 0.49f, 1f, 0.45f);
        public float InputHeight = 80f;
        public Color CheckBoxColor = Hex(0x340A5C);
        public Color CheckMarkColor = Hex(0x09EBFF);

        // Animation
        public float FadeSeconds = 0.12f;

        private static Skin current;
        private static float retryAt;

        /// <summary>True when the font was read from one of the game's own message boxes.</summary>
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

        /// <summary>The built-in look, before anything is read from the game.</summary>
        public static Skin CreateFallback()
        {
            var skin = new Skin();
            skin.Font = FindBuiltinFont();
            try
            {
                skin.PanelSprite = Shapes.Rounded(36);
                skin.InsetSprite = Shapes.Rounded(24);
                skin.ButtonSprite = Shapes.Rounded(22);
            }
            catch (Exception e)
            {
                Log.Warn("Could not draw the rounded sprites, windows will have square corners: " + e.Message);
            }
            return skin;
        }

        /// <summary>A colour from 0xRRGGBB.</summary>
        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        internal static ColorBlock DefaultButtonColors()
        {
            var c = ColorBlock.defaultColorBlock;
            c.normalColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            c.highlightedColor = Color.white;
            c.pressedColor = new Color(0.74f, 0.74f, 0.74f, 1f);
            c.selectedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            c.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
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
