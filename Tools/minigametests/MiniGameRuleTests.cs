// Tests for Mini Games Mode's rules, run without Unity by Tools/test_minigame_rules.sh.
// Compiled together with the real Assets/Scripts/MiniGames/MiniGameRules.cs and
// MiniGameRecords.cs - the files the game ships.

using System;
using System.Collections.Generic;

public static class MiniGameRuleTests
{
    private static int passed, failed;

    private static void Check(bool ok, string what)
    {
        if (ok) passed++;
        else { failed++; Console.WriteLine("FAIL: " + what); }
    }

    private static void Eq<T>(T expected, T actual, string what) =>
        Check(EqualityComparer<T>.Default.Equals(expected, actual), what + " - expected " + expected + ", got " + actual);

    public static int Main()
    {
        Stars();
        Levels();
        Unlocking();
        WordPicking();
        Grid();
        Tally();
        PairsRecallTests();
        Records();

        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }

    private static void Stars()
    {
        Eq(3, MiniGameRules.StarsFor(5, 5), "100% is 3 stars");
        Eq(2, MiniGameRules.StarsFor(4, 5), "80% exactly is 2 stars");
        Eq(1, MiniGameRules.StarsFor(3, 5), "60% exactly is 1 star");
        Eq(0, MiniGameRules.StarsFor(2, 5), "40% is 0 stars");
        Eq(2, MiniGameRules.StarsFor(7, 8), "87.5% is 2 stars");
        Eq(1, MiniGameRules.StarsFor(79, 100), "79% is 1 star");
        Eq(0, MiniGameRules.StarsFor(59, 100), "59% is 0 stars");
        Eq(2, MiniGameRules.StarsFor(14, 15), "93% is 2 stars");
        Eq(0, MiniGameRules.StarsFor(0, 0), "no attempts is 0 stars");
        Eq(0, MiniGameRules.StarsFor(3, 0), "no attempts with a stray count is 0 stars");

        Eq(66, MiniGameRules.AccuracyPercent(2, 3), "accuracy rounds down");
        Eq(79, MiniGameRules.AccuracyPercent(799, 1000), "79.9% shows as 79");
        Eq(100, MiniGameRules.AccuracyPercent(5, 5), "100%");
        Eq(0, MiniGameRules.AccuracyPercent(0, 0), "0 of 0");

        Eq(50, MiniGameRules.PointsFor(5), "10 points per correct");
        Eq(0, MiniGameRules.PointsFor(-1), "no negative points");

        Eq("Excellent!", MiniGameRules.FeedbackFor(3), "3-star feedback");
        Eq("Try again!", MiniGameRules.FeedbackFor(0), "0-star feedback");
    }

    private static void Levels()
    {
        int[] q = { 5, 5, 8, 10, 15 }, c = { 2, 3, 4, 4, 4 }, p = { 3, 4, 5, 6, 8 };
        MiniGameWordPool[] pools = { MiniGameWordPool.Bahay, MiniGameWordPool.Paaralan, MiniGameWordPool.Parke,
                                     MiniGameWordPool.Mixed, MiniGameWordPool.AllLearned };
        for (int l = 1; l <= 5; l++)
        {
            MiniGameLevelSpec h = MiniGameRules.DefaultSpec(MiniGameId.HanapinMo, l);
            Eq(q[l - 1], h.questionCount, "Hanapin L" + l + " questions");
            Eq(c[l - 1], h.choiceCount, "Hanapin L" + l + " choices");
            Eq(pools[l - 1], h.pool, "Hanapin L" + l + " pool");
            MiniGameLevelSpec s = MiniGameRules.DefaultSpec(MiniGameId.SabihinMo, l);
            Eq(q[l - 1], s.questionCount, "Sabihin L" + l + " words");
            Eq(l == 1, s.hintsFromStart, "Sabihin L" + l + " hints from start");
            MiniGameLevelSpec m = MiniGameRules.DefaultSpec(MiniGameId.HanapPares, l);
            Eq(p[l - 1], m.pairCount, "Pares L" + l + " pairs");
        }
        Eq(45, MiniGameRules.MaxStarsPerGame * MiniGameRules.AllGames.Length, "45 collectible stars");
    }

    private static void Unlocking()
    {
        Func<int, bool> none = ch => false, bahay = ch => ch == 1, all = ch => true;
        Func<int, int> noStars = l => 0;

        Check(!MiniGameRules.IsUnlocked(1, none, noStars), "L1 locked before Bahay");
        Check(MiniGameRules.IsUnlocked(1, bahay, noStars), "L1 opens with Bahay");
        Check(!MiniGameRules.IsUnlocked(2, bahay, noStars), "L2 waits for Paaralan");
        Check(MiniGameRules.IsUnlocked(3, all, noStars), "L3 opens with Parke");

        Check(!MiniGameRules.IsUnlocked(4, all, l => l == 1 || l == 2 ? 3 : 0), "L4 needs a star in L3 too");
        Check(MiniGameRules.IsUnlocked(4, all, l => l <= 3 ? 1 : 0), "L4 opens with 1 star in each of L1-3");
        Check(!MiniGameRules.IsUnlocked(5, all, l => l == 4 ? 1 : 3), "L5 needs 2 stars in L4");
        Check(MiniGameRules.IsUnlocked(5, all, l => l == 4 ? 2 : 0), "L5 opens with 2 stars in L4");
        Check(MiniGameRules.IsUnlocked(5, none, noStars, everPlayed: true), "a level once played stays open");
        Check(!MiniGameRules.IsUnlocked(6, all, l => 3), "no level 6");
    }

    private static void WordPicking()
    {
        Random rng = new Random(42);
        List<string> pool = new List<string> { "A", "B", "C", "D", "E", "F", "G", "H" };

        List<string> five = MiniGameRules.PickWords(pool, 5, rng);
        Eq(5, five.Count, "picks 5");
        Eq(5, new HashSet<string>(five).Count, "no repeats when the pool is big enough");

        List<string> twenty = MiniGameRules.PickWords(new[] { "A", "B", "C" }, 20, rng);
        Eq(20, twenty.Count, "fills from a small pool");
        bool back2back = false;
        for (int i = 1; i < twenty.Count; i++) if (twenty[i] == twenty[i - 1]) back2back = true;
        Check(!back2back, "never the same word twice in a row");

        // Randomised: 200 shuffles of 8 should not all put the same word first.
        HashSet<string> firsts = new HashSet<string>();
        for (int i = 0; i < 200; i++) firsts.Add(MiniGameRules.PickWords(pool, 8, rng)[0]);
        Check(firsts.Count > 4, "question order is randomised");

        List<IList<string>> groups = new List<IList<string>>
        {
            new List<string> { "b1", "b2", "b3", "b4", "b5", "shared" },
            new List<string> { "p1", "p2", "p3", "p4", "shared" },
            new List<string> { "k1", "k2", "k3", "k4" },
        };
        for (int run = 0; run < 50; run++)
        {
            List<string> mixed = MiniGameRules.PickBalanced(groups, 10, rng);
            Eq(10, mixed.Count, "balanced pick count");
            Eq(10, new HashSet<string>(mixed).Count, "balanced pick has no repeats");
            int b = 0, p = 0, k = 0;
            foreach (string w in mixed) { if (w[0] == 'b') b++; else if (w[0] == 'p') p++; else if (w[0] == 'k') k++; }
            Check(b >= 2 && p >= 2 && k >= 3, "every place is represented (b" + b + " p" + p + " k" + k + ")");
        }

        Func<string, string, bool> lookAlike = (x, y) =>
            (x == "Bati" || x == "Paalam") && (y == "Bati" || y == "Paalam") && x != y;
        for (int run = 0; run < 100; run++)
        {
            List<string> d = MiniGameRules.PickDistractors("Bati", new[] { "Bati", "Paalam", "Sabon", "Lapis" },
                                                           new[] { "Bag", "Aklat" }, 3, lookAlike, rng);
            Eq(3, d.Count, "3 distractors");
            Check(!d.Contains("Bati"), "never the answer");
            Check(!d.Contains("Paalam"), "never a look-alike");
            Check(d.Contains("Sabon") && d.Contains("Lapis"), "the level's own words come first");
        }
        Eq(0, MiniGameRules.PickDistractors("A", new[] { "A" }, null, 3, null, rng).Count, "none when nothing else exists");
    }

    private static void Grid()
    {
        int c, r;
        MiniGameRules.GridFor(6, 1760, 750, 0.8f, 24, out c, out r);
        Check(c * r >= 6 && c >= r, "6 cards: " + c + "x" + r);
        foreach (int n in new[] { 6, 8, 10, 12, 16 })
        {
            MiniGameRules.GridFor(n, 1760, 750, 0.8f, 24, out c, out r);
            Check(c * r >= n, n + " cards fit in " + c + "x" + r);
            Check(c * r - n < c, n + " cards leave less than a row empty");
            Check(c >= r, n + " cards are laid out landscape (" + c + "x" + r + ")");
        }
    }

    private static void Tally()
    {
        MiniGameTally t = new MiniGameTally();
        t.BeginQuestion(); t.Correct();                       // first try
        t.BeginQuestion(); t.Wrong(); t.Correct();            // retry - not counted
        t.BeginQuestion(); t.HintRevealedAnswer(); t.Correct(); // heard the answer - not counted
        t.BeginQuestion(); t.Wrong(); t.Wrong(); t.Skip();     // gave up
        t.BeginQuestion(); t.Exclude();                        // microphone failed
        Eq(4, t.Questions, "excluded question is not asked");
        Eq(1, t.FirstTryCorrect, "only first tries count");
        Eq(3, t.WrongAttempts, "wrong tries counted");
        Eq(1, t.Excluded, "excluded counted");
        Eq(25, t.AccuracyPercent, "1 of 4");
        Eq(10, t.Points, "points from first tries only");
        Check(t.HasScore, "has a score");

        MiniGameTally broken = new MiniGameTally();
        broken.BeginQuestion(); broken.Exclude();
        Check(!broken.HasScore, "all-excluded play has no score");
        Eq(0, broken.Stars, "and no stars");

        MiniGameTally pairs = new MiniGameTally { IsPairs = true };
        pairs.PairAttempt(false); pairs.PairAttempt(true); pairs.PairAttempt(true); pairs.PairAttempt(true);
        Eq(3, pairs.Correctly, "3 matches");
        Eq(4, pairs.Denominator, "4 attempts");
        Eq(75, pairs.AccuracyPercent, "matches over attempts");
        Eq(1, pairs.Stars, "75% is 1 star");
        Eq(30, pairs.Points, "10 per pair");
        Eq(1, pairs.WrongAttempts, "1 wrong try");
    }

    private static void PairsRecallTests()
    {
        string aw = PairsRecall.Key("Aso", false), ap = PairsRecall.Key("Aso", true);
        string bw = PairsRecall.Key("Bag", false), bp = PairsRecall.Key("Bag", true);
        string cw = PairsRecall.Key("Lapis", false);
        Check(PairsRecall.Key(" aso ", false) == aw, "key ignores case and spaces");

        PairsRecall r = new PairsRecall();
        Check(!r.MissCounts(aw, ap, bw), "two new cards: blind miss is free");
        Check(r.MissCounts(ap, aw, cw), "first card's partner was seen: miss counts");
        PairsRecall r2 = new PairsRecall();
        r2.MissCounts(aw, ap, bw);
        Check(r2.MissCounts(cw, PairsRecall.Key("Lapis", true), bw), "turning a known wrong card counts");
        PairsRecall r3 = new PairsRecall();
        r3.MissCounts(aw, ap, bw);
        Check(r3.MissCounts(bp, bw, ap), "known partner of first card counts");
        PairsRecall r4 = new PairsRecall();
        r4.MissCounts(aw, ap, bw);
        Check(!r4.MissCounts(cw, PairsRecall.Key("Lapis", true), PairsRecall.Key("Sabon", true)), "new card + new card again is free");

        MiniGameTally t = new MiniGameTally { IsPairs = true };
        t.PairAttempt(false, false); t.PairAttempt(false, false); t.PairAttempt(true); t.PairAttempt(true);
        Eq(4, t.PairTurns, "all turns shown as tries");
        Eq(2, t.FreeMisses, "2 free misses");
        Eq(2, t.Denominator, "free misses not scored");
        Eq(0, t.WrongAttempts, "no wrong tries");
        Eq(3, t.Stars, "perfect recall is 3 stars");

        // A player with perfect memory, on every board size, many shuffles: always 3 stars.
        // A forgetful player (never uses memory) must still be able to score below 3.
        Random rng = new Random(7);
        bool forgetfulBelow3 = false;
        for (int pairs = 3; pairs <= 8; pairs++)
            for (int run = 0; run < 300; run++)
            {
                Eq(3, PlayPairs(pairs, rng, true).Stars, "perfect memory, " + pairs + " pairs = 3 stars");
                if (PlayPairs(pairs, rng, false).Stars < 3) forgetfulBelow3 = true;
            }
        Check(forgetfulBelow3, "a player who ignores what they saw can get under 3 stars");
    }

    /// <summary>Plays one Hanap-Pares board. memory = always use what has been seen.</summary>
    private static MiniGameTally PlayPairs(int pairs, Random rng, bool memory)
    {
        List<string> deck = new List<string>();
        for (int i = 0; i < pairs; i++) { deck.Add(PairsRecall.Key("w" + i, false)); deck.Add(PairsRecall.Key("w" + i, true)); }
        MiniGameRules.Shuffle(deck, rng);
        string Partner(string k) => k.EndsWith("#word") ? k.Replace("#word", "#picture") : k.Replace("#picture", "#word");

        MiniGameTally t = new MiniGameTally { IsPairs = true };
        PairsRecall recall = new PairsRecall();
        HashSet<string> gone = new HashSet<string>();
        int guard = 0;
        while (gone.Count < deck.Count && guard++ < 1000)
        {
            List<string> left = deck.FindAll(k => !gone.Contains(k));
            string first = null, second = null;
            if (memory)
            {
                // A known pair still on the board? take it.
                foreach (string k in left)
                    if (recall.Seen(k) && recall.Seen(Partner(k))) { first = k; second = Partner(k); break; }
                if (first == null)
                {
                    List<string> unseen = left.FindAll(k => !recall.Seen(k));
                    first = unseen[rng.Next(unseen.Count)];
                    if (recall.Seen(Partner(first))) second = Partner(first);
                    else
                    {
                        List<string> rest = unseen.FindAll(k => k != first);
                        second = rest.Count > 0 ? rest[rng.Next(rest.Count)] : Partner(first);
                    }
                }
            }
            else
            {
                first = left[rng.Next(left.Count)];
                List<string> rest = left.FindAll(k => k != first);
                second = rest[rng.Next(rest.Count)];
            }
            bool match = second == Partner(first);
            bool counts = recall.MissCounts(first, Partner(first), second);
            t.PairAttempt(match, counts);
            if (match) { gone.Add(first); gone.Add(second); }
        }
        return t;
    }

    private static void Records()
    {
        MiniGameScore r = new MiniGameScore { game = "HanapinMo", level = 1 };
        MiniGameMergeResult m = MiniGameRecords.Merge(r, 40, 2, 80);
        Check(m.firstCompletion && m.newBestScore && m.newBestStars, "first play sets everything");
        Eq(2, m.starsGained, "2 stars gained");

        m = MiniGameRecords.Merge(r, 20, 0, 40);
        Eq(40, r.bestScore, "worse replay keeps best score");
        Eq(2, r.bestStars, "worse replay keeps stars");
        Eq(80, r.bestAccuracy, "worse replay keeps accuracy");
        Eq(0, m.starsGained, "worse replay gains no stars");
        Check(!m.firstCompletion, "not a first completion");

        m = MiniGameRecords.Merge(r, 40, 2, 80);
        Eq(0, m.starsGained, "same stars again are not counted twice");
        m = MiniGameRecords.Merge(r, 50, 3, 100);
        Eq(1, m.starsGained, "improving 2 -> 3 adds one star");
        Eq(4, r.timesPlayed, "4 plays");
        Eq(150, r.pointsEarned, "points earned across plays");

        MiniGameScore hacked = new MiniGameScore { game = "SabihinMo", level = 2, bestStars = 9, bestAccuracy = 400, bestScore = -5 };
        MiniGameRecords.Repair(hacked);
        Eq(3, hacked.bestStars, "stars clamped");
        Eq(100, hacked.bestAccuracy, "accuracy clamped");
        Eq(0, hacked.bestScore, "score clamped");

        List<MiniGameScore> list = new List<MiniGameScore>
        {
            r,
            new MiniGameScore { game = "HanapinMo", level = 2, bestStars = 3 },
            new MiniGameScore { game = "SabihinMo", level = 1, bestStars = 1 },
            new MiniGameScore { game = "HanapinMo", level = 0, bestScore = 999 },   // an entry from the old one-score API
        };
        Eq(6, MiniGameRecords.TotalStars(list, "HanapinMo"), "per-game stars");
        Eq(7, MiniGameRecords.TotalStars(list), "all stars");
        Check(MiniGameRecords.Find(list, "HanapinMo", 2) != null, "find by game and level");
        Check(MiniGameRecords.Find(list, "HanapPares", 1) == null, "games are independent");
    }
}
