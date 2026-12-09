using System.Collections.Generic;

/// <summary>What saving a finished play did, for the results screen.</summary>
public class MiniGameSaveOutcome
{
    public MiniGameMergeResult merge;
    public int bestScore;
    public int bestStars;
    /// <summary>Levels of this game that were locked before this play and are open now.</summary>
    public List<int> newlyUnlocked = new List<int>();
    /// <summary>False when nothing countable happened and nothing was written.</summary>
    public bool saved;
}

/// <summary>
/// Mini game progress for the PLAYING profile: what is unlocked, how many
/// stars, and saving a result. A thin layer over PlayerProfileStore, which
/// owns the file, and LevelProgress, which owns Adventure progress.
///
/// Unlocking reads the real Adventure record - LevelProgress.IsLevelComplete -
/// so a level opens because the child actually finished Bahay, never because a
/// number was written down for the mini games. Nothing here ever writes to
/// Adventure progress, the leaderboard totals or the words-learned list.
/// </summary>
public static class MiniGameProgress
{
    public static string Key(MiniGameId game) => game.ToString();

    public static MiniGameScore Record(MiniGameId game, int level) =>
        PlayerProfileStore.MiniGameRecord(Key(game), level);

    public static int BestStars(MiniGameId game, int level)
    {
        MiniGameScore r = Record(game, level);
        return r != null ? r.bestStars : 0;
    }

    public static int BestScore(MiniGameId game, int level)
    {
        MiniGameScore r = Record(game, level);
        return r != null ? r.bestScore : 0;
    }

    /// <summary>Adventure chapter 1 Bahay, 2 Paaralan, 3 Parke - finished, from the journey record.</summary>
    public static bool ChapterComplete(int chapter) => LevelProgress.IsLevelComplete(chapter);

    public static bool IsUnlocked(MiniGameId game, int level)
    {
        if (level < 1 || level > MiniGameRules.LevelsPerGame) return false;
        return MiniGameRules.IsUnlocked(level, ChapterComplete, l => BestStars(game, l), Record(game, level) != null);
    }

    public static int TotalStars(MiniGameId game) =>
        MiniGameRecords.TotalStars(PlayerProfileStore.Active.miniGames, Key(game));

    public static int TotalStarsAllGames() =>
        MiniGameRecords.TotalStars(PlayerProfileStore.Active.miniGames);

    public static int TotalPoints() =>
        MiniGameRecords.TotalPoints(PlayerProfileStore.Active.miniGames);

    /// <summary>
    /// Saves a finished play, keeping the best result, and works out which
    /// levels it opened. Called BEFORE the results screen appears, so the
    /// result is on disk whichever button the child presses next - or if they
    /// close the app instead.
    /// </summary>
    public static MiniGameSaveOutcome Save(MiniGameId game, int level, MiniGameTally tally)
    {
        MiniGameSaveOutcome outcome = new MiniGameSaveOutcome();
        if (tally == null || !tally.HasScore)
        {
            MiniGameScore r0 = Record(game, level);
            outcome.bestScore = r0 != null ? r0.bestScore : 0;
            outcome.bestStars = r0 != null ? r0.bestStars : 0;
            return outcome;
        }

        bool[] before = new bool[MiniGameRules.LevelsPerGame + 1];
        for (int l = 1; l <= MiniGameRules.LevelsPerGame; l++) before[l] = IsUnlocked(game, l);

        outcome.merge = PlayerProfileStore.RecordMiniGame(Key(game), level, tally.Points, tally.Stars, tally.AccuracyPercent);
        outcome.saved = true;

        for (int l = 1; l <= MiniGameRules.LevelsPerGame; l++)
            if (!before[l] && IsUnlocked(game, l)) outcome.newlyUnlocked.Add(l);

        MiniGameScore r = Record(game, level);
        outcome.bestScore = r != null ? r.bestScore : tally.Points;
        outcome.bestStars = r != null ? r.bestStars : tally.Stars;
        return outcome;
    }
}
