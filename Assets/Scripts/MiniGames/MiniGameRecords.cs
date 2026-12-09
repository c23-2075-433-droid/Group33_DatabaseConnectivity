using System;
using System.Collections.Generic;

/// <summary>
/// One mini game level's record on a profile - the entries of
/// PlayerProfile.miniGames.
///
/// This class was in PlayerProfile.cs with three fields (game, bestScore,
/// timesPlayed) and nothing ever wrote one. It moved here, unchanged in name
/// and in those three fields, and grew the rest. JsonUtility matches by field
/// name and leaves a missing field at its default, so a save written before
/// this change reads straight in: an old entry simply has level 0, which no
/// lookup asks for.
///
/// Kept free of UnityEngine so the merge rules can be tested with plain
/// dotnet (Tools/test_minigame_rules.sh).
/// </summary>
[Serializable]
public class MiniGameScore
{
    /// <summary>MiniGameId name: "HanapinMo", "SabihinMo", "HanapPares".</summary>
    public string game;

    /// <summary>1-5. 0 on an entry written by the old single-score API.</summary>
    public int level;

    /// <summary>Highest points from one play.</summary>
    public int bestScore;

    /// <summary>Finished plays. A play quit halfway does not count.</summary>
    public int timesPlayed;

    /// <summary>Finished at least once, whatever the stars.</summary>
    public bool completed;

    /// <summary>0-3. Only ever goes up - this is what the collectible star count adds up.</summary>
    public int bestStars;

    /// <summary>Whole percent, 0-100.</summary>
    public int bestAccuracy;

    /// <summary>Every mini game point this level has earned, across all plays.
    /// Mini game points only: they never reach the leaderboard.</summary>
    public int pointsEarned;
}

/// <summary>What saving one play changed.</summary>
public struct MiniGameMergeResult
{
    public bool newBestScore;
    public bool newBestStars;
    public bool newBestAccuracy;
    public bool firstCompletion;
    /// <summary>Stars added to the collectible total - never more than 3 a level, however often it is replayed.</summary>
    public int starsGained;
}

public static class MiniGameRecords
{
    /// <summary>
    /// Folds one finished play into a level's record, keeping the best of
    /// everything. A worse replay changes nothing but the play count and the
    /// points tally, which is how replaying can never duplicate stars or
    /// overwrite a better result.
    /// </summary>
    public static MiniGameMergeResult Merge(MiniGameScore record, int score, int stars, int accuracy)
    {
        MiniGameMergeResult r = new MiniGameMergeResult();
        if (record == null) return r;

        stars = Clamp(stars, 0, MiniGameRules.MaxStarsPerLevel);
        accuracy = Clamp(accuracy, 0, 100);
        if (score < 0) score = 0;

        r.firstCompletion = !record.completed;
        record.completed = true;
        record.timesPlayed++;
        record.pointsEarned += score;

        if (score > record.bestScore) { record.bestScore = score; r.newBestScore = true; }
        if (accuracy > record.bestAccuracy) { record.bestAccuracy = accuracy; r.newBestAccuracy = true; }
        if (stars > record.bestStars)
        {
            r.starsGained = stars - record.bestStars;
            record.bestStars = stars;
            r.newBestStars = true;
        }
        return r;
    }

    /// <summary>The record for one level, or null.</summary>
    public static MiniGameScore Find(IList<MiniGameScore> list, string game, int level)
    {
        if (list == null) return null;
        foreach (MiniGameScore s in list)
            if (s != null && s.game == game && s.level == level) return s;
        return null;
    }

    /// <summary>Collectible stars for one game (out of 15), or for all of them when <paramref name="game"/> is null (out of 45).</summary>
    public static int TotalStars(IList<MiniGameScore> list, string game = null)
    {
        int total = 0;
        if (list == null) return 0;
        foreach (MiniGameScore s in list)
        {
            if (s == null || s.level < 1 || s.level > MiniGameRules.LevelsPerGame) continue;
            if (game != null && s.game != game) continue;
            total += Clamp(s.bestStars, 0, MiniGameRules.MaxStarsPerLevel);
        }
        return total;
    }

    public static int TotalPoints(IList<MiniGameScore> list)
    {
        int total = 0;
        if (list == null) return 0;
        foreach (MiniGameScore s in list)
            if (s != null && s.pointsEarned > 0) total += s.pointsEarned;
        return total;
    }

    /// <summary>Keeps a hand-edited or old record inside its legal ranges.</summary>
    public static void Repair(MiniGameScore s)
    {
        if (s == null) return;
        if (s.game == null) s.game = "";
        s.bestStars = Clamp(s.bestStars, 0, MiniGameRules.MaxStarsPerLevel);
        s.bestAccuracy = Clamp(s.bestAccuracy, 0, 100);
        if (s.bestScore < 0) s.bestScore = 0;
        if (s.timesPlayed < 0) s.timesPlayed = 0;
        if (s.pointsEarned < 0) s.pointsEarned = 0;
    }

    private static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
}
