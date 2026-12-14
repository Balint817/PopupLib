using System;
using LocalizeLib;
using PopupLib.Interop;
using PopupLib.UI.Elements;
using PopupLib.UI.Styling;
using UnityEngine;
using UnityEngine.UI;

namespace PopupLib.UI.Windows.Abstract
{
    /// <summary>
    /// Everything a window needs: the overlay panel, a header, body and footer made of elements, queueing,
    /// closing and the language and skin updates. Subclass and override ComposeHeader, ComposeBody and
    /// ComposeFooter to change or extend what the presets do, or override <see cref="Compose"/> to lay
    /// everything out yourself. A window is composed from scratch each time it is shown.
    /// </summary>
    public abstract class BaseWindow
    {
        private RectTransform root;
        private CanvasGroup group;
        private Skin activeSkin;
        private Scroller bodyScroller;
        private float age;
        private int frames;
        private int seenLanguageVersion;

        // Content

        /// <summary>The label showing the title, if the header created one.</summary>
        public Label TitleLabel { get; protected set; }

        public Column Header { get; private set; }
        public Column Body { get; private set; }
        public Row Footer { get; private set; }

        // Behaviour

        /// <summary>Panel width in canvas units. Defaults to the skin's width.</summary>
        public float? Width { get; set; }
        /// <summary>Dims everything behind the window and blocks clicks on it.</summary>
        public bool Modal { get; set; } = true;
        public bool CloseOnBackdropClick { get; set; }
        public bool CloseOnEscape { get; set; }
        public bool ShowCloseButton { get; set; }
        public bool CloseOnSceneChange { get; set; }
        /// <summary>Wrap the body in a scroll area that kicks in when the content gets tall.</summary>
        public bool ScrollBody { get; set; } = true;
        /// <summary>Tallest the body may get before it scrolls. Defaults to 55% of the reference height.</summary>
        public float? MaxBodyHeight { get; set; }
        public ShowMode Mode { get; set; } = ShowMode.Queue;
        /// <summary>Use a different look for this window only. Start from Skin.Current.Clone().</summary>
        public Skin SkinOverride { get; set; }

        // State

        public bool IsOpen { get; internal set; }
        public bool IsQueued { get; internal set; }

        /// <summary>Show a window again after it completed without calling Reset first.</summary>
        public bool AutoReset { get; set; } = true;

        /// <summary>PopupLib is running, so the window can be created and shown. It does not depend on the scene.</summary>
        public bool IsLoaded => ModMain.IsLoaded;

        /// <summary>Show would work right now.</summary>
        public bool IsShowReady => ModMain.IsLoaded && !IsOpen && !IsQueued;

        /// <summary>The window was opened at least once since the last Reset.</summary>
        public bool Activated { get; private set; }

        /// <summary>The window was opened and has been closed again since the last Reset. Results can be read.</summary>
        public bool Completed { get; private set; }

        public CloseReason? ClosedBy { get; private set; }
        public Skin ActiveSkin => activeSkin;
        public RectTransform PanelRect { get; private set; }
        public RectTransform RootRect => root;

        /// <summary>Raised first when Show starts building the window, before anything exists.</summary>
        public event Action<BaseWindow> OnEarlyInternalShow;
        /// <summary>Raised once the window is built and on screen.</summary>
        public event Action<BaseWindow> OnInternalShow;
        /// <summary>Raised after the window closed, whatever the reason.</summary>
        public event Action<BaseWindow> OnCompletion;
        /// <summary>Raised when composing or showing the window failed, or one of its own handlers threw.</summary>
        public event Action<BaseWindow, Exception> OnInternalException;

        public event Action<BaseWindow, CloseRequest> Closing;
        public event Action<BaseWindow, CloseReason> Closed;

        // Overridable pieces

        /// <summary>Called once per Show, before anything is built. Fill Header, Body and Footer here.</summary>
        protected virtual void Compose()
        {
            ComposeHeader(Header);
            ComposeBody(Body);
            ComposeFooter(Footer);
        }

        protected virtual void ComposeHeader(Column header)
        {
            bool hasTitle = HeaderTitle != null;
            if (!hasTitle && !ShowCloseButton) return;

            var row = header.Add(new Row { StretchChildren = true });
            if (hasTitle)
            {
                TitleLabel = new Label(string.Empty, LabelStyle.Title) { FlexibleWidth = 1f, Alignment = TextAnchor.MiddleLeft };
                TitleLabel.Source = () => HeaderTitle?.Current() ?? string.Empty;
                row.Add(TitleLabel);
            }
            else
            {
                row.Add(new Spacer { FlexibleWidth = 1f });
            }
            if (ShowCloseButton)
            {
                var close = new ActionButton("X", () => Close(CloseReason.Button), ButtonEmphasis.Secondary) { MinWidth = 80f };
                row.Add(close);
            }
            header.Add(new Divider());
        }

        /// <summary>The title shown in the header, or null for no title.</summary>
        protected virtual LocalString HeaderTitle => null;

        protected virtual void ComposeBody(Column body) { }

        protected virtual void ComposeFooter(Row footer) { }

        /// <summary>The window has been built and is on screen (it may still be fading in).</summary>
        protected virtual void OnShown() { }

        /// <summary>Called once per frame while the window is open.</summary>
        protected virtual void OnTick(float deltaTime) { }

        /// <summary>Return false to keep the window open. Runs before the Closing event.</summary>
        protected virtual bool OnClosing(CloseReason reason) => true;

        protected virtual void OnClosed(CloseReason reason) { }

        /// <summary>Called by Reset. Clear results and per-run state here.</summary>
        protected virtual void OnReset() { }

        /// <summary>Last chance to adjust the raw panel objects before the elements are built.</summary>
        protected virtual void OnPanelCreated(RectTransform panel, Image background) { }

        // Public API

        /// <summary>
        /// Opens the window, or queues it behind the ones that are already open. Returns false if it is already
        /// open or queued, or if it completed earlier and AutoReset is off.
        /// </summary>
        public bool Show()
        {
            if (IsOpen || IsQueued) return false;
            if (Activated)
            {
                if (!AutoReset) return false;
                Reset();
            }
            return WindowManager.Show(this);
        }

        /// <summary>Forget that the window ever ran, so it can be shown again and its results are cleared.</summary>
        public void Reset()
        {
            if (IsOpen || IsQueued) throw new InvalidOperationException("A window that is open or queued cannot be reset.");
            Activated = false;
            Completed = false;
            ClosedBy = null;
            OnReset();
        }

        /// <summary>Close, or cancel the queue entry if the window has not opened yet. OnClosing and handlers may refuse.</summary>
        public bool Close(CloseReason reason = CloseReason.Programmatic) => CloseCore(reason, false);

        /// <summary>Close no matter what. Nothing gets to refuse.</summary>
        public void ForceClose() => CloseCore(CloseReason.Programmatic, true);

        private bool CloseCore(CloseReason reason, bool force)
        {
            if (IsQueued && !IsOpen)
            {
                WindowManager.Unqueue(this);
                return true;
            }
            if (!IsOpen) return false;

            if (!force)
            {
                bool allowed;
                try { allowed = OnClosing(reason); }
                catch (Exception e) { Fail("OnClosing", e); allowed = true; }
                if (!allowed) return false;

                var request = new CloseRequest(reason);
                try { Closing?.Invoke(this, request); }
                catch (Exception e) { Fail("Closing handler", e); }
                if (request.Cancel) return false;
            }

            WindowManager.Remove(this);
            ClosedBy = reason;
            Completed = true;
            Teardown();
            try { OnClosed(reason); }
            catch (Exception e) { Fail("OnClosed", e); }
            try { Closed?.Invoke(this, reason); }
            catch (Exception e) { Fail("Closed handler", e); }
            try { OnCompletion?.Invoke(this); }
            catch (Exception e) { Fail("OnCompletion handler", e); }
            return true;
        }

        internal void Fail(string where, Exception e)
        {
            Log.Error(GetType().Name + ": " + where, e);
            try { OnInternalException?.Invoke(this, e); }
            catch (Exception inner) { Log.Error("OnInternalException handler", inner); }
        }

        // Plumbing

        internal void Open(Transform canvasRoot)
        {
            ClosedBy = null;
            Completed = false;
            Activated = true;
            try { OnEarlyInternalShow?.Invoke(this); }
            catch (Exception e) { Fail("OnEarlyInternalShow handler", e); }
            activeSkin = SkinOverride ?? Skin.Current;
            seenLanguageVersion = LocalizeLib.Utils.LanguageVersion;
            age = 0f;
            frames = 0;

            Header = new Column { Name = "Header", Spacing = 12f };
            if (ScrollBody)
            {
                bodyScroller = new Scroller
                {
                    Name = "BodyScroller",
                    MaxHeight = MaxBodyHeight ?? activeSkin.ReferenceResolution.y * 0.55f,
                };
                Body = bodyScroller.Content;
                Body.Name = "Body";
            }
            else
            {
                bodyScroller = null;
                Body = new Column { Name = "Body" };
            }
            Footer = new Row { Name = "Footer", Spacing = activeSkin.Spacing, ChildAlignment = TextAnchor.MiddleCenter };
            TitleLabel = null;

            Compose();

            BuildObjects(canvasRoot);
            IsOpen = true;
            try { OnShown(); }
            catch (Exception e) { Fail("OnShown", e); }
            try { OnInternalShow?.Invoke(this); }
            catch (Exception e) { Fail("OnInternalShow handler", e); }
        }

        private void BuildObjects(Transform canvasRoot)
        {
            var skin = activeSkin;

            root = UiFactory.Create(GetType().Name, canvasRoot);
            UiFactory.Stretch(root);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var backdrop = UiFactory.Create("Backdrop", root);
            UiFactory.Stretch(backdrop);
            var backdropImage = UiFactory.AddImage(backdrop.gameObject, null,
                Modal ? skin.BackdropColor : new Color(0f, 0f, 0f, 0f), Image.Type.Simple, Modal);
            if (Modal && CloseOnBackdropClick)
            {
                var button = backdrop.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = backdropImage;
                button.onClick.AddListener(Il2.Act(() => Close(CloseReason.Backdrop)));
            }

            var panel = UiFactory.Create("Panel", root);
            PanelRect = panel;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(Width ?? skin.PanelWidth, 0f);
            var panelImage = UiFactory.AddImage(panel.gameObject, skin.PanelSprite, skin.PanelColor, skin.PanelImageType, true);

            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            int pad = Mathf.RoundToInt(skin.PanelPadding);
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = skin.Spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            OnPanelCreated(panel, panelImage);

            SyncSections();

            Header.Build(panel, skin, this);
            if (bodyScroller != null) bodyScroller.Build(panel, skin, this);
            else Body.Build(panel, skin, this);
            Footer.Build(panel, skin, this);
        }

        // Empty sections must not leave gaps behind in the panel's layout.
        private void SyncSections()
        {
            SetVisible(Header, Header.Children.Count > 0);
            SetVisible(Footer, Footer.Children.Count > 0);
            if (bodyScroller != null) SetVisible(bodyScroller, Body.Children.Count > 0);
            else SetVisible(Body, Body.Children.Count > 0);
        }

        private static void SetVisible(Element e, bool visible)
        {
            if (e.Visible != visible) e.Visible = visible;
        }

        internal void Tick(float dt)
        {
            if (!IsOpen) return;
            SyncSections();

            frames++;
            if (frames > 2) age += dt;
            if (group != null)
            {
                float fade = activeSkin.FadeSeconds;
                group.alpha = frames <= 2 ? 0f : (fade <= 0f ? 1f : Mathf.Clamp01(age / fade));
            }

            if (LocalizeLib.Utils.LanguageVersion != seenLanguageVersion)
            {
                seenLanguageVersion = LocalizeLib.Utils.LanguageVersion;
                if (SkinOverride == null) activeSkin = Skin.Current;
                RestyleAll();
            }

            Header.Tick();
            if (bodyScroller != null) bodyScroller.Tick(); else Body.Tick();
            Footer.Tick();

            try { OnTick(dt); }
            catch (Exception e) { Fail("OnTick", e); }
        }

        internal void LateTick()
        {
            if (!IsOpen) return;
            Header.LateTick();
            if (bodyScroller != null) bodyScroller.LateTick(); else Body.LateTick();
            Footer.LateTick();
        }

        private void RestyleAll()
        {
            Header.Restyle(activeSkin);
            if (bodyScroller != null) bodyScroller.Restyle(activeSkin); else Body.Restyle(activeSkin);
            Footer.Restyle(activeSkin);
        }

        // Cleans up after an Open that threw halfway.
        internal void Abort()
        {
            try { Teardown(); }
            catch (Exception e) { Log.Error("Cleaning up " + GetType().Name, e); }
        }

        private void Teardown()
        {
            IsOpen = false;
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            Header?.Teardown();
            if (bodyScroller != null) bodyScroller.Teardown(); else Body?.Teardown();
            Footer?.Teardown();
            root = null; group = null; PanelRect = null; bodyScroller = null;
        }
    }
}
