using System.Collections.Generic;

/// <summary>
/// The running total for one playthrough of a level, kept across its scenes.
///
/// A level is split over several scenes - Bahay is the bedroom, then the
/// hallway and bathroom, with more to come - but the child plays it as one
/// go, so the result they are shown at the end has to be the whole level's.
/// Counting inside a single scene gave "5 / 8" at the end of the bathroom,
/// which quietly dropped Bangon, Tayo and Lakad from the bedroom before it.
///
/// Static rather than a DontDestroyOnLoad object, because there is nothing to
/// keep alive: a few counts that need to outlive a scene load. RunScoreCounter
/// adds to this in each scene; SessionScoreTracker reads it when it saves.
///
/// Each scene keeps its OWN tally inside the run (QA fix, Dec 2026). The run
/// used to be three bare totals that only a level's first scene ever cleared,
/// which went wrong two ways:
///
///   - a child who left mid-level with the Back button left their counts
///     behind, and whoever next opened a later scene from the map - another
///     child, on a shared classroom tablet - inherited them, points and all;
///   - replaying scene 3 from its own summary added scene 3's words a second
///     time, so a level's points grew with every replay of a middle scene.
///
/// Now a replayed scene replaces what it scored last time, and the whole run
/// is dropped the moment a scene starts for a different player or a different
/// level. The totals are the sum of the scenes, so every caller reads exactly
/// what it read before. The scoring rules themselves (PointsFor) are unchanged.
/// </summary>
public static class RunScore
{
    private class SceneTally
    {
        public string scene;
        public int correct;
        public int attempts;
        public readonly List<string> words = new List<string>();
    }

    private static readonly List<SceneTally> scenes = new List<SceneTally>();
    private static SceneTally current;
    private static string owner;

    /// <summary>
    /// Called by RunScoreCounter as a scene starts. <paramref name="runOwner"/>
    /// names the player and the level; a different one means a new run. A scene
    /// already in this run is being replayed, so what it scored last time is
    /// forgotten rather than counted twice.
    /// </summary>
    public static void BeginScene(string runOwner, string sceneName)
    {
        if (owner != runOwner)
        {
            Reset();
            owner = runOwner;
        }
        scenes.RemoveAll(t => t.scene == sceneName);
        current = new SceneTally { scene = sceneName ?? "" };
        scenes.Add(current);
    }

    private static SceneTally Current
    {
        get
        {
            // A scene with no RunScoreCounter (or a test) still counts.
            if (current == null)
            {
                current = new SceneTally { scene = "" };
                scenes.Add(current);
            }
            return current;
        }
    }

    /// <summary>Words said correctly so far this run.</summary>
    public static int Correct
    {
        get { int n = 0; foreach (SceneTally t in scenes) n += t.correct; return n; }
    }

    /// <summary>Every voice attempt so far this run, right or wrong.</summary>
    public static int Attempts
    {
        get { int n = 0; foreach (SceneTally t in scenes) n += t.attempts; return n; }
    }

    /// <summary>
    /// The Filipino words said correctly this run, in the order they were
    /// met and without repeats. This is what the level-complete panel shows
    /// and what a parent or teacher would actually want to know - two counts
    /// say how well it went, this says what was learned.
    /// </summary>
    public static IList<string> Practised
    {
        get
        {
            List<string> all = new List<string>();
            foreach (SceneTally t in scenes)
                foreach (string w in t.words)
                    if (!ContainsIgnoreCase(all, w)) all.Add(w);
            return all.AsReadOnly();
        }
    }

    /// <summary>The words completed so far in the scene being played now.</summary>
    public static IList<string> PractisedThisScene =>
        current != null ? current.words.AsReadOnly() : new List<string>().AsReadOnly();

    /// <summary>
    /// How many of the attempts landed, 0..1. Used for the star rating, which
    /// is why it reports 0 rather than dividing by zero on an empty run.
    /// </summary>
    public static float Accuracy
    {
        get { int a = Attempts; return a > 0 ? (float)Correct / a : 0f; }
    }

    /// <summary>
    /// Points per word said correctly, and the most an accurate run can add on
    /// top. Ten a word so the number grows visibly with effort; up to fifty for
    /// getting them right first time, which is what the stars reward too - the
    /// two rows on the summary should agree rather than tell a child different
    /// stories about the same run.
    /// </summary>
    public const int PointsPerWord = 10;
    public const int AccuracyBonus = 50;

    /// <summary>
    /// The score for a given tally. A pure function rather than a reading of
    /// this class, because the summary panel counts its OWN scene while this
    /// counts the whole level, and both want to show points.
    /// </summary>
    public static int PointsFor(int correct, int attempts)
    {
        if (correct <= 0) return 0;

        // No attempts recorded but words completed: nothing was ever misheard,
        // so the run was perfect rather than unmeasurable.
        float accuracy = attempts > 0 ? (float)correct / attempts : 1f;
        if (accuracy > 1f) accuracy = 1f;

        return correct * PointsPerWord + (int)System.Math.Round(accuracy * AccuracyBonus);
    }

    /// <summary>The whole run's score so far.</summary>
    public static int Points => PointsFor(Correct, Attempts);

    /// <summary>Records one voice attempt, against the scene being played.</summary>
    public static void Add(bool wasCorrect)
    {
        SceneTally t = Current;
        t.attempts++;
        if (wasCorrect) t.correct++;
    }

    /// <summary>
    /// Notes a word the child got right. Kept separate from Add because the
    /// two arrive from different places: the count comes from the recogniser's
    /// verdict, the word from whichever objective was being asked, which only
    /// SceneObjectiveController knows for certain.
    /// </summary>
    public static void NotePractised(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return;
        string trimmed = word.Trim();
        List<string> words = Current.words;
        if (!ContainsIgnoreCase(words, trimmed)) words.Add(trimmed);
    }

    /// <summary>
    /// Starts a fresh run. Called at the start of a level's first scene, and
    /// again once a result has been saved, so replaying never adds to the
    /// previous run's total.
    /// </summary>
    public static void Reset()
    {
        scenes.Clear();
        current = null;
        owner = null;
    }

    private static bool ContainsIgnoreCase(List<string> list, string word)
    {
        foreach (string seen in list)
            if (string.Equals(seen, word, System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
