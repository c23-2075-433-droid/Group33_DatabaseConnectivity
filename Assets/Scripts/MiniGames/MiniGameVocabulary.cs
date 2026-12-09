using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One Adventure word as the mini games see it: where it is taught and what
/// picture stands for it. Everything else about the word - its spelling with
/// stress marks, its English meaning, its recording - is NOT copied here; it
/// is read from the narrator voice bank, which is where Adventure Mode keeps
/// it too.
/// </summary>
[Serializable]
public class MiniGameWord
{
    [Tooltip("The plain key, exactly as the scene objectives spell it: 'Bati', not 'Báti'.")]
    public string word = "";

    [Tooltip("Adventure chapters that teach this word: 1 Bahay, 2 Paaralan, 3 Parke. Generated from the scenes.")]
    public int[] chapters = new int[0];

    [Tooltip("The picture used for this word. Empty = the word cannot be used in a picture game yet.")]
    public Sprite picture;

    [Tooltip("Draw the picture mirrored - how one arrow serves both Kaliwa and Kanan.")]
    public bool flipPicture;

    [Tooltip("Optional frames that play as a small animation in Sabihin Mo! (Adventure's own pose frames).")]
    public Sprite[] frames = new Sprite[0];

    [Tooltip("Words with the same group look alike (two people waving, two people sitting) " +
             "and are never offered as each other's wrong answer.")]
    public string confusionGroup = "";

    public bool InChapter(int chapter)
    {
        if (chapters == null) return false;
        foreach (int c in chapters) if (c == chapter) return true;
        return false;
    }
}

/// <summary>
/// The 51 Adventure words, indexed for the mini games.
///
/// Why this exists rather than reading the vocabulary from Adventure Mode
/// directly: the word list lives only in each scene's SceneObjectiveController,
/// and a scene's objects cannot be read without loading the scene. So
/// Tools > SALINLAHI > Build Mini Games Scenes walks the 15 Adventure scenes,
/// copies out which words each teaches, and pairs each with a picture already
/// in Assets/Sprites. It is an index of existing vocabulary, generated - no
/// word is typed in by hand, and adding a word to a scene and re-running the
/// builder is all it takes to reach the mini games.
///
/// Lives at Assets/Resources/MiniGames/MiniGameVocabulary.asset.
/// </summary>
[CreateAssetMenu(fileName = "MiniGameVocabulary", menuName = "SALINLAHI/Mini Game Vocabulary")]
public class MiniGameVocabulary : ScriptableObject
{
    public const string ResourcePath = "MiniGames/MiniGameVocabulary";

    public MiniGameWord[] words = new MiniGameWord[0];

    private static MiniGameVocabulary cached;

    /// <summary>The asset, or an empty one (with a console error) if the builder has never been run.</summary>
    public static MiniGameVocabulary Load()
    {
        if (cached != null) return cached;
        cached = Resources.Load<MiniGameVocabulary>(ResourcePath);
        if (cached != null) return cached;

        // Not cached, so the asset is picked up as soon as the builder makes it.
        Debug.LogError("[SALINLAHI] No mini game vocabulary at Resources/" + ResourcePath +
                       ". Run Tools > SALINLAHI > Build Mini Games Scenes.");
        return CreateInstance<MiniGameVocabulary>();
    }

    public MiniGameWord Find(string word)
    {
        if (string.IsNullOrEmpty(word) || words == null) return null;
        foreach (MiniGameWord w in words)
            if (w != null && string.Equals(w.word, word.Trim(), StringComparison.OrdinalIgnoreCase)) return w;
        return null;
    }

    public List<string> WordsInChapter(int chapter)
    {
        List<string> list = new List<string>();
        if (words == null) return list;
        foreach (MiniGameWord w in words)
            if (w != null && w.InChapter(chapter)) list.Add(w.word);
        return list;
    }

    public List<string> AllWords()
    {
        List<string> list = new List<string>();
        if (words == null) return list;
        foreach (MiniGameWord w in words) if (w != null) list.Add(w.word);
        return list;
    }

    /// <summary>True when the two words share a look-alike group.</summary>
    public bool LookAlike(string a, string b)
    {
        MiniGameWord wa = Find(a), wb = Find(b);
        if (wa == null || wb == null) return false;
        if (wa.picture != null && wa.picture == wb.picture && wa.flipPicture == wb.flipPicture) return true;
        if (string.IsNullOrEmpty(wa.confusionGroup)) return false;
        return string.Equals(wa.confusionGroup, wb.confusionGroup, StringComparison.OrdinalIgnoreCase);
    }

    // ---- what each game needs ----

    public bool HasPicture(string word)
    {
        MiniGameWord w = Find(word);
        return w != null && w.picture != null;
    }

    /// <summary>Teacher Rachel's recording of the word itself (word_&lt;word&gt;.wav), from the voice bank.</summary>
    public static AudioClip WordClip(string word)
    {
        NarratorVoiceBank bank = NarratorVoiceBank.Load();
        NarratorLine line = bank != null ? bank.Find(NarratorScript.WordId(word)) : null;
        return line != null ? line.clip : null;
    }

    /// <summary>
    /// Whether a word can be used by a game at all.
    ///   Hanapin Mo!  - picture AND recording (the word is only heard).
    ///   Sabihin Mo!  - picture (the recording is only a hint).
    ///   Hanap-Pares  - picture (the word card is read; audio is a bonus).
    /// </summary>
    public bool IsUsable(MiniGameId game, string word)
    {
        if (!HasPicture(word)) return false;
        if (game == MiniGameId.HanapinMo) return WordClip(word) != null;
        return true;
    }

    /// <summary>Why a word cannot be used by a game, or null if it can. For the vocabulary report.</summary>
    public string WhyNotUsable(MiniGameId game, string word)
    {
        if (Find(word) == null) return "not in the mini game vocabulary";
        if (!HasPicture(word)) return "no picture";
        if (game == MiniGameId.HanapinMo && WordClip(word) == null) return "no word recording (word_" + word.ToLowerInvariant() + ".wav)";
        return null;
    }
}
