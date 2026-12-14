using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>The Almanac's four tabs. The numbers are the Adventure chapter
/// numbers MiniGameWord.chapters uses, so a tab IS a chapter filter.</summary>
public enum AlmanacCategory
{
    Lahat = 0,
    Bahay = 1,
    Paaralan = 2,
    Parke = 3,
}

/// <summary>
/// One collectible word in the Almanac.
///
/// Nothing about the word is copied in here. Its chapters, picture and pose
/// frames come from the mini game vocabulary index (which the Mini Games
/// builder generates from the Adventure scenes), its spelling, English gloss
/// and recording from the narrator voice bank, and its stress marks from
/// WordStress - the same three places Adventure Mode reads them. The only
/// thing the Almanac adds is the Filipino definition and example sentence,
/// which exist nowhere else in the project; see AlmanacText.
/// </summary>
public class AlmanacEntry
{
    /// <summary>The plain key the scene objectives use ("Bati", not "Báti").
    /// It is what wordsLearned and almanacEntries store.</summary>
    public readonly string key;
    public readonly MiniGameWord word;
    public readonly AlmanacText.Row text;

    public AlmanacEntry(MiniGameWord word, AlmanacText.Row text)
    {
        this.word = word;
        this.key = word.word.Trim();
        this.text = text;
    }

    /// <summary>The word as Adventure shows it on screen, stress marks and all ("Tayô", "Báti").</summary>
    public string Display => WordStress.Display(key);

    /// <summary>True for the words whose meaning changes with the stress (tayô / táyo).</summary>
    public bool IsMinimalPair => WordStress.IsMarked(key);

    /// <summary>English meaning, from the VoiceOverScript gloss. Empty if none.</summary>
    public string English => NarratorScript.GlossFor(key);

    public string Kahulugan => text != null ? text.kahulugan : "";
    public string Halimbawa => text != null ? text.halimbawa : "";

    /// <summary>Teacher Rachel's recording of the word, or null when it was never recorded.</summary>
    public AudioClip Clip => MiniGameVocabulary.WordClip(key);

    public Sprite Picture => word.picture;

    public bool InCategory(AlmanacCategory category)
    {
        return category == AlmanacCategory.Lahat || word.InChapter((int)category);
    }
}

/// <summary>
/// What the Almanac knows, and how much of it a given child has found. No UI
/// in here: AlmanacPanel draws, this counts.
///
/// THE UNLOCK RULE IS ADVENTURE'S OWN. A word is discovered when it is in the
/// profile's wordsLearned list, which SessionScoreTracker fills at the end of
/// every Adventure level with the words the child said correctly
/// (PlayerProfileStore.RecordRun). Nothing here adds to that list - not
/// opening the book, not playing a word's recording, and not the mini games,
/// which deliberately keep away from it (see RecordMiniGame).
///
/// almanacEntries, the field that was waiting for this book, records which
/// discovered words the child has already opened here. A word that is learned
/// but not yet in it is shown as NEW. It is the only thing the Almanac writes,
/// and it touches neither points, stars nor the leaderboard.
/// </summary>
public static class AlmanacCatalog
{
    private static List<AlmanacEntry> cached;

    /// <summary>Every word, in the vocabulary's own order - the order the
    /// story teaches them in. Built once and kept.</summary>
    public static List<AlmanacEntry> All
    {
        get
        {
            if (cached != null) return cached;
            cached = new List<AlmanacEntry>();
            MiniGameVocabulary vocab = MiniGameVocabulary.Load();
            if (vocab == null || vocab.words == null) return cached;

            // The index is one entry per word already, but a key repeated by
            // hand would otherwise become two collectibles of the same word.
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (MiniGameWord w in vocab.words)
            {
                if (w == null || string.IsNullOrWhiteSpace(w.word)) continue;
                if (!seen.Add(w.word.Trim())) continue;
                cached.Add(new AlmanacEntry(w, AlmanacText.Find(w.word)));
            }
            return cached;
        }
    }

    /// <summary>The words under one tab, story order.</summary>
    public static List<AlmanacEntry> In(AlmanacCategory category)
    {
        List<AlmanacEntry> list = new List<AlmanacEntry>();
        foreach (AlmanacEntry e in All) if (e.InCategory(category)) list.Add(e);
        return list;
    }

    public static bool IsUnlocked(PlayerProfile profile, string key)
    {
        return profile != null && Contains(profile.wordsLearned, key);
    }

    /// <summary>Discovered, and not yet opened in the Almanac.</summary>
    public static bool IsNew(PlayerProfile profile, string key)
    {
        return IsUnlocked(profile, key) && !Contains(profile.almanacEntries, key);
    }

    /// <summary>Notes that the child has opened this word's page. Only for a
    /// discovered word, and only once.</summary>
    public static void MarkSeen(PlayerProfile profile, string key)
    {
        if (!IsNew(profile, key)) return;
        PlayerProfileStore.UnlockAlmanacEntry(key);
    }

    public struct Progress
    {
        public int found;
        public int total;
        public int Percent => total > 0 ? Mathf.RoundToInt(100f * found / total) : 0;
        public float Fraction => total > 0 ? (float)found / total : 0f;
        public bool Complete => total > 0 && found >= total;
    }

    /// <summary>How many of a tab's words this child has found. Counts each
    /// word once, however many scenes ask for it.</summary>
    public static Progress ProgressFor(PlayerProfile profile, AlmanacCategory category)
    {
        Progress p = new Progress();
        foreach (AlmanacEntry e in All)
        {
            if (!e.InCategory(category)) continue;
            p.total++;
            if (IsUnlocked(profile, e.key)) p.found++;
        }
        return p;
    }

    private static bool Contains(List<string> list, string key)
    {
        if (list == null || string.IsNullOrEmpty(key)) return false;
        string k = key.Trim();
        foreach (string s in list)
            if (s != null && string.Equals(s.Trim(), k, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
