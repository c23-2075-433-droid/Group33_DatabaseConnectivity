using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sabihin Mo! - see a picture, press the microphone, say the Filipino word.
///
/// Recognition is Adventure Mode's own: the scene's VoiceCommand, with its
/// default settings, judged by AnswerJudge/PronunciationChecker against the
/// same WordVariants table. Nothing about how a word is accepted is new here,
/// and nothing here changes how Adventure listens.
///
/// The one difference is WHEN it listens. Adventure listens continuously; here
/// the child presses the microphone for each try. The VoiceCommand only judges
/// speech while currentTargetWord is set, so the word is set when the
/// microphone is pressed and cleared again as soon as an answer, a failure or
/// a timeout arrives. Clearing it also stops Rachel's "Tama!" being heard by
/// the microphone and scored as the child's next answer.
///
/// What counts:
///   right word, first try (no audio hint)  - correct, 10 points
///   wrong word                             - a wrong try; may try again
///   nothing heard / recogniser error /
///   stress unclear / microphone blocked    - NOT counted; just try again
/// After two wrong tries a hint is offered (from the start on Level 1); after
/// three a skip, so a child the recogniser keeps missing is never stuck.
/// </summary>
public class SabihinMoGame : MiniGameController
{
    [Header("Sabihin Mo!")]
    public VoiceCommand recognizer;
    public MiniGamePictureView picture;
    public Button micButton;
    [Tooltip("Pulses while listening. Optional.")]
    public Image micGlow;
    public Text statusText;
    public Button hintButton;
    public Text hintButtonLabel;
    public Text hintText;
    public Button skipButton;
    [Tooltip("Shows the word and meaning once it is answered or skipped.")]
    public Text answerText;

    [Tooltip("Seconds to listen after the microphone is pressed before giving up quietly.")]
    public float listenSeconds = 9f;
    public float nextQuestionDelay = 2.2f;
    public int wrongTriesBeforeHint = 2;
    public int wrongTriesBeforeSkip = 3;
    public int micFailuresBeforeSkip = 2;

    private List<string> questions;
    private int index = -1;
    private bool armed;
    private bool answered;
    private bool micBlocked;
    private int wrongTries;
    private int micFailures;      // the recogniser or the microphone failed
    private int silentTimeouts;   // nobody spoke
    private int hintStep;
    private float armedAt;

    protected override string BeginLevel()
    {
        MiniGameWordPicker words = MiniGameWordPicker.Pick(game, Spec, Vocab, PlayerProfileStore.Active.wordsLearned, Rng);
        if (!string.IsNullOrEmpty(words.shortfall)) Debug.LogWarning("[SALINLAHI] Sabihin Mo!: " + words.shortfall);
        if (words.targets.Count == 0) return "There are no words with pictures for this level yet.";
        questions = words.targets;

        if (recognizer == null) recognizer = FindAnyObjectByType<VoiceCommand>();
        if (recognizer == null) return "This scene has no VoiceCommand, so it cannot listen.";

        recognizer.currentTargetWord = "";
        recognizer.currentTargetWordVariants = null;
        recognizer.SuspendListening();
        recognizer.OnAnswerChecked += HandleAnswer;
        recognizer.OnNothingHeard += HandleNothingHeard;
        recognizer.OnStressUnclear += HandleStressUnclear;
        recognizer.OnMicrophoneUnavailable += HandleMicUnavailable;
        recognizer.OnSpeechBegan += HandleSpeechBegan;

        if (micButton != null) micButton.onClick.AddListener(OnMicPressed);
        if (hintButton != null) hintButton.onClick.AddListener(OnHintPressed);
        if (skipButton != null) skipButton.onClick.AddListener(OnSkipPressed);

        NextQuestion();
        return null;
    }

    private string Target => questions[index];

    private void NextQuestion()
    {
        index++;
        if (index >= questions.Count) { Finish(); return; }

        Disarm();
        answered = false;
        wrongTries = 0;
        micFailures = 0;
        silentTimeouts = 0;
        hintStep = 0;
        Tally.BeginQuestion();

        if (hud != null) hud.SetProgress("Word " + (index + 1) + " of " + questions.Count);
        if (picture != null) picture.Show(Vocab.Find(Target));
        if (answerText != null) answerText.text = "";
        if (hintText != null) hintText.text = "";
        SetStatus(IdlePrompt());
        RefreshButtons();
    }

    private string IdlePrompt()
    {
        string s = "What is this in Filipino? Press the microphone and say it!";
#if UNITY_EDITOR
        s += "\n<size=26>(Editor: press the microphone, then ENTER for the right word or X for a wrong one)</size>";
#endif
        return s;
    }

    // ---------------- the microphone ----------------

    private void OnMicPressed()
    {
        if (answered || Paused || Finished) return;
        if (armed) { Disarm(); SetStatus(IdlePrompt()); return; }   // a second press stops listening

        if (voice != null) voice.Stop();
        armed = true;
        armedAt = Time.time;
        recognizer.currentTargetWord = Target;
        recognizer.currentTargetWordVariants = null;   // as in Adventure: every objective's variants are empty, WordVariants supplies them
        recognizer.ResumeListening();
        if (micBlocked) recognizer.RequestPermissionAndListen();
        SetStatus("Listening... say the word now!");
        RefreshButtons();
    }

    private void Disarm()
    {
        armed = false;
        if (recognizer != null)
        {
            recognizer.currentTargetWord = "";
            recognizer.SuspendListening();
        }
        RefreshButtons();
    }

    protected override void Update()
    {
        base.Update();
        if (micGlow != null)
        {
            bool listening = armed && !Paused;
            micGlow.enabled = listening;
            if (listening) micGlow.color = new Color(1f, 1f, 1f, 0.35f + 0.35f * Mathf.Sin(Time.time * 6f));
        }
        if (armed && !Paused && Time.time - armedAt > listenSeconds)
        {
            Disarm();
            silentTimeouts++;
            RefreshButtons();
            SetStatus("I didn't hear anything. Press the microphone and try again.");
        }
    }

    private void HandleSpeechBegan()
    {
        micBlocked = false;   // it heard a voice, so the microphone works now
        if (!armed) return;
        armedAt = Time.time;   // the child is talking: the recogniser gets its full time from here
        SetStatus("Listening...");
    }

    // ---------------- what the recogniser said ----------------

    private void HandleAnswer(string spoken, bool correct)
    {
        if (!armed || answered) return;
        Disarm();

        if (correct)
        {
            answered = true;
            Tally.Correct();
            UpdateScore();
            SetStatus("Tama! That's right!");
            Reveal();
            if (voice != null) voice.PlayCorrect();
            StartCoroutine(NextAfter(nextQuestionDelay));
            return;
        }

        Tally.Wrong();
        wrongTries++;
        if (voice != null) voice.PlayWrong();
        SetStatus(wrongTries >= wrongTriesBeforeHint && !HintsAlwaysOn
            ? "Not quite. Try again - you can press HINT for help."
            : "Not quite. Press the microphone and try again!");
        RefreshButtons();
    }

    private void HandleNothingHeard()
    {
        if (!armed) return;
        Disarm();
        CountMicFailure();
        SetStatus("I couldn't hear you clearly. Press the microphone and say it a little louder.");
    }

    private void HandleStressUnclear(string word, string reason)
    {
        if (!armed) return;
        Disarm();
        SetStatus("Say just the one word, clearly. Press the microphone and try again.");
    }

    private void HandleMicUnavailable()
    {
        micBlocked = true;
        Disarm();
        if (!answered) CountMicFailure();
        SetStatus("The microphone isn't working. Please allow microphone access, then press the microphone again.");
    }

    /// <summary>Technical trouble is never a wrong answer - it only opens the skip button sooner.</summary>
    private void CountMicFailure()
    {
        micFailures++;
        RefreshButtons();
    }

    // ---------------- help ----------------

    private bool HintsAlwaysOn => Spec.hintsFromStart;

    private void OnHintPressed()
    {
        if (answered || Paused || Finished) return;
        hintStep++;
        string spelled = Spelling(Target).ToUpperInvariant();
        if (hintStep == 1)
        {
            // First letter and the length: a nudge that leaves the word to the child.
            string blanks = spelled.Substring(0, 1);
            for (int i = 1; i < spelled.Length; i++) blanks += spelled[i] == ' ' ? "  " : " _";
            if (hintText != null) hintText.text = blanks;
            SetStatus("Here is a hint. Press the microphone and try!");
        }
        else
        {
            // Hearing the word gives the answer away, so this one can no longer count as a first try.
            Tally.HintRevealedAnswer();
            Disarm();
            bool said = voice != null && voice.PlayWord(Target);
            if (hintText != null) hintText.text = spelled;
            SetStatus(said ? "Listen, then say it yourself!" : "Read it, then say it yourself!");
        }
        RefreshButtons();
    }

    private void OnSkipPressed()
    {
        if (answered || Paused || Finished) return;
        answered = true;
        Disarm();
        // A question lost only to a broken microphone is left out of the score.
        // Silence alone is not a breakdown, so it is skipped like any other.
        if (wrongTries == 0 && micFailures > 0) Tally.Exclude();
        else Tally.Skip();
        SetStatus("The word is:");
        Reveal();
        if (voice != null) voice.PlayWord(Target);
        StartCoroutine(NextAfter(nextQuestionDelay + 0.6f));
    }

    private void Reveal()
    {
        if (answerText != null) answerText.text = SpellingAndMeaning(Target);
        if (hintText != null) hintText.text = "";
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        bool live = !answered && !Finished;
        if (micButton != null) micButton.interactable = live;
        if (hintButton != null)
        {
            bool offered = HintsAlwaysOn || wrongTries >= wrongTriesBeforeHint;
            hintButton.gameObject.SetActive(live && offered && hintStep < 2);
            if (hintButtonLabel != null) hintButtonLabel.text = hintStep == 0 ? "Hint" : "Listen";
        }
        if (skipButton != null)
            skipButton.gameObject.SetActive(live && (wrongTries >= wrongTriesBeforeSkip || micFailures + silentTimeouts >= micFailuresBeforeSkip));
    }

    private void SetStatus(string s)
    {
        if (statusText != null) statusText.text = s;
    }

    private IEnumerator NextAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        NextQuestion();
    }

    protected override void OnPaused()
    {
        if (armed) { Disarm(); SetStatus(IdlePrompt()); }
    }

    protected override bool HasProgress => base.HasProgress || Tally.Excluded > 0;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (recognizer == null) return;
        recognizer.OnAnswerChecked -= HandleAnswer;
        recognizer.OnNothingHeard -= HandleNothingHeard;
        recognizer.OnStressUnclear -= HandleStressUnclear;
        recognizer.OnMicrophoneUnavailable -= HandleMicUnavailable;
        recognizer.OnSpeechBegan -= HandleSpeechBegan;
    }
}
