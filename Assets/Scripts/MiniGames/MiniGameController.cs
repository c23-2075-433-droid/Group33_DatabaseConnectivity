using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// What every mini game shares: which level is being played, the score, the
/// pause menu, and saving the result before the results screen opens.
/// HanapinMoGame, SabihinMoGame and HanapParesGame each add only their own
/// rules on top.
///
/// One scene per game, never one per level: the level arrives through
/// MiniGameSession and its numbers come from MiniGameCatalog. Opened straight
/// from the Project window in the Editor, with no session, the scene plays
/// <see cref="editorTestLevel"/> so it can be tried on its own.
/// </summary>
public abstract class MiniGameController : MonoBehaviour
{
    [Header("Game")]
    public MiniGameId game;
    [Tooltip("EDITOR ONLY: the level played when this scene is opened directly, without coming through the menu. " +
             "Locks are not checked in that case.")]
    [Range(1, 5)] public int editorTestLevel = 1;

    [Header("Shared UI")]
    public MiniGameHUD hud;
    public MiniGamePausePanel pausePanel;
    public MiniGameResultsPanel resultsPanel;
    public MiniGameAudio voice;
    [Tooltip("Shown instead of the game when the level cannot be played (e.g. not enough words with pictures).")]
    public GameObject problemRoot;
    public Text problemText;
    public Button problemBackButton;

    protected MiniGameDefinition Definition { get; private set; }
    protected MiniGameLevelSpec Spec { get; private set; }
    protected int Level { get; private set; }
    protected MiniGameVocabulary Vocab { get; private set; }
    protected MiniGameTally Tally { get; private set; }
    protected System.Random Rng { get; private set; }
    protected bool Finished { get; private set; }
    protected bool Paused { get; private set; }

    protected virtual void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        VolumeSettings.Apply();

        Vocab = MiniGameVocabulary.Load();
        Definition = MiniGameCatalog.Load().Get(game);

        if (MiniGameSession.HasSelection && MiniGameSession.Game == game) Level = MiniGameSession.Level;
        else
        {
            Level = Mathf.Clamp(editorTestLevel, 1, MiniGameRules.LevelsPerGame);
            Debug.Log("[SALINLAHI] " + game + " opened without the menu - playing test level " + Level + ".");
        }
        Spec = Definition.Level(Level);

        if (hud != null)
        {
            hud.Setup(Definition, Spec);
            hud.SetScore(0);
            if (hud.pauseButton != null) hud.pauseButton.onClick.AddListener(Pause);
        }
        if (pausePanel != null) pausePanel.Wire(Resume, AskRestart, AskLeave);
        if (problemRoot != null) problemRoot.SetActive(false);
        if (problemBackButton != null) problemBackButton.onClick.AddListener(() => MiniGameSession.OpenLevelSelect(game));

        Tally = new MiniGameTally { IsPairs = game == MiniGameId.HanapPares };
        Rng = new System.Random();
        Finished = false;

        string problem = BeginLevel();
        if (!string.IsNullOrEmpty(problem)) ShowProblem(problem);
    }

    /// <summary>Sets up the first question. Returns a message if the level cannot be played, else null.</summary>
    protected abstract string BeginLevel();

    /// <summary>Called when the game pauses, so a game can stop the microphone or a timer.</summary>
    protected virtual void OnPaused() { }
    protected virtual void OnResumed() { }

    /// <summary>
    /// The app went to the background mid-level (home button, a notification,
    /// the screen locking). Pause, so the child comes back to the pause panel
    /// rather than to a round that carried on - in Sabihin Mo! a listening
    /// window that ran out while they were away and counted as silence.
    /// </summary>
    void OnApplicationPause(bool paused)
    {
        if (paused && !Finished) Pause();
    }

    protected virtual void Update()
    {
        // Android's back button opens the pause menu, and closes it again.
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (resultsPanel != null && resultsPanel.IsOpen) { MiniGameSession.OpenLevelSelect(game); return; }
        if (Paused) Resume(); else Pause();
    }

    // ---------------- pause ----------------

    public void Pause()
    {
        if (Paused || Finished) return;
        Paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        OnPaused();
        if (pausePanel != null) pausePanel.Show();
    }

    public void Resume()
    {
        if (!Paused) return;
        Paused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (pausePanel != null) pausePanel.Hide();
        OnResumed();
    }

    /// <summary>True once anything has been answered - the point after which leaving loses something.</summary>
    protected virtual bool HasProgress =>
        Tally != null && (Tally.Questions > 0 || Tally.WrongAttempts > 0 || Tally.PairTurns > 0);

    private void AskRestart()
    {
        if (!HasProgress || pausePanel == null) { Restart(); return; }
        pausePanel.Confirm("Start this level again? This round's answers will not be saved.", Restart);
    }

    private void AskLeave()
    {
        if (!HasProgress || pausePanel == null) { LeaveToLevels(); return; }
        pausePanel.Confirm("Leave this level? This round's answers will not be saved.", LeaveToLevels);
    }

    protected void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    protected void LeaveToLevels() => MiniGameSession.OpenLevelSelect(game);

    // ---------------- ending ----------------

    /// <summary>
    /// The level is over. Saves FIRST, then opens the results screen, so the
    /// result is kept whatever happens next.
    /// </summary>
    protected void Finish()
    {
        if (Finished) return;
        Finished = true;
        if (voice != null) voice.Stop();

        MiniGameSaveOutcome saved = MiniGameProgress.Save(game, Level, Tally);

        MiniGameResultData r = new MiniGameResultData
        {
            gameTitle = Definition.title,
            level = Level,
            isPairs = Tally.IsPairs,
            correct = Tally.Correctly,
            incorrect = Tally.WrongAttempts,
            accuracy = Tally.AccuracyPercent,
            points = Tally.Points,
            stars = Tally.Stars,
            bestScore = Mathf.Max(saved.bestScore, Tally.Points),
            newBest = saved.saved && saved.merge.newBestScore,
            excluded = Tally.Excluded,
            noScore = !Tally.HasScore,
            unlockedText = UnlockText(saved.newlyUnlocked),
        };
        int next = Level + 1;
        r.hasNextLevel = next <= MiniGameRules.LevelsPerGame && MiniGameProgress.IsUnlocked(game, next);

        if (resultsPanel != null)
            resultsPanel.Show(r,
                Restart,
                () => MiniGameSession.Launch(game, next),
                () => MiniGameSession.OpenLevelSelect(game),
                MiniGameSession.OpenGamesMenu);
        else
            MiniGameSession.OpenLevelSelect(game);
    }

    private static string UnlockText(List<int> levels)
    {
        if (levels == null || levels.Count == 0) return null;
        if (levels.Count == 1) return "New! Level " + levels[0] + " is now open.";
        return "New! Levels " + string.Join(", ", levels) + " are now open.";
    }

    protected void ShowProblem(string message)
    {
        Finished = true;
        Debug.LogWarning("[SALINLAHI] " + game + " level " + Level + ": " + message);
        if (problemText != null) problemText.text = message;
        if (problemRoot != null) problemRoot.SetActive(true);
    }

    protected void UpdateScore()
    {
        if (hud != null) hud.SetScore(Tally.Points);
    }

    /// <summary>"Báti" - the spelling a child reads, with stress marks.</summary>
    protected static string Spelling(string word) => NarratorScript.SpellingFor(word);

    /// <summary>"Báti - to greet", or the word alone when it has no recorded meaning.</summary>
    protected static string SpellingAndMeaning(string word)
    {
        string gloss = NarratorScript.GlossFor(word);
        string spelled = Spelling(word).ToUpperInvariant();
        return string.IsNullOrEmpty(gloss) ? spelled : spelled + "\n<size=34>" + gloss + "</size>";
    }

    protected virtual void OnDestroy()
    {
        // Never leave the next scene frozen or silent.
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
