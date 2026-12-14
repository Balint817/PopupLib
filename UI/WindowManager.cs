using System;
using System.Collections.Generic;
using System.Reflection;
using PopupLib.UI.Styling;
using PopupLib.UI.Windows;
using PopupLib.UI.Windows.Abstract;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PopupLib.UI
{
    /// <summary>
    /// Owns the overlay canvas the windows live on and decides which window is visible when.
    /// Windows are normally shown through <see cref="Window.Show"/>; this class is the place to ask
    /// what is currently open or to close everything.
    /// </summary>
    public static class WindowManager
    {
        private static readonly List<BaseWindow> open = new List<BaseWindow>();
        private static readonly Queue<BaseWindow> queue = new Queue<BaseWindow>();
        private static GameObject rootObject;
        private static Canvas canvas;
        private static CanvasScaler scaler;
        private static bool escapeUnavailable;

        /// <summary>
        /// Sorting order of the overlay canvas. The default stays one below the canvas that holds the game's own
        /// tips and toasts, so a toast is still visible over an open window. When that canvas cannot be found
        /// the value is used as it is.
        /// </summary>
        public static int SortingOrder { get; set; } = 30000;

        public static IReadOnlyList<BaseWindow> OpenWindows => open;
        public static BaseWindow Top => open.Count > 0 ? open[open.Count - 1] : null;
        public static bool AnyOpen => open.Count > 0;
        public static int QueuedCount => queue.Count;

        public static event Action<BaseWindow> WindowOpened;
        public static event Action<BaseWindow> WindowClosed;

        public static bool Show(BaseWindow window)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));
            if (window.IsOpen || window.IsQueued) return false;

            switch (window.Mode)
            {
                case ShowMode.Queue:
                    if (open.Count > 0 || queue.Count > 0)
                    {
                        queue.Enqueue(window);
                        window.IsQueued = true;
                        return true;
                    }
                    break;
                case ShowMode.Replace:
                    CloseAll(CloseReason.Replaced);
                    break;
            }
            return OpenNow(window);
        }

        public static void CloseAll(CloseReason reason)
        {
            while (queue.Count > 0) queue.Dequeue().IsQueued = false;
            foreach (var w in open.ToArray()) w.Close(reason);
        }

        internal static void Unqueue(BaseWindow window)
        {
            if (!window.IsQueued) return;
            var keep = new List<BaseWindow>();
            while (queue.Count > 0)
            {
                var w = queue.Dequeue();
                if (w != window) keep.Add(w);
            }
            foreach (var w in keep) queue.Enqueue(w);
            window.IsQueued = false;
        }

        internal static void Remove(BaseWindow window)
        {
            open.Remove(window);
            try { WindowClosed?.Invoke(window); }
            catch (Exception e) { Log.Error("WindowClosed handler", e); }
        }

        private static bool OpenNow(BaseWindow window)
        {
            try
            {
                EnsureRoot();
                window.IsQueued = false;
                open.Add(window);
                window.Open(rootObject.transform);
                try { WindowOpened?.Invoke(window); }
                catch (Exception e) { Log.Error("WindowOpened handler", e); }
                return true;
            }
            catch (Exception e)
            {
                window.Fail("Open", e);
                open.Remove(window);
                window.Abort();
                return false;
            }
        }

        private static void EnsureRoot()
        {
            var skin = Skin.Current;
            if (rootObject == null)
            {
                rootObject = new GameObject("PopupLib Root");
                UnityEngine.Object.DontDestroyOnLoad(rootObject);
                rootObject.AddComponent<RectTransform>();
                canvas = rootObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                scaler = rootObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                rootObject.AddComponent<GraphicRaycaster>();
            }
            canvas.sortingOrder = ResolveSortingOrder();
            scaler.referenceResolution = skin.ReferenceResolution;
            scaler.matchWidthOrHeight = skin.MatchWidthOrHeight;

            if (EventSystem.current == null)
            {
                Log.Warn("No EventSystem in the scene, creating one so windows can be clicked.");
                var es = new GameObject("PopupLib EventSystem");
                UnityEngine.Object.DontDestroyOnLoad(es);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private static int ResolveSortingOrder()
        {
            try
            {
                var type = Interop.Il2.FindGameType("PnlTipsManager");
                if (type == null) return SortingOrder;
                const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
                object instance = type.GetProperty("instance", flags)?.GetValue(null) ?? type.GetField("instance", flags)?.GetValue(null);
                var component = instance as Component;
                if (component == null) return SortingOrder;
                var tips = component.GetComponentInParent<Canvas>();
                if (tips == null) return SortingOrder;
                int order = tips.rootCanvas.sortingOrder;
                return Math.Min(SortingOrder, order - 1);
            }
            catch (Exception e)
            {
                Log.Debug("Could not read the tips canvas order: " + e.Message);
                return SortingOrder;
            }
        }

        internal static void Tick()
        {
            Components.ForumObject.PollDownloads();
            if (open.Count == 0 && queue.Count == 0) return;

            float dt = Time.unscaledDeltaTime;
            foreach (var w in open.ToArray())
            {
                try { w.Tick(dt); }
                catch (Exception e) { Log.Error("Window tick", e); }
            }

            HandleEscape();

            if (open.Count == 0)
            {
                while (queue.Count > 0)
                {
                    var next = queue.Dequeue();
                    next.IsQueued = false;
                    if (OpenNow(next)) break;
                }
            }
        }

        internal static void LateTick()
        {
            if (open.Count == 0) return;
            foreach (var w in open.ToArray())
            {
                try { w.LateTick(); }
                catch (Exception e) { Log.Error("Window late tick", e); }
            }
        }

        internal static void OnSceneLoaded(string sceneName)
        {
            foreach (var w in open.ToArray())
                if (w.CloseOnSceneChange) w.Close(CloseReason.SceneChange);
        }

        private static void HandleEscape()
        {
            if (escapeUnavailable || open.Count == 0) return;
            try
            {
                if (!Input.GetKeyDown(KeyCode.Escape)) return;
            }
            catch (Exception)
            {
                // The game may not ship the legacy input backend. Stop asking.
                escapeUnavailable = true;
                return;
            }
            var top = Top;
            if (top != null && top.CloseOnEscape) top.Close(CloseReason.Escape);
        }
    }
}
