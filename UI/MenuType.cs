namespace PopupLib.UI
{
    /// <summary>Where the player is in the game's menus. Sub pages of a screen get their own values.</summary>
    public enum MenuType
    {
        None = -100,
        Welcome = -1,
        Unknown = 0,
        MainMenu = 1,
        LevelSelect = 2,
        Shop = 3,
        Settings = 100,
        Characters = 101,
        Elfins = 102,
        Trove = 103,
        Achievements = 104,
        Loading = 1000,
        InGame = 1001,
        Victory = 1002,
        FailScreen = 1003,
        Settings_Offset = 10000,
        Settings_Controls = 10001,
        Settings_Display = 10002,
        Settings_Display_FeverBG = 10003,
        Settings_Display_Brightness = 10004,
        Settings_Audio = 10005,
        Settings_Streamer = 10006,
        Settings_Credits = 10007,
        Settings_GoodsStore = 10008,
        Settings_QA = 10009,
    }
}
