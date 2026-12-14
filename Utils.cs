using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

namespace PopupLib
{
    public static class Utils
    {
        // Assemblies and tasks

        public static bool IsAssemblyLoaded(string assemblyName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Any(a => string.Equals(a.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Blocks until the task finishes. Exceptions come out unwrapped.</summary>
        public static void WaitTask(Task task)
        {
            if (task == null) throw new ArgumentNullException(nameof(task));
            try { task.GetAwaiter().GetResult(); }
            catch (AggregateException e) when (e.InnerExceptions.Count == 1) { throw e.InnerException; }
        }

        public static T WaitTask<T>(Task<T> task)
        {
            if (task == null) throw new ArgumentNullException(nameof(task));
            return task.GetAwaiter().GetResult();
        }

        // Embedded resources. The name is the end of the full resource name, so "icon.png" is enough.

        public static byte[] GetResource(string name, Assembly assembly = null)
        {
            using (var stream = OpenResource(name, assembly ?? Assembly.GetCallingAssembly()))
            using (var memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }

        public static string GetStringResource(string name, Assembly assembly = null)
        {
            using (var stream = OpenResource(name, assembly ?? Assembly.GetCallingAssembly()))
            using (var reader = new StreamReader(stream))
            {
                return reader.ReadToEnd();
            }
        }

        public static Task<byte[]> GetResourceAsync(string name, Assembly assembly = null)
        {
            assembly = assembly ?? Assembly.GetCallingAssembly();
            return Task.Run(() => GetResource(name, assembly));
        }

        public static Task<string> GetStringResourceAsync(string name, Assembly assembly = null)
        {
            assembly = assembly ?? Assembly.GetCallingAssembly();
            return Task.Run(() => GetStringResource(name, assembly));
        }

        private static Stream OpenResource(string name, Assembly assembly)
        {
            string full = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.Equals(name, StringComparison.Ordinal) || n.EndsWith("." + name, StringComparison.Ordinal));
            if (full == null) throw new FileNotFoundException("No embedded resource named " + name + " in " + assembly.GetName().Name);
            return assembly.GetManifestResourceStream(full);
        }

        // Textures

        public static Texture2D LoadImage(byte[] data)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(texture, data))
            {
                UnityEngine.Object.Destroy(texture);
                throw new InvalidDataException("The data is not an image Unity can read.");
            }
            return texture;
        }

        public static Texture2D LoadImage(string path)
        {
            return LoadImage(File.ReadAllBytes(path));
        }

        public static Texture2D CreateSingleColorPixel(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        /// <summary>The purple the game uses for its own panels.</summary>
        public static Texture2D CreateDefaultTexture()
        {
            return CreateSingleColorPixel(new Color(84f / 256f, 45f / 256f, 134f / 256f, 1f));
        }

        // Events

        /// <summary>Calls every handler of a delegate, logging the ones that throw instead of stopping.</summary>
        public static void GenericEventSafeInvoke(Delegate handlers, params object[] args)
        {
            if (handlers == null) return;
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    handler.DynamicInvoke(args);
                }
                catch (TargetInvocationException e)
                {
                    Log.Error("Event handler " + handler.Method.Name, e.InnerException ?? e);
                }
                catch (Exception e)
                {
                    Log.Error("Event handler " + handler.Method.Name, e);
                }
            }
        }

        // Colors

        /// <summary>RRGGBB, two digits per channel.</summary>
        public static string ToHex(this Color color)
        {
            return Channel(color.r) + Channel(color.g) + Channel(color.b);
        }

        /// <summary>RRGGBBAA, two digits per channel.</summary>
        public static string ToHexWithAlpha(this Color color)
        {
            return color.ToHex() + Channel(color.a);
        }

        /// <summary>Same color with a different alpha.</summary>
        public static Color WithAlpha(this Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        private static string Channel(float value)
        {
            int v = Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
            return v.ToString("X2");
        }
    }
}
