using System;
using LocalizeLib;
using PopupLib.UI.Styling;
using UnityEngine;
using UnityEngine.UI;

namespace PopupLib.UI.Elements
{
    /// <summary>
    /// A vertically scrolling area. It grows with its content up to <see cref="MaxHeight"/>, then scrolls.
    /// Put things into <see cref="Content"/>.
    /// </summary>
    public class Scroller : Element
    {
        private ScrollRect scroll;
        private LayoutElement layout;
        private float appliedHeight = -1;

        public Column Content { get; } = new Column();

        /// <summary>Draws a rounded background behind the scrolled content, using the skin's inset look.</summary>
        public ScrollerBackground Background { get; set; }

        /// <summary>Never grow beyond this many canvas units. Zero or less means unlimited.</summary>
        public float MaxHeight { get; set; }

        /// <summary>Never shrink below this many canvas units, even with little content.</summary>
        public float MinScrollHeight { get; set; }

        public Scroller()
        {
            Content.StretchChildren = true;
        }

        public float ScrollPosition
        {
            get => scroll != null ? scroll.verticalNormalizedPosition : 1f;
            set { if (scroll != null) scroll.verticalNormalizedPosition = Mathf.Clamp01(value); }
        }

        protected override GameObject Create(Transform parent)
        {
            var rt = UiFactory.Create("Scroller", parent);
            layout = rt.gameObject.AddComponent<LayoutElement>();
            layout.flexibleWidth = 1f;

            if (Background != ScrollerBackground.None)
            {
                var color = Background == ScrollerBackground.Side ? Style.SideInsetColor : Style.InsetColor;
                UiFactory.AddImage(rt.gameObject, Style.InsetSprite, color, Image.Type.Sliced, false);
                int pad = Mathf.RoundToInt(Style.InsetPadding);
                Content.Padding = new Thickness(pad * 0.5f, pad * 0.5f, pad * 0.5f, pad * 0.5f);
            }

            var viewport = UiFactory.Create("Viewport", rt);
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            UiFactory.AddHitArea(viewport.gameObject);

            Content.Build(viewport, Style, Window);
            var contentRt = Content.Rect;
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = new Vector2(0f, contentRt.offsetMin.y);
            contentRt.offsetMax = new Vector2(0f, contentRt.offsetMax.y);
            var fitter = Content.GameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            scroll = rt.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = contentRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            scroll.inertia = true;

            var bar = CreateScrollbar(rt);
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = 6f;

            appliedHeight = -1;
            return rt.gameObject;
        }

        private Scrollbar CreateScrollbar(RectTransform parent)
        {
            var barRt = UiFactory.Create("Scrollbar", parent);
            barRt.anchorMin = new Vector2(1f, 0f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(1f, 1f);
            barRt.sizeDelta = new Vector2(Style.ScrollbarWidth, 0f);
            barRt.anchoredPosition = new Vector2(-6f, 0f);
            UiFactory.AddImage(barRt.gameObject, Style.InsetSprite, Style.ScrollbarTrackColor, Image.Type.Sliced, true);

            var area = UiFactory.Create("Sliding Area", barRt);
            UiFactory.Stretch(area);

            var handle = UiFactory.Create("Handle", area);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.one;
            handle.offsetMin = Vector2.zero;
            handle.offsetMax = Vector2.zero;
            var handleImage = UiFactory.AddImage(handle.gameObject, Style.InsetSprite, Style.ScrollbarHandleColor, Image.Type.Sliced, true);

            var bar = barRt.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.targetGraphic = handleImage;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.transition = Selectable.Transition.None;
            return bar;
        }

        protected internal override void Tick()
        {
            if (layout == null) return;
            Content.Tick();

            if (PreferredHeight >= 0) return; // the caller fixed the height
            float want = LayoutUtility.GetPreferredHeight(Content.Rect);
            if (MaxHeight > 0f) want = Mathf.Min(want, MaxHeight);
            want = Mathf.Max(want, MinScrollHeight);
            if (Mathf.Abs(want - appliedHeight) < 0.5f) return;
            appliedHeight = want;
            layout.preferredHeight = want;
        }

        protected internal override void LateTick()
        {
            Content.LateTick();
        }

        protected internal override void Restyle(Skin style)
        {
            base.Restyle(style);
            Content.Restyle(style);
        }

        internal override void Teardown()
        {
            Content.Teardown();
            scroll = null; layout = null;
            base.Teardown();
        }
    }

    public enum ScrollerBackground
    {
        None,
        /// <summary>The darker panel used for content.</summary>
        Content,
        /// <summary>The slightly lighter panel used for lists beside content.</summary>
        Side,
    }

    public class Tab
    {
        public string Title = string.Empty;
        public LocalString Local;
        public Column Content { get; } = new Column();

        internal string CurrentTitle => Local != null ? Local.Current() : Title;
    }

    /// <summary>A row of buttons that switch between pages.</summary>
    public class Tabs : Element
    {
        private readonly System.Collections.Generic.List<Tab> tabs = new System.Collections.Generic.List<Tab>();
        private readonly System.Collections.Generic.List<ActionButton> headers = new System.Collections.Generic.List<ActionButton>();
        private Column inner;
        private Row headerRow;
        private int selected;

        public event Action<int> SelectionChanged;

        public System.Collections.Generic.IReadOnlyList<Tab> Items => tabs;

        public Tab AddTab(string title)
        {
            if (IsBuilt) throw new InvalidOperationException("Add tabs before the window is shown.");
            var tab = new Tab { Title = title };
            tabs.Add(tab);
            return tab;
        }

        public Tab AddTab(LocalString title)
        {
            if (IsBuilt) throw new InvalidOperationException("Add tabs before the window is shown.");
            var tab = new Tab { Local = title };
            tabs.Add(tab);
            return tab;
        }

        public int SelectedIndex
        {
            get => selected;
            set
            {
                if (tabs.Count == 0) { selected = 0; return; }
                value = Mathf.Clamp(value, 0, tabs.Count - 1);
                if (value == selected && IsBuilt && tabs[value].Content.Visible) return;
                selected = value;
                ApplySelection();
                SelectionChanged?.Invoke(selected);
            }
        }

        protected override GameObject Create(Transform parent)
        {
            inner = new Column();
            headerRow = new Row { Spacing = 12f };
            headers.Clear();
            for (int i = 0; i < tabs.Count; i++)
            {
                int index = i;
                var tab = tabs[i];
                var button = new ActionButton(tab.CurrentTitle, () => SelectedIndex = index, ButtonEmphasis.Secondary);
                if (tab.Local != null) button.Local = tab.Local;
                headers.Add(button);
                headerRow.Add(button);
            }
            inner.Add(headerRow);
            foreach (var tab in tabs) inner.Add(tab.Content);

            inner.Build(parent, Style, Window);
            ApplySelection();
            return inner.GameObject;
        }

        private void ApplySelection()
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                tabs[i].Content.Visible = i == selected;
                if (i < headers.Count) headers[i].Emphasis = i == selected ? ButtonEmphasis.Primary : ButtonEmphasis.Secondary;
            }
        }

        protected internal override void Tick() { if (inner != null) inner.Tick(); }
        protected internal override void LateTick() { if (inner != null) inner.LateTick(); }

        protected internal override void Restyle(Skin style)
        {
            base.Restyle(style);
            if (inner != null) inner.Restyle(style);
        }

        internal override void Teardown()
        {
            if (inner != null) inner.Teardown();
            inner = null; headerRow = null;
            headers.Clear();
            base.Teardown();
        }
    }
}
