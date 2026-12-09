using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hanap-Pares - a memory game. Each pair is a Filipino word card and its
/// picture card. Turn two over: a match stays up, a miss turns back after a
/// moment. No timer.
///
/// Never more than two unmatched cards are face up: the board ignores taps
/// from the moment a second card turns until that pair is settled.
/// Accuracy is matches over counted attempts. A miss on two cards the child
/// could not have known about yet is free (PairsRecall), so a perfect memory
/// can earn 3 stars without a lucky first flip.
/// </summary>
public class HanapParesGame : MiniGameController
{
    [Header("Hanap-Pares")]
    public RectTransform board;
    public MemoryCardView cardPrefab;
    [Tooltip("Card width / height.")]
    public float cardAspect = 0.8f;
    public float spacing = 24f;
    [Tooltip("Largest a card may be, in canvas pixels (height).")]
    public float maxCardHeight = 380f;
    [Tooltip("Seconds two different cards stay up before turning back.")]
    public float mismatchDelay = 1.1f;
    [Tooltip("Say the word when its WORD card is turned over, if it has a recording.")]
    public bool sayWordOnReveal = true;
    [Tooltip("Shows the matched word and meaning. Optional.")]
    public Text matchText;

    private readonly List<MemoryCardView> cards = new List<MemoryCardView>();
    private MemoryCardView first;
    private bool busy;
    private int pairs;
    private int matched;
    private readonly PairsRecall recall = new PairsRecall();

    protected override string BeginLevel()
    {
        MiniGameWordPicker words = MiniGameWordPicker.Pick(game, Spec, Vocab, PlayerProfileStore.Active.wordsLearned, Rng);
        if (!string.IsNullOrEmpty(words.shortfall)) Debug.LogWarning("[SALINLAHI] Hanap-Pares: " + words.shortfall);
        if (words.targets.Count < 2) return "There are not enough words with pictures for this level yet.";
        if (board == null || cardPrefab == null) return "The card board is not set up in this scene.";

        pairs = words.targets.Count;
        BuildBoard(words.targets);
        UpdateProgress();
        if (matchText != null) matchText.text = "Find each word and its picture!";
        return null;
    }

    private void BuildBoard(List<string> chosen)
    {
        List<KeyValuePair<string, bool>> deck = new List<KeyValuePair<string, bool>>();
        foreach (string word in chosen)
        {
            deck.Add(new KeyValuePair<string, bool>(word, false));   // word card
            deck.Add(new KeyValuePair<string, bool>(word, true));    // picture card
        }
        MiniGameRules.Shuffle(deck, Rng);

        Rect area = board.rect;
        float w = area.width > 0 ? area.width : 1700f;
        float h = area.height > 0 ? area.height : 780f;
        int cols, rows;
        MiniGameRules.GridFor(deck.Count, w, h, cardAspect, spacing, out cols, out rows);
        float cellW = (w - spacing * (cols - 1)) / cols;
        float cellH = (h - spacing * (rows - 1)) / rows;
        float cardH = Mathf.Min(cellH, cellW / cardAspect, maxCardHeight);
        float cardW = cardH * cardAspect;

        GridLayoutGroup grid = board.GetComponent<GridLayoutGroup>();
        if (grid == null) grid = board.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(cardW, cardH);
        grid.spacing = new Vector2(spacing, spacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;
        grid.childAlignment = TextAnchor.MiddleCenter;

        foreach (KeyValuePair<string, bool> c in deck)
        {
            MemoryCardView card = Instantiate(cardPrefab, board);
            card.name = "Card";
            card.Setup(Vocab.Find(c.Key), c.Value, Spelling(c.Key).ToUpperInvariant(), Definition.color, OnPick);
            cards.Add(card);
        }
    }

    private void OnPick(MemoryCardView card)
    {
        if (busy || Paused || Finished || card.FaceUp || card.Matched) return;

        card.Turn(true);
        if (sayWordOnReveal && !card.IsPictureCard && voice != null) voice.PlayWord(card.Word);

        if (first == null)
        {
            first = card;
            return;
        }

        MemoryCardView second = card;
        busy = true;   // two cards up: nothing else turns until they are settled
        StartCoroutine(Settle(first, second));
        first = null;
    }

    private IEnumerator Settle(MemoryCardView a, MemoryCardView b)
    {
        bool match = string.Equals(a.Word, b.Word, System.StringComparison.OrdinalIgnoreCase)
                     && a.IsPictureCard != b.IsPictureCard;
        bool missCounts = recall.MissCounts(
            PairsRecall.Key(a.Word, a.IsPictureCard),
            PairsRecall.Key(a.Word, !a.IsPictureCard),
            PairsRecall.Key(b.Word, b.IsPictureCard));
        Tally.PairAttempt(match, missCounts);
        UpdateProgress();

        if (match)
        {
            yield return new WaitForSeconds(0.4f);
            a.SetMatched();
            b.SetMatched();
            matched++;
            UpdateScore();
            UpdateProgress();
            if (voice != null) voice.PlayCorrect();
            if (matchText != null) matchText.text = SpellingAndMeaning(a.Word);
            busy = false;
            if (matched >= pairs)
            {
                yield return new WaitForSeconds(1.2f);
                Finish();
            }
        }
        else
        {
            if (voice != null) voice.PlayWrong();
            yield return new WaitForSeconds(mismatchDelay);
            a.Turn(false);
            b.Turn(false);
            yield return new WaitForSeconds(0.4f);
            busy = false;
        }
    }

    private void UpdateProgress()
    {
        if (hud != null) hud.SetProgress("Pairs " + matched + " of " + pairs + "   Tries " + Tally.PairTurns);
    }
}
