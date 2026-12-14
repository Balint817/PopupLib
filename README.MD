# PopupLib

Windows that look like the game's own. Nothing patches the game's windows: PopupLib draws its own overlay canvas (sorting order 30000) and works in every scene. The default look follows the game's menus (purple panels, rounded corners, cyan highlight) and is drawn in code; only the font is taken from the game at runtime.

## Presets

```csharp
using LocalizeLib;
using PopupLib.UI.Windows;

new MessageWindow("Saved.", "Settings").Show();

var ask = new PromptWindow("Delete the file?", "Confirm");
ask.OnCompletion += _ => { if (ask.Result == true) Delete(); };
ask.Show();

var name = new InputWindow("Name") { Placeholder = "Enter a name", CharacterLimit = 24 };
name.OnCompletion += _ => { if (name.Confirmed) Use(name.Result); };
name.Show();
```

`ForumWindow` shows a list of `ForumObject` pages with links in the content (`<link=id>text</link>`). `KeybindWindow` records a keybind and needs KeybindManager (`KeybindWindow.IsKeybindManagerLoaded`).

`Result` properties throw `InvalidOperationException` until the window completed. A window can be shown again: `Show()` resets it first while `AutoReset` is on.

## Composing your own

`Window` is the general window. Fill `Body` and `Footer` from the `Composing` event, or inherit from any preset and override `ComposeHeader`, `ComposeBody` and `ComposeFooter` (or `Compose` to replace everything).

```csharp
var w = new Window("Pick") { Width = 900f };
w.Composing += win =>
{
    win.Body.Add(new Label("Links work: <link=https://example.com>example</link>"));
    win.Footer.Add(new ActionButton("Done", () => win.Close()));
};
w.Show();
```

Elements are in `PopupLib.UI.Elements`: `Label`, `ActionButton`, `TextBox`, `CheckBox`, `Picture`, `Scroller`, `Column`, `Row`, `Spacer`, `Divider` and `CustomElement` for anything else. Windows are styled by `PopupLib.UI.Styling.Skin`; set `SkinOverride` on a window or replace `Skin.Current`.

## Other

`PopupLib.UI.Events` reports scene, menu, search and pause changes. `PopupUtils` has `ShowInfo`, `ActiveMenu`, `IsGamePaused` and similar. `WindowManager` lists open windows. Settings are in `UserData/PopupLib.cfg`: `Debug` for extra logging and `DumpSkin` to write what the skin sampler found to the log, and `SampleGameSkin` to copy colours, sizes and sprites from the game's message box instead of using the built-in look (experimental).

Limits: no keyboard or gamepad navigation, and the game keeps running under open windows.
