using System;
using System.Collections.Generic;

/// <summary>The three mini games. The name is what the save file stores, so never rename one.</summary>
public enum MiniGameId
{
    HanapinMo = 0,
    SabihinMo = 1,
    HanapPares = 2,
}

/// <summary>Which words a level draws from.</summary>
public enum MiniGameWordPool
{
    /// <summary>Words taught in the Bahay scenes (Adventure chapter 1).</summary>
    Bahay = 1,
    /// <summary>Words taught in the Paaralan scenes (chapter 2).</summary>
    Paaralan = 2,
    /// <summary>Words taught in the Parke scenes (chapter 3).</summary>
    Parke = 3,
    /// <summary>An even share from all three places.</summary>
    Mixed = 4,
    /// <summary>Everything the child has learned, topped up from everything taught.</summary>
    AllLearned = 5,
}

/// <summary>
/// The numbers that make one level what it is. The defaults come from
/// <see cref="MiniGameRules.DefaultSpec"/>; MiniGameCatalog holds the copy a
/// designer can change in the Inspector.
/// </summary>
[Serializable]
public class MiniGameLevelSpec
{
    public int level = 1;
    public MiniGameWordPool pool = MiniGameWordPool.Bahay;

    /// <summary>Hanapin Mo! and Sabihin Mo!: how many words are asked.</summary>
    public int questionCount = 5;

    /// <summary>Hanapin Mo!: pictures on screen per question, the answer included.</summary>
    public int choiceCount = 2;

    /// <summary>Hanap-Pares: word/picture pairs on the board.</summary>
    public int pairCount = 3;

    /// <summary>Sabihin Mo!: the hint button is offered from the start instead of after two misses.</summary>
    public bool hintsFromStart = false;

    public MiniGameLevelSpec Clone() => (MiniGameLevelSpec)MemberwiseClone();
}

/// <summary>
/// Everything about Mini Games Mode that is a rule rather than a screen:
/// scoring, stars, unlocking, choosing words and laying out the card grid.
///
/// Deliberately free of UnityEngine so Tools/test_minigame_rules.sh can run it
/// with plain dotnet - the same arrangement NicknameRules has. Anything that
/// touches the save file or the scene lives in MiniGameProgress and the
/// controllers, which call into this.
/// </summary>
public static class MiniGameRules
{
    public const int LevelsPerGame = 5;
    public const int MaxStarsPerLevel = 3;
    public const int PointsPerCorrect = 10;

    /// <summary>Stars one game can hold: 5 levels x 3.</summary>
    public const int MaxStarsPerGame = LevelsPerGame * MaxStarsPerLevel;

    public static readonly MiniGameId[] AllGames = { MiniGameId.HanapinMo, MiniGameId.SabihinMo, MiniGameId.HanapPares };

    // ------------------------------------------------------------------
    // Level table
    // ------------------------------------------------------------------

    /// <summary>
    /// The agreed difficulty table. Level 1 is Bahay, 2 Paaralan, 3 Parke,
    /// 4 a mix of all three, 5 everything learned.
    /// </summary>
    public static MiniGameLevelSpec DefaultSpec(MiniGameId game, int level)
    {
        level = Clamp(level, 1, LevelsPerGame);
        MiniGameLevelSpec s = new MiniGameLevelSpec { level = level, pool = PoolForLevel(level) };

        int[] questions = { 5, 5, 8, 10, 15 };
        int[] choices = { 2, 3, 4, 4, 4 };
        int[] pairs = { 3, 4, 5, 6, 8 };

        s.questionCount = questions[level - 1];
        s.choiceCount = game == MiniGameId.HanapinMo ? choices[level - 1] : 0;
        s.pairCount = game == MiniGameId.HanapPares ? pairs[level - 1] : 0;
        if (game == MiniGameId.HanapPares) s.questionCount = 0;
        s.hintsFromStart = game == MiniGameId.SabihinMo && level == 1;
        return s;
    }

    public static MiniGameWordPool PoolForLevel(int level)
    {
        switch (level)
        {
            case 1: return MiniGameWordPool.Bahay;
            case 2: return MiniGameWordPool.Paaralan;
            case 3: return MiniGameWordPool.Parke;
            case 4: return MiniGameWordPool.Mixed;
            default: return MiniGameWordPool.AllLearned;
        }
    }

    /// <summary>"Bahay", "Paaralan", "Parke", "Halo-halo", "Lahat" - shown on the level button.</summary>
    public static string PoolLabel(MiniGameWordPool pool)
    {
        switch (pool)
        {
            case MiniGameWordPool.Bahay: return "Bahay";
            case MiniGameWordPool.Paaralan: return "Paaralan";
            case MiniGameWordPool.Parke: return "Parke";
            case MiniGameWordPool.Mixed: return "Halo-halo";
            default: return "Lahat ng Salita";
        }
    }

    // ------------------------------------------------------------------
    // Scoring
    // ------------------------------------------------------------------

    /// <summary>Whole-percent accuracy, rounded DOWN so 79.9% never shows as 80% next to one star.</summary>
    public static int AccuracyPercent(int correct, int attempts)
    {
        if (attempts <= 0 || correct <= 0) return 0;
        if (correct >= attempts) return 100;
        return (int)((long)correct * 100 / attempts);
    }

    /// <summary>
    /// 100% = 3, 80% to under 100% = 2, 60% to under 80% = 1, under 60% = 0.
    /// Worked in whole numbers from the raw counts, not from a rounded
    /// percentage, so the boundaries are exact.
    /// </summary>
    public static int StarsFor(int correct, int attempts)
    {
        if (attempts <= 0 || correct <= 0) return 0;
        long c = (long)correct * 100;
        if (correct >= attempts) return 3;
        if (c >= 80L * attempts) return 2;
        if (c >= 60L * attempts) return 1;
        return 0;
    }

    public static string FeedbackFor(int stars)
    {
        switch (stars)
        {
            case 3: return "Excellent!";
            case 2: return "Great job!";
            case 1: return "Good job!";
            default: return "Try again!";
        }
    }

    /// <summary>A gentle second line under the headline, for a Grade 2-3 reader.</summary>
    public static string EncouragementFor(int stars)
    {
        switch (stars)
        {
            case 3: return "Ang galing mo! You got every one right!";
            case 2: return "Magaling! Just a little more for 3 stars.";
            case 1: return "Mabuti! Keep practicing and you will get more stars.";
            default: return "Kaya mo 'yan! Let's practice and try again.";
        }
    }

    public static int PointsFor(int correct) => correct <= 0 ? 0 : correct * PointsPerCorrect;

    // ------------------------------------------------------------------
    // Unlocking
    // ------------------------------------------------------------------

    /// <summary>
    /// Whether a level can be played. <paramref name="chapterComplete"/>
    /// answers for Adventure chapters 1-3 and <paramref name="bestStars"/>
    /// for this game's own levels - each game unlocks on its own stars only.
    /// <paramref name="everPlayed"/> keeps a level open once it has been
    /// played, so nothing a child has reached is ever taken away.
    /// </summary>
    public static bool IsUnlocked(int level, Func<int, bool> chapterComplete, Func<int, int> bestStars, bool everPlayed = false)
    {
        if (everPlayed) return true;
        switch (level)
        {
            case 1:
            case 2:
            case 3:
                return chapterComplete != null && chapterComplete(level);
            case 4:
                if (bestStars == null) return false;
                return bestStars(1) >= 1 && bestStars(2) >= 1 && bestStars(3) >= 1;
            case 5:
                return bestStars != null && bestStars(4) >= 2;
            default:
                return false;
        }
    }

    /// <summary>What a locked level tells the child, in one short line.</summary>
    public static string LockReason(int level)
    {
        switch (level)
        {
            case 1: return "Finish BAHAY in Adventure to open this level.";
            case 2: return "Finish PAARALAN in Adventure to open this level.";
            case 3: return "Finish PARKE in Adventure to open this level.";
            case 4: return "Get at least 1 star in Levels 1, 2 and 3 to open this level.";
            case 5: return "Get at least 2 stars in Level 4 to open this level.";
            default: return "This level is locked.";
        }
    }

    // ------------------------------------------------------------------
    // Choosing words
    // ------------------------------------------------------------------

    public static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            T t = list[i];
            list[i] = list[j];
            list[j] = t;
        }
    }

    /// <summary>
    /// <paramref name="count"/> words in random order, none repeated while the
    /// pool lasts. A pool smaller than the count is gone through again in a
    /// fresh order, never putting the same word twice in a row.
    /// </summary>
    public static List<string> PickWords(IList<string> pool, int count, Random rng)
    {
        List<string> result = new List<string>();
        List<string> distinct = Distinct(pool);
        if (distinct.Count == 0 || count <= 0) return result;

        while (result.Count < count)
        {
            List<string> round = new List<string>(distinct);
            Shuffle(round, rng);
            if (result.Count > 0 && round.Count > 1 && Same(round[0], result[result.Count - 1]))
            {
                string first = round[0];
                round[0] = round[round.Count - 1];
                round[round.Count - 1] = first;
            }
            foreach (string w in round)
            {
                if (result.Count >= count) break;
                result.Add(w);
            }
        }
        return result;
    }

    /// <summary>
    /// An even share from each group, taken in turn: Level 4's "mixed
    /// environments". A word in two groups is only taken once. Falls back to
    /// <see cref="PickWords"/> behaviour if every group runs dry.
    /// </summary>
    public static List<string> PickBalanced(IList<IList<string>> groups, int count, Random rng)
    {
        List<string> result = new List<string>();
        if (groups == null || count <= 0) return result;

        List<List<string>> queues = new List<List<string>>();
        List<string> everything = new List<string>();
        foreach (IList<string> g in groups)
        {
            List<string> q = Distinct(g);
            Shuffle(q, rng);
            queues.Add(q);
            everything.AddRange(q);
        }

        // Start from a random group so group 1 is not always over-represented
        // when the count does not divide evenly.
        int start = queues.Count > 0 ? rng.Next(queues.Count) : 0;
        bool tookAny = true;
        while (result.Count < count && tookAny)
        {
            tookAny = false;
            for (int k = 0; k < queues.Count && result.Count < count; k++)
            {
                List<string> q = queues[(start + k) % queues.Count];
                while (q.Count > 0)
                {
                    string w = q[0];
                    q.RemoveAt(0);
                    if (Contains(result, w)) continue;
                    result.Add(w);
                    tookAny = true;
                    break;
                }
            }
        }

        if (result.Count < count)
        {
            List<string> more = PickWords(everything, count - result.Count, rng);
            result.AddRange(more);
        }
        Shuffle(result, rng);
        return result;
    }

    /// <summary>
    /// Wrong answers for a question. Taken from <paramref name="preferred"/>
    /// first (the level's own words), then <paramref name="fallback"/>, never
    /// the target itself and never a word <paramref name="tooSimilar"/> says a
    /// child could reasonably mistake for it - two waving pictures, two
    /// people sitting down.
    /// </summary>
    public static List<string> PickDistractors(string target, IList<string> preferred, IList<string> fallback,
                                               int count, Func<string, string, bool> tooSimilar, Random rng)
    {
        List<string> result = new List<string>();
        if (count <= 0) return result;

        foreach (IList<string> source in new[] { preferred, fallback })
        {
            if (source == null) continue;
            List<string> candidates = Distinct(source);
            Shuffle(candidates, rng);
            foreach (string w in candidates)
            {
                if (result.Count >= count) return result;
                if (Same(w, target) || Contains(result, w)) continue;
                if (tooSimilar != null && tooSimilar(target, w)) continue;
                bool clashes = false;
                if (tooSimilar != null)
                    foreach (string chosen in result)
                        if (tooSimilar(chosen, w)) { clashes = true; break; }
                if (clashes) continue;
                result.Add(w);
            }
        }
        return result;
    }

    // ------------------------------------------------------------------
    // Card grid
    // ------------------------------------------------------------------

    /// <summary>
    /// Columns and rows for <paramref name="cards"/> cards in an area, picking
    /// whichever arrangement gives the biggest card of the given width/height
    /// ratio. 6 cards come out 3x2, 16 come out 6x3 on a landscape screen.
    /// </summary>
    public static void GridFor(int cards, float areaWidth, float areaHeight, float cardAspect, float spacing,
                               out int columns, out int rows)
    {
        columns = 1;
        rows = Math.Max(1, cards);
        if (cards <= 0) { rows = 0; return; }
        if (cardAspect <= 0) cardAspect = 1f;

        float best = -1f;
        for (int c = 1; c <= cards; c++)
        {
            int r = (cards + c - 1) / c;
            float cellW = (areaWidth - spacing * (c - 1)) / c;
            float cellH = (areaHeight - spacing * (r - 1)) / r;
            if (cellW <= 0 || cellH <= 0) continue;
            float w = Math.Min(cellW, cellH * cardAspect);
            // Prefer fewer empty slots when two layouts are about as big.
            float score = w - (c * r - cards) * 0.5f;
            if (score > best)
            {
                best = score;
                columns = c;
                rows = r;
            }
        }
    }

    // ------------------------------------------------------------------

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static bool Contains(List<string> list, string w)
    {
        foreach (string x in list) if (Same(x, w)) return true;
        return false;
    }

    private static List<string> Distinct(IList<string> source)
    {
        List<string> d = new List<string>();
        if (source == null) return d;
        foreach (string w in source)
        {
            if (string.IsNullOrWhiteSpace(w)) continue;
            string t = w.Trim();
            if (!Contains(d, t)) d.Add(t);
        }
        return d;
    }

    private static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
}

/// <summary>
/// The running count for one play of a level.
///
/// Hanapin Mo! and Sabihin Mo! are scored on FIRST tries: a question counts as
/// correct only if the first answer was right and no hint gave the word away.
/// Retries are there to learn from and still end the question, but they do
/// not raise accuracy. Hanap-Pares is scored on matches over attempts.
///
/// A question can also be EXCLUDED - the microphone failed, the recogniser
/// errored - which takes it out of the count altogether. A broken microphone
/// is not a wrong answer.
/// </summary>
/// <summary>
/// Which Hanap-Pares cards the child has already seen, so a miss is only
/// scored when it was avoidable.
///
/// The first turns of a memory game are blind: no one can know where a
/// card's partner is before it has been turned over, so scoring those misses
/// would make 3 stars a matter of luck. A miss counts when
///   - the first card's partner had already been seen (they could have found it), or
///   - the second card had already been seen (they turned a card they knew was wrong).
/// Otherwise both cards were new information and the miss is free.
///
/// Cards are named by any stable key; partners share a word and differ in face.
/// </summary>
public class PairsRecall
{
    private readonly HashSet<string> seen = new HashSet<string>();

    public static string Key(string word, bool pictureCard) =>
        (word ?? "").Trim().ToLowerInvariant() + (pictureCard ? "#picture" : "#word");

    public bool Seen(string key) => seen.Contains(key);

    /// <summary>
    /// Call once per pair turned, BEFORE recording it. Returns whether a miss
    /// on this pair should count against the child, then remembers both cards.
    /// </summary>
    public bool MissCounts(string firstKey, string firstPartnerKey, string secondKey)
    {
        bool counts = seen.Contains(firstPartnerKey) || seen.Contains(secondKey);
        seen.Add(firstKey);
        seen.Add(secondKey);
        return counts;
    }
}

public class MiniGameTally
{
    public int Questions { get; private set; }
    public int FirstTryCorrect { get; private set; }
    public int WrongAttempts { get; private set; }
    public int Excluded { get; private set; }

    public int PairAttempts { get; private set; }
    public int PairMatches { get; private set; }

    private bool open;
    private bool wrongThisQuestion;
    private bool hintGaveItAway;

    public bool QuestionOpen => open;
    public bool HadWrongThisQuestion => wrongThisQuestion;

    public void BeginQuestion()
    {
        if (open) Skip();
        open = true;
        wrongThisQuestion = false;
        hintGaveItAway = false;
    }

    /// <summary>A wrong answer. The question stays open for another try.</summary>
    public void Wrong()
    {
        if (!open) return;
        WrongAttempts++;
        wrongThisQuestion = true;
    }

    /// <summary>A hint that says the answer out loud. The question can still be finished, but not first-try.</summary>
    public void HintRevealedAnswer()
    {
        if (open) hintGaveItAway = true;
    }

    /// <summary>The right answer. Closes the question.</summary>
    public void Correct()
    {
        if (!open) return;
        Questions++;
        if (!wrongThisQuestion && !hintGaveItAway) FirstTryCorrect++;
        open = false;
    }

    /// <summary>Gave up on the question. Counts as asked and not answered.</summary>
    public void Skip()
    {
        if (!open) return;
        Questions++;
        open = false;
    }

    /// <summary>Took the question out of the count - a technical failure, not the child's.</summary>
    public void Exclude()
    {
        if (!open) return;
        Excluded++;
        open = false;
    }

    /// <summary>
    /// One pair of cards turned in Hanap-Pares. A match always counts. A miss
    /// counts only when the child could have known better (see
    /// PairsRecall.MissCounts); a blind miss is learning, not a mistake.
    /// </summary>
    public void PairAttempt(bool matched, bool missCounts = true)
    {
        PairTurns++;
        if (matched) { PairAttempts++; PairMatches++; }
        else if (missCounts) { PairAttempts++; WrongAttempts++; }
        else FreeMisses++;
    }

    /// <summary>Every pair turned, counted or not - what the HUD shows as "Tries".</summary>
    public int PairTurns { get; private set; }

    /// <summary>Misses where neither card could have been known. Not scored.</summary>
    public int FreeMisses { get; private set; }

    public bool IsPairs { get; set; }

    /// <summary>Right answers (first tries) or matched pairs.</summary>
    public int Correctly => IsPairs ? PairMatches : FirstTryCorrect;

    /// <summary>What accuracy is measured over: questions asked, or pair attempts.</summary>
    public int Denominator => IsPairs ? PairAttempts : Questions;

    public int AccuracyPercent => MiniGameRules.AccuracyPercent(Correctly, Denominator);
    public int Stars => MiniGameRules.StarsFor(Correctly, Denominator);
    public int Points => MiniGameRules.PointsFor(Correctly);

    /// <summary>False when nothing countable happened (every question excluded) - nothing should be saved.</summary>
    public bool HasScore => Denominator > 0;
}
