using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The words one play of a level uses, chosen from the Adventure vocabulary.
///
///   Level 1-3  the words taught in Bahay / Paaralan / Parke
///   Level 4    an even share from all three places
///   Level 5    everything this child has said correctly in Adventure, topped
///              up from everything taught if that is not enough to fill the level
///
/// Only words the game can actually show are considered (see
/// MiniGameVocabulary.IsUsable), so a word with no picture yet is left out
/// rather than shown as a blank card.
/// </summary>
public class MiniGameWordPicker
{
    public readonly List<string> targets = new List<string>();
    /// <summary>This level's own usable words - first choice for wrong answers.</summary>
    public readonly List<string> levelPool = new List<string>();
    /// <summary>Every usable word in the game - the fallback for wrong answers.</summary>
    public readonly List<string> allUsable = new List<string>();
    /// <summary>Set when the level had to make do with fewer distinct words than it asked for.</summary>
    public string shortfall;

    public static MiniGameWordPicker Pick(MiniGameId game, MiniGameLevelSpec spec, MiniGameVocabulary vocab,
                                          IList<string> learnedWords, System.Random rng)
    {
        MiniGameWordPicker p = new MiniGameWordPicker();
        foreach (string w in vocab.AllWords())
            if (vocab.IsUsable(game, w)) p.allUsable.Add(w);

        List<List<string>> byChapter = new List<List<string>>();
        for (int c = 1; c <= 3; c++)
        {
            List<string> chapter = new List<string>();
            foreach (string w in vocab.WordsInChapter(c))
                if (vocab.IsUsable(game, w)) chapter.Add(w);
            byChapter.Add(chapter);
        }

        int wanted = game == MiniGameId.HanapPares ? spec.pairCount : spec.questionCount;
        if (wanted < 1) wanted = 1;

        switch (spec.pool)
        {
            case MiniGameWordPool.Bahay:
            case MiniGameWordPool.Paaralan:
            case MiniGameWordPool.Parke:
                p.levelPool.AddRange(byChapter[(int)spec.pool - 1]);
                break;
            case MiniGameWordPool.Mixed:
                foreach (List<string> c in byChapter) AddDistinct(p.levelPool, c);
                break;
            default:
                // Learned first; then the rest of what Adventure has taught.
                if (learnedWords != null)
                    foreach (string w in learnedWords)
                    {
                        MiniGameWord entry = vocab.Find(w);
                        if (entry != null && vocab.IsUsable(game, entry.word)) AddDistinct(p.levelPool, new[] { entry.word });
                    }
                break;
        }

        // A memory board cannot show the same pair twice, so it is cut down
        // to what there is instead of repeating.
        bool distinctOnly = game == MiniGameId.HanapPares;

        if (spec.pool == MiniGameWordPool.Mixed)
        {
            List<IList<string>> groups = new List<IList<string>>();
            foreach (List<string> c in byChapter) groups.Add(c);
            int take = distinctOnly ? Mathf.Min(wanted, p.levelPool.Count) : wanted;
            p.targets.AddRange(MiniGameRules.PickBalanced(groups, take, rng));
        }
        else if (spec.pool == MiniGameWordPool.AllLearned)
        {
            List<string> learned = new List<string>(p.levelPool);
            MiniGameRules.Shuffle(learned, rng);
            foreach (string w in learned) if (p.targets.Count < wanted) p.targets.Add(w);

            if (p.targets.Count < wanted)
            {
                List<string> rest = new List<string>();
                foreach (string w in p.allUsable) if (!Contains(p.targets, w)) rest.Add(w);
                MiniGameRules.Shuffle(rest, rng);
                foreach (string w in rest) if (p.targets.Count < wanted) p.targets.Add(w);
                AddDistinct(p.levelPool, rest);
            }
            if (!distinctOnly && p.targets.Count < wanted && p.targets.Count > 0)
                p.targets.AddRange(MiniGameRules.PickWords(p.targets, wanted - p.targets.Count, rng));
            MiniGameRules.Shuffle(p.targets, rng);
        }
        else
        {
            int take = distinctOnly ? Mathf.Min(wanted, p.levelPool.Count) : wanted;
            p.targets.AddRange(MiniGameRules.PickWords(p.levelPool, take, rng));
        }

        if (p.levelPool.Count < wanted)
            p.shortfall = spec.pool + " has only " + p.levelPool.Count + " usable word(s) for " + game +
                          " (wanted " + wanted + "). " +
                          (distinctOnly ? "The board was made smaller." : "Some words repeat in this play.");
        return p;
    }

    private static void AddDistinct(List<string> into, IEnumerable<string> words)
    {
        foreach (string w in words) if (!Contains(into, w)) into.Add(w);
    }

    private static bool Contains(List<string> list, string w)
    {
        foreach (string x in list) if (string.Equals(x, w, System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
