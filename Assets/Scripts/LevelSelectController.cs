using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drives the two screens behind ADVENTURE: first a board per place, then the
/// levels inside the place that was picked.
///
/// This used to be one screen with arrows either side of the board, flipped
/// through place by place. A child who wanted the park had to know it was
/// three presses to the right. Showing the places first makes that one press
/// and gives each one a picture to recognise it by, which matters more than
/// compactness for a reader who is six.
///
/// A place is open once the player has reached its first step. A locked one
/// keeps its board but wears the stone face and the padlock, and cannot be
/// pressed - same answer the tiles give, in the same language.
///
/// A tile can be entered once the player has reached its step AND the scene
/// behind it has been built. Under each are the stars it was last finished
/// with, read back from LevelProgress - the one thing on this screen that
/// rewards going back to a scene that is already open.
///
/// Built by BuildLevelSelectScene.cs, which lays both screens out and fills in
/// the references below.
/// </summary>
public class LevelSelectController : MonoBehaviour
{
    [System.Serializable]
    public class StepNode
    {
        public Button button;

        [Tooltip("The tile itself - the numbered wood, or the padlock.")]
        public Image icon;

        [Tooltip("The tile printed with this scene's number within its place.")]
        public Sprite unlockedSprite;

        [Tooltip("The padlock tile, shown when the scene cannot be entered.")]
        public Sprite lockedSprite;

        [Tooltip("The three stars under the tile, left to right.")]
        public Image[] stars;

        [Tooltip("Index into JourneyMap.Steps.")]
        public int stepIndex;

        [Tooltip("Scene to load. Empty for a place with nothing built yet.")]
        public string sceneName;
    }

    /// <summary>
    /// One place: its board on the picker, and the page of tiles it opens.
    /// </summary>
    [System.Serializable]
    public class Place
    {
        [Tooltip("Holds this place's tiles on the levels screen. Only the open one is active.")]
        public GameObject tilesRoot;

        [Tooltip("The board on the picker. Switched off when the place is locked.")]
        public Button boardButton;

        [Tooltip("The board's own art - wood when open, stone with a padlock when not.")]
        public Image boardImage;
        public Sprite openBoard;
        [Tooltip("Leave empty for a place that is never locked, such as the first one.")]
        public Sprite lockedBoard;

        [Tooltip("The picture inside the board - the house, the school, the park.")]
        public Image illustration;
        public Sprite openIllustration;
        public Sprite lockedIllustration;

        [Tooltip("The banner over the levels screen: HOME LEVELS, SCHOOL LEVELS...")]
        public Sprite gridTitle;

        [Tooltip("The place's name. Used in the console line only.")]
        public string label;

        [Tooltip("First step of this place in JourneyMap, marker included. " +
                 "The place is open once the player has reached it.")]
        public int firstStep;
    }

    [Tooltip("Scene loaded by the notebook button, and by Back from the picker.")]
    public string mainMenuSceneName = "MainMenu";

    [Tooltip("Up one screen: levels to places, places to the main menu.")]
    public Button backButton;
    [Tooltip("Straight out to the main menu, from either screen.")]
    public Button menuButton;

    [Header("Screens")]
    [Tooltip("The place picker - YOUR ADVENTURE AWAITS.")]
    public GameObject pickerRoot;
    [Tooltip("The levels of whichever place was picked.")]
    public GameObject gridRoot;
    [Tooltip("The banner over the levels screen. Its sprite is the place's own.")]
    public Image gridTitleImage;

    public StepNode[] nodes;
    public Place[] places;

    [Header("Stars")]
    public Sprite starOnSprite;
    public Sprite starOffSprite;

    [Header("Entrance")]
    [Tooltip("Seconds between one tile popping in and the next.")]
    public float popStagger = 0.08f;
    [Tooltip("Seconds each tile takes to grow to full size.")]
    public float popDuration = 0.32f;
    [Tooltip("Seconds a title banner takes to drop in from above the screen.")]
    public float bannerDropDuration = 0.5f;
    [Tooltip("The share of the banner's drop that passes before the tiles start " +
             "popping, so they arrive as it settles rather than all at once.")]
    [Range(0f, 1f)] public float popsAfterBanner = 0.6f;

    [Tooltip("Seconds each tile or board takes to shrink away when its screen is left.")]
    public float exitDuration = 0.2f;
    [Tooltip("Seconds between one shrinking away and the next, last one first.")]
    public float exitStagger = 0.04f;

    [Tooltip("YOUR ADVENTURE AWAITS. Found by name under the picker when empty.")]
    public RectTransform pickerTitle;

    void Start()
    {
        AddEntrancePops();

        if (backButton != null) backButton.onClick.AddListener(OnBackPressed);
        if (menuButton != null) menuButton.onClick.AddListener(GoToMainMenu);

        foreach (StepNode node in nodes)
        {
            if (node == null) continue;

            bool reached = LevelProgress.IsStepUnlocked(node.stepIndex);
            bool playable = reached && !string.IsNullOrEmpty(node.sceneName);

            if (node.icon != null)
            {
                Sprite face = playable ? node.unlockedSprite : node.lockedSprite;
                if (face != null) node.icon.sprite = face;
            }

            ShowStars(node);

            if (node.button != null)
            {
                node.button.interactable = playable;
                if (playable)
                {
                    string scene = node.sceneName;
                    node.button.onClick.AddListener(() => Go(scene));
                }
            }
        }

        for (int i = 0; i < (places != null ? places.Length : 0); i++)
        {
            Place place = places[i];
            if (place == null) continue;

            bool open = LevelProgress.IsStepUnlocked(place.firstStep);
            ShowPlace(place, open);

            if (place.boardButton != null)
            {
                place.boardButton.interactable = open;
                if (open)
                {
                    int index = i;
                    place.boardButton.onClick.AddListener(() => LeaveThen(() => OpenPlace(index)));
                }
            }
        }

        // After the loops above, which decide what is locked.
        AddButtonMotions();
        ShowPicker();
    }

    /// <summary>
    /// Makes the tiles pop in one after another each time a place's page is
    /// shown, and the place boards each time the picker is. UIPopIn replays on
    /// every OnEnable, so switching gridRoot or pickerRoot back on is enough
    /// to play it again - nothing here has to remember to trigger it.
    ///
    /// Added at runtime rather than by BuildLevelSelectScene so the saved
    /// scene stays as it is. Only localScale moves: positions, sizes and
    /// sprites are untouched, the buttons stay pressable throughout, and
    /// UIPopIn puts the scale back to 1 when it ends or is switched off.
    /// </summary>
    private void AddEntrancePops()
    {
        // A tile's stars are its siblings, not its children, so each is given
        // the tile's turn plus a beat - they land just after the tile does.
        var turnInPage = new System.Collections.Generic.Dictionary<Transform, int>();
        foreach (StepNode node in nodes ?? new StepNode[0])
        {
            if (node == null || node.button == null) continue;

            Transform page = node.button.transform.parent;
            turnInPage.TryGetValue(page, out int turn);
            turnInPage[page] = turn + 1;

            float delay = TilesLead + turn * popStagger;
            AddPop(node.button.gameObject, delay, 0f);

            if (node.stars == null) continue;
            for (int i = 0; i < node.stars.Length; i++)
            {
                if (node.stars[i] == null) continue;
                AddPop(node.stars[i].gameObject, delay + 0.12f + i * 0.04f, 0f);

                // Twinkles once its pop has settled - if earned, which
                // ShowStars decides below.
                GameObject star = node.stars[i].gameObject;
                if (star.GetComponent<StarTwinkle>() == null) star.AddComponent<StarTwinkle>();
            }
        }

        // The levels page's banner drops each time the page opens, and the
        // tiles above wait TilesLead for it.
        if (gridTitleImage != null) AddDrop(gridTitleImage.gameObject, 0f);

        // The first time, the scene is still fading in from black, so the
        // picker waits until it is half up rather than play unseen behind it.
        SceneFader fader = Object.FindAnyObjectByType<SceneFader>();
        SetPickerEntrance(fader != null ? fader.fadeInDuration * 0.5f : 0f);
    }

    /// <summary>How long the tiles or boards wait for their banner.</summary>
    private float TilesLead => bannerDropDuration * popsAfterBanner;

    /// <summary>
    /// Press squash on every tile and board, a wobble on the locked ones, and
    /// a slow pulse on the scene the player is up to - plus the board of the
    /// place it is in, so the picker points the same way.
    ///
    /// "Up to" is the step LevelProgress has opened furthest. Once the whole
    /// journey is done that is one past the last step, matches no tile, and
    /// nothing pulses - there is no next one to point at.
    /// </summary>
    private void AddButtonMotions()
    {
        int next = LevelProgress.HighestUnlockedStep;
        Transform nextPage = null;

        foreach (StepNode node in nodes ?? new StepNode[0])
        {
            if (node == null || node.button == null) continue;

            bool isNext = node.stepIndex == next && node.button.interactable;
            AddMotion(node.button.gameObject).pulse = isNext;
            if (isNext) nextPage = node.button.transform.parent;
        }

        if (places == null) return;
        foreach (Place place in places)
        {
            if (place == null || place.boardButton == null) continue;
            bool holdsNext = nextPage != null && place.tilesRoot != null &&
                             place.tilesRoot.transform == nextPage;
            AddMotion(place.boardButton.gameObject).pulse = holdsNext;
        }
    }

    private static LevelButtonMotion AddMotion(GameObject target)
    {
        LevelButtonMotion motion = target.GetComponent<LevelButtonMotion>();
        return motion != null ? motion : target.AddComponent<LevelButtonMotion>();
    }

    /// <summary>
    /// The picker's banner after <paramref name="lead"/> seconds, then the
    /// place boards one by one as it settles.
    /// </summary>
    private void SetPickerEntrance(float lead)
    {
        if (pickerTitle == null && pickerRoot != null)
            pickerTitle = pickerRoot.transform.Find("Title") as RectTransform;
        if (pickerTitle != null) AddDrop(pickerTitle.gameObject, lead);

        if (places == null) return;
        lead += pickerTitle != null ? TilesLead : 0f;
        for (int i = 0; i < places.Length; i++)
        {
            if (places[i] != null && places[i].boardButton != null)
                AddPop(places[i].boardButton.gameObject, lead + i * popStagger * 1.5f, 0f);
        }
    }

    private void AddDrop(GameObject target, float delay)
    {
        UIDropIn drop = target.GetComponent<UIDropIn>();
        if (drop == null) drop = target.AddComponent<UIDropIn>();
        drop.delay = delay;
        drop.duration = bannerDropDuration;

        // On screen already (the picker's, on the first frame): restart it so
        // the delay just set is the one it uses.
        if (target.activeInHierarchy) { drop.enabled = false; drop.enabled = true; }
    }

    private void AddPop(GameObject target, float delay, float startScale)
    {
        UIPopIn pop = target.GetComponent<UIPopIn>();
        if (pop == null) pop = target.AddComponent<UIPopIn>();
        pop.delay = delay;
        pop.staggerPerSibling = 0f;
        pop.duration = popDuration;
        pop.startScale = startScale;

        // Already on screen (the picker, on the first frame): play now rather
        // than wait for the next time it is switched on.
        if (target.activeInHierarchy) { pop.enabled = false; pop.enabled = true; }
    }

    /// <summary>
    /// Dresses one board as open or locked. The padlock is painted into the
    /// locked board, and the picture inside it has a grey twin of its own, so
    /// a locked place is drawn rather than tinted - a greyed-out button says
    /// "broken" to a child where a padlock says "not yet".
    /// </summary>
    private void ShowPlace(Place place, bool open)
    {
        if (place.boardImage != null)
        {
            Sprite face = open ? place.openBoard : place.lockedBoard;
            if (face != null) place.boardImage.sprite = face;
        }
        if (place.illustration != null)
        {
            Sprite picture = open ? place.openIllustration : place.lockedIllustration;
            if (picture != null) place.illustration.sprite = picture;
        }
    }

    /// <summary>Lights as many stars as this scene has been finished with.</summary>
    private void ShowStars(StepNode node)
    {
        if (node.stars == null) return;

        // The summary panel rates out of five and these tiles hold three, so
        // the rating is scaled rather than read straight.
        int earned = LevelProgress.StarsScaledTo(node.sceneName, node.stars.Length);
        for (int i = 0; i < node.stars.Length; i++)
        {
            Image star = node.stars[i];
            if (star == null) continue;
            Sprite face = i < earned ? starOnSprite : starOffSprite;
            if (face != null) star.sprite = face;

            StarTwinkle twinkle = star.GetComponent<StarTwinkle>();
            if (twinkle != null) twinkle.lit = i < earned;
        }
    }

    private void ShowPicker()
    {
        if (pickerRoot != null) pickerRoot.SetActive(true);
        if (gridRoot != null) gridRoot.SetActive(false);
    }

    /// <summary>
    /// Swaps to the levels of one place: its banner over the board, its tiles
    /// on it, everyone else's put away.
    /// </summary>
    private void OpenPlace(int index)
    {
        if (places == null || index < 0 || index >= places.Length) return;

        for (int i = 0; i < places.Length; i++)
        {
            Place place = places[i];
            if (place != null && place.tilesRoot != null) place.tilesRoot.SetActive(i == index);
        }

        if (gridTitleImage != null && places[index].gridTitle != null)
            gridTitleImage.sprite = places[index].gridTitle;

        if (pickerRoot != null) pickerRoot.SetActive(false);
        if (gridRoot != null) gridRoot.SetActive(true);

        // Coming back to the picker from here involves no fade.
        SetPickerEntrance(0f);
    }

    /// <summary>
    /// Back goes up one screen, not straight out: from the levels to the
    /// places, and only from the places to the main menu. A child who opened
    /// the wrong place should land back where they chose it.
    /// </summary>
    private void OnBackPressed()
    {
        if (gridRoot != null && gridRoot.activeSelf)
        {
            LeaveThen(ShowPicker);
            return;
        }
        GoToMainMenu();
    }

    private void GoToMainMenu() => Go(mainMenuSceneName);

    private void Go(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || leaving) return;

        // Out of the scene the fade is the wait: the tiles shrink away under
        // it rather than before it, so starting a level is no slower. And no
        // way back - this screen is not coming back.
        leaving = true;
        ShrinkAway();

        SceneFader fader = Object.FindAnyObjectByType<SceneFader>();
        if (fader != null) fader.FadeOutAndLoad(sceneName);
        else SceneManager.LoadScene(sceneName);
    }

    // ---------- leaving a screen ----------

    /// <summary>True while a screen is shrinking away; presses wait it out.</summary>
    private bool leaving;

    /// <summary>
    /// Shrinks the screen on show away, then does <paramref name="then"/> -
    /// which switches to the next screen, and that one pops in as usual.
    /// Presses in between are ignored: a second tap on Back would otherwise
    /// skip the picker and land on the main menu.
    /// </summary>
    private void LeaveThen(System.Action then)
    {
        if (leaving) return;
        leaving = true;
        StartCoroutine(AfterShrink(ShrinkAway(), then));
    }

    private IEnumerator AfterShrink(float seconds, System.Action then)
    {
        for (float e = 0f; e < seconds; e += Mathf.Min(Time.unscaledDeltaTime, 1f / 20f))
            yield return null;
        leaving = false;
        then();
    }

    /// <summary>
    /// Shrinks away whichever screen is showing, the reverse of its entrance:
    /// last tile first, each with its stars, or the boards right to left.
    /// Returns how long it takes. The banner stays up; the next screen drops
    /// its own over it.
    /// </summary>
    private float ShrinkAway()
    {
        var order = new List<List<GameObject>>();

        if (gridRoot != null && gridRoot.activeSelf)
        {
            foreach (StepNode node in nodes ?? new StepNode[0])
            {
                if (node == null || node.button == null || !node.button.gameObject.activeInHierarchy)
                    continue;
                var group = new List<GameObject> { node.button.gameObject };
                if (node.stars != null)
                    foreach (Image star in node.stars)
                        if (star != null) group.Add(star.gameObject);
                order.Add(group);
            }
        }
        else if (places != null)
        {
            foreach (Place place in places)
                if (place != null && place.boardButton != null && place.boardButton.gameObject.activeInHierarchy)
                    order.Add(new List<GameObject> { place.boardButton.gameObject });
        }

        float longest = 0f;
        for (int turn = 0; turn < order.Count; turn++)
        {
            float wait = (order.Count - 1 - turn) * exitStagger;
            foreach (GameObject item in order[turn])
            {
                UIPopIn pop = item.GetComponent<UIPopIn>();
                if (pop != null) longest = Mathf.Max(longest, pop.PlayOut(wait, exitDuration));
            }
        }
        return longest;
    }
}
