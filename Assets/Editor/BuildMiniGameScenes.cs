// Assets/Editor/BuildMiniGameScenes.cs
//
// Tools > SALINLAHI > Build Mini Games Scenes
//
// Builds everything Mini Games Mode needs, in this order:
//
//   1. Resources/MiniGames/MiniGameVocabulary.asset - the 51 Adventure words,
//      read out of the 15 chapter scenes, each paired with a picture already in
//      Assets/Sprites (the table below). Regenerated every run; a picture you
//      set by hand in the Inspector for a word this table has none for is KEPT.
//   2. Resources/MiniGames/MiniGameCatalog.asset - the three games and their
//      15 levels. Created once; never overwritten, so Inspector edits stay.
//   3. Prefabs/MiniGames/*.prefab - every reusable UI piece. Created once and
//      then left alone, so Canva art put into them survives a rebuild. Use
//      "Reset Mini Game Prefabs" to throw them away and start again.
//   4. Scenes/MiniGames.unity (selection + level select) and one gameplay
//      scene per game. Regenerated every run from the prefabs.
//   5. Build Settings - the four scenes are added if they are missing.
//
// The UI is a deliberate PLACEHOLDER: flat coloured panels, Unity's default
// rounded sprite and the Fredoka font. See Docs/MiniGames.md for swapping in
// the Canva designs.

using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class BuildMiniGameScenes
{
    private const string SceneFolder = "Assets/Scenes";
    private const string MenuScenePath = SceneFolder + "/MiniGames.unity";
    private const string ResourceFolder = "Assets/Resources/MiniGames";
    private const string PrefabFolder = "Assets/Prefabs/MiniGames";
    private const string SpriteFolder = "Assets/Sprites/";

    private const string VocabularyPath = ResourceFolder + "/MiniGameVocabulary.asset";
    private const string CatalogPath = ResourceFolder + "/MiniGameCatalog.asset";

    private const string CardPrefabPath = PrefabFolder + "/MiniGameCard.prefab";
    private const string LevelButtonPrefabPath = PrefabFolder + "/MiniGameLevelButton.prefab";
    private const string PictureChoicePrefabPath = PrefabFolder + "/PictureChoice.prefab";
    private const string MemoryCardPrefabPath = PrefabFolder + "/MemoryCard.prefab";
    private const string HudPrefabPath = PrefabFolder + "/MiniGameHUD.prefab";
    private const string PausePrefabPath = PrefabFolder + "/MiniGamePausePanel.prefab";
    private const string ResultsPrefabPath = PrefabFolder + "/MiniGameResultsPanel.prefab";

    // Placeholder palette. The game colours come from the catalog.
    private static readonly Color PageColor = new Color(0.96f, 0.94f, 0.88f);
    private static readonly Color Ink = new Color(0.16f, 0.14f, 0.12f);
    private static readonly Color Paper = Color.white;
    private static readonly Color Dim = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color Neutral = new Color(0.45f, 0.45f, 0.5f);
    private static readonly Color Gold = new Color(0.95f, 0.7f, 0.1f);

    // ------------------------------------------------------------------
    // The picture for each word. Only sprites that already exist in
    // Assets/Sprites; no new art. A word missing here has no picture yet and
    // is left out of the picture games (see the vocabulary report).
    // group = look-alike set: never offered as each other's wrong answer.
    // ------------------------------------------------------------------

    private class Pic
    {
        public string sprite;
        public bool flip;
        public string group = "";
        public string[] frames = new string[0];
    }

    private static Pic P(string sprite, string group = "", bool flip = false, params string[] frames) =>
        new Pic { sprite = sprite, group = group, flip = flip, frames = frames };

    private static readonly Dictionary<string, Pic> Pictures = new Dictionary<string, Pic>(System.StringComparer.OrdinalIgnoreCase)
    {
        // Bahay
        { "Bangon",  P("sitting_up", "sit") },
        { "Tayo",    P("standing", "stand") },
        { "Lakad",   P("walk_frame_2", "stand", false, "walk_frame_1", "walk_frame_2", "walk_frame_3", "walk_frame_4") },
        { "Kaliwa",  P("ui_arrow_point", "", true) },     // the arrow points right; mirrored for left
        { "Kanan",   P("ui_arrow_point") },
        { "Bukas",   P("door_open") },
        { "Tuwalya", P("item_tuwalya", "bath") },
        { "Sabon",   P("item_sabon") },
        { "Maligo",  P("standing_towel", "bath") },
        { "Sipilyo", P("item_sipilyo") },
        { "Suklay",  P("item_suklay") },
        { "Damit",   P("prop_damit") },
        { "Medyas",  P("prop_medyas") },
        { "Sapatos", P("prop_sapatos") },
        { "Bag",     P("prop_bag") },
        { "Kunin",   P("kunin_reach_canva", "take", false, "kunin_look_canva", "kunin_reach_canva", "kunin_lift_canva", "kunin_shoulder_canva") },
        { "Upo",     P("sitting_desk_uniform", "sit") },
        { "Pagkain", P("prop_kanin", "eat") },
        { "Kain",    P("eat_bite_bahay", "eat", false, "eat_bite_bahay", "eat_chew_bahay") },
        { "Inom",    P("drink_sip_bahay", "", false, "drink_tilt_bahay", "drink_sip_bahay") },
        // Paaralan
        { "Bati",    P("bati_wave_up_uniform_with_bag", "hand", false, "bati_wave_mid_uniform_with_bag", "bati_wave_up_uniform_with_bag", "bati_wave_out_uniform_with_bag", "bati_wave_up_uniform_with_bag") },
        { "Pasok",   P("pasok_turn_uniform_with_bag", "stand") },
        { "Takbo",   P("back_run_1_uniform_with_bag", "", false, "back_run_1_uniform_with_bag", "back_run_2_uniform_with_bag") },
        { "Kuha",    P("kuha_frame_2_uniform", "take", false, "kuha_frame_1_uniform", "kuha_frame_2_uniform", "kuha_frame_3_uniform") },
        { "Lapis",   P("prop_lapis") },
        { "Aklat",   P("prop_aklat") },
        { "Basa",    P("basa_frame_2_uniform", "desk", false, "basa_frame_1_uniform", "basa_frame_2_uniform", "basa_frame_3_uniform", "basa_frame_4_uniform") },
        { "Sulat",   P("sulat_hand_3_uniform", "desk", false, "sulat_hand_1_uniform", "sulat_hand_2_uniform", "sulat_hand_3_uniform", "sulat_hand_4_uniform", "sulat_hand_5_uniform") },
        { "Sagot",   P("sagot_answer_1_uniform", "hand", false, "sagot_answer_1_uniform", "sagot_answer_2_uniform") },
        { "Ligpit",  P("place_frame_1_uniform", "desk", false, "place_frame_1_uniform", "place_frame_2_uniform", "place_frame_3_uniform") },
        { "Tapon",   P("prop_basurahan") },
        { "Paalam",  P("paalam_up_canva", "hand", false, "paalam_raise_canva", "paalam_up_canva", "paalam_out_canva", "paalam_up_canva") },
        { "Alis",    P("alis_walk_2_canva", "stand", false, "alis_walk_1_canva", "alis_walk_2_canva", "alis_walk_3_canva", "alis_walk_4_canva") },
        // Parke
        { "Tuwa",    P("celebrate_uniform_with_bag") },
        { "Tanong",  P("tanong_frame_3_uniform", "hand", false, "tanong_frame_1_uniform", "tanong_frame_2_uniform", "tanong_frame_3_uniform") },
        { "Kumusta", P("talking_uniform_with_bag", "hand") },
        // No picture in the project yet: Ilaw, Linis, Kinig (the frames show
        // only Kylo's face), Tingin, Akyat, Dausdos, Sakay, Tulak, Talon,
        // Ngiti, Laro, Ibahagi, Salamat, Pagod, Uwi.
    };

    // ------------------------------------------------------------------

    [MenuItem("Tools/SALINLAHI/Build Mini Games Scenes")]
    public static void BuildAll()
    {
        Build(false);
    }

    [MenuItem("Tools/SALINLAHI/Reset Mini Game Prefabs (loses edits)")]
    public static void ResetPrefabs()
    {
        if (!EditorUtility.DisplayDialog("Reset mini game prefabs?",
                "This deletes the prefabs in " + PrefabFolder + " - including any Canva art put into them - " +
                "and builds placeholder ones again, then rebuilds the four scenes.", "Reset", "Cancel")) return;
        Build(true);
    }

    [MenuItem("Tools/SALINLAHI/Mini Games Vocabulary Report")]
    public static void Report()
    {
        MiniGameVocabulary vocab = AssetDatabase.LoadAssetAtPath<MiniGameVocabulary>(VocabularyPath);
        if (vocab == null) { Debug.LogError("[SALINLAHI] No vocabulary yet - run Build Mini Games Scenes."); return; }
        Debug.Log(ReportText(vocab));
    }

    private static void Build(bool resetPrefabs)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[SALINLAHI] Stop Play mode first - this rebuilds scenes.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder("Assets/Resources", "MiniGames");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets/Prefabs", "MiniGames");

        List<string> needed = new List<string> { "ui_star_on", "ui_star_off", "ui_lock", "btn_replay", "mic_icon" };
        foreach (Pic p in Pictures.Values) { needed.Add(p.sprite); needed.AddRange(p.frames); }
        SpriteImportFixer.Verify(needed, "Mini Games builder");

        MiniGameVocabulary vocab = BuildVocabulary();
        MiniGameCatalog catalog = EnsureCatalog();

        if (resetPrefabs)
            foreach (string path in new[] { CardPrefabPath, LevelButtonPrefabPath, PictureChoicePrefabPath, MemoryCardPrefabPath,
                                            HudPrefabPath, PausePrefabPath, ResultsPrefabPath })
                AssetDatabase.DeleteAsset(path);

        BuildMenuScene(catalog);
        BuildHanapinScene(catalog);
        BuildSabihinScene(catalog);
        BuildParesScene(catalog);
        AddToBuildSettings();

        AssetDatabase.SaveAssets();
        Debug.Log("[SALINLAHI] Mini Games built: 4 scenes, prefabs in " + PrefabFolder + ".\n" + ReportText(vocab));
        EditorSceneManager.OpenScene(MenuScenePath);
    }

    // ------------------------------------------------------------------
    // Data assets
    // ------------------------------------------------------------------

    /// <summary>The 51 words from the chapter scenes, in journey order, with their pictures.</summary>
    private static MiniGameVocabulary BuildVocabulary()
    {
        // word -> chapters, in the order first met
        List<string> order = new List<string>();
        Dictionary<string, SortedSet<int>> chapters = new Dictionary<string, SortedSet<int>>(System.StringComparer.OrdinalIgnoreCase);
        Regex wordLine = new Regex(@"^  - word:\s*(\S+)\s*$", RegexOptions.Multiline);

        foreach (JourneyMap.Step step in JourneyMap.Steps)
        {
            if (!step.IsPlayable) continue;
            string path = SceneFolder + "/" + step.sceneName + ".unity";
            if (!File.Exists(path)) { Debug.LogWarning("[SALINLAHI] Mini Games: scene not found " + path); continue; }
            foreach (Match m in wordLine.Matches(File.ReadAllText(path)))
            {
                string w = m.Groups[1].Value.Trim().Trim('"', '\'');
                if (w.Length == 0) continue;
                if (!chapters.ContainsKey(w)) { chapters[w] = new SortedSet<int>(); order.Add(w); }
                chapters[w].Add(step.levelIndex);
            }
        }

        MiniGameVocabulary vocab = AssetDatabase.LoadAssetAtPath<MiniGameVocabulary>(VocabularyPath);
        bool isNew = vocab == null;
        if (isNew) vocab = ScriptableObject.CreateInstance<MiniGameVocabulary>();

        List<MiniGameWord> words = new List<MiniGameWord>();
        foreach (string w in order)
        {
            MiniGameWord old = vocab.Find(w);
            MiniGameWord entry = new MiniGameWord { word = w, chapters = new List<int>(chapters[w]).ToArray() };
            Pic pic;
            if (Pictures.TryGetValue(w, out pic))
            {
                entry.picture = LoadSprite(pic.sprite);
                entry.flipPicture = pic.flip;
                entry.confusionGroup = pic.group;
                List<Sprite> frames = new List<Sprite>();
                foreach (string f in pic.frames) { Sprite s = LoadSprite(f); if (s != null) frames.Add(s); }
                entry.frames = frames.ToArray();
            }
            else if (old != null)
            {
                // A picture chosen by hand in the Inspector survives the rebuild.
                entry.picture = old.picture;
                entry.flipPicture = old.flipPicture;
                entry.frames = old.frames ?? new Sprite[0];
                entry.confusionGroup = old.confusionGroup ?? "";
            }
            words.Add(entry);
        }
        vocab.words = words.ToArray();

        if (isNew) AssetDatabase.CreateAsset(vocab, VocabularyPath);
        else EditorUtility.SetDirty(vocab);
        return vocab;
    }

    private static MiniGameCatalog EnsureCatalog()
    {
        MiniGameCatalog catalog = AssetDatabase.LoadAssetAtPath<MiniGameCatalog>(CatalogPath);
        if (catalog != null) return catalog;
        catalog = ScriptableObject.CreateInstance<MiniGameCatalog>();
        catalog.FillDefaults();
        AssetDatabase.CreateAsset(catalog, CatalogPath);
        return catalog;
    }

    private static string ReportText(MiniGameVocabulary vocab)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("Mini Games vocabulary: " + vocab.words.Length + " words from the Adventure scenes.");
        List<string> noPicture = new List<string>(), noClip = new List<string>();
        foreach (MiniGameWord w in vocab.words)
        {
            if (w.picture == null) noPicture.Add(w.word);
            if (MiniGameVocabulary.WordClip(w.word) == null) noClip.Add(w.word);
        }
        sb.AppendLine("  No picture (" + noPicture.Count + "): " + string.Join(", ", noPicture));
        sb.AppendLine("  No word recording (" + noClip.Count + "): " + string.Join(", ", noClip));
        foreach (MiniGameId g in MiniGameRules.AllGames)
        {
            sb.Append("  " + g + " usable words -");
            for (int c = 1; c <= 3; c++)
            {
                int n = 0;
                foreach (string w in vocab.WordsInChapter(c)) if (vocab.IsUsable(g, w)) n++;
                sb.Append(" " + MiniGameRules.PoolLabel((MiniGameWordPool)c) + ": " + n);
            }
            int all = 0;
            foreach (string w in vocab.AllWords()) if (vocab.IsUsable(g, w)) all++;
            sb.AppendLine(", all: " + all);
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------
    // Scenes
    // ------------------------------------------------------------------

    private static void BuildMenuScene(MiniGameCatalog catalog)
    {
        Transform canvas = NewScene("MiniGames_Canvas");
        GameObject root = canvas.gameObject;
        MiniGamesMenuController menu = root.AddComponent<MiniGamesMenuController>();

        // --- games panel ---
        GameObject games = Stretch(Child(canvas, "GamesPanel"));
        Label(games.transform, "Title", "MINI GAMES", 76, Ink, TextAnchor.MiddleCenter, Top(0, -90), new Vector2(1000, 120));
        Label(games.transform, "Subtitle", "Pick a game to practice your Filipino words!", 36, Ink, TextAnchor.MiddleCenter,
              Top(0, -175), new Vector2(1400, 60));
        menu.backToMainMenuButton = MakeButton(games.transform, "BackButton", "< Back", Neutral, TopLeft(150, -80), new Vector2(220, 100), 38);
        menu.totalStarsLabel = Label(games.transform, "TotalStars", "Mini game stars: 0 / 45", 32, Ink, TextAnchor.MiddleRight,
                                     TopRight(-260, -80), new Vector2(460, 80));

        GameObject cards = Child(games.transform, "Cards");
        Place(cards, Center(0, -80), new Vector2(1760, 720));
        HorizontalLayoutGroup cardRow = cards.AddComponent<HorizontalLayoutGroup>();
        cardRow.spacing = 50;
        cardRow.childAlignment = TextAnchor.MiddleCenter;
        cardRow.childControlWidth = cardRow.childControlHeight = false;
        cardRow.childForceExpandWidth = cardRow.childForceExpandHeight = false;
        menu.gamesPanel = games;
        menu.cardsContainer = cards.transform;
        menu.cardPrefab = PrefabComponent<MiniGameCardView>(CardPrefabPath, BuildCardPrefab);

        // --- levels panel ---
        GameObject levels = Stretch(Child(canvas, "LevelsPanel"));
        Image header = Img(levels.transform, "Header", catalog.Get(MiniGameId.HanapinMo).color, null);
        Anchor(header.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 200));
        menu.levelsHeader = header;
        menu.levelsTitle = Label(header.transform, "Title", "Game", 70, Color.white, TextAnchor.MiddleCenter, Center(0, 20), new Vector2(1000, 100));
        menu.levelsSubtitle = Label(header.transform, "Stars", "Stars: 0 / 15", 34, Color.white, TextAnchor.MiddleCenter, Center(0, -55), new Vector2(800, 50));
        menu.backToGamesButton = MakeButton(header.transform, "BackButton", "< Back", Neutral, new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(220, 100), 38, new Vector2(0.5f, 0.5f));
        Label(levels.transform, "Hint", "Tap a level to play. Locked levels show how to open them.", 32, Ink, TextAnchor.MiddleCenter,
              Center(0, -400), new Vector2(1500, 60));

        GameObject row = Child(levels.transform, "Levels");
        Place(row, Center(0, -40), new Vector2(1800, 460));
        HorizontalLayoutGroup levelRow = row.AddComponent<HorizontalLayoutGroup>();
        levelRow.spacing = 36;
        levelRow.childAlignment = TextAnchor.MiddleCenter;
        levelRow.childControlWidth = levelRow.childControlHeight = false;
        levelRow.childForceExpandWidth = levelRow.childForceExpandHeight = false;
        menu.levelsPanel = levels;
        menu.levelsContainer = row.transform;
        menu.levelButtonPrefab = PrefabComponent<MiniGameLevelButton>(LevelButtonPrefabPath, BuildLevelButtonPrefab);

        // --- locked level popup ---
        GameObject popup = Stretch(Child(canvas, "LockedPopup"));
        Img(popup.transform, "Dim", Dim, null, true).gameObject.transform.SetAsFirstSibling();
        Image box = Img(popup.transform, "Box", Paper, Rounded());
        Place(box.gameObject, Center(0, 0), new Vector2(1000, 480));
        Image lockIcon = Img(box.transform, "Lock", Color.white, LoadSprite("ui_lock"));
        lockIcon.preserveAspect = true;
        Place(lockIcon.gameObject, Center(0, 140), new Vector2(130, 130));
        menu.lockedMessage = Label(box.transform, "Message", "Locked", 40, Ink, TextAnchor.MiddleCenter, Center(0, -10), new Vector2(900, 150));
        menu.lockedOkButton = MakeButton(box.transform, "OkButton", "OK", catalog.Get(MiniGameId.SabihinMo).color, Center(0, -170), new Vector2(260, 100), 42);
        menu.lockedPopup = popup;

        SaveScene(MenuScenePath);
    }

    private static void BuildHanapinScene(MiniGameCatalog catalog)
    {
        MiniGameDefinition def = catalog.Get(MiniGameId.HanapinMo);
        Transform canvas = NewScene("Hanapin_Canvas");
        HanapinMoGame game = canvas.gameObject.AddComponent<HanapinMoGame>();
        game.game = MiniGameId.HanapinMo;

        GameObject area = Stretch(Child(canvas, "PlayArea"), 0, 0, 0, 160);
        game.promptText = Label(area.transform, "Prompt", "Listen, then tap the right picture!", 52, Ink, TextAnchor.MiddleCenter,
                                Top(0, -110), new Vector2(1500, 170));
        Button replay = MakeIconButton(area.transform, "ReplayButton", LoadSprite("btn_replay"), def.color, TopLeft(190, -110), new Vector2(170, 150));
        Label(replay.transform, "Label", "Listen again", 26, Ink, TextAnchor.UpperCenter, Center(0, -110), new Vector2(240, 40));
        game.replayButton = replay;

        GameObject choices = Child(area.transform, "Choices");
        Place(choices, Center(0, -110), new Vector2(1760, 500));
        HorizontalLayoutGroup row = choices.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 40;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        game.choicesContainer = (RectTransform)choices.transform;
        game.choicePrefab = PrefabComponent<PictureChoiceButton>(PictureChoicePrefabPath, BuildPictureChoicePrefab);

        AddShared(game, canvas, def.color);
        SaveScene(SceneFolder + "/" + def.sceneName + ".unity");
    }

    private static void BuildSabihinScene(MiniGameCatalog catalog)
    {
        MiniGameDefinition def = catalog.Get(MiniGameId.SabihinMo);
        Transform canvas = NewScene("Sabihin_Canvas");
        SabihinMoGame game = canvas.gameObject.AddComponent<SabihinMoGame>();
        game.game = MiniGameId.SabihinMo;

        GameObject area = Stretch(Child(canvas, "PlayArea"), 0, 0, 0, 160);

        Image frame = Img(area.transform, "PictureFrame", Paper, Rounded());
        Place(frame.gameObject, Center(-440, -20), new Vector2(800, 680));
        Image pic = Img(frame.transform, "Picture", Color.white, null);
        Stretch(pic.gameObject, 40, 40, 40, 40);
        pic.preserveAspect = true;
        MiniGamePictureView view = pic.gameObject.AddComponent<MiniGamePictureView>();
        view.image = pic;
        view.animate = true;
        game.picture = view;

        float x = 470;
        game.statusText = Label(area.transform, "Status", "Press the microphone and say the word!", 40, Ink, TextAnchor.MiddleCenter,
                                Center(x, 260), new Vector2(840, 200));
        game.hintText = Label(area.transform, "Hint", "", 66, def.color, TextAnchor.MiddleCenter, Center(x, 90), new Vector2(840, 120));
        game.answerText = Label(area.transform, "Answer", "", 60, Ink, TextAnchor.MiddleCenter, Center(x, 90), new Vector2(840, 170));

        Image glow = Img(area.transform, "MicGlow", new Color(1f, 1f, 1f, 0.5f), Knob());
        Place(glow.gameObject, Center(x, -150), new Vector2(330, 330));
        glow.color = def.color;
        glow.raycastTarget = false;
        game.micGlow = glow;
        Button mic = MakeIconButton(area.transform, "MicButton", LoadSprite("mic_icon"), def.color, Center(x, -150), new Vector2(250, 250), Knob());
        game.micButton = mic;

        game.hintButton = MakeButton(area.transform, "HintButton", "Hint", Gold, Center(x - 170, -390), new Vector2(300, 100), 40);
        game.hintButtonLabel = game.hintButton.GetComponentInChildren<Text>();
        game.skipButton = MakeButton(area.transform, "SkipButton", "Skip", Neutral, Center(x + 170, -390), new Vector2(300, 100), 40);

        GameObject vcGO = new GameObject("VoiceCommand");
        VoiceCommand vc = vcGO.AddComponent<VoiceCommand>();
        vc.listenContinuously = true;   // restarts only while a word is armed - see SabihinMoGame
        game.recognizer = vc;

        AddShared(game, canvas, def.color);
        SaveScene(SceneFolder + "/" + def.sceneName + ".unity");
    }

    private static void BuildParesScene(MiniGameCatalog catalog)
    {
        MiniGameDefinition def = catalog.Get(MiniGameId.HanapPares);
        Transform canvas = NewScene("Pares_Canvas");
        HanapParesGame game = canvas.gameObject.AddComponent<HanapParesGame>();
        game.game = MiniGameId.HanapPares;

        GameObject boardGO = Stretch(Child(canvas, "Board"), 80, 140, 80, 190);
        GridLayoutGroup grid = boardGO.AddComponent<GridLayoutGroup>();
        grid.childAlignment = TextAnchor.MiddleCenter;
        game.board = (RectTransform)boardGO.transform;
        game.cardPrefab = PrefabComponent<MemoryCardView>(MemoryCardPrefabPath, BuildMemoryCardPrefab);

        Text match = Label(canvas, "MatchText", "Find each word and its picture!", 44, Ink, TextAnchor.MiddleCenter,
                           new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(1600, 120), new Vector2(0.5f, 0.5f));
        game.matchText = match;

        AddShared(game, canvas, def.color);
        SaveScene(SceneFolder + "/" + def.sceneName + ".unity");
    }

    /// <summary>HUD, pause menu, results, the "can't play this" box and the voice - every gameplay scene has them.</summary>
    private static void AddShared(MiniGameController game, Transform canvas, Color color)
    {
        game.hud = InstancePrefab<MiniGameHUD>(HudPrefabPath, BuildHudPrefab, canvas);

        GameObject problem = Stretch(Child(canvas, "Problem"));
        Img(problem.transform, "Dim", Dim, null, true);
        Image box = Img(problem.transform, "Box", Paper, Rounded());
        Place(box.gameObject, Center(0, 0), new Vector2(1100, 460));
        game.problemText = Label(box.transform, "Message", "", 40, Ink, TextAnchor.MiddleCenter, Center(0, 50), new Vector2(1000, 260));
        game.problemBackButton = MakeButton(box.transform, "BackButton", "Back to levels", color, Center(0, -150), new Vector2(420, 100), 38);
        game.problemRoot = problem;

        game.pausePanel = InstancePrefab<MiniGamePausePanel>(PausePrefabPath, BuildPausePrefab, canvas);
        game.resultsPanel = InstancePrefab<MiniGameResultsPanel>(ResultsPrefabPath, BuildResultsPrefab, canvas);

        GameObject audioGO = new GameObject("MiniGameAudio");
        audioGO.AddComponent<AudioSource>();
        game.voice = audioGO.AddComponent<MiniGameAudio>();
    }

    // ------------------------------------------------------------------
    // Prefabs. Built once; after that the saved prefab is used as it is.
    // ------------------------------------------------------------------

    private static void BuildCardPrefab(GameObject root)
    {
        Place(root, Center(0, 0), new Vector2(520, 700));
        Image bg = root.AddComponent<Image>();
        bg.sprite = Rounded(); bg.type = Image.Type.Sliced; bg.color = Neutral;
        Button cardButton = root.AddComponent<Button>();
        cardButton.targetGraphic = bg;
        MiniGameCardView v = root.AddComponent<MiniGameCardView>();
        v.background = bg;
        v.cardButton = cardButton;

        Image iconBox = Img(root.transform, "IconBox", Paper, Rounded());
        Place(iconBox.gameObject, Top(0, -170), new Vector2(440, 260));
        v.icon = Img(iconBox.transform, "Icon", Color.white, null);
        Stretch(v.icon.gameObject, 20, 20, 20, 20);
        v.icon.preserveAspect = true;
        v.iconPlaceholder = Label(iconBox.transform, "Initials", "?", 110, Ink, TextAnchor.MiddleCenter, Center(0, 0), new Vector2(420, 240));
        v.title = Label(root.transform, "Title", "Game", 54, Color.white, TextAnchor.MiddleCenter, Top(0, -350), new Vector2(480, 80));
        v.description = Label(root.transform, "Description", "", 30, Color.white, TextAnchor.UpperCenter, Top(0, -470), new Vector2(460, 150));
        v.starIcon = Img(root.transform, "StarIcon", Color.white, LoadSprite("ui_star_on"));
        v.starIcon.preserveAspect = true;
        Place(v.starIcon.gameObject, Bottom(-80, 165), new Vector2(60, 60));
        v.starsLabel = Label(root.transform, "Stars", "0 / 15", 36, Color.white, TextAnchor.MiddleLeft, Bottom(50, 165), new Vector2(200, 60));
        v.playButton = MakeButton(root.transform, "PlayButton", "PLAY", Paper, Bottom(0, 70), new Vector2(300, 100), 44);
        v.playButton.GetComponentInChildren<Text>().color = Ink;
    }

    private static void BuildLevelButtonPrefab(GameObject root)
    {
        Place(root, Center(0, 0), new Vector2(310, 420));
        Image bg = root.AddComponent<Image>();
        bg.sprite = Rounded(); bg.type = Image.Type.Sliced; bg.color = Neutral;
        Button b = root.AddComponent<Button>();
        b.targetGraphic = bg;
        MiniGameLevelButton v = root.AddComponent<MiniGameLevelButton>();
        v.button = b;
        v.background = bg;
        v.levelNumber = Label(root.transform, "Level", "Level 1", 50, Color.white, TextAnchor.MiddleCenter, Top(0, -70), new Vector2(290, 80));
        v.poolLabel = Label(root.transform, "Pool", "Bahay", 28, Color.white, TextAnchor.MiddleCenter, Center(0, 30), new Vector2(290, 120));
        v.stars = StarRow(root.transform, "Stars", Bottom(0, 70), 72, 10);
        Image lockImg = Img(root.transform, "Lock", Color.white, LoadSprite("ui_lock"));
        lockImg.preserveAspect = true;
        Place(lockImg.gameObject, Bottom(0, 80), new Vector2(110, 110));
        v.lockIcon = lockImg.gameObject;
    }

    private static void BuildPictureChoicePrefab(GameObject root)
    {
        Place(root, Center(0, 0), new Vector2(400, 400));
        Image frame = root.AddComponent<Image>();
        frame.sprite = Rounded(); frame.type = Image.Type.Sliced; frame.color = Color.white;
        Button b = root.AddComponent<Button>();
        b.targetGraphic = frame;
        root.AddComponent<LayoutElement>();
        PictureChoiceButton v = root.AddComponent<PictureChoiceButton>();
        v.button = b;
        // The frame tints and shakes; the button is the root so a layout group can place it.
        Image inner = Img(root.transform, "Frame", Paper, Rounded());
        Stretch(inner.gameObject, 8, 8, 8, 8);
        inner.raycastTarget = false;
        v.frame = inner;
        frame.color = new Color(0.82f, 0.82f, 0.85f);
        Image pic = Img(inner.transform, "Picture", Color.white, null);
        Stretch(pic.gameObject, 28, 70, 28, 28);
        pic.raycastTarget = false;
        MiniGamePictureView view = pic.gameObject.AddComponent<MiniGamePictureView>();
        view.image = pic;
        v.picture = view;
        v.caption = Label(inner.transform, "Caption", "", 40, Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 40),
                          new Vector2(380, 70), new Vector2(0.5f, 0.5f));
    }

    private static void BuildMemoryCardPrefab(GameObject root)
    {
        Place(root, Center(0, 0), new Vector2(240, 300));
        Image hit = root.AddComponent<Image>();
        hit.color = new Color(1, 1, 1, 0);   // invisible, takes the tap
        Button b = root.AddComponent<Button>();
        b.targetGraphic = hit;
        MemoryCardView v = root.AddComponent<MemoryCardView>();
        v.button = b;

        Image back = Img(root.transform, "Back", Neutral, Rounded());
        Stretch(back.gameObject);
        back.raycastTarget = false;
        Text q = Label(back.transform, "Mark", "?", 90, Color.white, TextAnchor.MiddleCenter, Center(0, 0), new Vector2(200, 200));
        q.raycastTarget = false;
        v.back = back;

        GameObject face = Stretch(Child(root.transform, "Face"));
        Image faceBg = Img(face.transform, "Background", Paper, Rounded());
        Stretch(faceBg.gameObject);
        faceBg.raycastTarget = false;
        v.face = face;
        v.faceBackground = faceBg;
        Image pic = Img(face.transform, "Picture", Color.white, null);
        Stretch(pic.gameObject, 16, 16, 16, 16);
        pic.raycastTarget = false;
        MiniGamePictureView view = pic.gameObject.AddComponent<MiniGamePictureView>();
        view.image = pic;
        v.picture = view;
        Text word = Label(face.transform, "Word", "WORD", 56, Ink, TextAnchor.MiddleCenter, Center(0, 0), new Vector2(220, 280));
        Stretch(word.gameObject, 10, 10, 10, 10);
        word.resizeTextForBestFit = true;
        word.resizeTextMinSize = 18;
        word.resizeTextMaxSize = 64;
        word.raycastTarget = false;
        v.wordText = word;
    }

    private static void BuildHudPrefab(GameObject root)
    {
        Anchor(root, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 150));
        Image header = root.AddComponent<Image>();
        header.color = Neutral;
        MiniGameHUD v = root.AddComponent<MiniGameHUD>();
        v.header = header;
        v.title = Label(root.transform, "Title", "Game", 50, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(60, 25), new Vector2(700, 70), new Vector2(0, 0.5f));
        v.levelLabel = Label(root.transform, "Level", "Level 1", 30, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(60, -35), new Vector2(700, 46), new Vector2(0, 0.5f));
        v.progressLabel = Label(root.transform, "Progress", "", 38, Color.white, TextAnchor.MiddleCenter, Center(60, 0), new Vector2(700, 70));
        v.scoreLabel = Label(root.transform, "Score", "0 pts", 40, Color.white, TextAnchor.MiddleRight, new Vector2(1, 0.5f), new Vector2(-260, 0), new Vector2(300, 70), new Vector2(1, 0.5f));
        v.pauseButton = MakeButton(root.transform, "PauseButton", "II", new Color(0, 0, 0, 0.25f), new Vector2(1, 0.5f), new Vector2(-120, 0), new Vector2(160, 110), 54, new Vector2(0.5f, 0.5f));
    }

    private static void BuildPausePrefab(GameObject root)
    {
        Stretch(root);
        MiniGamePausePanel v = root.AddComponent<MiniGamePausePanel>();
        GameObject panel = Stretch(Child(root.transform, "Panel"));
        Img(panel.transform, "Dim", Dim, null, true);
        Image box = Img(panel.transform, "Box", Paper, Rounded());
        Place(box.gameObject, Center(0, 0), new Vector2(820, 700));
        Label(box.transform, "Title", "Paused", 70, Ink, TextAnchor.MiddleCenter, Top(0, -90), new Vector2(700, 100));
        v.resumeButton = MakeButton(box.transform, "ResumeButton", "Resume", new Color(0.18f, 0.62f, 0.30f), Center(0, 90), new Vector2(560, 115), 44);
        v.restartButton = MakeButton(box.transform, "RestartButton", "Restart", Gold, Center(0, -45), new Vector2(560, 115), 44);
        v.levelSelectButton = MakeButton(box.transform, "LevelSelectButton", "Level Selection", Neutral, Center(0, -180), new Vector2(560, 115), 44);
        v.root = panel;

        GameObject confirm = Stretch(Child(root.transform, "Confirm"));
        Img(confirm.transform, "Dim", Dim, null, true);
        Image cbox = Img(confirm.transform, "Box", Paper, Rounded());
        Place(cbox.gameObject, Center(0, 0), new Vector2(1000, 480));
        v.confirmMessage = Label(cbox.transform, "Message", "Are you sure?", 40, Ink, TextAnchor.MiddleCenter, Center(0, 70), new Vector2(900, 200));
        v.confirmYesButton = MakeButton(cbox.transform, "YesButton", "Yes", new Color(0.85f, 0.35f, 0.3f), Center(-180, -140), new Vector2(300, 110), 44);
        v.confirmNoButton = MakeButton(cbox.transform, "NoButton", "No, keep playing", new Color(0.18f, 0.62f, 0.30f), Center(180, -140), new Vector2(380, 110), 36);
        v.confirmRoot = confirm;
    }

    private static void BuildResultsPrefab(GameObject root)
    {
        Stretch(root);
        MiniGameResultsPanel v = root.AddComponent<MiniGameResultsPanel>();
        GameObject panel = Stretch(Child(root.transform, "Panel"));
        Img(panel.transform, "Dim", Dim, null, true);
        Image box = Img(panel.transform, "Box", Paper, Rounded());
        Place(box.gameObject, Center(0, 0), new Vector2(1400, 980));
        Transform b = box.transform;
        v.gameAndLevel = Label(b, "GameAndLevel", "Game - Level 1", 36, Neutral, TextAnchor.MiddleCenter, Top(0, -60), new Vector2(1200, 60));
        v.headline = Label(b, "Headline", "Great job!", 80, Ink, TextAnchor.MiddleCenter, Top(0, -145), new Vector2(1200, 110));
        v.stars = StarRow(b, "Stars", Top(0, -270), 120, 24);
        v.encouragement = Label(b, "Encouragement", "", 34, Ink, TextAnchor.MiddleCenter, Top(0, -380), new Vector2(1250, 80));
        v.correctLabel = Label(b, "Correct", "Correct answers: 0", 38, Ink, TextAnchor.MiddleLeft, Top(-300, -470), new Vector2(560, 60));
        v.incorrectLabel = Label(b, "Incorrect", "Incorrect tries: 0", 38, Ink, TextAnchor.MiddleLeft, Top(-300, -535), new Vector2(560, 60));
        v.accuracyLabel = Label(b, "Accuracy", "Accuracy: 0%", 38, Ink, TextAnchor.MiddleLeft, Top(-300, -600), new Vector2(560, 120));
        v.pointsLabel = Label(b, "Points", "Points: 0", 38, Ink, TextAnchor.MiddleLeft, Top(310, -470), new Vector2(560, 60));
        v.bestLabel = Label(b, "Best", "Best score: 0", 38, Ink, TextAnchor.MiddleLeft, Top(310, -535), new Vector2(560, 60));
        v.unlockedLabel = Label(b, "Unlocked", "", 40, new Color(0.75f, 0.45f, 0f), TextAnchor.MiddleCenter, Top(0, -705), new Vector2(1250, 70));
        v.playAgainButton = MakeButton(b, "PlayAgainButton", "Play Again", Gold, Bottom(-495, 90), new Vector2(300, 110), 36);
        v.nextLevelButton = MakeButton(b, "NextLevelButton", "Next Level", new Color(0.18f, 0.62f, 0.30f), Bottom(-165, 90), new Vector2(300, 110), 36);
        v.levelSelectButton = MakeButton(b, "LevelSelectButton", "Level Selection", Neutral, Bottom(165, 90), new Vector2(300, 110), 34);
        v.gamesMenuButton = MakeButton(b, "GamesMenuButton", "Mini Games Menu", Neutral, Bottom(495, 90), new Vector2(300, 110), 32);
        v.root = panel;
    }

    private static MiniGameStars StarRow(Transform parent, string name, PosInfo pos, float size, float spacing)
    {
        GameObject row = Child(parent, name);
        Place(row, pos, new Vector2(size * 3 + spacing * 2, size));
        HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = false;
        MiniGameStars stars = row.AddComponent<MiniGameStars>();
        stars.starOn = LoadSprite("ui_star_on");
        stars.starOff = LoadSprite("ui_star_off");
        stars.stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            Image s = Img(row.transform, "Star" + (i + 1), Color.white, stars.starOff);
            s.preserveAspect = true;
            ((RectTransform)s.transform).sizeDelta = new Vector2(size, size);
            stars.stars[i] = s;
        }
        return stars;
    }

    // ------------------------------------------------------------------
    // Prefab plumbing
    // ------------------------------------------------------------------

    private static GameObject GetOrBuildPrefab(string path, System.Action<GameObject> build)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        GameObject temp = new GameObject(Path.GetFileNameWithoutExtension(path), typeof(RectTransform));
        build(temp);
        ApplyFontEverywhere(temp);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
        return saved;
    }

    private static T PrefabComponent<T>(string path, System.Action<GameObject> build) where T : Component
    {
        GameObject prefab = GetOrBuildPrefab(path, build);
        return prefab != null ? prefab.GetComponent<T>() : null;
    }

    private static T InstancePrefab<T>(string path, System.Action<GameObject> build, Transform parent) where T : Component
    {
        GameObject prefab = GetOrBuildPrefab(path, build);
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        return go.GetComponent<T>();
    }

    // ------------------------------------------------------------------
    // Scene plumbing
    // ------------------------------------------------------------------

    private static Transform NewScene(string canvasName)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camGO = new GameObject("Main Camera");
        Camera cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = PageColor;
        cam.transform.position = new Vector3(0, 0, -10);
        camGO.tag = "MainCamera";
        camGO.AddComponent<AudioListener>();

        GameObject canvasGO = new GameObject(canvasName, typeof(RectTransform));
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        // Expand: the whole 1920x1080 layout always fits; a wider or taller
        // screen gets extra margin rather than cropping a button.
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvasGO.AddComponent<GraphicRaycaster>();

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        Image page = Img(canvasGO.transform, "Background", PageColor, null);
        Stretch(page.gameObject);
        page.raycastTarget = false;
        return canvasGO.transform;
    }

    private static void SaveScene(string path)
    {
        UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects()) ApplyFontEverywhere(root, true);
        EditorSceneManager.SaveScene(scene, path);
    }

    private static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        List<string> wanted = new List<string> { MenuScenePath };
        MiniGameCatalog catalog = AssetDatabase.LoadAssetAtPath<MiniGameCatalog>(CatalogPath);
        foreach (MiniGameId id in MiniGameRules.AllGames)
            wanted.Add(SceneFolder + "/" + (catalog != null ? catalog.Get(id) : MiniGameCatalog.DefaultDefinition(id)).sceneName + ".unity");

        foreach (string path in wanted)
        {
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
                if (scenes[i].path == path) { scenes[i] = new EditorBuildSettingsScene(path, true); found = true; }
            if (!found) scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    /// <summary>Every Text gets the game's font. Prefab instances are left to their prefab.</summary>
    private static void ApplyFontEverywhere(GameObject root, bool skipPrefabInstances = false)
    {
        Font font = UIFont.Get();
        foreach (Text t in root.GetComponentsInChildren<Text>(true))
        {
            if (skipPrefabInstances && PrefabUtility.IsPartOfPrefabInstance(t)) continue;
            t.font = font;
        }
    }

    // ------------------------------------------------------------------
    // Small UI helpers
    // ------------------------------------------------------------------

    private struct PosInfo
    {
        public Vector2 anchor;
        public Vector2 pos;
    }

    private static PosInfo Center(float x, float y) => new PosInfo { anchor = new Vector2(0.5f, 0.5f), pos = new Vector2(x, y) };
    private static PosInfo Top(float x, float y) => new PosInfo { anchor = new Vector2(0.5f, 1f), pos = new Vector2(x, y) };
    private static PosInfo Bottom(float x, float y) => new PosInfo { anchor = new Vector2(0.5f, 0f), pos = new Vector2(x, y) };
    private static PosInfo TopLeft(float x, float y) => new PosInfo { anchor = new Vector2(0f, 1f), pos = new Vector2(x, y) };
    private static PosInfo TopRight(float x, float y) => new PosInfo { anchor = new Vector2(1f, 1f), pos = new Vector2(x, y) };

    private static GameObject Child(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Place(GameObject go, PosInfo p, Vector2 size)
    {
        Anchor(go, p.anchor, p.anchor, new Vector2(0.5f, 0.5f), p.pos, size);
    }

    private static void Anchor(GameObject go, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    /// <summary>Fills the parent, inset by the given margins.</summary>
    private static GameObject Stretch(GameObject go, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return go;
    }

    private static Image Img(Transform parent, string name, Color color, Sprite sprite, bool stretch = false)
    {
        GameObject go = Child(parent, name);
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.sprite = sprite;
        if (sprite != null && sprite == Rounded()) img.type = Image.Type.Sliced;
        if (stretch) Stretch(go);
        return img;
    }

    private static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align, PosInfo p, Vector2 box)
    {
        return Label(parent, name, text, size, color, align, p.anchor, p.pos, box, new Vector2(0.5f, 0.5f));
    }

    private static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align,
                              Vector2 anchor, Vector2 pos, Vector2 box, Vector2 pivot)
    {
        GameObject go = Child(parent, name);
        Anchor(go, anchor, anchor, pivot, pos, box);
        Text t = go.AddComponent<Text>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.font = UIFont.Get();
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = true;
        t.raycastTarget = false;
        return t;
    }

    private static Button MakeButton(Transform parent, string name, string label, Color color, PosInfo p, Vector2 size, int fontSize)
    {
        return MakeButton(parent, name, label, color, p.anchor, p.pos, size, fontSize, new Vector2(0.5f, 0.5f));
    }

    private static Button MakeButton(Transform parent, string name, string label, Color color, Vector2 anchor, Vector2 pos,
                                     Vector2 size, int fontSize, Vector2 pivot)
    {
        GameObject go = Child(parent, name);
        Anchor(go, anchor, anchor, pivot, pos, size);
        Image img = go.AddComponent<Image>();
        img.sprite = Rounded();
        img.type = Image.Type.Sliced;
        img.color = color;
        Button b = go.AddComponent<Button>();
        b.targetGraphic = img;
        b.colors = PressColors();
        Text t = Label(go.transform, "Label", label, fontSize, Color.white, TextAnchor.MiddleCenter, Center(0, 0), size);
        Stretch(t.gameObject, 8, 4, 8, 4);
        return b;
    }

    private static Button MakeIconButton(Transform parent, string name, Sprite icon, Color color, PosInfo p, Vector2 size, Sprite shape = null)
    {
        GameObject go = Child(parent, name);
        Place(go, p, size);
        Image img = go.AddComponent<Image>();
        img.sprite = shape != null ? shape : Rounded();
        img.type = shape != null ? Image.Type.Simple : Image.Type.Sliced;
        img.color = color;
        Button b = go.AddComponent<Button>();
        b.targetGraphic = img;
        b.colors = PressColors();
        Image i = Img(go.transform, "Icon", Color.white, icon);
        i.preserveAspect = true;
        i.raycastTarget = false;
        Stretch(i.gameObject, size.x * 0.18f, size.y * 0.18f, size.x * 0.18f, size.y * 0.18f);
        return b;
    }

    private static ColorBlock PressColors()
    {
        ColorBlock c = ColorBlock.defaultColorBlock;
        c.highlightedColor = new Color(0.95f, 0.95f, 0.95f);
        c.pressedColor = new Color(0.75f, 0.75f, 0.75f);
        c.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.6f);
        return c;
    }

    private static Sprite Rounded() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    private static Sprite Knob() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

    private static Sprite LoadSprite(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + name + ".png");
        if (s == null) Debug.LogWarning("[SALINLAHI] Mini Games: could not load sprite " + SpriteFolder + name + ".png");
        return s;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
