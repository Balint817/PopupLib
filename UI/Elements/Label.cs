using System;
using System.Collections.Generic;
using LocalizeLib;
using PopupLib.UI.RichText;
using PopupLib.UI.Styling;
using PopupLib.Interop;
using UnityEngine;
using UnityEngine.UI;

namespace PopupLib.UI.Elements
{
    public enum LabelStyle
    {
        Body,
        Title,
        Small,
        Muted,
    }

    /// <summary>
    /// Text with Unity rich text and clickable links. Write links as <c>&lt;link=id&gt;text&lt;/link&gt;</c>.
    /// Ids that start with http:// or https:// are opened in the browser unless <see cref="OpenUrls"/> is off;
    /// every click also raises <see cref="LinkClicked"/>.
    /// </summary>
    public class Label : Element
    {
        private string markup = string.Empty;
        private Func<string> source;
        private string lastSource;
        private LabelStyle labelStyle;
        private int? fontSize;
        private Color? color;
        private TextAnchor alignment = TextAnchor.UpperLeft;

        private Text text;
        private ParsedText parsed = new ParsedText();
        private readonly LinkLayout layout = new LinkLayout();
        private readonly List<GameObject> overlays = new List<GameObject>();
        private Vector2 laidOutSize = new Vector2(-1, -1);
        private bool linksDirty = true;
        private int retries;
        private static bool layoutFailureLogged;

        public Label() { }
        public Label(string markup, LabelStyle style = LabelStyle.Body) { this.markup = markup ?? string.Empty; labelStyle = style; }
        public Label(LocalString local, LabelStyle style = LabelStyle.Body) { labelStyle = style; Local = local; }

        /// <summary>The Unity Text component, once built. Exposed for tweaks the label itself doesn't cover.</summary>
        public Text TextComponent => text;

        public string Markup
        {
            get => markup;
            set { markup = value ?? string.Empty; source = null; Refresh(); }
        }

        /// <summary>Re-evaluated whenever the language changes; use for text that depends on live state.</summary>
        public Func<string> Source
        {
            get => source;
            set { source = value; Refresh(); }
        }

        public LocalString Local
        {
            set { source = value == null ? null : (Func<string>)(() => value.Current()); Refresh(); }
        }

        public LabelStyle Look { get => labelStyle; set { labelStyle = value; ApplyStyle(); } }
        public int? FontSize { get => fontSize; set { fontSize = value; ApplyStyle(); } }
        public Color? TextColor { get => color; set { color = value; ApplyStyle(); } }
        public TextAnchor Alignment { get => alignment; set { alignment = value; if (text != null) text.alignment = value; } }

        public bool OpenUrls { get; set; } = true;
        public event Action<string> LinkClicked;

        /// <summary>Colour used for links. Defaults to the skin's link colour.</summary>
        public Color? LinkColor { get => linkColor; set { linkColor = value; lastSource = null; Refresh(); } }
        private Color? linkColor;

        protected override GameObject Create(Transform parent)
        {
            var rt = UiFactory.Create("Label", parent);
            text = UiFactory.AddText(rt.gameObject, Style, 30, Style.TextColor, alignment);
            ApplyStyle();
            return rt.gameObject;
        }

        protected override void OnBuilt()
        {
            lastSource = null;
            Refresh();
        }

        protected internal override void Restyle(Skin style)
        {
            if (style != null) base.Restyle(style);
            ApplyStyle();
            linksDirty = true;
        }

        private void ApplyStyle()
        {
            if (text == null) return;
            int size;
            Color col;
            switch (labelStyle)
            {
                case LabelStyle.Title: size = Style.TitleSize; col = Style.TitleColor; break;
                case LabelStyle.Small: size = Style.SmallSize; col = Style.TextColor; break;
                case LabelStyle.Muted: size = Style.SmallSize; col = Style.MutedColor; break;
                default: size = Style.BodySize; col = Style.TextColor; break;
            }
            UiFactory.ApplyFont(text, Style, fontSize ?? size, this.color ?? col);
        }

        private string CurrentRaw()
        {
            if (source == null) return markup;
            try { return source() ?? string.Empty; }
            catch (Exception e) { Log.Error("Label text source", e); return string.Empty; }
        }

        private void Refresh()
        {
            if (text == null) return;
            string raw = CurrentRaw();
            if (raw == lastSource) return;
            lastSource = raw;
            parsed = RichText.Markup.Parse(raw, LinkColor ?? Style.LinkColor);
            text.text = parsed.UnityText;
            linksDirty = true;
            retries = 0;
        }

        protected internal override void Tick()
        {
            if (source != null) Refresh();
            base.Tick();
        }

        protected internal override void LateTick()
        {
            if (text == null) return;

            Vector2 size = text.rectTransform.rect.size;
            bool resized = (size - laidOutSize).sqrMagnitude > 0.25f;
            if (!linksDirty && !resized) return;
            if (size.x < 1f) return; // layout has not run yet

            laidOutSize = size;
            linksDirty = false;
            RebuildOverlays();

            // The first pass can run before the layout system has settled on a height; look once more shortly after.
            if (parsed.Links.Count > 0 && retries++ < 2) linksDirty = true;
        }

        private void RebuildOverlays()
        {
            foreach (var go in overlays) if (go != null) UnityEngine.Object.Destroy(go);
            overlays.Clear();
            if (parsed.Links.Count == 0) return;

            List<LinkRect> rects;
            try { rects = layout.Compute(text, parsed); }
            catch (Exception e)
            {
                if (!layoutFailureLogged)
                {
                    layoutFailureLogged = true;
                    Log.Warn("Could not work out link positions, links will not be clickable: " + e.Message);
                }
                return;
            }

            float underline = Mathf.Max(2f, text.fontSize / 14f);
            foreach (var r in rects)
            {
                string id = parsed.Links[r.LinkIndex].Id;

                var hit = UiFactory.Create("Link", text.transform);
                hit.anchorMin = hit.anchorMax = text.rectTransform.pivot;
                hit.pivot = new Vector2(0f, 1f);
                hit.anchoredPosition = r.TopLeft;
                hit.sizeDelta = r.Size;
                UiFactory.AddHitArea(hit.gameObject);

                var line = UiFactory.Create("Underline", hit);
                line.anchorMin = new Vector2(0f, 0f);
                line.anchorMax = new Vector2(1f, 0f);
                line.pivot = new Vector2(0.5f, 0f);
                line.anchoredPosition = new Vector2(0f, r.Size.y * 0.1f);
                line.sizeDelta = new Vector2(0f, underline);
                var lineImage = UiFactory.AddImage(line.gameObject, null, Color.white, UnityEngine.UI.Image.Type.Simple, false);

                var button = hit.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = lineImage;
                var colors = ColorBlock.defaultColorBlock;
                colors.normalColor = LinkColor ?? Style.LinkColor;
                colors.highlightedColor = Style.LinkHoverColor;
                colors.pressedColor = Style.TextColor;
                colors.selectedColor = colors.normalColor;
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.05f;
                button.colors = colors;
                button.transition = Selectable.Transition.ColorTint;
                string captured = id;
                button.onClick.AddListener(Il2.Act(() => HandleClick(captured)));

                overlays.Add(hit.gameObject);
            }
        }

        private void HandleClick(string id)
        {
            try
            {
                OnLinkClicked(id);
            }
            catch (Exception e)
            {
                Log.Error("Link handler for '" + id + "'", e);
            }
        }

        /// <summary>Override to change what happens on a click. The base version opens URLs and raises the event.</summary>
        protected virtual void OnLinkClicked(string id)
        {
            LinkClicked?.Invoke(id);
            if (OpenUrls && (id.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || id.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
            {
                Application.OpenURL(id);
            }
        }

        internal override void Teardown()
        {
            overlays.Clear();
            text = null;
            laidOutSize = new Vector2(-1, -1);
            linksDirty = true;
            base.Teardown();
        }
    }
}
