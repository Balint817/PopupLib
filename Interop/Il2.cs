using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PopupLib.Interop
{
    /// <summary>
    /// Small helpers that hide the differences between plain managed Unity and the
    /// Il2CppInterop proxies. Nothing outside this folder should need #if blocks.
    /// </summary>
    internal static class Il2
    {
        public static UnityAction Act(Action action)
        {
#if DUMPCHECK
            return new UnityAction(action);
#else
            return action;
#endif
        }

        public static UnityAction<T> Act<T>(Action<T> action)
        {
#if DUMPCHECK
            return new UnityAction<T>(action);
#else
            return action;
#endif
        }

        /// <summary>Copies an engine-side array into a managed list so callers don't care what the array type is.</summary>
        public static List<T> ToList<T>(IEnumerable<T> source)
        {
            var list = new List<T>();
            if (source == null) return list;
            foreach (var item in source) list.Add(item);
            return list;
        }

        private static Dictionary<string, Type> gameTypes;

        /// <summary>
        /// Looks a game type up by its short name, with or without the Il2Cpp namespace prefix.
        /// The first type found under that name wins.
        /// </summary>
        public static Type FindGameType(string shortName)
        {
            if (gameTypes == null)
            {
                gameTypes = new Dictionary<string, Type>();
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    string asmName = asm.GetName().Name;
                    if (!asmName.StartsWith("Il2Cpp", StringComparison.Ordinal) && !asmName.StartsWith("Assembly-CSharp", StringComparison.Ordinal))
                        continue;
                    Type[] types;
                    try { types = asm.GetTypes(); }
                    catch (ReflectionTypeLoadException e) { types = e.Types; }
                    catch (Exception) { continue; }
                    foreach (var t in types)
                    {
                        if (t != null && !gameTypes.ContainsKey(t.Name)) gameTypes[t.Name] = t;
                    }
                }
            }
            gameTypes.TryGetValue(shortName, out var found);
            return found;
        }

        /// <summary>
        /// Reads the generator's per-character and per-line results into plain arrays.
        /// The generator only exposes lists, and the list type differs between Il2Cpp and managed Unity.
        /// </summary>
        public static void ReadLayout(TextGenerator generator, out UICharInfo[] chars, out UILineInfo[] lines)
        {
#if DUMPCHECK
            var c = new List<UICharInfo>();
            var l = new List<UILineInfo>();
#else
            var c = new Il2CppSystem.Collections.Generic.List<UICharInfo>();
            var l = new Il2CppSystem.Collections.Generic.List<UILineInfo>();
#endif
            generator.GetCharacters(c);
            generator.GetLines(l);
            chars = new UICharInfo[c.Count];
            for (int i = 0; i < chars.Length; i++) chars[i] = c[i];
            lines = new UILineInfo[l.Count];
            for (int i = 0; i < lines.Length; i++) lines[i] = l[i];
        }
    }
}
