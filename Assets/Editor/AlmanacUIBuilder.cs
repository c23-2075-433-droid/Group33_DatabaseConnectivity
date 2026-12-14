// Assets/Editor/AlmanacUIBuilder.cs
//
// Builds the Almanac into the main menu: turns the stack of books in the
// bottom-left corner into a button, and puts the open book it opens on a
// canvas of its own above the menu. See AlmanacPanel for what the book does.
//
// Art. Everything but the book itself was already in the project:
//   ui_almanac_book        NEW - the open book, made in Canva for this
//                          ("SALINLAHI — Vocabulary Almanac UI"), white cut out
//                          by Tools/cut_almanac_book.py
//   menu_books             the "Lahat" tab icon - the same stack of books
//   badge_bahay / _paaralan / _parke   the other three tab icons, and the
//                          stand-in picture for a word with no picture yet
//   ui_summary_plaque      the parchment plate behind each tab
//   ui_slider_track, ui_slider_fill    the progress bar (the settings sliders' art)
//   btn_level_blank, btn_level_locked  a discovered tile / a locked tile
//   ui_step_star_on        the NEW star on a freshly discovered tile
//   btn_page_left/right    the page arrows
//   btn_settings_close     the round wooden X every board on this menu closes on
//   ui_summary_board       the frame the word's picture sits in
//   ui_lock                the padlock on a locked word's page
//   MiniGames/Icons/mg_icon_speaker   the speaker, from the Mini Games icon set
//
// Every position below is in the 1920x1080 reference canvas the menu uses,
// measured off the book art: its two pages, at the size drawn here, run from
// x -749 to -53 and 44 to 748, y 325 to -400. To adjust, move the
// RectTransforms in the Scene view; no code change needed.
//
// Run as part of Tools > SALINLAHI > Build Main Menu Scene, or on its own -
// leaving the rest of the menu as it is - with
// Tools > SALINLAHI > Add Almanac To Main Menu.

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AlmanacUIBuilder
{
    private const string SpriteFolder = "Assets/Sprites/";
    private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string PrefabFolder = "Assets/Prefabs/Almanac";
    private const string CardPrefabPath = PrefabFolder + "/AlmanacCard.prefab";
    public const string CanvasName = "Almanac_Canvas";

    public static readonly string[] Sprites =
    {
        "ui_almanac_book", "menu_books", "badge_bahay", "badge_paaralan", "badge_parke",
        "ui_summary_plaque", "ui_slider_track", "ui_slider_fill", "btn_level_blank",
        "btn_level_locked", "ui_step_star_on", "btn_page_left", "btn_page_right",
        "btn_settings_close", "ui_summary_board", "ui_lock", "MiniGames/Icons/mg_icon_speaker",
    };

    // The book, and its two pages at that size.
    private static readonly Vector2 BookPosition = new Vector2(0f, -15f);
    private static readonly Vector2 BookSize = new Vector2(1760f, 1019f);
    private const float LeftX = -402f;
    private const float RightX = 396f;
    private const float PageWidth = 600f;

    // Ink on parchment.
    private static readonly Color Ink = new Color(0.29f, 0.16f, 0.07f);
    private static readonly Color Accent = new Color(0.66f, 0.30f, 0.07f);
    private static readonly Color Gold = new Color(1f, 0.78f, 0.2f);

    [MenuItem("Tools/SALINLAHI/Add Almanac To Main Menu")]
    public static void AddToMainMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[SALINLAHI] Stop Play mode first - this edits the scene, which Unity doesn't allow while the game is running.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        MainMenuController controller = Object.FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
        if (controller == null)
        {
            Debug.LogError("[SALINLAHI] No MainMenuController in " + MenuScenePath + " - run Build Main Menu Scene first.");
            return;
        }

        Transform books = controller.transform.Find("Books");
        if (books == null)
        {
            Debug.LogError("[SALINLAHI] No 'Books' image under the menu canvas, so there is nothing to open the Almanac with.");
            return;
        }

        Build(books.gameObject, controller.menuBlur);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[SALINLAHI] Almanac added to " + MenuScenePath + ". Press the stack of books in Play mode to open it.");
    }

    /// <summary>
    /// Makes the books a button and builds the book it opens. Safe to run
    /// again: an earlier Almanac canvas is removed first.
    /// </summary>
    public static AlmanacPanel Build(GameObject books, MenuBlurBackdrop blur)
    {
        SpriteImportFixer.Verify(Sprites, "Almanac");

        foreach (GameObject old in FindAllInScene(CanvasName)) Object.DestroyImmediate(old);

        Button open = MakeBooksAButton(books);
        AlmanacCard cardPrefab = BuildCardPrefab();

        // --- its own canvas, over the menu's ---
        GameObject canvasGO = new GameObject(CanvasName);
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // same as the menu's
        canvasGO.AddComponent<GraphicRaycaster>();
        AudioSource voice = canvasGO.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        AlmanacPanel panel = canvasGO.AddComponent<AlmanacPanel>();
        Transform c = canvasGO.transform;

        GameObject root = Stretch(new GameObject("Almanac", typeof(RectTransform)), c);

        // A full-screen catch for every press that misses the book, and the
        // slight darkening of the classroom behind it. It closes nothing: the
        // book covers most of the screen and a child's stray tap beside it
        // should not throw them out of it. The X and the back button do that.
        GameObject dim = Stretch(new GameObject("Dimmer", typeof(RectTransform)), root.transform);
        Image dimImage = dim.AddComponent<Image>();
        dimImage.color = new Color(0.08f, 0.04f, 0.01f, 0f);

        GameObject book = Img(root.transform, "Book", "ui_almanac_book", BookPosition, BookSize);
        book.GetComponent<Image>().raycastTarget = true;
        CanvasGroup bookGroup = book.AddComponent<CanvasGroup>();
        Transform b = book.transform;
        // Children are placed in canvas coordinates; the book is centred
        // slightly low, so undo that offset for everything on it.
        Vector2 o = -BookPosition;

        // ---------- left page ----------
        Text title = Label(b, "Title", "ALMANAC NG MGA SALITA", new Vector2(LeftX, 282f) + o, new Vector2(PageWidth, 64f), 46, TextAnchor.MiddleCenter, Ink);
        VocabularyFont.Apply(title);

        Text total = Label(b, "Total", "", new Vector2(LeftX, 226f) + o, new Vector2(PageWidth, 36f), 27, TextAnchor.MiddleCenter, Ink);

        GameObject track = Img(b, "ProgressTrack", "ui_slider_track", new Vector2(LeftX, 186f) + o, new Vector2(500f, 62f), false);
        GameObject fill = Img(track.transform, "ProgressFill", "ui_slider_fill", Vector2.zero, new Vector2(452f, 32f), false);
        Image fillImage = fill.GetComponent<Image>();
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 0f;

        AlmanacPanel.Tab[] tabs =
        {
            BuildTab(b, AlmanacCategory.Lahat,    "Lahat",    "menu_books",     new Vector2(LeftX - 228f, 82f) + o),
            BuildTab(b, AlmanacCategory.Bahay,    "Bahay",    "badge_bahay",    new Vector2(LeftX - 76f, 82f) + o),
            BuildTab(b, AlmanacCategory.Paaralan, "Paaralan", "badge_paaralan", new Vector2(LeftX + 76f, 82f) + o),
            BuildTab(b, AlmanacCategory.Parke,    "Parke",    "badge_parke",    new Vector2(LeftX + 228f, 82f) + o),
        };

        GameObject gridGO = new GameObject("Words", typeof(RectTransform));
        gridGO.transform.SetParent(b, false);
        RectTransform gridRect = gridGO.GetComponent<RectTransform>();
        gridRect.anchoredPosition = new Vector2(LeftX, -150f) + o;
        gridRect.sizeDelta = new Vector2(PageWidth, 266f);
        GridLayoutGroup layout = gridGO.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(142f, 121f);
        layout.spacing = new Vector2(10f, 18f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 4;
        layout.childAlignment = TextAnchor.UpperCenter;
        CanvasGroup gridGroup = gridGO.AddComponent<CanvasGroup>();

        Button prev = Btn(Img(b, "PreviousPage", "btn_page_left", new Vector2(LeftX - 200f, -352f) + o, new Vector2(64f, 60f)));
        Button next = Btn(Img(b, "NextPage", "btn_page_right", new Vector2(LeftX + 200f, -352f) + o, new Vector2(64f, 60f)));
        Text pageLabel = Label(b, "PageLabel", "", new Vector2(LeftX, -352f) + o, new Vector2(260f, 40f), 26, TextAnchor.MiddleCenter, Ink);

        // ---------- right page: a discovered word ----------
        GameObject details = Group(b, "WordDetails", o);
        Transform d = details.transform;
        Text word = Label(d, "Word", "", new Vector2(RightX - 60f, 276f), new Vector2(480f, 76f), 62, TextAnchor.MiddleCenter, Ink);
        VocabularyFont.Apply(word);
        GameObject speaker = Img(d, "Speaker", "MiniGames/Icons/mg_icon_speaker", new Vector2(RightX + 250f, 276f), new Vector2(92f, 85f));
        Button speakerButton = Btn(speaker);
        Text noAudio = Label(d, "NoAudio", "Wala pang tunog", new Vector2(RightX + 250f, 222f), new Vector2(180f, 26f), 17, TextAnchor.MiddleCenter, Accent);
        Text stress = Label(d, "StressNote", "", new Vector2(RightX, 224f), new Vector2(PageWidth - 60f, 28f), 19, TextAnchor.MiddleCenter, Accent);
        stress.fontStyle = FontStyle.Italic;

        Img(d, "PictureFrame", "ui_summary_board", new Vector2(RightX, 104f), new Vector2(400f, 233f), false);
        GameObject pictureGO = new GameObject("Picture", typeof(RectTransform));
        pictureGO.transform.SetParent(d, false);
        RectTransform picRect = pictureGO.GetComponent<RectTransform>();
        picRect.anchoredPosition = new Vector2(RightX, 104f);
        picRect.sizeDelta = new Vector2(320f, 180f);
        Image picImage = pictureGO.AddComponent<Image>();
        picImage.preserveAspect = true;
        picImage.raycastTarget = false;
        MiniGamePictureView view = pictureGO.AddComponent<MiniGamePictureView>();
        view.image = picImage;
        view.animate = true;
        view.framesPerSecond = 3f;
        GameObject badge = Img(d, "PlaceBadge", "badge_bahay", new Vector2(RightX, 104f), new Vector2(170f, 170f));

        Text english = Label(d, "English", "", new Vector2(RightX, -38f), new Vector2(PageWidth, 36f), 28, TextAnchor.MiddleCenter, Ink);
        Label(d, "MeaningHeading", "Kahulugan:", new Vector2(RightX, -82f), new Vector2(PageWidth, 30f), 24, TextAnchor.MiddleLeft, Accent);
        Text meaning = Label(d, "Meaning", "", new Vector2(RightX, -126f), new Vector2(PageWidth, 60f), 23, TextAnchor.UpperLeft, Ink);
        meaning.fontStyle = FontStyle.Normal;
        Label(d, "ExampleHeading", "Halimbawa:", new Vector2(RightX, -176f), new Vector2(PageWidth, 30f), 24, TextAnchor.MiddleLeft, Accent);
        Text example = Label(d, "Example", "", new Vector2(RightX, -220f), new Vector2(PageWidth, 60f), 23, TextAnchor.UpperLeft, Ink);
        example.fontStyle = FontStyle.Italic;
        Text places = Label(d, "Places", "", new Vector2(RightX, -300f), new Vector2(PageWidth, 34f), 24, TextAnchor.MiddleCenter, Accent);

        // ---------- right page: nothing chosen yet ----------
        GameObject hint = Group(b, "Hint", o);
        Img(hint.transform, "Books", "menu_books", new Vector2(RightX, 110f), new Vector2(210f, 215f));
        Text hintLabel = Label(hint.transform, "Text", "", new Vector2(RightX, -110f), new Vector2(PageWidth - 40f, 200f), 30, TextAnchor.MiddleCenter, Ink);

        // ---------- right page: a word not yet discovered ----------
        GameObject locked = Group(b, "Locked", o);
        Text qm = Label(locked.transform, "Unknown", "? ? ?", new Vector2(RightX, 276f), new Vector2(480f, 76f), 62, TextAnchor.MiddleCenter, Ink);
        VocabularyFont.Apply(qm);
        Img(locked.transform, "Padlock", "ui_lock", new Vector2(RightX, 90f), new Vector2(170f, 222f));
        Label(locked.transform, "Text", AlmanacPanel.LockedText, new Vector2(RightX, -110f), new Vector2(PageWidth - 40f, 120f), 30, TextAnchor.MiddleCenter, Ink);
        Text lockedPlace = Label(locked.transform, "Place", "", new Vector2(RightX, -210f), new Vector2(PageWidth - 40f, 40f), 25, TextAnchor.MiddleCenter, Accent);

        // ---------- the way out ----------
        Button close = Btn(Img(b, "CloseButton", "btn_settings_close", new Vector2(744f, 450f) + o, new Vector2(84f, 84f)));

        // ---------- wiring ----------
        panel.openButton = open;
        panel.root = root;
        panel.dimmer = dimImage;
        panel.book = book.GetComponent<RectTransform>();
        panel.bookGroup = bookGroup;
        panel.closeButton = close;
        panel.menuBlur = blur;
        panel.totalLabel = total;
        panel.progressFill = fillImage;
        panel.tabs = tabs;
        panel.cardPrefab = cardPrefab;
        panel.grid = gridRect;
        panel.gridGroup = gridGroup;
        panel.cardsPerPage = 8;
        panel.previousPage = prev;
        panel.nextPage = next;
        panel.pageLabel = pageLabel;
        panel.detailsRoot = details;
        panel.wordLabel = word;
        panel.stressNote = stress;
        panel.picture = view;
        panel.placeBadge = badge.GetComponent<Image>();
        panel.englishLabel = english;
        panel.meaningLabel = meaning;
        panel.exampleLabel = example;
        panel.placesLabel = places;
        panel.speakerButton = speakerButton;
        panel.speakerIcon = speaker.GetComponent<RectTransform>();
        panel.noAudioLabel = noAudio;
        panel.hintRoot = hint;
        panel.hintLabel = hintLabel;
        panel.lockedRoot = locked;
        panel.lockedPlaceLabel = lockedPlace;
        panel.bahayBadge = LoadSprite("badge_bahay");
        panel.paaralanBadge = LoadSprite("badge_paaralan");
        panel.parkeBadge = LoadSprite("badge_parke");

        root.SetActive(false);
        return panel;
    }

    // ---------- the books on the menu ----------

    /// <summary>
    /// The stack of books was drawn as decoration with no raycast, waiting
    /// for this. It stays exactly where it is and the size it is; it just
    /// becomes pressable, with the same press tint as the menu's plates.
    /// </summary>
    private static Button MakeBooksAButton(GameObject books)
    {
        Image image = books.GetComponent<Image>();
        if (image != null) image.raycastTarget = true;
        Button button = books.GetComponent<Button>();
        if (button == null) button = books.AddComponent<Button>();
        button.targetGraphic = image;
        Tint(button);
        if (books.GetComponent<AlmanacPressScale>() == null) books.AddComponent<AlmanacPressScale>();
        // No click sound to add: UIClickSound hears every interactable button.
        return button;
    }

    // ---------- tabs ----------

    private static AlmanacPanel.Tab BuildTab(Transform parent, AlmanacCategory category, string name, string icon, Vector2 position)
    {
        // The plaque's tan face runs from about 45 px below its centre to 50
        // above; the icon, the name and the count all have to sit inside it.
        GameObject plate = Img(parent, "Tab_" + name, "ui_summary_plaque", position, new Vector2(144f, 136f), false);
        Button button = Btn(plate);
        Outline ring = plate.AddComponent<Outline>();
        ring.effectColor = Gold;
        ring.effectDistance = new Vector2(4f, -4f);
        ring.enabled = false;
        Img(plate.transform, "Icon", icon, new Vector2(0f, 24f), new Vector2(62f, 62f)).GetComponent<Image>().raycastTarget = false;
        Label(plate.transform, "Name", name, new Vector2(0f, -16f), new Vector2(124f, 24f), 21, TextAnchor.MiddleCenter, Ink);
        Text count = Label(plate.transform, "Count", "", new Vector2(0f, -38f), new Vector2(124f, 22f), 20, TextAnchor.MiddleCenter, Accent);
        return new AlmanacPanel.Tab { category = category, button = button, plate = plate.GetComponent<Image>(), count = count, ring = ring };
    }

    // ---------- the card prefab ----------

    /// <summary>The reusable word tile. Rebuilt each run so a change here
    /// reaches it; nothing in it is hand-tuned.</summary>
    private static AlmanacCard BuildCardPrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Almanac");

        GameObject go = new GameObject("AlmanacCard", typeof(RectTransform));
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(142f, 121f);
        Image frame = go.AddComponent<Image>();
        frame.sprite = LoadSprite("btn_level_blank");
        frame.preserveAspect = true;
        Button button = go.AddComponent<Button>();
        button.targetGraphic = frame;
        Tint(button);
        go.AddComponent<AlmanacPressScale>();
        Outline ring = go.AddComponent<Outline>();
        ring.effectColor = Gold;
        ring.effectDistance = new Vector2(5f, -5f);
        ring.enabled = false;

        GameObject pic = new GameObject("Picture", typeof(RectTransform));
        pic.transform.SetParent(go.transform, false);
        RectTransform picRect = pic.GetComponent<RectTransform>();
        picRect.anchoredPosition = new Vector2(0f, 12f);
        picRect.sizeDelta = new Vector2(112f, 70f);
        Image picture = pic.AddComponent<Image>();
        picture.preserveAspect = true;
        picture.raycastTarget = false;

        Text word = Label(go.transform, "Word", "", new Vector2(0f, -34f), new Vector2(120f, 30f), 22, TextAnchor.MiddleCenter, Ink);

        GameObject star = Img(go.transform, "NewBadge", "ui_step_star_on", new Vector2(56f, 46f), new Vector2(38f, 38f));
        star.GetComponent<Image>().raycastTarget = false;
        star.SetActive(false);

        AlmanacCard card = go.AddComponent<AlmanacCard>();
        card.button = button;
        card.frame = frame;
        card.picture = picture;
        card.wordLabel = word;
        card.newBadge = star;
        card.selectedOutline = ring;
        card.discoveredFrame = LoadSprite("btn_level_blank");
        card.lockedFrame = LoadSprite("btn_level_locked");

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, CardPrefabPath);
        Object.DestroyImmediate(go);
        return saved.GetComponent<AlmanacCard>();
    }

    // ---------- helpers ----------

    private static GameObject Stretch(GameObject go, Transform parent)
    {
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return go;
    }

    /// <summary>An empty container the size of the book, so its children can
    /// be placed in the same page coordinates as the rest.</summary>
    private static GameObject Group(Transform book, string name, Vector2 offset)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(book, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = offset;
        rect.sizeDelta = BookSize;
        return go;
    }

    private static GameObject Img(Transform parent, string name, string sprite, Vector2 position, Vector2 size, bool preserveAspect = true)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.sprite = LoadSprite(sprite);
        image.preserveAspect = preserveAspect;
        image.raycastTarget = false;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return go;
    }

    private static Button Btn(GameObject go)
    {
        Image image = go.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        Tint(button);
        go.AddComponent<AlmanacPressScale>();
        return button;
    }

    private static void Tint(Button button)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.97f, 0.9f);
        colors.pressedColor = new Color(0.8f, 0.75f, 0.7f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.4f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    private static Text Label(Transform parent, string name, string content, Vector2 position, Vector2 size,
                              int fontSize, TextAnchor alignment, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = UIFont.Get();
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = color;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Min(14, fontSize);
        text.resizeTextMaxSize = fontSize;
        text.raycastTarget = false;
        text.text = content;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return text;
    }

    private static Sprite LoadSprite(string name)
    {
        string path = SpriteFolder + name + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogWarning("[SALINLAHI] Almanac: could not load sprite at '" + path + "'.");
        return sprite;
    }

    private static List<GameObject> FindAllInScene(string name)
    {
        List<GameObject> found = new List<GameObject>();
        foreach (GameObject top in SceneManager.GetActiveScene().GetRootGameObjects())
            if (top.name == name) found.Add(top);
        return found;
    }
}
