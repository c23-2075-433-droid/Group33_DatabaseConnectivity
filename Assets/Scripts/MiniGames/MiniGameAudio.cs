using UnityEngine;

/// <summary>
/// Plays the mini games' voice: a word's own recording and Teacher Rachel's
/// short "Tama!" / "Subukan ulit" lines, all taken from the narrator voice
/// bank Adventure Mode already uses. Effects go through SoundEffects.
///
/// Its own AudioSource rather than VoiceNarrator, because the narrator shows
/// a caption of whatever it says - and in Hanapin Mo! the caption would print
/// the very word the child is supposed to find by ear.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class MiniGameAudio : MonoBehaviour
{
    [Tooltip("Played when an answer is right. From Assets/Resources/Sfx.")]
    public string correctEffect = "SALINLAHI_Correct";
    [Tooltip("Played when an answer is wrong. From Assets/Resources/Sfx.")]
    public string wrongEffect = "SALINLAHI_Incorrect";
    [Tooltip("Also say Rachel's 'Tama!' lines after a right answer.")]
    public bool speakPraise = true;

    private AudioSource source;
    private int praiseIndex;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    public bool IsPlaying => source != null && source.isPlaying;

    /// <summary>Says the word. False if it has no recording.</summary>
    public bool PlayWord(string word, float pitch = 1f)
    {
        return Play(MiniGameVocabulary.WordClip(word), pitch);
    }

    public void PlayCorrect()
    {
        SoundEffects.Play(correctEffect);
        if (!speakPraise) return;
        string id = NarratorScript.CorrectCues[praiseIndex++ % NarratorScript.CorrectCues.Length];
        PlayLineAfter(id, 0.35f);
    }

    public void PlayWrong()
    {
        SoundEffects.Play(wrongEffect);
    }

    /// <summary>One of Rachel's lines by id, e.g. NarratorScript.NotHeard1. Silent if not recorded.</summary>
    public bool PlayLine(string id)
    {
        NarratorVoiceBank bank = NarratorVoiceBank.Load();
        NarratorLine line = bank != null ? bank.Find(id) : null;
        return Play(line != null ? line.clip : null, 1f);
    }

    public void Stop()
    {
        CancelInvoke();
        if (source != null) source.Stop();
    }

    private string pendingLine;
    private void PlayLineAfter(string id, float delay)
    {
        pendingLine = id;
        CancelInvoke(nameof(PlayPending));
        Invoke(nameof(PlayPending), delay);
    }
    private void PlayPending() { if (pendingLine != null) PlayLine(pendingLine); pendingLine = null; }

    private bool Play(AudioClip clip, float pitch)
    {
        if (clip == null || source == null) return false;
        source.Stop();
        source.pitch = pitch;
        source.volume = VolumeSettings.Narration;
        source.clip = clip;
        source.Play();
        return true;
    }
}
