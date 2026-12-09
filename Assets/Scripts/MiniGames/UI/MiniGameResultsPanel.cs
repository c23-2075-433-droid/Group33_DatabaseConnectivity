using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Everything the results screen shows, worked out by the controller.</summary>
public class MiniGameResultData
{
    public string gameTitle;
    public int level;
    public bool isPairs;
    public int correct;
    public int incorrect;
    public int accuracy;
    public int points;
    public int stars;
    public int bestScore;
    public bool newBest;
    /// <summary>Questions left out because the microphone or recogniser failed.</summary>
    public int excluded;
    /// <summary>Nothing countable happened (e.g. no working microphone) - nothing was saved.</summary>
    public bool noScore;
    public string unlockedText;
    public bool hasNextLevel;
}

/// <summary>
/// The results screen shared by all three games. Presentation only: the
/// result was saved before this opened (MiniGameController.Finish), so no
/// button here can lose it.
/// </summary>
public class MiniGameResultsPanel : MonoBehaviour
{
    [Tooltip("Switched on when a level ends. A child of this object, not this object itself.")]
    public GameObject root;
    public Text gameAndLevel;
    public Text headline;
    public Text encouragement;
    public MiniGameStars stars;
    public Text correctLabel;
    public Text incorrectLabel;
    public Text accuracyLabel;
    public Text pointsLabel;
    public Text bestLabel;
    [Tooltip("'New! Level 4 is open.' Hidden when nothing was unlocked.")]
    public Text unlockedLabel;

    [Header("Buttons")]
    public Button playAgainButton;
    public Button nextLevelButton;
    public Button levelSelectButton;
    public Button gamesMenuButton;

    void Awake()
    {
        if (root != null) root.SetActive(false);
    }

    public bool IsOpen => root != null && root.activeSelf;

    public void Show(MiniGameResultData r, Action playAgain, Action nextLevel, Action levelSelect, Action gamesMenu)
    {
        if (gameAndLevel != null) gameAndLevel.text = r.gameTitle + "  -  Level " + r.level;

        if (r.noScore)
        {
            Set(headline, "Let's try again!");
            Set(encouragement, "The microphone did not work this time, so nothing was scored. " +
                               "Check that the microphone is allowed, then play again.");
        }
        else
        {
            Set(headline, MiniGameRules.FeedbackFor(r.stars));
            Set(encouragement, MiniGameRules.EncouragementFor(r.stars));
        }
        if (stars != null) stars.Set(r.noScore ? 0 : r.stars);

        Set(correctLabel, (r.isPairs ? "Pairs matched: " : "Correct answers: ") + r.correct);
        Set(incorrectLabel, (r.isPairs ? "Wrong tries: " : "Incorrect tries: ") + r.incorrect);
        string acc = "Accuracy: " + r.accuracy + "%";
        if (r.excluded > 0) acc += "  (" + r.excluded + " skipped - microphone trouble)";
        Set(accuracyLabel, acc);
        Set(pointsLabel, "Points: " + r.points);
        Set(bestLabel, "Best score: " + r.bestScore + (r.newBest ? "  - New best!" : ""));

        if (unlockedLabel != null)
        {
            unlockedLabel.gameObject.SetActive(!string.IsNullOrEmpty(r.unlockedText));
            unlockedLabel.text = r.unlockedText ?? "";
        }

        Bind(playAgainButton, playAgain);
        Bind(nextLevelButton, nextLevel);
        Bind(levelSelectButton, levelSelect);
        Bind(gamesMenuButton, gamesMenu);
        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(r.hasNextLevel);

        if (root != null) root.SetActive(true);
    }

    private static void Set(Text t, string s)
    {
        if (t != null) t.text = s;
    }

    private static void Bind(Button b, Action a)
    {
        if (b == null) return;
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(() => a?.Invoke());
    }
}
