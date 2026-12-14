using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Decides WHAT Rachel says and WHEN. VoiceNarrator only says it.
///
/// Each word is a beat of Kylo's story rather than an item on a word list:
/// Rachel says what is happening, what the Filipino word means in English,
/// then what to say - and once the child says it, what it did and what comes
/// next. Those are separate lines on purpose, so each becomes its own
/// subtitle card instead of one paragraph flashing past.
///
/// Everything here hangs off events the scene already raises - an objective
/// going live, an answer being checked, the sequence being paused - so the
/// rule from the design holds by construction: Rachel speaks at a state
/// change and is silent the rest of the time. Nothing narrates while Kylo is
/// walking, because SceneObjectiveController does not raise an objective
/// while she is.
///
/// Nothing needs wiring: VoicePromptBootstrap adds one of these to every
/// scene that has a SceneObjectiveController, so the fifteen scene builders
/// are untouched and a rebuilt scene still prompts.
/// </summary>
public class VoicePromptDirector : MonoBehaviour
{
    [Header("Help after repeated misses")]
    [Tooltip("Misses on the same word before the word is automatically said again, slowly. The most important accessibility behaviour here: a child who cannot reach the replay button still gets help.")]
    public int missesBeforeHint = 2;

    [Tooltip("Misses on the same word before Rachel points at the replay button.")]
    public int missesBeforeReplayHint = 4;

    [Tooltip("Misses on the same word before Rachel says it one last time and the story moves on " +
             "without it. Kylo still does the word's action, but it is not counted as said: no " +
             "\"Tama!\", not marked practised, and every miss still counts against accuracy. " +
             "Exists because the recognizer can keep rejecting a child who says the word right. " +
             "0 turns it off (unlimited tries, the old behaviour).")]
    public int missesBeforeMoveOn = 5;

    [Header("Silence")]
    [Tooltip("Seconds of silence before Rachel encourages the player. Reset by any speech, right or wrong.")]
    public float idleNudgeSeconds = 10f;

    [Tooltip("Seconds between repeats of the whole prompt after that first nudge.")]
    public float idleRepromptSeconds = 20f;

    [Tooltip("Chirp the crickets when that first nudge goes off, as a joke about the quiet. " +
             "Turn this off to get the nudge line on its own, as it was before.")]
    public bool chirpOnSilence = true;

    [Tooltip("How loud the crickets are against the other effects. Low on purpose: this plays " +
             "straight into an open microphone and it is a joke, not an answer.")]
    [Range(0f, 1f)]
    public float silenceChirpVolume = 0.55f;

    [Header("Scene lines")]
    [Tooltip("Play the scene's intro and outro lines (rachel_lX_sY_intro/_outro) when they exist in the voice bank.")]
    public bool speakSceneLines = true;

    [Tooltip("Introduce each word as part of Kylo's story - what is happening, what the word " +
             "means in English, then what to say - instead of the bare \"Sabihin mo: LAKAD\" " +
             "frame. Turn this off to hear the original drill-style prompting.")]
    public bool tellTheStory = true;

    [Tooltip("For a word already taught earlier in this sitting, skip its story line and go " +
             "straight to the one-line reminder and the instruction - less waiting before the " +
             "child gets to speak. Story lines the instruction depends on are still played: " +
             "see NarratorScript.StoryNeededOnReview. New words always get the full teaching.")]
    public bool skipStoryOnReviewWords = true;

    [Tooltip("After a correct answer, play the scene's praise line (rachel_lX_sY_<word>_done) " +
             "after \"Tama!\". Off skips only that line: \"Tama!\", the word's action, the " +
             "score and the next word are unchanged. Set from PraiseLineSetting when the " +
             "director is created, because the director is made fresh in every scene; " +
             "change it for good with Tools > SALINLAHI > Say Praise Line.")]
    public bool sayPraiseLine = true;

    [Tooltip("Say \"Nakikinig ako\" before the first word of a scene only. After that the pulsing mic says it without words.")]
    public bool cueListeningOnFirstWord = false;

    /// <summary>The crickets, in Assets/Resources/Sfx.</summary>
    public const string SilenceSfxId = "crickets";

    /// <summary>
    /// Ten seconds went by with nobody speaking. GameplayHUD listens for this
    /// and puts "Walang narinig! Subukan ulit!" on the state plank, so the
    /// message and the chirp are the same event rather than two timers that
    /// can drift apart.
    ///
    /// Raised once per silent stretch, not once per recognizer timeout - see
    /// the comment on OnNothingHeard in VoiceCommand for why those are not the
    /// same thing. Nothing here is scored and nothing here advances anything.
    /// </summary>
    public event System.Action OnSilenceNoticed;

    private SceneObjectiveController controller;
    private VoiceCommand voiceCommand;
    private VoiceNarrator narrator;

    private SceneObjectiveController.SceneObjective currentObjective;
    private int missCount;
    private int notHeardCount;
    private int promptsThisScene;
    private float silenceTimer;
    private bool nudged;

    // Long enough to cover Assets/Resources/Sfx/crickets.wav (0.74 s). Only
    // used to decide whether leaving the scene has to cut the chirp short, so
    // being a shade generous costs nothing.
    private const float SilenceChirpSeconds = 0.8f;
    private float chirpingUntil;

    void Awake()
    {
        controller = FindAnyObjectByType<SceneObjectiveController>();
        if (controller == null)
        {
            enabled = false;
            return;
        }

        voiceCommand = controller.voiceCommand != null
            ? controller.voiceCommand
            : FindAnyObjectByType<VoiceCommand>();

        narrator = VoiceNarrator.Instance;

        // VoicePromptBootstrap creates this component fresh in every scene, so
        // an Inspector change would be lost at the next one. The saved setting
        // is what carries the choice across scenes and sessions.
        sayPraiseLine = PraiseLineSetting.Enabled;

        controller.OnObjectiveShown += HandleObjectiveShown;
        controller.OnObjectiveCompleted += HandleObjectiveCompleted;
        controller.onAllObjectivesComplete.AddListener(HandleSceneComplete);

        if (voiceCommand != null)
        {
            voiceCommand.OnAnswerChecked += HandleAnswerChecked;
            voiceCommand.OnNothingHeard += HandleNothingHeard;
            voiceCommand.OnStressUnclear += HandleStressUnclear;
            voiceCommand.OnMicrophoneUnavailable += HandleMicrophoneUnavailable;
        }

        // Queued in Awake, which runs before any Start, so the intro is
        // already in front of the first prompt by the time
        // SceneObjectiveController asks for it.
        if (speakSceneLines) SpeakSceneLine(true);
    }

    void OnDestroy()
    {
        if (controller != null)
        {
            controller.OnObjectiveShown -= HandleObjectiveShown;
            controller.OnObjectiveCompleted -= HandleObjectiveCompleted;
            controller.onAllObjectivesComplete.RemoveListener(HandleSceneComplete);
        }
        if (voiceCommand != null)
        {
            voiceCommand.OnAnswerChecked -= HandleAnswerChecked;
            voiceCommand.OnNothingHeard -= HandleNothingHeard;
            voiceCommand.OnStressUnclear -= HandleStressUnclear;
            voiceCommand.OnMicrophoneUnavailable -= HandleMicrophoneUnavailable;
        }
        if (narrator != null) narrator.StopSpeaking();

        // The effects player outlives the scene, so a chirp fired in the last
        // moments of one would otherwise go on sounding over the result panel
        // or into the next scene. Only cut it if it is actually ours and still
        // going: stopping unconditionally would also kill the correct-answer
        // cue on the way out of a finished scene.
        if (Time.time < chirpingUntil) SoundEffects.StopEffects();
    }

    // ---- A word goes live -------------------------------------------------

    /// <summary>
    /// A word has gone up, so Rachel tells its story before asking for it:
    ///
    ///   A  what is happening      "Kylo is still sleeping. Time to wake up!"
    ///   B  what the word means    "In Filipino, 'Bangon' means to get up."
    ///   C  what to say            "Let's help him up! Say BANGON!"
    ///
    /// Three separate lines, so each gets its own subtitle card rather than
    /// arriving as one paragraph. Nothing is matched until the last of them
    /// finishes - SceneObjectiveController holds the badge faint and the word
    /// unset for as long as the narrator is speaking.
    ///
    /// B is the full explanation the first time a word comes up and a one-line
    /// reminder every time after, so meeting Lakad for the fourth time does
    /// not stop the game to define it again.
    /// </summary>
    private void HandleObjectiveShown(SceneObjectiveController.SceneObjective objective)
    {
        currentObjective = objective;
        missCount = 0;
        notHeardCount = 0;
        ResetSilence();

        if (narrator == null) return;

        if (promptsThisScene == 0 && cueListeningOnFirstWord)
            narrator.SpeakLine(NarratorScript.CueListening);

        string scene = SceneManager.GetActiveScene().name;

        if (tellTheStory)
        {
            bool review = VocabularyMemory.HasBeenTaught(objective.word);
            string story = NarratorScript.StoryId(scene, objective.word);

            // A review word skips the scene-setting: the child knows the word,
            // and the intro or the last praise line has already said where
            // Kylo is. Kept where the instruction needs it (see the list).
            if (!review || !skipStoryOnReviewWords || NarratorScript.StoryNeededOnReview.Contains(story))
                narrator.SpeakLine(story);

            narrator.SpeakLine(review
                ? NarratorScript.RecallId(objective.word)
                : NarratorScript.TeachId(objective.word));

            // Noted now rather than when the word is first said correctly: the
            // explanation has been played either way, and a child who needed
            // six tries has heard it six times over.
            VocabularyMemory.MarkTaught(objective.word);

            // Falls back to the plain "Sabihin mo:" frame on its own when the
            // script has no instruction written for this word yet.
            narrator.SpeakAsk(NarratorScript.AskId(scene, objective.word),
                              objective.word, objective.instructionClip);
        }
        else
        {
            narrator.SpeakPrompt(objective.word, objective.instructionClip, promptsThisScene > 0);
        }

        promptsThisScene++;
    }

    // ---- An answer comes back --------------------------------------------

    /// <summary>
    /// A word was said correctly. Taken from the controller rather than from
    /// VoiceCommand.OnAnswerChecked, because the controller raises this
    /// BEFORE it moves on to the next word - so "Tama!" is always queued
    /// ahead of the next prompt, even in a scene with waitForActionToFinish
    /// turned off.
    /// </summary>
    private void HandleObjectiveCompleted(string word)
    {
        currentObjective = null;
        ResetSilence();
        if (narrator == null) return;

        // Short on purpose: this plays over Kylo starting to move.
        narrator.SpeakCorrect();

        // Then what the word actually did, in the story: "Great job! Kylo is
        // finally awake." Queued here rather than anywhere later because the
        // controller raises this BEFORE it moves on, so the praise is always
        // ahead of the next word's story line.
        // Optional so play with and without it can be compared. Skipping it
        // changes nothing else: the score is counted by RunScoreCounter, and
        // the word's action was already started by its onCorrect event.
        if (tellTheStory && sayPraiseLine)
            narrator.SpeakLine(NarratorScript.DoneId(SceneManager.GetActiveScene().name, word));
    }

    private void HandleAnswerChecked(string spokenText, bool wasCorrect)
    {
        ResetSilence();

        // The correct case is handled by HandleObjectiveCompleted above.
        if (wasCorrect) return;
        if (narrator == null || currentObjective == null) return;

        missCount++;
        notHeardCount = 0;

        // Checked before anything else, the wrong-stress case included: past
        // this many misses another try is more likely to discourage than to
        // teach. Rachel models the word one last time and the story goes on.
        if (missesBeforeMoveOn > 0 && missCount >= missesBeforeMoveOn)
        {
            string word = currentObjective.word;
            currentObjective = null;
            narrator.SpeakHint(word);
            narrator.SpeakLine(NarratorScript.MoveOn);
            controller.MoveOnWithoutAnswer();
            return;
        }

        // The right letters with the stress on the wrong syllable: the child
        // said the OTHER word (táyo, "we", for tayô, "stand up"). "Malapit
        // na! You are very close" is exactly true, and the most useful thing
        // after it is the word itself, at normal speed, so the child hears
        // where the stress goes. Every time, not only on later misses - this
        // is the one mistake a retry alone cannot fix.
        if (voiceCommand != null &&
            voiceCommand.LastJudgement.outcome == AnswerJudge.Outcome.WrongStress)
        {
            narrator.SpeakLine(NarratorScript.Retry2);
            controller.PlayCurrentInstruction();
            return;
        }

        if (missCount == missesBeforeHint)
        {
            // Say it again, slowly, without being asked.
            narrator.SpeakHint(currentObjective.word);
        }
        else if (missCount >= missesBeforeReplayHint)
        {
            narrator.SpeakLine(NarratorScript.Retry2);
            narrator.SpeakLine(NarratorScript.HintReplay);
        }
        else
        {
            narrator.SpeakLine(missCount > missesBeforeHint
                ? NarratorScript.Retry2
                : NarratorScript.Retry1);
        }
    }

    /// <summary>
    /// Nothing was recognised at all - a different problem from saying the
    /// wrong word, and it needs a different thing from the child, so it gets
    /// its own line. This never counts as a miss.
    /// </summary>
    private void HandleNothingHeard()
    {
        ResetSilence();
        if (narrator == null || currentObjective == null) return;

        notHeardCount++;
        narrator.SpeakLine(notHeardCount >= 2
            ? NarratorScript.NotHeard2
            : NarratorScript.NotHeard1);
    }

    /// <summary>
    /// The right word, but its stress could not be judged ("tayo po", or too
    /// faint). Not a miss: Rachel just says the word again - "Pakinggan mo
    /// ulit: TAYÔ" - which shows the child to say it on its own.
    /// </summary>
    private void HandleStressUnclear(string word, string reason)
    {
        ResetSilence();
        if (narrator == null || currentObjective == null) return;
        controller.PlayCurrentInstruction();
    }

    private void HandleMicrophoneUnavailable()
    {
        if (narrator == null) return;
        narrator.SpeakLine(NarratorScript.MicBlocked);
    }

    // ---- Silence ----------------------------------------------------------

    void Update()
    {
        if (narrator == null || currentObjective == null) return;
        if (controller == null || controller.IsPaused) return;
        if (narrator.IsSpeaking) return;

        silenceTimer += Time.deltaTime;

        if (!nudged)
        {
            if (silenceTimer < idleNudgeSeconds) return;
            nudged = true;
            silenceTimer = 0f;

            // The crickets go AHEAD of the line, not over it. Rachel's nudge
            // is encouragement and the chirp is the joke it answers, in that
            // order - and SpeakLine suspends the microphone for as long as she
            // talks, so a chirp started afterwards would be the one sound in
            // the game guaranteed to be heard by a live recognizer.
            //
            // `nudged` is the once-per-silence latch and it already exists:
            // only ResetSilence clears it, and every speech event calls that.
            // So one chirp per silent stretch, and the 20 s reprompt below
            // never chirps at all.
            if (chirpOnSilence)
            {
                SoundEffects.Play(SilenceSfxId, silenceChirpVolume);
                chirpingUntil = Time.time + SilenceChirpSeconds;
            }

            OnSilenceNoticed?.Invoke();
            narrator.SpeakLine(NarratorScript.IdleNudge);
            return;
        }

        if (silenceTimer < idleRepromptSeconds) return;
        silenceTimer = 0f;
        narrator.SpeakReplay(currentObjective.word, currentObjective.instructionClip);
    }

    private void ResetSilence()
    {
        silenceTimer = 0f;
        nudged = false;
    }

    // ---- Scene lines ------------------------------------------------------

    private void HandleSceneComplete()
    {
        currentObjective = null;
        if (speakSceneLines) SpeakSceneLine(false);
    }

    private void SpeakSceneLine(bool intro)
    {
        if (narrator == null) return;

        string id = NarratorScript.SceneLineId(SceneManager.GetActiveScene().name, intro);
        // Silent rather than captioned when the line is neither recorded nor
        // in the bank: the scene intros are long English story lines, and a
        // caption bar holding the screen for one is worse than nothing.
        if (!narrator.CanSay(id)) return;

        narrator.SpeakLine(id);
    }
}

/// <summary>
/// Puts a VoicePromptDirector in every scene that has voice objectives,
/// without any scene storing a reference to it.
///
/// This is why no scene builder had to change: the scenes are generated, and
/// anything added to them by hand is wiped the next time someone runs
/// Tools > SALINLAHI > Build Bahay Scene 2. Nothing that is created at
/// runtime can be wiped.
/// </summary>
public static class VoicePromptBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Attach();
    }

    private static void Attach()
    {
        // Runs after every Awake and before every Start, so the director is
        // subscribed in time for SceneObjectiveController.Start() raising the
        // scene's first objective.
        if (Object.FindAnyObjectByType<SceneObjectiveController>() == null) return;
        if (Object.FindAnyObjectByType<VoicePromptDirector>() != null) return;

        GameObject go = new GameObject("VoicePromptDirector");
        go.AddComponent<VoicePromptDirector>();
    }
}

/// <summary>
/// Whether Rachel says the praise line after a correct answer, saved on the
/// device so the choice survives scene changes and restarts. On by default.
///
/// It lives here rather than only on VoicePromptDirector because the director
/// is created fresh in every scene by VoicePromptBootstrap, so a value set on
/// one director in the Inspector is gone by the next scene. Stored the same
/// way as VolumeSettings.
///
/// Exists to compare play with and without the extra praise during testing.
/// In the Editor: Tools > SALINLAHI > Say Praise Line.
/// </summary>
public static class PraiseLineSetting
{
    private const string Key = "SALINLAHI_SayPraiseLine";

    public static bool Enabled
    {
        get { return PlayerPrefs.GetInt(Key, 1) != 0; }
        set
        {
            PlayerPrefs.SetInt(Key, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
