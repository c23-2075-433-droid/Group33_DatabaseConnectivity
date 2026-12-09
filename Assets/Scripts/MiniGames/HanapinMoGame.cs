using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hanapin Mo! - hear a Filipino word, tap its picture.
///
/// The word is only ever HEARD until it is answered: the pictures carry no
/// labels and the clip plays through MiniGameAudio, which shows no caption.
/// After the right picture is found its spelling and meaning appear, so each
/// question ends with the word read as well as heard.
///
/// A wrong picture is marked and switched off and the word is said again; the
/// child keeps going until they find it. Only a first-try answer counts
/// towards accuracy and points (MiniGameTally).
/// </summary>
public class HanapinMoGame : MiniGameController
{
    [Header("Hanapin Mo!")]
    public RectTransform choicesContainer;
    public PictureChoiceButton choicePrefab;
    public Button replayButton;
    [Tooltip("'Listen, then find the picture!' - swapped for the answer once found.")]
    public Text promptText;
    [Tooltip("Largest a picture may be, in canvas pixels.")]
    public float maxChoiceSize = 430f;
    public float choiceSpacing = 40f;
    [Tooltip("Seconds the found word stays up before the next question.")]
    public float nextQuestionDelay = 2f;

    private const string PromptListen = "Listen, then tap the right picture!";

    private List<string> questions;
    private MiniGameWordPicker words;
    private int index = -1;
    private bool answered;
    private readonly List<PictureChoiceButton> choices = new List<PictureChoiceButton>();

    protected override string BeginLevel()
    {
        words = MiniGameWordPicker.Pick(game, Spec, Vocab, PlayerProfileStore.Active.wordsLearned, Rng);
        if (!string.IsNullOrEmpty(words.shortfall)) Debug.LogWarning("[SALINLAHI] Hanapin Mo!: " + words.shortfall);
        if (words.targets.Count == 0 || words.allUsable.Count < 2)
            return "There are not enough words with both a picture and a recording for this level yet.";

        questions = words.targets;
        if (replayButton != null) replayButton.onClick.AddListener(ReplayWord);
        NextQuestion();
        return null;
    }

    private string Target => questions[index];

    private void NextQuestion()
    {
        index++;
        if (index >= questions.Count) { Finish(); return; }

        answered = false;
        Tally.BeginQuestion();
        if (hud != null) hud.SetProgress("Word " + (index + 1) + " of " + questions.Count);
        if (promptText != null) promptText.text = PromptListen;

        int wrongCount = Mathf.Max(1, Spec.choiceCount) - 1;
        List<string> options = MiniGameRules.PickDistractors(Target, words.levelPool, words.allUsable,
                                                             wrongCount, Vocab.LookAlike, Rng);
        options.Add(Target);
        MiniGameRules.Shuffle(options, Rng);
        BuildChoices(options);

        StartCoroutine(SayAfter(0.4f));
    }

    private void BuildChoices(List<string> options)
    {
        foreach (PictureChoiceButton c in choices) if (c != null) Destroy(c.gameObject);
        choices.Clear();
        if (choicesContainer == null || choicePrefab == null) return;

        float width = choicesContainer.rect.width > 0 ? choicesContainer.rect.width : 1600f;
        float size = Mathf.Min(maxChoiceSize, (width - choiceSpacing * (options.Count - 1)) / options.Count);

        HorizontalLayoutGroup row = choicesContainer.GetComponent<HorizontalLayoutGroup>();
        if (row != null) row.spacing = choiceSpacing;

        foreach (string w in options)
        {
            PictureChoiceButton c = Instantiate(choicePrefab, choicesContainer);
            c.name = "Choice";   // never the word: the hierarchy is visible in a debug build
            LayoutElement le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            c.Setup(Vocab.Find(w), OnPick);
            choices.Add(c);
        }
    }

    private IEnumerator SayAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        ReplayWord();
    }

    private void ReplayWord()
    {
        if (Paused || Finished || index < 0 || index >= questions.Count) return;
        if (voice != null) voice.PlayWord(Target);
    }

    private void OnPick(PictureChoiceButton choice)
    {
        if (answered || Paused || Finished) return;

        if (string.Equals(choice.Word, Target, System.StringComparison.OrdinalIgnoreCase))
        {
            answered = true;
            Tally.Correct();
            UpdateScore();
            foreach (PictureChoiceButton c in choices) c.SetInteractable(false);
            choice.ShowCorrect(Spelling(Target).ToUpperInvariant());
            if (promptText != null) promptText.text = SpellingAndMeaning(Target);
            if (voice != null) voice.PlayCorrect();
            StartCoroutine(NextAfter(nextQuestionDelay));
        }
        else
        {
            Tally.Wrong();
            choice.ShowWrong();
            if (promptText != null) promptText.text = "Not that one. Listen again!";
            if (voice != null) voice.PlayWrong();
            StartCoroutine(SayAfter(0.8f));
        }
    }

    private IEnumerator NextAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        NextQuestion();
    }
}
