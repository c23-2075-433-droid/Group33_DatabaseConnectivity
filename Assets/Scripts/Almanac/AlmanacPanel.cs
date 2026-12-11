using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Almanac: the open book that comes up when the stack of books on the
/// main menu is pressed.
///
/// Left page: the collection - how many words this child has found, the four
/// tabs (Lahat, Bahay, Paaralan, Parke) with a count each, and a page of word
/// tiles with arrows to turn it. Right page: whatever tile was last pressed -
/// the word, its picture (its Adventure pose frames playing, where it has
/// them), what it means in English and in Filipino, an example sentence,
/// where in the story it is met, and a speaker that plays Teacher Rachel's
/// recording of it. A tile not yet discovered shows only a padlock and a
/// nudge to keep playing.
///
/// This is presentation only. What there is to collect, and what this child
/// has collected, comes from AlmanacCatalog, which reads the existing
/// vocabulary index and the profile's own wordsLearned list. Nothing here
/// awards points, touches the leaderboard, or changes Adventure progress;
/// the one thing it records is which discovered words have been opened here
/// (AlmanacCatalog.MarkSeen).
///
/// Lives on its own Screen Space - Overlay canvas, sorted above the menu's.
/// That keeps every press inside the book (the full-screen scrim stops one
/// reaching the menu underneath), and keeps MenuBlurBackdrop - which swaps
/// every sprite under the MENU canvas for its soft twin - from softening the
/// book's own art. Built by AlmanacUIBuilder.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AlmanacPanel : MonoBehaviour
{
    [Header("Opening")]
    [Tooltip("The stack of books on the menu.")]
    public Button openButton;
    [Tooltip("Everything the Almanac draws. Starts inactive.")]
    public GameObject root;
    [Tooltip("Full-screen, under the book: darkens the classroom slightly and stops presses reaching the menu.")]
    public Image dimmer;
    [Range(0f, 1f)] public float dimAlpha = 0.3f;
    public RectTransform book;
    public CanvasGroup bookGroup;
    public Button closeButton;
    [Tooltip("Optional. Throws the menu out of focus while the book is open.")]
    public MenuBlurBackdrop menuBlur;

    [Header("Progress")]
    public Text totalLabel;
    [Tooltip("A Filled image; its fillAmount is the share of words found.")]
    public Image progressFill;
    public Color totalColor = new Color(0.29f, 0.16f, 0.07f);
    public Color completeColor = new Color(0.80f, 0.45f, 0.05f);

    [System.Serializable]
    public class Tab
    {
        public AlmanacCategory category;
        public Button button;
        public Image plate;
        public Text count;
        [Tooltip("Gold ring drawn round the chosen tab.")]
        public Outline ring;
    }

    [Header("Categories")]
    public Tab[] tabs;
    public Color tabIdle = new Color(0.86f, 0.80f, 0.72f);
    public float tabSelectedScale = 1.1f;

    [Header("Words")]
    public AlmanacCard cardPrefab;
    [Tooltip("Where the tiles go. Its GridLayoutGroup does the placing.")]
    public RectTransform grid;
    public CanvasGroup gridGroup;
    public int cardsPerPage = 8;
    public Button previousPage;
    public Button nextPage;
    public Text pageLabel;

    [Header("Right page - a discovered word")]
    public GameObject detailsRoot;
    public Text wordLabel;
    public Text stressNote;
    public MiniGamePictureView picture;
    [Tooltip("Shown instead of the picture when a word has none yet: the badge of the place it is taught.")]
    public Image placeBadge;
    public Text englishLabel;
    public Text meaningLabel;
    public Text exampleLabel;
    public Text placesLabel;
    public Button speakerButton;
    public RectTransform speakerIcon;
    public Text noAudioLabel;

    [Header("Right page - nothing chosen")]
    public GameObject hintRoot;
    public Text hintLabel;

    [Header("Right page - not yet discovered")]
    public GameObject lockedRoot;
    public Text lockedPlaceLabel;

    [Header("Art")]
    public Sprite bahayBadge;
    public Sprite paaralanBadge;
    public Sprite parkeBadge;

    // ---- the words ----
    public const string HintText =
        "Pumili ng isang salita sa kaliwang pahina upang makita ang kahulugan nito.";
    public const string NothingYetText =
        "Wala ka pang natutuklasang salita. Maglaro sa Adventure upang mapuno ang iyong Almanac!";
    public const string CompleteText =
        "Natuklasan mo na ang lahat ng salita! Ang galing mo!";
    public const string LockedText =
        "Ipagpatuloy ang iyong pakikipagsapalaran upang matuklasan ang salitang ito!";

    private AudioSource voice;
    private PlayerProfile profile;
    private AlmanacCategory category = AlmanacCategory.Lahat;
    private List<AlmanacEntry> listed = new List<AlmanacEntry>();
    private readonly List<AlmanacCard> cards = new List<AlmanacCard>();
    private int page;
    private AlmanacEntry selected;
    private Coroutine opening;
    private Coroutine turning;
    private Coroutine filling;

    public bool IsOpen => root != null && root.activeSelf;

    void Awake()
    {
        voice = GetComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.loop = false;
        voice.spatialBlend = 0f;
    }

    void Start()
    {
        if (openButton != null) openButton.onClick.AddListener(Open);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (previousPage != null) previousPage.onClick.AddListener(() => TurnPage(-1));
        if (nextPage != null) nextPage.onClick.AddListener(() => TurnPage(1));
        if (speakerButton != null) speakerButton.onClick.AddListener(PlayWord);
        if (tabs != null)
        {
            foreach (Tab tab in tabs)
            {
                Tab t = tab;
                if (t.button != null) t.button.onClick.AddListener(() => SelectCategory(t.category));
            }
        }
        if (root != null) root.SetActive(false);
    }

    void Update()
    {
        if (!IsOpen) return;

        // Android's back button, and Escape in the editor.
        if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }

        // The speaker throbs while Rachel is saying the word, and rests after.
        if (speakerIcon != null)
        {
            float s = voice != null && voice.isPlaying ? 1f + 0.1f * Mathf.Sin(Time.unscaledTime * 14f) : 1f;
            speakerIcon.localScale = new Vector3(s, s, 1f);
        }
    }

    // ---------- open / close ----------

    public void Open()
    {
        if (root == null) return;
        StopVoice();

        // Read on every open: a different child may have been chosen on the
        // profile board since the last time.
        profile = PlayerProfileStore.Active;
        category = AlmanacCategory.Lahat;
        page = 0;
        selected = null;

        if (menuBlur != null) menuBlur.SetBlurred(true);
        root.SetActive(true);

        EnsureCards();
        RefreshProgress(true);
        RefreshTabs();
        ShowPage();
        ShowNothing();

        if (opening != null) StopCoroutine(opening);
        opening = StartCoroutine(OpenAnimation(true));
    }

    public void Close()
    {
        if (!IsOpen) return;
        StopVoice();
        if (picture != null) picture.Stop();
        if (opening != null) StopCoroutine(opening);
        opening = StartCoroutine(OpenAnimation(false));
    }

    private IEnumerator OpenAnimation(bool opening)
    {
        // A book swinging open: it widens from its spine as it fades in, with
        // a little overshoot; closing is the same thing backwards, quicker.
        float duration = opening ? 0.32f : 0.18f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / duration);
            float e = opening ? EaseOutBack(k) : 1f - k * k;
            SetOpenness(e, opening ? k : 1f - k);
            yield return null;
        }
        SetOpenness(opening ? 1f : 0f, opening ? 1f : 0f);

        if (!opening)
        {
            root.SetActive(false);
            if (menuBlur != null) menuBlur.SetBlurred(false);
        }
        this.opening = null;
    }

    private void SetOpenness(float shape, float fade)
    {
        if (book != null) book.localScale = new Vector3(Mathf.Lerp(0.55f, 1f, shape), Mathf.Lerp(0.85f, 1f, shape), 1f);
        if (bookGroup != null) bookGroup.alpha = fade;
        if (dimmer != null)
        {
            Color c = dimmer.color;
            c.a = dimAlpha * fade;
            dimmer.color = c;
        }
    }

    private static float EaseOutBack(float k)
    {
        const float c1 = 1.4f, c3 = c1 + 1f;
        float x = k - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    // ---------- the left page ----------

    private void RefreshProgress(bool animate)
    {
        AlmanacCatalog.Progress all = AlmanacCatalog.ProgressFor(profile, AlmanacCategory.Lahat);
        if (totalLabel != null)
        {
            totalLabel.text = "Kabuuang Natuklasan: " + all.found + "/" + all.total + "  (" + all.Percent + "%)";
            totalLabel.color = all.Complete ? completeColor : totalColor;
        }
        if (progressFill != null)
        {
            if (filling != null) StopCoroutine(filling);
            if (animate && isActiveAndEnabled) filling = StartCoroutine(Fill(all.Fraction));
            else progressFill.fillAmount = all.Fraction;
        }
    }

    private IEnumerator Fill(float target)
    {
        progressFill.fillAmount = 0f;
        yield return new WaitForSecondsRealtime(0.2f);
        const float duration = 0.7f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            progressFill.fillAmount = target * (1f - (1f - k) * (1f - k));
            yield return null;
        }
        progressFill.fillAmount = target;
        filling = null;
    }

    private void RefreshTabs()
    {
        if (tabs == null) return;
        foreach (Tab tab in tabs)
        {
            AlmanacCatalog.Progress p = AlmanacCatalog.ProgressFor(profile, tab.category);
            if (tab.count != null) tab.count.text = p.found + "/" + p.total;
            bool on = tab.category == category;
            if (tab.plate != null) tab.plate.color = on ? Color.white : tabIdle;
            if (tab.ring != null) tab.ring.enabled = on;
            if (tab.button != null)
                tab.button.transform.localScale = Vector3.one * (on ? tabSelectedScale : 1f);
        }
    }

    public void SelectCategory(AlmanacCategory next)
    {
        if (next == category && listed.Count > 0) return;
        category = next;
        page = 0;
        RefreshTabs();
        Turn(0);
    }

    private int PageCount => Mathf.Max(1, (listed.Count + cardsPerPage - 1) / Mathf.Max(1, cardsPerPage));

    private void TurnPage(int direction)
    {
        int next = Mathf.Clamp(page + direction, 0, PageCount - 1);
        if (next == page) return;
        page = next;
        Turn(direction);
    }

    private void Turn(int direction)
    {
        if (turning != null) StopCoroutine(turning);
        turning = StartCoroutine(TurnAnimation(direction));
    }

    private IEnumerator TurnAnimation(int direction)
    {
        // The old page slides off towards the spine (or away from it) and the
        // new one slides in from the other side - a page turn, cheaply.
        RectTransform rt = gridGroup != null ? gridGroup.transform as RectTransform : null;
        Vector2 home = rt != null ? rt.anchoredPosition : Vector2.zero;
        float shift = direction == 0 ? 0f : 40f * direction;

        if (rt != null && gridGroup != null)
        {
            for (float t = 0f; t < 0.1f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.1f;
                gridGroup.alpha = 1f - k;
                rt.anchoredPosition = home + new Vector2(-shift * k, 0f);
                yield return null;
            }
        }

        ShowPage();

        if (rt != null && gridGroup != null)
        {
            for (float t = 0f; t < 0.16f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.16f;
                gridGroup.alpha = k;
                rt.anchoredPosition = home + new Vector2(shift * (1f - k), 0f);
                yield return null;
            }
            gridGroup.alpha = 1f;
            rt.anchoredPosition = home;
        }
        turning = null;
    }

    private void EnsureCards()
    {
        if (cards.Count > 0 || cardPrefab == null || grid == null) return;
        for (int i = 0; i < cardsPerPage; i++)
        {
            AlmanacCard card = Instantiate(cardPrefab, grid);
            card.name = "Card" + (i + 1);
            cards.Add(card);
        }
    }

    private void ShowPage()
    {
        listed = AlmanacCatalog.In(category);
        page = Mathf.Clamp(page, 0, PageCount - 1);

        for (int i = 0; i < cards.Count; i++)
        {
            int index = page * cardsPerPage + i;
            AlmanacEntry entry = index < listed.Count ? listed[index] : null;
            if (entry == null) { cards[i].Bind(null, false, false, false, null, null); continue; }
            cards[i].Bind(entry,
                          AlmanacCatalog.IsUnlocked(profile, entry.key),
                          AlmanacCatalog.IsNew(profile, entry.key),
                          entry == selected,
                          BadgeFor(entry),
                          OnCardPressed);
        }

        if (pageLabel != null) pageLabel.text = "Pahina " + (page + 1) + " / " + PageCount;
        if (previousPage != null) previousPage.interactable = page > 0;
        if (nextPage != null) nextPage.interactable = page < PageCount - 1;
    }

    private void OnCardPressed(AlmanacCard card)
    {
        if (card == null || card.Entry == null) return;
        selected = card.Entry;
        foreach (AlmanacCard c in cards) c.SetSelected(c.Entry == selected && c.gameObject.activeSelf);

        if (AlmanacCatalog.IsUnlocked(profile, selected.key))
        {
            bool wasNew = AlmanacCatalog.IsNew(profile, selected.key);
            AlmanacCatalog.MarkSeen(profile, selected.key);
            card.ClearNew();
            ShowWord(selected, wasNew);
        }
        else
        {
            ShowLocked(selected);
        }
    }

    // ---------- the right page ----------

    private void ShowOnly(GameObject which)
    {
        if (detailsRoot != null) detailsRoot.SetActive(detailsRoot == which);
        if (hintRoot != null) hintRoot.SetActive(hintRoot == which);
        if (lockedRoot != null) lockedRoot.SetActive(lockedRoot == which);
    }

    private void ShowNothing()
    {
        StopVoice();
        if (picture != null) picture.Stop();
        ShowOnly(hintRoot);
        if (hintLabel == null) return;

        AlmanacCatalog.Progress all = AlmanacCatalog.ProgressFor(profile, AlmanacCategory.Lahat);
        hintLabel.text = all.Complete ? CompleteText + "\n\n" + HintText
                       : all.found == 0 ? NothingYetText
                       : HintText;
    }

    private void ShowLocked(AlmanacEntry entry)
    {
        StopVoice();
        if (picture != null) picture.Stop();
        ShowOnly(lockedRoot);
        // Where to look is encouragement, not a spoiler: it says which part
        // of the story to play, never the word or what it means.
        if (lockedPlaceLabel != null) lockedPlaceLabel.text = "Hanapin ito sa: " + Places(entry);
        Pop(lockedRoot != null ? lockedRoot.transform : null);
    }

    private void ShowWord(AlmanacEntry entry, bool justDiscovered)
    {
        StopVoice();
        ShowOnly(detailsRoot);

        if (wordLabel != null) wordLabel.text = entry.Display.ToUpperInvariant();
        if (stressNote != null)
        {
            // Only for the six words whose meaning moves with the stress -
            // the same six Adventure judges strictly. See WordStress.
            stressNote.gameObject.SetActive(entry.IsMinimalPair);
            stressNote.text = "Pansinin ang diin: ibang salita ito kapag iba ang diin.";
        }

        bool hasPicture = entry.Picture != null;
        if (picture != null)
        {
            picture.gameObject.SetActive(hasPicture);
            if (hasPicture) picture.Show(entry.word);
            else picture.Stop();
        }
        if (placeBadge != null)
        {
            placeBadge.gameObject.SetActive(!hasPicture);
            placeBadge.sprite = BadgeFor(entry);
        }

        string english = entry.English;
        if (englishLabel != null)
        {
            englishLabel.gameObject.SetActive(!string.IsNullOrEmpty(english));
            englishLabel.text = "English: " + english;
        }
        if (meaningLabel != null) meaningLabel.text = Or(entry.Kahulugan);
        if (exampleLabel != null) exampleLabel.text = Or(entry.Halimbawa);
        if (placesLabel != null) placesLabel.text = "Makikita sa: " + Places(entry);

        bool hasClip = entry.Clip != null;
        if (speakerButton != null) speakerButton.interactable = hasClip;
        if (noAudioLabel != null) noAudioLabel.gameObject.SetActive(!hasClip);
        if (!hasClip)
            Debug.LogWarning("[SALINLAHI] Almanac: no recording for '" + entry.key + "' (word_" +
                             entry.key.ToLowerInvariant() + ".wav in the narrator voice bank).");

        Pop(wordLabel != null ? wordLabel.transform : null, justDiscovered ? 1.35f : 1.12f);
    }

    private static string Or(string s) => string.IsNullOrEmpty(s) ? "-" : s;

    private static string Places(AlmanacEntry entry)
    {
        List<string> names = new List<string>();
        if (entry.word.InChapter(1)) names.Add("Bahay");
        if (entry.word.InChapter(2)) names.Add("Paaralan");
        if (entry.word.InChapter(3)) names.Add("Parke");
        return names.Count > 0 ? string.Join(", ", names.ToArray()) : "-";
    }

    private Sprite BadgeFor(AlmanacEntry entry)
    {
        if (entry == null) return null;
        if (entry.word.InChapter(1)) return bahayBadge;
        if (entry.word.InChapter(2)) return paaralanBadge;
        if (entry.word.InChapter(3)) return parkeBadge;
        return null;
    }

    // ---------- audio ----------

    /// <summary>Plays the chosen word's recording from the start. Pressing
    /// again restarts it rather than layering a second copy on top.</summary>
    public void PlayWord()
    {
        if (selected == null || voice == null) return;
        AudioClip clip = selected.Clip;
        if (clip == null) return;
        voice.Stop();
        voice.clip = clip;
        // Rachel's own volume slider; the master volume and mute are already
        // on the AudioListener (VolumeSettings.Apply).
        voice.volume = VolumeSettings.Narration;
        voice.Play();
    }

    private void StopVoice()
    {
        if (voice != null && voice.isPlaying) voice.Stop();
        if (speakerIcon != null) speakerIcon.localScale = Vector3.one;
    }

    void OnDisable() => StopVoice();

    // ---------- little animations ----------

    private void Pop(Transform t, float from = 1.12f)
    {
        if (t == null || !isActiveAndEnabled) return;
        StartCoroutine(PopRoutine(t, from));
    }

    private static IEnumerator PopRoutine(Transform t, float from)
    {
        const float duration = 0.22f;
        for (float e = 0f; e < duration; e += Time.unscaledDeltaTime)
        {
            float s = Mathf.Lerp(from, 1f, e / duration);
            t.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
