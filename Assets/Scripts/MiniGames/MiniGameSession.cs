using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// What carries over from one mini game screen to the next: which game and
/// level to play, and which menu panel to come back to. Static for the same
/// reason RunScore is - it is a handful of values that have to outlive a
/// scene load, and nothing about it needs a GameObject.
/// </summary>
public static class MiniGameSession
{
    public const string MainMenuScene = "MainMenu";

    public static bool HasSelection { get; private set; }
    public static MiniGameId Game { get; private set; }
    public static int Level { get; private set; } = 1;

    /// <summary>Set when coming back from a game: open that game's level list instead of the three cards.</summary>
    public static bool ReturnToLevels { get; private set; }

    /// <summary>Starts a level. Assumes the caller checked it is unlocked.</summary>
    public static void Launch(MiniGameId game, int level)
    {
        Game = game;
        Level = Mathf.Clamp(level, 1, MiniGameRules.LevelsPerGame);
        HasSelection = true;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        string scene = MiniGameCatalog.Load().Get(game).sceneName;
        SceneManager.LoadScene(scene);
    }

    /// <summary>Back to the mini games screen, on the level list of <paramref name="game"/>.</summary>
    public static void OpenLevelSelect(MiniGameId game)
    {
        Game = game;
        ReturnToLevels = true;
        LoadMenu();
    }

    /// <summary>Back to the mini games screen, on the three game cards.</summary>
    public static void OpenGamesMenu()
    {
        ReturnToLevels = false;
        LoadMenu();
    }

    /// <summary>Read once by the menu when it opens.</summary>
    public static bool ConsumeReturnToLevels()
    {
        bool r = ReturnToLevels;
        ReturnToLevels = false;
        return r;
    }

    public static void OpenMainMenu()
    {
        ReturnToLevels = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(MainMenuScene);
    }

    private static void LoadMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(MiniGameCatalog.MenuSceneName);
    }
}
