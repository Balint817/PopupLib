using System;
using System.Collections.Generic;
using System.IO;
using LocalizeLib;
using UnityEngine;
using UnityEngine.Networking;

namespace PopupLib.UI.Components
{
    /// <summary>One entry of a <see cref="Windows.ForumWindow"/>: a title, the content and an optional picture.</summary>
    public class ForumObject
    {
        private static readonly List<ForumObject> loading = new List<ForumObject>();

        private string textureUrl;
        private Texture2D texture;
        private UnityWebRequest request;

        public ForumObject(LocalString titles, LocalString contents, bool isNew = false)
        {
            Titles = titles;
            Contents = contents;
            IsNew = isNew;
        }

        public LocalString Titles { get; set; }
        public LocalString Contents { get; set; }

        /// <summary>Shown with a marker in the list until the entry was opened once.</summary>
        public bool IsNew { get; set; }

        /// <summary>The picture shown above the content. Setting it cancels a download that is still running.</summary>
        public Texture2D Texture
        {
            get => texture;
            set
            {
                CancelLoad();
                texture = value;
            }
        }

        /// <summary>
        /// An http or https address is downloaded, anything else is read as a path to an image file.
        /// The picture appears in <see cref="Texture"/> once it is ready; a failure is logged and leaves it empty.
        /// </summary>
        public string TextureURL
        {
            get => textureUrl;
            set
            {
                CancelLoad();
                textureUrl = value;
                if (string.IsNullOrWhiteSpace(value)) return;

                if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    StartDownload(value);
                    return;
                }

                try { texture = Utils.LoadImage(File.ReadAllBytes(value)); }
                catch (Exception e) { Log.Error("Loading " + value, e); }
            }
        }

        /// <param name="deepCopyTexture">Copy the pixels too, instead of sharing the texture with the original.</param>
        public ForumObject Copy(bool deepCopyTexture = false)
        {
            var copy = new ForumObject(Titles, Contents, IsNew);
            if (!deepCopyTexture || texture == null)
            {
                copy.texture = texture;
            }
            else
            {
                copy.texture = CopyTexture(texture);
            }
            copy.textureUrl = textureUrl;
            if (texture == null && request != null) copy.StartDownload(textureUrl);
            return copy;
        }

        private static Texture2D CopyTexture(Texture2D source)
        {
            // Textures loaded from a file are not readable on the GPU side, so go through a render texture.
            var target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                var result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                result.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                result.Apply();
                return result;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private void StartDownload(string url)
        {
            try
            {
                request = UnityWebRequestTexture.GetTexture(url);
                request.SendWebRequest();
                loading.Add(this);
            }
            catch (Exception e)
            {
                Log.Error("Downloading " + url, e);
                request = null;
            }
        }

        private void CancelLoad()
        {
            if (request == null) return;
            loading.Remove(this);
            try { request.Dispose(); }
            catch (Exception) { }
            request = null;
        }

        private void Finish()
        {
            var done = request;
            request = null;
            try
            {
                if (string.IsNullOrEmpty(done.error))
                    texture = DownloadHandlerTexture.GetContent(done);
                else
                    Log.Warn("Could not download " + textureUrl + ": " + done.error);
            }
            catch (Exception e) { Log.Error("Reading " + textureUrl, e); }
            finally
            {
                try { done.Dispose(); }
                catch (Exception) { }
            }
        }

        // Called once per frame by the window manager.
        internal static void PollDownloads()
        {
            for (int i = loading.Count - 1; i >= 0; i--)
            {
                var item = loading[i];
                if (item.request == null) { loading.RemoveAt(i); continue; }
                if (!item.request.isDone) continue;
                loading.RemoveAt(i);
                item.Finish();
            }
        }
    }
}
