using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Mini Games screen: the three game cards, and each game's five levels.
///
///   Main Menu -> [Games panel] -> [Levels panel] -> gameplay scene -> results
///
/// Both panels live in one scene (MiniGames) and are switched on and off, the
/// way LevelSelect switches its place picker and level grid. Coming back from
/// a game opens straight onto that game's levels (MiniGameSession).
///
/// Everything visible comes from the two prefabs and the references below, so
/// replacing the placeholder UI with Canva art never touches this file.
/// </summary>
public class MiniGamesMenuController : MonoBehaviour
{
    [Header("Games panel")]
    public GameObject gamesPanel;
    public Transform cardsContainer;
    public MiniGameCardView cardPrefab;
    public Button backToMainMenuButton;
    [Tooltip("Optional: 'Mini game stars: 12 / 45'.")]
    public Text totalStarsLabel;

    [Header("Levels panel")]
    public GameObject levelsPanel;
    public Transform levelsContainer;
    public MiniGameLevelButton levelButtonPrefab;
    public Button backToGamesButton;
    public Text levelsTitle;
    public Text levelsSubtitle;
    [Tooltip("Tinted with the selected game's colour.")]
    public Image levelsHeader;
    [Tooltip("Optional: the selected game's picture beside its title.")]
    public Image levelsIcon;

    [Header("Locked level message")]
    public GameObject lockedPopup;
    public Text lockedMessage;
    public Button lockedOkButton;

    private MiniGameCatalog catalog;
    private MiniGameId selected;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        VolumeSettings.Apply();
        catalog = MiniGameCatalog.Load();

        if (backToMainMenuButton != null) backToMainMenuButton.onClick.AddListener(MiniGameSession.OpenMainMenu);
        if (backToGamesButton != null) backToGamesButton.onClick.AddListener(ShowGames);
        if (lockedOkButton != null) lockedOkButton.onClick.AddListener(HideLocked);
        HideLocked();

        if (MiniGameSession.ConsumeReturnToLevels()) ShowLevels(MiniGameSession.Game);
        else ShowGames();
    }

    void Update()
    {
        // Android's back button.
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (lockedPopup != null && lockedPopup.activeSelf) HideLocked();
        else if (levelsPanel != null && levelsPanel.activeSelf) ShowGames();
        else MiniGameSession.OpenMainMenu();
    }

    public void ShowGames()
    {
        if (gamesPanel != null) gamesPanel.SetActive(true);
        if (levelsPanel != null) levelsPanel.SetActive(false);
        Clear(cardsContainer);

        foreach (MiniGameId id in MiniGameRules.AllGames)
        {
            MiniGameDefinition def = catalog.Get(id);
            if (cardPrefab == null || cardsContainer == null) break;
            MiniGameCardView card = Instantiate(cardPrefab, cardsContainer);
            card.name = "Card_" + id;
            MiniGameId captured = id;
            card.Show(def, MiniGameProgress.TotalStars(id), () => ShowLevels(captured));
        }

        if (totalStarsLabel != null)
            totalStarsLabel.text = "Mini game stars: " + MiniGameProgress.TotalStarsAllGames() + " / " +
                                   (MiniGameRules.MaxStarsPerGame * MiniGameRules.AllGames.Length);
    }

    public void ShowLevels(MiniGameId id)
    {
        selected = id;
        MiniGameDefinition def = catalog.Get(id);
        if (gamesPanel != null) gamesPanel.SetActive(false);
        if (levelsPanel != null) levelsPanel.SetActive(true);
        if (levelsTitle != null) levelsTitle.text = def.title;
        if (levelsSubtitle != null)
            levelsSubtitle.text = "Stars: " + MiniGameProgress.TotalStars(id) + " / " + MiniGameRules.MaxStarsPerGame;
        if (levelsHeader != null) levelsHeader.color = def.color;
        if (levelsIcon != null)
        {
            levelsIcon.sprite = def.icon;
            levelsIcon.enabled = def.icon != null;
        }

        Clear(levelsContainer);
        for (int level = 1; level <= MiniGameRules.LevelsPerGame; level++)
        {
            if (levelButtonPrefab == null || levelsContainer == null) break;
            MiniGameLevelSpec spec = def.Level(level);
            bool open = MiniGameProgress.IsUnlocked(id, level);
            MiniGameLevelButton b = Instantiate(levelButtonPrefab, levelsContainer);
            b.name = "Level_" + level;
            int captured = level;
            b.Show(level, MiniGameRules.PoolLabel(spec.pool) + "\n" + Describe(id, spec),
                   MiniGameProgress.BestStars(id, level), open, def.color,
                   () => OnLevelPressed(captured));
        }
    }

    private void OnLevelPressed(int level)
    {
        if (MiniGameProgress.IsUnlocked(selected, level))
        {
            MiniGameSession.Launch(selected, level);
            return;
        }
        if (lockedMessage != null) lockedMessage.text = MiniGameRules.LockReason(level);
        if (lockedPopup != null) lockedPopup.SetActive(true);
    }

    private void HideLocked()
    {
        if (lockedPopup != null) lockedPopup.SetActive(false);
    }

    /// <summary>The level's size in a few words: "5 words, 2 pictures", "4 pairs".</summary>
    public static string Describe(MiniGameId id, MiniGameLevelSpec spec)
    {
        switch (id)
        {
            case MiniGameId.HanapinMo: return spec.questionCount + " words, " + spec.choiceCount + " pictures";
            case MiniGameId.SabihinMo: return spec.questionCount + " words" + (spec.hintsFromStart ? ", with hints" : "");
            default: return spec.pairCount + " pairs";
        }
    }

    private void Clear(Transform container)
    {
        if (container == null) return;
        for (int i = container.childCount - 1; i >= 0; i--)
        {
            GameObject child = container.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }
}
