using System;
using UnityEngine;

/// <summary>
/// One mini game as the menus show it: its name, colour, picture, blurb,
/// gameplay scene and five levels.
/// </summary>
[Serializable]
public class MiniGameDefinition
{
    public MiniGameId id;
    public string title = "";
    [TextArea(2, 4)] public string description = "";

    [Tooltip("Placeholder theme colour. Used for the card, the level buttons and the gameplay header " +
             "until the Canva art replaces them.")]
    public Color color = Color.gray;

    [Tooltip("Optional card picture. Empty draws a coloured placeholder with the game's initials.")]
    public Sprite icon;

    [Tooltip("The gameplay scene. One scene per game; the level is handed over in MiniGameSession.")]
    public string sceneName = "";

    [Tooltip("Exactly five, Level 1 to Level 5.")]
    public MiniGameLevelSpec[] levels = new MiniGameLevelSpec[0];

    public MiniGameLevelSpec Level(int level)
    {
        if (levels != null)
            foreach (MiniGameLevelSpec l in levels)
                if (l != null && l.level == level) return l;
        return MiniGameRules.DefaultSpec(id, level);
    }
}

/// <summary>
/// The three games and their 15 levels, as data. Lives at
/// Assets/Resources/MiniGames/MiniGameCatalog.asset and is created there by
/// Tools > SALINLAHI > Build Mini Games Scenes the first time - after that the
/// builder leaves it alone, so numbers changed in the Inspector stay changed.
///
/// With no asset at all the game builds the same catalog in memory from
/// MiniGameRules.DefaultSpec, so nothing breaks before the builder is run.
/// </summary>
[CreateAssetMenu(fileName = "MiniGameCatalog", menuName = "SALINLAHI/Mini Game Catalog")]
public class MiniGameCatalog : ScriptableObject
{
    public const string ResourcePath = "MiniGames/MiniGameCatalog";

    public const string MenuSceneName = "MiniGames";

    public MiniGameDefinition[] games = new MiniGameDefinition[0];

    public MiniGameDefinition Get(MiniGameId id)
    {
        if (games != null)
            foreach (MiniGameDefinition g in games)
                if (g != null && g.id == id) return g;
        return DefaultDefinition(id);
    }

    private static MiniGameCatalog cached;

    public static MiniGameCatalog Load()
    {
        if (cached != null) return cached;
        cached = Resources.Load<MiniGameCatalog>(ResourcePath);
        if (cached == null)
        {
            cached = CreateInstance<MiniGameCatalog>();
            cached.FillDefaults();
        }
        return cached;
    }

    /// <summary>The agreed three games and level table. Used by the builder and as the no-asset fallback.</summary>
    public void FillDefaults()
    {
        games = new MiniGameDefinition[MiniGameRules.AllGames.Length];
        for (int i = 0; i < games.Length; i++) games[i] = DefaultDefinition(MiniGameRules.AllGames[i]);
    }

    public static MiniGameDefinition DefaultDefinition(MiniGameId id)
    {
        MiniGameDefinition d = new MiniGameDefinition { id = id };
        switch (id)
        {
            case MiniGameId.HanapinMo:
                d.title = "Hanapin Mo!";
                d.description = "Listen to the word, then tap the picture that matches.";
                d.color = new Color(0.16f, 0.45f, 0.85f);
                d.sceneName = "MiniGame_HanapinMo";
                break;
            case MiniGameId.SabihinMo:
                d.title = "Sabihin Mo!";
                d.description = "Look at the picture, press the microphone and say the Filipino word.";
                d.color = new Color(0.18f, 0.62f, 0.30f);
                d.sceneName = "MiniGame_SabihinMo";
                break;
            default:
                d.title = "Hanap-Pares";
                d.description = "Turn over two cards at a time. Match each word with its picture.";
                d.color = new Color(0.52f, 0.30f, 0.78f);
                d.sceneName = "MiniGame_HanapPares";
                break;
        }
        d.levels = new MiniGameLevelSpec[MiniGameRules.LevelsPerGame];
        for (int l = 1; l <= MiniGameRules.LevelsPerGame; l++) d.levels[l - 1] = MiniGameRules.DefaultSpec(id, l);
        return d;
    }
}
