using System;
using MelonLoader;

namespace PopupLib
{
    internal static class Log
    {
        private static MelonLogger.Instance logger;
        internal static MelonPreferences_Entry<bool> DebugEntry;
        internal static MelonPreferences_Entry<bool> DumpSkinEntry;
        internal static MelonPreferences_Entry<bool> SampleColorsEntry;

        internal static void Init(MelonLogger.Instance instance)
        {
            logger = instance;
            var cat = MelonPreferences.CreateCategory("PopupLib");
            cat.SetFilePath("UserData/PopupLib.cfg");
            DebugEntry = cat.CreateEntry("Debug", false, description: "Verbose logging.");
            DumpSkinEntry = cat.CreateEntry("DumpSkin", false,
                description: "Log what the skin sampler found in the game's own message box, and the box's hierarchy.");
            SampleColorsEntry = cat.CreateEntry("SampleGameSkin", false,
                description: "Copy colours, sizes and sprites from the game's own message box instead of using the built-in menu look. Experimental.");
        }

        internal static bool SampleColorsEnabled => SampleColorsEntry != null && SampleColorsEntry.Value;

        internal static bool DebugEnabled => DebugEntry != null && DebugEntry.Value;

        public static void Info(string s) => logger?.Msg(s);
        public static void Info(string s, ConsoleColor color) => logger?.Msg(color, s);
        public static void Warn(string s) => logger?.Warning(s);
        public static void Error(string s) => logger?.Error(s);
        public static void Error(string context, Exception e) => logger?.Error(context + ": " + e);
        public static void Debug(string s) { if (DebugEnabled) logger?.Msg("[debug] " + s); }
    }
}
