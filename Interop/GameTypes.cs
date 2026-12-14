// Every reference to a game type or an Il2Cpp-specific name lives in this file
// and in Il2.cs. If a MelonLoader update renames namespaces again, this is the
// only place that needs to change.

#if DUMPCHECK
// Compiled against the Cpp2IL dump (managed names, no Il2Cpp prefix).
global using GameMessageBox = Assets.Scripts.UI.Tips.AbstractMessageBox;
global using GameButtonType = Assets.Scripts.UI.Tips.ButtonType;
global using GameCanvasScaler = UICanvasScalerHandle;
global using GameDatabase = Assets.Scripts.Database.GlobalDataBase;
global using GameShowText = Assets.Scripts.UI.Controls.ShowText;
#else
global using GameMessageBox = Il2CppAssets.Scripts.UI.Tips.AbstractMessageBox;
global using GameButtonType = Il2CppAssets.Scripts.UI.Tips.ButtonType;
global using GameCanvasScaler = Il2Cpp.UICanvasScalerHandle;
global using GameDatabase = Il2CppAssets.Scripts.Database.GlobalDataBase;
global using GameShowText = Il2CppAssets.Scripts.UI.Controls.ShowText;
#endif
