using UnityEngine;

/// <summary>
/// Adds this scene's voice attempts to the level's running total (RunScore).
///
/// One of these goes in every scene of a level. The scene that ends the level
/// also has a SessionScoreTracker, which saves the total and shows it; this
/// only counts, so no scene counts twice.
/// </summary>
public class RunScoreCounter : MonoBehaviour
{
    [Tooltip("The scene's VoiceCommand. If empty, one is looked up in the scene.")]
    public VoiceCommand voiceCommand;

    [Tooltip("The scene's objective list, for recording WHICH words were said. " +
             "If empty, one is looked up in the scene.")]
    public SceneObjectiveController objectiveController;

    [Tooltip("Tick this in a level's FIRST scene, so starting the level clears " +
             "the previous run's total. Leave it off in later scenes or they " +
             "would wipe the score the player has already earned.")]
    public bool resetOnStart = false;

    void Awake()
    {
        if (voiceCommand == null) voiceCommand = FindAnyObjectByType<VoiceCommand>();
        if (objectiveController == null) objectiveController = FindAnyObjectByType<SceneObjectiveController>();
        // Awake, not Start: a scene's first spoken answer can arrive before
        // Start has run everywhere, and clearing after that would lose it.
        if (resetOnStart) RunScore.Reset();

        // Tie this scene's counts to who is playing and which level it is, so
        // a run abandoned with the Back button - or one left by another child
        // on a shared tablet - is never added to this one, and a replayed
        // scene replaces its old tally instead of counting twice.
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        RunScore.BeginScene(RunOwnerFor(scene), scene);
    }

    /// <summary>The player and the level a scene's run belongs to.</summary>
    private static string RunOwnerFor(string sceneName)
    {
        int step = JourneyMap.IndexOfScene(sceneName);
        int level = step >= 0 ? JourneyMap.Steps[step].levelIndex : -1;
        return PlayerProfileStore.Active.playerId + "/" + level;
    }

    /// <summary>
    /// The scene is finished: its words go into the child's learning record
    /// now, not only when the whole five-scene level ends. Otherwise a child
    /// who stops after scene 3 is told on the Words Learned board that they
    /// learned Tuwalya and Sabon, and then finds neither in the Almanac (and
    /// the mini games never offer them). Points are untouched: those are still
    /// added once, at the end of the level, by SessionScoreTracker.
    /// </summary>
    private void HandleSceneFinished()
    {
        PlayerProfileStore.RecordWordsLearned(RunScore.PractisedThisScene);
    }

    void OnEnable()
    {
        if (voiceCommand != null) voiceCommand.OnAnswerChecked += HandleAnswerChecked;
        if (objectiveController != null)
        {
            objectiveController.OnObjectiveCompleted += HandleObjectiveCompleted;
            objectiveController.onAllObjectivesComplete.AddListener(HandleSceneFinished);
        }
    }

    void OnDisable()
    {
        if (voiceCommand != null) voiceCommand.OnAnswerChecked -= HandleAnswerChecked;
        if (objectiveController != null)
        {
            objectiveController.OnObjectiveCompleted -= HandleObjectiveCompleted;
            objectiveController.onAllObjectivesComplete.RemoveListener(HandleSceneFinished);
        }
    }

    private void HandleObjectiveCompleted(string word)
    {
        RunScore.NotePractised(word);
    }

    private void HandleAnswerChecked(string spokenText, bool wasCorrect)
    {
        RunScore.Add(wasCorrect);
        Debug.Log("RunScoreCounter: run total " + RunScore.Correct + " correct / " +
                   RunScore.Attempts + " attempts.");
    }
}
