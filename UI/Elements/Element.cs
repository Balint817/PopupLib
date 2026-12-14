using System;
using System.Collections.Generic;
using PopupLib.UI.Styling;
using PopupLib.UI.Windows.Abstract;
using UnityEngine;
using UnityEngine.UI;

namespace PopupLib.UI.Elements
{
    public struct Thickness
    {
        public float Left, Top, Right, Bottom;

        public Thickness(float all) { Left = Top = Right = Bottom = all; }
        public Thickness(float horizontal, float vertical) { Left = Right = horizontal; Top = Bottom = vertical; }
        public Thickness(float left, float top, float right, float bottom)
        {
            Left = left; Top = top; Right = right; Bottom = bottom;
        }
    }

    /// <summary>
    /// A piece of window content. Elements are plain C# objects; the uGUI objects behind them are created
    /// when the owning window is shown and thrown away when it closes. Override <see cref="Create"/> to make
    /// your own, or use <see cref="CustomElement"/> if you just have a GameObject to drop in.
    /// </summary>
    public abstract class Element
    {
        private float preferredWidth = -1, preferredHeight = -1, minWidth = -1, minHeight = -1;
        private float flexibleWidth = -1, flexibleHeight = -1;
        private bool visible = true;

        public string Name { get; set; }
        public object Tag { get; set; }

        public GameObject GameObject { get; private set; }
        public RectTransform Rect { get; private set; }
        public BaseWindow Window { get; private set; }
        public Container Parent { get; internal set; }
        public bool IsBuilt => GameObject != null;

        /// <summary>The skin the window was built with.</summary>
        protected Skin Style { get; private set; }

        public float PreferredWidth { get => preferredWidth; set { preferredWidth = value; ApplyLayoutHints(); } }
        public float PreferredHeight { get => preferredHeight; set { preferredHeight = value; ApplyLayoutHints(); } }
        public float MinWidth { get => minWidth; set { minWidth = value; ApplyLayoutHints(); } }
        public float MinHeight { get => minHeight; set { minHeight = value; ApplyLayoutHints(); } }
        /// <summary>Share of leftover space this element takes in a row or column. 0 means none.</summary>
        public float FlexibleWidth { get => flexibleWidth; set { flexibleWidth = value; ApplyLayoutHints(); } }
        public float FlexibleHeight { get => flexibleHeight; set { flexibleHeight = value; ApplyLayoutHints(); } }

        public bool Visible
        {
            get => visible;
            set
            {
                visible = value;
                if (GameObject != null) GameObject.SetActive(value);
            }
        }

        /// <summary>Create the GameObject (with a RectTransform) under <paramref name="parent"/>.</summary>
        protected abstract GameObject Create(Transform parent);

        /// <summary>Called after the GameObject exists and layout hints are applied.</summary>
        protected virtual void OnBuilt() { }

        /// <summary>Called every frame while the window is open.</summary>
        protected internal virtual void Tick() { }

        /// <summary>Called every frame after all Update calls. Used for anything that needs finished layout.</summary>
        protected internal virtual void LateTick() { }

        /// <summary>The skin or language changed while the window was open.</summary>
        protected internal virtual void Restyle(Skin style) { Style = style; }

        internal void Build(Transform parent, Skin style, BaseWindow window)
        {
            Style = style;
            Window = window;
            GameObject = Create(parent);
            Rect = GameObject.GetComponent<RectTransform>();
            if (Name != null) GameObject.name = Name;
            ApplyLayoutHints();
            GameObject.SetActive(visible);
            OnBuilt();
        }

        internal virtual void Teardown()
        {
            GameObject = null;
            Rect = null;
            Window = null;
        }

        private void ApplyLayoutHints()
        {
            if (GameObject == null) return;
            if (preferredWidth < 0 && preferredHeight < 0 && minWidth < 0 && minHeight < 0
                && flexibleWidth < 0 && flexibleHeight < 0) return;

            var le = GameObject.GetComponent<LayoutElement>();
            if (le == null) le = GameObject.AddComponent<LayoutElement>();
            if (preferredWidth >= 0) le.preferredWidth = preferredWidth;
            if (preferredHeight >= 0) le.preferredHeight = preferredHeight;
            if (minWidth >= 0) le.minWidth = minWidth;
            if (minHeight >= 0) le.minHeight = minHeight;
            if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
            if (flexibleHeight >= 0) le.flexibleHeight = flexibleHeight;
        }
    }

    /// <summary>Wraps any GameObject you build yourself so it can sit inside a window like a normal element.</summary>
    public sealed class CustomElement : Element
    {
        private readonly Func<Transform, GameObject> factory;

        public CustomElement(Func<Transform, GameObject> factory)
        {
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        protected override GameObject Create(Transform parent)
        {
            var go = factory(parent);
            if (go.transform.parent != parent) go.transform.SetParent(parent, false);
            if (go.GetComponent<RectTransform>() == null) go.AddComponent<RectTransform>();
            return go;
        }
    }

    /// <summary>An element that holds other elements and lays them out with a uGUI layout group.</summary>
    public abstract class Container : Element
    {
        private readonly List<Element> children = new List<Element>();
        private float? spacing;
        private Thickness padding;
        private TextAnchor alignment;
        private bool stretch;
        private HorizontalOrVerticalLayoutGroup group;

        protected Container(TextAnchor alignment, bool stretch)
        {
            this.alignment = alignment;
            this.stretch = stretch;
        }

        public IReadOnlyList<Element> Children => children;

        /// <summary>Gap between children. Defaults to the skin's spacing.</summary>
        public float? Spacing { get => spacing; set { spacing = value; ApplyGroup(); } }
        public Thickness Padding { get => padding; set { padding = value; ApplyGroup(); } }
        public TextAnchor ChildAlignment { get => alignment; set { alignment = value; ApplyGroup(); } }
        /// <summary>Whether children are stretched across the container (width in a column, height in a row).</summary>
        public bool StretchChildren { get => stretch; set { stretch = value; ApplyGroup(); } }

        protected virtual Transform ChildParent => GameObject.transform;

        protected abstract HorizontalOrVerticalLayoutGroup AddGroup(GameObject go);

        protected override GameObject Create(Transform parent)
        {
            var rt = UiFactory.Create(Name ?? GetType().Name, parent);
            group = AddGroup(rt.gameObject);
            ApplyGroup();
            return rt.gameObject;
        }

        protected override void OnBuilt()
        {
            foreach (var child in children.ToArray())
                child.Build(ChildParent, Style, Window);
        }

        public T Add<T>(T child) where T : Element
        {
            if (child == null) throw new ArgumentNullException(nameof(child));
            if (child.Parent != null) child.Parent.Remove(child);
            child.Parent = this;
            children.Add(child);
            if (IsBuilt) child.Build(ChildParent, Style, Window);
            return child;
        }

        public Container AddRange(params Element[] items)
        {
            foreach (var e in items) Add(e);
            return this;
        }

        public bool Remove(Element child)
        {
            if (!children.Remove(child)) return false;
            child.Parent = null;
            if (child.IsBuilt)
            {
                UnityEngine.Object.Destroy(child.GameObject);
                child.Teardown();
            }
            return true;
        }

        public void Clear()
        {
            foreach (var child in children.ToArray()) Remove(child);
        }

        protected internal override void Tick()
        {
            foreach (var child in children) if (child.IsBuilt) child.Tick();
        }

        protected internal override void LateTick()
        {
            foreach (var child in children) if (child.IsBuilt) child.LateTick();
        }

        protected internal override void Restyle(Skin style)
        {
            base.Restyle(style);
            ApplyGroup();
            foreach (var child in children) if (child.IsBuilt) child.Restyle(style);
        }

        internal override void Teardown()
        {
            foreach (var child in children) child.Teardown();
            group = null;
            base.Teardown();
        }

        private void ApplyGroup()
        {
            if (group == null) return;
            group.spacing = spacing ?? Style.Spacing;
            group.padding = new RectOffset(
                Mathf.RoundToInt(padding.Left), Mathf.RoundToInt(padding.Right),
                Mathf.RoundToInt(padding.Top), Mathf.RoundToInt(padding.Bottom));
            group.childAlignment = alignment;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childScaleWidth = false;
            group.childScaleHeight = false;
            ConfigureStretch(group, stretch);
        }

        protected abstract void ConfigureStretch(HorizontalOrVerticalLayoutGroup g, bool stretchChildren);
    }

    /// <summary>Stacks children top to bottom.</summary>
    public class Column : Container
    {
        public Column() : base(TextAnchor.UpperLeft, true) { }

        protected override HorizontalOrVerticalLayoutGroup AddGroup(GameObject go) => go.AddComponent<VerticalLayoutGroup>();

        protected override void ConfigureStretch(HorizontalOrVerticalLayoutGroup g, bool stretchChildren)
        {
            g.childForceExpandWidth = stretchChildren;
            g.childForceExpandHeight = false;
        }
    }

    /// <summary>Places children side by side.</summary>
    public class Row : Container
    {
        public Row() : base(TextAnchor.MiddleCenter, false) { }

        protected override HorizontalOrVerticalLayoutGroup AddGroup(GameObject go) => go.AddComponent<HorizontalLayoutGroup>();

        protected override void ConfigureStretch(HorizontalOrVerticalLayoutGroup g, bool stretchChildren)
        {
            g.childForceExpandWidth = false;
            g.childForceExpandHeight = stretchChildren;
        }
    }

    /// <summary>Empty space. Give it a size, or set FlexibleWidth/FlexibleHeight to let it soak up the rest.</summary>
    public sealed class Spacer : Element
    {
        public Spacer() { }
        public Spacer(float size) { PreferredWidth = size; PreferredHeight = size; }

        public static Spacer Flexible() => new Spacer { FlexibleWidth = 1, FlexibleHeight = 1 };

        protected override GameObject Create(Transform parent) => UiFactory.Create("Spacer", parent).gameObject;
    }

    /// <summary>A thin horizontal line.</summary>
    public sealed class Divider : Element
    {
        public float Height { get; set; } = 2f;
        public Color? Tint { get; set; }

        protected override GameObject Create(Transform parent)
        {
            var rt = UiFactory.Create("Divider", parent);
            UiFactory.AddImage(rt.gameObject, null, Tint ?? Style.SeparatorColor, UnityEngine.UI.Image.Type.Simple, false);
            if (PreferredHeight < 0) PreferredHeight = Height;
            return rt.gameObject;
        }
    }
}
