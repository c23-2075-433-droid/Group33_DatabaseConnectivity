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
//      then left alone, so hand edits survive a rebuild. (A prefab still drawn
//      with Unity's default rounded sprite is the old placeholder and is
//      replaced.) Use "Reset Mini Game Prefabs" to throw them away and start again.
//   4. Scenes/MiniGames.unity (selection + level select) and one gameplay
//      scene per game. Regenerated every run from the prefabs.
//   5. Build Settings - the four scenes are added if they are missing.
//
// The UI is drawn from SALINLAHI's own art - the wooden plates, boards, stars,
// padlock tiles, Rachel's plaque, the classroom paintings - plus the few
// pieces made for Mini Games in Assets/Sprites/MiniGames (see "Art" below and
// Docs/MiniGames.md).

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
                "and builds them again from the SALINLAHI art, then rebuilds the four scenes.", "Reset", "Cancel")) return;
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

        PrepareArt();
        List<string> needed = new List<string>(ReusedArt);
        foreach (Pic p in Pictures.Values) { needed.Add(p.sprite); needed.AddRange(p.frames); }
        SpriteImportFixer.Verify(needed, "Mini Games builder");

        MiniGameVocabulary vocab = BuildVocabulary();
        MiniGameCatalog catalog = EnsureCatalog();
        FillCatalogArt(catalog);

        if (resetPrefabs)
            foreach (string path in AllPrefabPaths) AssetDatabase.DeleteAsset(path);
        else
            DropPlaceholderPrefabs();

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
    // Art. Existing SALINLAHI sprites first (Assets/Sprites), then the few
    // pieces made for Mini Games (Assets/Sprites/MiniGames/...): the three
    // game covers, the card back and four icons from the Canva design
    // "SALINLAHI - Mini Games UI Assets", and adaptations of existing art
    // (a text-free OKAY plate, a parchment card face, blurred backdrops).
    // ------------------------------------------------------------------

    private const string MG = "MiniGames/";
    private const string ArtPlate = MG + "Buttons/mg_btn_plate";
    private const string ArtCardBack = MG + "Cards/mg_card_back";
    private const string ArtCardFace = MG + "Cards/mg_card_face";
    private const string ArtSpeaker = MG + "Icons/mg_icon_speaker";
    private const string ArtCheck = MG + "Icons/mg_icon_check";
    private const string ArtCross = MG + "Icons/mg_icon_cross";
    private const string ArtHint = MG + "Icons/mg_icon_hint";

    private static readonly Dictionary<MiniGameId, string> Covers = new Dictionary<MiniGameId, string>
    {
        { MiniGameId.HanapinMo, MG + "Illustrations/mg_cover_hanapin" },
        { MiniGameId.SabihinMo, MG + "Illustrations/mg_cover_sabihin" },
        { MiniGameId.HanapPares, MG + "Illustrations/mg_cover_pares" },
    };

    // Each scene's own backdrop and the soft copy shown behind its dialogs
    // ("dim" here means out of focus, never a colour wash - see MenuBlurBackdrop).
    private const string MenuBg = "menu_classroom_bg", MenuBgBlur = "menu_classroom_bg_blur";
    private const string HanapinBg = "school_background", HanapinBgBlur = MG + "Backgrounds/mg_school_background_blur";
    private const string SabihinBg = "park_background", SabihinBgBlur = MG + "Backgrounds/mg_park_background_blur";
    private const string ParesBg = "menu_room_bg", ParesBgBlur = MG + "Backgrounds/mg_menu_room_bg_blur";

    private static readonly string[] ReusedArt =
    {
        "btn_back", "btn_menu_round", "btn_okay", "btn_level_blank_leaf", "btn_level_locked", "ui_name_plate",
        "ui_status_plank", "ui_levels_board", "ui_results_panel", "ui_level_board", "ui_narration_panel", "ui_step",
        "ui_lock", "ui_star_on", "ui_star_off", "star_gold_mid", "star_grey_mid", "ui_summary_icon_gem", "mic_icon",
        MenuBg, MenuBgBlur, HanapinBg, SabihinBg, ParesBg,
    };

    // Text colours, taken from the art: the cream of the painted button
    // lettering, the dark bark of every outline, the gold of the stars.
    private static readonly Color Cream = new Color(1f, 0.95f, 0.82f);
    private static readonly Color Bark = new Color(0.29f, 0.16f, 0.07f);
    private static readonly Color Gold = new Color(1f, 0.8f, 0.26f);
    private static readonly Color Clear = new Color(1f, 1f, 1f, 0f);

    private static Font Display => LoadFont("Assets/Fonts/Fredoka/static/Fredoka-Bold.ttf");
    private static Font Body => LoadFont("Assets/Fonts/Fredoka/static/Fredoka-SemiBold.ttf");
    private static Font WordFont => LoadFont("Assets/Fonts/Vocabulary/LuckiestGuy-Regular.ttf");

    private static Font LoadFont(string path)
    {
        Font f = AssetDatabase.LoadAssetAtPath<Font>(path);
        return f != null ? f : UIFont.Get();
    }

    /// <summary>Import settings for the Mini Games sprites: sprite, no mipmaps, capped size, the plate 9-sliced.</summary>
    private static void PrepareArt()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites/MiniGames" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool isBackdrop = path.Contains("/Backgrounds/");
            Vector4 border = path.EndsWith("mg_btn_plate.png") ? new Vector4(70, 40, 70, 40) : Vector4.zero;
            int max = isBackdrop ? 512 : 512;
            bool alpha = !isBackdrop;
            if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single &&
                !ti.mipmapEnabled && ti.maxTextureSize == max && ti.spriteBorder == border &&
                ti.alphaIsTransparency == alpha) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = alpha;
            ti.maxTextureSize = max;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.spriteBorder = border;
            ti.SaveAndReimport();
        }

        // The levels board is stretched to a wide shelf, so its bamboo frame
        // and corner flowers are kept by 9-slicing. Nothing else draws it sliced.
        TextureImporter board = AssetImporter.GetAtPath(SpriteFolder + "ui_level_board.png") as TextureImporter;
        Vector4 boardBorder = new Vector4(170, 170, 170, 170);
        if (board != null && board.spriteBorder != boardBorder)
        {
            board.spriteBorder = boardBorder;
            board.SaveAndReimport();
        }
    }

    /// <summary>The covers become the games' icons, unless an icon was already chosen in the Inspector.</summary>
    private static void FillCatalogArt(MiniGameCatalog catalog)
    {
        bool dirty = false;
        foreach (MiniGameId id in MiniGameRules.AllGames)
        {
            MiniGameDefinition def = catalog.Get(id);
            if (def == null || def.icon != null) continue;
            def.icon = LoadSprite(Covers[id]);
            dirty = true;
        }
        if (dirty) EditorUtility.SetDirty(catalog);
    }

    /// <summary>
    /// A saved prefab still drawn with Unity's default rounded sprite is the old
    /// placeholder; it is replaced. One that has been given real art is kept.
    /// </summary>
    private static void DropPlaceholderPrefabs()
    {
        Sprite placeholder = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        foreach (string path in AllPrefabPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            foreach (Image img in prefab.GetComponentsInChildren<Image>(true))
                if (img.sprite == placeholder) { AssetDatabase.DeleteAsset(path); break; }
        }
    }

    private static readonly string[] AllPrefabPaths =
    {
        CardPrefabPath, LevelButtonPrefabPath, PictureChoicePrefabPath, MemoryCardPrefabPath,
        HudPrefabPath, PausePrefabPath, ResultsPrefabPath,
    };

    // ------------------------------------------------------------------
    // Scenes
    // ------------------------------------------------------------------

    private static void BuildMenuScene(MiniGameCatalog catalog)
    {
        Transform canvas = NewScene("MiniGames_Canvas", MenuBg);
        GameObject root = canvas.gameObject;
        MiniGamesMenuController menu = root.AddComponent<MiniGamesMenuController>();

        // --- games panel ---
        GameObject games = Stretch(Child(canvas, "GamesPanel"));
        Banner(games.transform, "TitleBanner", "MINI GAMES", Top(0, -112), new Vector2(860, 209), 78);
        menu.backToMainMenuButton = IconButton(games.transform, "BackButton", "btn_back", null, TopLeft(120, -108), new Vector2(150, 140));
        Image totalPlank = Art(games.transform, "TotalStars", "ui_status_plank", TopRight(-260, -110), new Vector2(440, 92));
        Art(totalPlank.transform, "Star", "ui_star_on", new PosInfo { anchor = new Vector2(0, 0.5f), pos = new Vector2(48, 2) }, new Vector2(58, 58));
        menu.totalStarsLabel = Label(totalPlank.transform, "Label", "Mini game stars: 0 / 45", 28, Cream, TextAnchor.MiddleCenter,
                                     Center(26, 2), new Vector2(350, 70), Body, true);

        GameObject cards = Child(games.transform, "Cards");
        Place(cards, Center(0, -95), new Vector2(1760, 760));
        HorizontalLayoutGroup cardRow = cards.AddComponent<HorizontalLayoutGroup>();
        cardRow.spacing = 70;
        cardRow.childAlignment = TextAnchor.MiddleCenter;
        cardRow.childControlWidth = cardRow.childControlHeight = false;
        cardRow.childForceExpandWidth = cardRow.childForceExpandHeight = false;
        menu.gamesPanel = games;
        menu.cardsContainer = cards.transform;
        menu.cardPrefab = PrefabComponent<MiniGameCardView>(CardPrefabPath, BuildCardPrefab);

        // --- levels panel ---
        GameObject levels = Stretch(Child(canvas, "LevelsPanel"));
        menu.levelsTitle = Banner(levels.transform, "TitleBanner", "Game", Top(0, -112), new Vector2(860, 209), 70);
        menu.backToGamesButton = IconButton(levels.transform, "BackButton", "btn_back", null, TopLeft(120, -108), new Vector2(150, 140));
        Image icon = Art(levels.transform, "GameIcon", null, TopLeft(330, -112), new Vector2(170, 176));
        menu.levelsIcon = icon;
        Image starPlank = Art(levels.transform, "GameStars", "ui_status_plank", TopRight(-230, -110), new Vector2(380, 92));
        Art(starPlank.transform, "Star", "ui_star_on", new PosInfo { anchor = new Vector2(0, 0.5f), pos = new Vector2(48, 2) }, new Vector2(58, 58));
        menu.levelsSubtitle = Label(starPlank.transform, "Label", "Stars: 0 / 15", 30, Cream, TextAnchor.MiddleCenter,
                                    Center(26, 2), new Vector2(290, 70), Body, true);

        Image board = Art(levels.transform, "Board", "ui_level_board", Center(0, -120), new Vector2(1800, 700), false);
        board.type = Image.Type.Sliced;
        GameObject row = Child(board.transform, "Levels");
        Place(row, Center(0, 10), new Vector2(1600, 470));
        HorizontalLayoutGroup levelRow = row.AddComponent<HorizontalLayoutGroup>();
        levelRow.spacing = 28;
        levelRow.childAlignment = TextAnchor.MiddleCenter;
        levelRow.childControlWidth = levelRow.childControlHeight = false;
        levelRow.childForceExpandWidth = levelRow.childForceExpandHeight = false;
        Label(levels.transform, "Hint", "Pindutin ang level para maglaro. Tap a padlock to see how to open it.", 30, Cream,
              TextAnchor.MiddleCenter, Bottom(0, 52), new Vector2(1600, 60), Body, true);
        menu.levelsPanel = levels;
        menu.levelsContainer = row.transform;
        menu.levelButtonPrefab = PrefabComponent<MiniGameLevelButton>(LevelButtonPrefabPath, BuildLevelButtonPrefab);

        // --- locked level popup ---
        GameObject popup = Stretch(Child(canvas, "LockedPopup"));
        Backdrop(popup.transform, LoadSprite(MenuBgBlur));
        Image box = DialogBox(popup.transform, new Vector2(900, 662));
        Art(box.transform, "Lock", "ui_lock", Center(0, 175), new Vector2(120, 156));
        menu.lockedMessage = Label(box.transform, "Message", "Locked", 38, Cream, TextAnchor.MiddleCenter, Center(0, -5), new Vector2(720, 170), Body, true);
        menu.lockedOkButton = IconButton(box.transform, "OkButton", "btn_okay", null, Center(0, -200), new Vector2(300, 116));
        menu.lockedPopup = popup;

        SaveScene(MenuScenePath);
    }

    private static void BuildHanapinScene(MiniGameCatalog catalog)
    {
        MiniGameDefinition def = catalog.Get(MiniGameId.HanapinMo);
        Transform canvas = NewScene("Hanapin_Canvas", HanapinBg);
        HanapinMoGame game = canvas.gameObject.AddComponent<HanapinMoGame>();
        game.game = MiniGameId.HanapinMo;

        GameObject area = Stretch(Child(canvas, "PlayArea"), 0, 0, 0, 170);

        // Teacher Rachel's plaque from Adventure Mode carries the instruction.
        Vector2 plaque = new Vector2(1240, 312);
        GameObject narration = Child(area.transform, "Narration");
        Place(narration, Top(110, -170), plaque);
        Image face = Art(narration.transform, "RachelPortrait", null, Center((UITheme.RingCentreX - 0.5f) * plaque.x,
                         (0.5f - UITheme.RingCentreY) * plaque.y), Vector2.one * UITheme.RingDiameter * plaque.x);
        face.sprite = RachelPortrait();
        face.enabled = face.sprite != null;
        Image panel = Art(narration.transform, "Plaque", "ui_narration_panel", Center(0, 0), plaque, false);
        Stretch(panel.gameObject);
        game.promptText = Label(narration.transform, "Prompt", "Listen, then tap the right picture!", 44, Cream, TextAnchor.MiddleCenter,
                                Center((0.25f + 0.95f) / 2f * plaque.x - plaque.x / 2f, 0), new Vector2(0.68f * plaque.x, 0.58f * plaque.y), Display, true);

        Button replay = IconButton(area.transform, "ReplayButton", "btn_level_blank_leaf", ArtSpeaker, TopLeft(205, -160), new Vector2(230, 213), 0.62f);
        Label(replay.transform, "Label", "Listen again", 28, Cream, TextAnchor.UpperCenter, Center(0, -132), new Vector2(260, 44), Display, true);
        replay.gameObject.AddComponent<UIPulse>().amount = 0.03f;
        game.replayButton = replay;

        GameObject choices = Child(area.transform, "Choices");
        Place(choices, Center(0, -150), new Vector2(1760, 470));
        HorizontalLayoutGroup row = choices.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 40;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        game.choicesContainer = (RectTransform)choices.transform;
        game.maxChoiceSize = 430f;
        game.choicePrefab = PrefabComponent<PictureChoiceButton>(PictureChoicePrefabPath, BuildPictureChoicePrefab);

        AddShared(game, canvas, HanapinBgBlur);
        SaveScene(SceneFolder + "/" + def.sceneName + ".unity");
    }

    private static void BuildSabihinScene(MiniGameCatalog catalog)
    {
        MiniGameDefinition def = catalog.Get(MiniGameId.SabihinMo);
        Transform canvas = NewScene("Sabihin_Canvas", SabihinBg);
        SabihinMoGame game = canvas.gameObject.AddComponent<SabihinMoGame>();
        game.game = MiniGameId.SabihinMo;

        GameObject area = Stretch(Child(canvas, "PlayArea"), 0, 0, 0, 170);

        // The picture on a parchment card, the same card as Hanap-Pares.
        Image frame = Art(area.transform, "PictureFrame", ArtCardFace, Center(-440, -10), new Vector2(640, 745), false);
        frame.gameObject.AddComponent<UIPopIn>();
        Image pic = Img(frame.transform, "Picture", Color.white, null);
        Stretch(pic.gameObject, 60, 60, 60, 60);
        pic.preserveAspect = true;
        pic.raycastTarget = false;
        MiniGamePictureView view = pic.gameObject.AddComponent<MiniGamePictureView>();
        view.image = pic;
        view.animate = true;
        game.picture = view;

        float x = 440;
        // Rachel's dark board holds the listening status and the word.
        // Positions below are inside the play area (910 tall, under the HUD).
        Image board = Art(area.transform, "StatusBoard", "ui_levels_board", Center(x, 205), new Vector2(680, 500), false);
        game.statusText = Label(board.transform, "Status", "Press the microphone and say the word!", 36, Cream, TextAnchor.MiddleCenter,
                                Center(0, 80), new Vector2(560, 150), Body, true);
        game.hintText = Label(board.transform, "Hint", "", 66, Gold, TextAnchor.MiddleCenter, Center(0, -80), new Vector2(640, 120), WordFont, true);
        game.answerText = Label(board.transform, "Answer", "", 52, Cream, TextAnchor.MiddleCenter, Center(0, -80), new Vector2(640, 170), WordFont, true);

        Image glow = Img(area.transform, "MicGlow", def.color, Knob());
        Place(glow.gameObject, Center(x, -150), new Vector2(320, 320));
        glow.raycastTarget = false;
        game.micGlow = glow;
        Button mic = IconButton(area.transform, "MicButton", "ui_step", "mic_icon", Center(x, -150), new Vector2(260, 209), 0.8f);
        mic.gameObject.AddComponent<UIPulse>().whileEnabled = glow;
        game.micButton = mic;

        game.hintButton = Plate(area.transform, "HintButton", "Hint", Center(x - 170, -375), new Vector2(300, 100), 34);
        Image bulb = Art(game.hintButton.transform, "Icon", ArtHint, new PosInfo { anchor = new Vector2(0, 0.5f), pos = new Vector2(4, 8) }, new Vector2(66, 76));
        bulb.transform.SetAsFirstSibling();
        game.hintButtonLabel = game.hintButton.GetComponentInChildren<Text>();
        game.skipButton = Plate(area.transform, "SkipButton", "Skip", Center(x + 170, -375), new Vector2(300, 100), 34);

        GameObject vcGO = new GameObject("VoiceCommand");
        VoiceCommand vc = vcGO.AddComponent<VoiceCommand>();
        vc.listenContinuously = true;   // restarts only while a word is armed - see SabihinMoGame
        game.recognizer = vc;

        AddShared(game, canvas, SabihinBgBlur);
        SaveScene(SceneFolder + "/" + def.sceneName + ".unity");
    }

    private static void BuildParesScene(MiniGameCatalog catalog)
    {
        MiniGameDefinition def = catalog.Get(MiniGameId.HanapPares);
        Transform canvas = NewScene("Pares_Canvas", ParesBg);
        HanapParesGame game = canvas.gameObject.AddComponent<HanapParesGame>();
        game.game = MiniGameId.HanapPares;

        GameObject boardGO = Stretch(Child(canvas, "Board"), 80, 140, 80, 190);
        GridLayoutGroup grid = boardGO.AddComponent<GridLayoutGroup>();
        grid.childAlignment = TextAnchor.MiddleCenter;
        game.board = (RectTransform)boardGO.transform;
        game.cardAspect = 407f / 474f;   // the card art's own shape
        game.cardPrefab = PrefabComponent<MemoryCardView>(MemoryCardPrefabPath, BuildMemoryCardPrefab);

        Image plank = Art(canvas, "Instructions", "ui_status_plank", Bottom(0, 68), new Vector2(1180, 104), false);
        game.matchText = Label(plank.transform, "MatchText", "Find each word and its picture!", 36, Cream, TextAnchor.MiddleCenter,
                               Center(0, 2), new Vector2(1080, 90), Body, true);

        AddShared(game, canvas, ParesBgBlur);
        SaveScene(SceneFolder + "/" + def.sceneName + ".unity");
    }

    /// <summary>HUD, pause menu, results, the "can't play this" box and the voice - every gameplay scene has them.</summary>
    private static void AddShared(MiniGameController game, Transform canvas, string blurSprite)
    {
        Sprite blur = LoadSprite(blurSprite);
        game.hud = InstancePrefab<MiniGameHUD>(HudPrefabPath, BuildHudPrefab, canvas);

        GameObject problem = Stretch(Child(canvas, "Problem"));
        Backdrop(problem.transform, blur);
        Image box = DialogBox(problem.transform, new Vector2(980, 720));
        game.problemText = Label(box.transform, "Message", "", 38, Cream, TextAnchor.MiddleCenter, Center(0, 50), new Vector2(800, 260), Body, true);
        game.problemBackButton = Plate(box.transform, "BackButton", "Back to levels", Center(0, -200), new Vector2(440, 116), 38);
        game.problemRoot = problem;

        game.pausePanel = InstancePrefab<MiniGamePausePanel>(PausePrefabPath, BuildPausePrefab, canvas);
        game.resultsPanel = InstancePrefab<MiniGameResultsPanel>(ResultsPrefabPath, BuildResultsPrefab, canvas);
        // The prefabs carry the menu's blurred classroom; each scene shows its own.
        foreach (Component panel in new Component[] { game.pausePanel, game.resultsPanel })
            foreach (Image img in panel.GetComponentsInChildren<Image>(true))
                if (img.name == "BackdropArt" && blur != null)
                {
                    img.sprite = blur;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(img);
                }

        GameObject audioGO = new GameObject("MiniGameAudio");
        audioGO.AddComponent<AudioSource>();
        game.voice = audioGO.AddComponent<MiniGameAudio>();
    }

    // ------------------------------------------------------------------
    // Prefabs. Built once; after that the saved prefab is used as it is.
    // ------------------------------------------------------------------

    private static void BuildCardPrefab(GameObject root)
    {
        Place(root, Center(0, 0), new Vector2(500, 740));
        Image hit = root.AddComponent<Image>();
        hit.color = Clear;   // the whole card takes the press
        MiniGameCardView v = root.AddComponent<MiniGameCardView>();
        root.AddComponent<UIPressScale>();
        UIPopIn pop = root.AddComponent<UIPopIn>();
        pop.staggerPerSibling = 0.1f;

        // The Canva cover: frame, title and picture in one illustration.
        v.icon = Art(root.transform, "Cover", null, Top(0, -250), new Vector2(484, 500));
        v.background = v.icon;
        v.tintBackground = false;
        Button cardButton = root.AddComponent<Button>();
        cardButton.targetGraphic = v.icon;
        cardButton.colors = PressColors();
        v.cardButton = cardButton;

        Image plank = Art(root.transform, "DescriptionPlank", "ui_status_plank", Top(0, -572), new Vector2(490, 128), false);
        v.description = Label(plank.transform, "Description", "", 28, Cream, TextAnchor.MiddleCenter, Center(0, 2), new Vector2(430, 104), Body, true);

        Image starPlank = Art(root.transform, "StarsPlank", "ui_status_plank", Top(0, -690), new Vector2(260, 74), false);
        v.starIcon = Art(starPlank.transform, "StarIcon", "ui_star_on", Center(-62, 2), new Vector2(52, 52));
        v.starsLabel = Label(starPlank.transform, "Stars", "0 / 15", 32, Cream, TextAnchor.MiddleLeft, Center(48, 2), new Vector2(140, 60), Display, true);
    }

    private static void BuildLevelButtonPrefab(GameObject root)
    {
        Place(root, Center(0, 0), new Vector2(290, 450));
        Image hit = root.AddComponent<Image>();
        hit.color = Clear;
        MiniGameLevelButton v = root.AddComponent<MiniGameLevelButton>();
        root.AddComponent<UIPressScale>();
        root.AddComponent<UIPopIn>().staggerPerSibling = 0.06f;

        Image tile = Art(root.transform, "Tile", "btn_level_blank_leaf", Top(0, -125), new Vector2(262, 243), false);
        Button b = root.AddComponent<Button>();
        b.targetGraphic = tile;
        b.colors = PressColors();
        v.button = b;
        v.background = tile;
        v.tintBackground = false;
        v.openSprite = LoadSprite("btn_level_blank_leaf");
        v.lockedSprite = LoadSprite("btn_level_locked");
        v.levelDigit = Label(tile.transform, "Digit", "1", 120, Cream, TextAnchor.MiddleCenter, Center(-6, -10), new Vector2(220, 170), WordFont, true);
        Outline o = v.levelDigit.GetComponent<Outline>();
        if (o != null) o.effectDistance = new Vector2(4, -4);

        GameObject perfect = Art(tile.transform, "Perfect", "star_gold_mid", new PosInfo { anchor = new Vector2(1, 1), pos = new Vector2(-14, -18) }, new Vector2(76, 73)).gameObject;
        perfect.transform.localRotation = Quaternion.Euler(0, 0, -14);
        v.perfectMark = perfect;

        v.levelNumber = Label(root.transform, "Level", "Level 1", 36, Gold, TextAnchor.MiddleCenter, Top(0, -275), new Vector2(280, 46), Display, true);
        v.poolLabel = Label(root.transform, "Pool", "Bahay", 28, Cream, TextAnchor.UpperCenter, Top(0, -340), new Vector2(285, 90), Body, true);
        v.stars = StarRow(root.transform, "Stars", Bottom(0, 28), 62, 6, "ui_star_on", "ui_star_off");
    }

    private static void BuildPictureChoicePrefab(GameObject root)
    {
        Place(root, Center(0, 0), new Vector2(400, 400));
        Image hit = root.AddComponent<Image>();
        hit.color = Clear;
        root.AddComponent<LayoutElement>();
        PictureChoiceButton v = root.AddComponent<PictureChoiceButton>();
        Button b = root.AddComponent<Button>();
        b.colors = PressColors();
        v.button = b;
        // The card tints and shakes; the button is the root so a layout group can place it.
        Image card = Art(root.transform, "Frame", ArtCardFace, Center(0, 0), new Vector2(400, 400), false);
        Stretch(card.gameObject);
        card.gameObject.AddComponent<UIPopIn>().staggerPerSibling = 0f;
        b.targetGraphic = card;
        v.frame = card;
        v.normalColor = Color.white;
        v.correctColor = new Color(0.72f, 1f, 0.6f);
        v.wrongColor = new Color(1f, 0.74f, 0.6f);
        Image pic = Img(card.transform, "Picture", Color.white, null);
        Stretch(pic.gameObject, 40, 74, 40, 40);
        pic.raycastTarget = false;
        MiniGamePictureView view = pic.gameObject.AddComponent<MiniGamePictureView>();
        view.image = pic;
        v.picture = view;
        v.caption = Label(card.transform, "Caption", "", 42, Bark, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 48),
                          new Vector2(360, 64), new Vector2(0.5f, 0.5f), WordFont);
        v.correctMark = Art(card.transform, "Correct", ArtCheck, new PosInfo { anchor = new Vector2(1, 1), pos = new Vector2(-30, -30) }, new Vector2(120, 120)).gameObject;
        v.correctMark.AddComponent<UIPopIn>().startScale = 0.2f;
        v.wrongMark = Art(card.transform, "Wrong", ArtCross, new PosInfo { anchor = new Vector2(1, 1), pos = new Vector2(-30, -30) }, new Vector2(104, 115)).gameObject;
        v.wrongMark.AddComponent<UIPopIn>().startScale = 0.2f;
    }

    private static void BuildMemoryCardPrefab(GameObject root)
    {
        Place(root, Center(0, 0), new Vector2(240, 280));
        Image hit = root.AddComponent<Image>();
        hit.color = Clear;   // invisible, takes the tap
        Button b = root.AddComponent<Button>();
        b.targetGraphic = hit;
        MemoryCardView v = root.AddComponent<MemoryCardView>();
        v.button = b;

        Image back = Art(root.transform, "Back", ArtCardBack, Center(0, 0), new Vector2(240, 280), false);
        Stretch(back.gameObject);
        v.back = back;
        v.tintBack = false;

        GameObject face = Stretch(Child(root.transform, "Face"));
        Image faceBg = Art(face.transform, "Background", ArtCardFace, Center(0, 0), new Vector2(240, 280), false);
        Stretch(faceBg.gameObject);
        v.face = face;
        v.faceBackground = faceBg;
        v.faceColor = Color.white;
        v.matchedColor = new Color(0.72f, 1f, 0.6f);
        Image pic = Img(face.transform, "Picture", Color.white, null);
        Stretch(pic.gameObject, 22, 22, 22, 22);
        pic.raycastTarget = false;
        MiniGamePictureView view = pic.gameObject.AddComponent<MiniGamePictureView>();
        view.image = pic;
        v.picture = view;
        Text word = Label(face.transform, "Word", "WORD", 56, Bark, TextAnchor.MiddleCenter, Center(0, 0), new Vector2(220, 260), WordFont);
        Stretch(word.gameObject, 18, 18, 18, 18);
        word.resizeTextForBestFit = true;
        word.resizeTextMinSize = 18;
        word.resizeTextMaxSize = 60;
        v.wordText = word;
    }

    private static void BuildHudPrefab(GameObject root)
    {
        Anchor(root, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 170));
        Image header = root.AddComponent<Image>();
        header.color = Clear;
        header.raycastTarget = false;
        MiniGameHUD v = root.AddComponent<MiniGameHUD>();
        v.header = header;
        v.tintHeader = false;

        Image titlePlank = Art(root.transform, "TitlePlank", "ui_status_plank", new PosInfo { anchor = new Vector2(0, 0.5f), pos = new Vector2(330, 0) }, new Vector2(600, 126), false);
        v.title = Label(titlePlank.transform, "Title", "Game", 44, Cream, TextAnchor.MiddleCenter, Center(0, 18), new Vector2(540, 56), Display, true);
        v.levelLabel = Label(titlePlank.transform, "Level", "Level 1", 26, Gold, TextAnchor.MiddleCenter, Center(0, -28), new Vector2(540, 38), Body, true);

        Image progressPlank = Art(root.transform, "ProgressPlank", "ui_status_plank", Center(90, 0), new Vector2(430, 92), false);
        v.progressLabel = Label(progressPlank.transform, "Progress", "", 34, Cream, TextAnchor.MiddleCenter, Center(0, 2), new Vector2(390, 70), Display, true);

        Image scorePlank = Art(root.transform, "ScorePlank", "ui_status_plank", new PosInfo { anchor = new Vector2(1, 0.5f), pos = new Vector2(-350, 0) }, new Vector2(300, 92), false);
        Art(scorePlank.transform, "Gem", "ui_summary_icon_gem", new PosInfo { anchor = new Vector2(0, 0.5f), pos = new Vector2(46, 2) }, new Vector2(62, 62));
        v.scoreLabel = Label(scorePlank.transform, "Score", "0 pts", 34, Cream, TextAnchor.MiddleCenter, Center(30, 2), new Vector2(200, 70), Display, true);

        // Adventure Mode's round menu button opens the pause menu here too.
        v.pauseButton = IconButton(root.transform, "PauseButton", "btn_menu_round", null,
                                   new PosInfo { anchor = new Vector2(1, 0.5f), pos = new Vector2(-110, 0) }, new Vector2(122, 125));
    }

    private static void BuildPausePrefab(GameObject root)
    {
        Stretch(root);
        MiniGamePausePanel v = root.AddComponent<MiniGamePausePanel>();
        GameObject panel = Stretch(Child(root.transform, "Panel"));
        Backdrop(panel.transform, LoadSprite(MenuBgBlur));
        Image box = DialogBox(panel.transform, new Vector2(900, 720));
        Image plank = Art(box.transform, "TitlePlank", "ui_status_plank", Top(0, -105), new Vector2(520, 106), false);
        Label(plank.transform, "Title", "Paused", 56, Cream, TextAnchor.MiddleCenter, Center(0, 2), new Vector2(480, 90), Display, true);
        v.resumeButton = Plate(box.transform, "ResumeButton", "Resume", Center(0, 40), new Vector2(520, 124), 44);
        v.restartButton = Plate(box.transform, "RestartButton", "Restart", Center(0, -95), new Vector2(520, 124), 44);
        v.levelSelectButton = Plate(box.transform, "LevelSelectButton", "Level Selection", Center(0, -230), new Vector2(520, 124), 40);
        v.root = panel;

        GameObject confirm = Stretch(Child(root.transform, "Confirm"));
        Image blocker = Img(confirm.transform, "Blocker", Clear, null, true);   // nothing behind can be pressed
        blocker.raycastTarget = true;
        Image cbox = DialogBox(confirm.transform, new Vector2(960, 706));
        v.confirmMessage = Label(cbox.transform, "Message", "Are you sure?", 40, Cream, TextAnchor.MiddleCenter, Center(0, 60), new Vector2(780, 200), Body, true);
        v.confirmYesButton = Plate(cbox.transform, "YesButton", "Yes", Center(-200, -170), new Vector2(300, 116), 42);
        v.confirmNoButton = Plate(cbox.transform, "NoButton", "No, keep playing", Center(170, -170), new Vector2(400, 116), 34);
        v.confirmRoot = confirm;
    }

    private static void BuildResultsPrefab(GameObject root)
    {
        Stretch(root);
        MiniGameResultsPanel v = root.AddComponent<MiniGameResultsPanel>();
        GameObject panel = Stretch(Child(root.transform, "Panel"));
        Backdrop(panel.transform, LoadSprite(MenuBgBlur));
        Image box = Art(panel.transform, "Box", "ui_results_panel", Center(0, -55), new Vector2(1250, 977), false);
        box.raycastTarget = true;
        box.gameObject.AddComponent<UIPopIn>().startScale = 0.85f;
        Transform b = box.transform;

        Image banner = Art(b, "HeadlinePlank", "ui_name_plate", Top(0, 0), new Vector2(760, 184), false);
        v.headline = Label(banner.transform, "Headline", "Great job!", 62, Cream, TextAnchor.MiddleCenter, Center(40, 0), new Vector2(680, 110), Display, true);
        v.gameAndLevel = Label(b, "GameAndLevel", "Game - Level 1", 32, Gold, TextAnchor.MiddleCenter, Top(0, -150), new Vector2(1000, 50), Display, true);
        v.stars = StarRow(b, "Stars", Top(0, -270), 150, 28, "star_gold_mid", "star_grey_mid");
        for (int i = 0; i < v.stars.stars.Length; i++)
        {
            UIPopIn pop = v.stars.stars[i].gameObject.AddComponent<UIPopIn>();
            pop.delay = 0.25f + 0.2f * i;
            pop.startScale = 0f;
            pop.duration = 0.35f;
        }
        v.encouragement = Label(b, "Encouragement", "", 32, Cream, TextAnchor.MiddleCenter, Top(0, -395), new Vector2(1000, 90), Body, true);
        v.correctLabel = Label(b, "Correct", "Correct answers: 0", 32, Cream, TextAnchor.MiddleLeft, Top(-250, -480), new Vector2(480, 50), Body, true);
        v.incorrectLabel = Label(b, "Incorrect", "Incorrect tries: 0", 32, Cream, TextAnchor.MiddleLeft, Top(-250, -535), new Vector2(480, 50), Body, true);
        v.accuracyLabel = Label(b, "Accuracy", "Accuracy: 0%", 32, Cream, TextAnchor.UpperLeft, Top(-250, -610), new Vector2(480, 90), Body, true);
        v.pointsLabel = Label(b, "Points", "Points: 0", 32, Cream, TextAnchor.MiddleLeft, Top(270, -480), new Vector2(480, 50), Body, true);
        v.bestLabel = Label(b, "Best", "Best score: 0", 32, Cream, TextAnchor.MiddleLeft, Top(270, -535), new Vector2(480, 50), Body, true);
        v.unlockedLabel = Label(b, "Unlocked", "", 36, Gold, TextAnchor.MiddleCenter, Top(0, -690), new Vector2(1000, 60), Display, true);
        v.unlockedLabel.gameObject.AddComponent<UIPopIn>().delay = 0.9f;

        GameObject buttons = Child(b, "Buttons");
        Place(buttons, Bottom(0, 140), new Vector2(1120, 110));
        HorizontalLayoutGroup row = buttons.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 16;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        v.playAgainButton = Plate(buttons.transform, "PlayAgainButton", "Play Again", Center(0, 0), new Vector2(270, 104), 30);
        v.nextLevelButton = Plate(buttons.transform, "NextLevelButton", "Next Level", Center(0, 0), new Vector2(270, 104), 30);
        v.levelSelectButton = Plate(buttons.transform, "LevelSelectButton", "Level Selection", Center(0, 0), new Vector2(270, 104), 26);
        v.gamesMenuButton = Plate(buttons.transform, "GamesMenuButton", "Mini Games Menu", Center(0, 0), new Vector2(270, 104), 25);
        v.root = panel;
    }

    private static MiniGameStars StarRow(Transform parent, string name, PosInfo pos, float size, float spacing, string on, string off)
    {
        GameObject row = Child(parent, name);
        Place(row, pos, new Vector2(size * 3 + spacing * 2, size));
        HorizontalLayoutGroup h = row.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = false;
        MiniGameStars stars = row.AddComponent<MiniGameStars>();
        stars.starOn = LoadSprite(on);
        stars.starOff = LoadSprite(off);
        stars.stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            Image s = Img(row.transform, "Star" + (i + 1), Color.white, stars.starOff);
            s.preserveAspect = true;
            s.raycastTarget = false;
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

    private static Transform NewScene(string canvasName, string background)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camGO = new GameObject("Main Camera");
        Camera cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Bark;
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

        // The painting fills the screen at any shape, cropped rather than squashed.
        GameObject bg = Stretch(Child(canvasGO.transform, "Background"));
        Image page = Img(bg.transform, "Art", Color.white, LoadSprite(background));
        page.raycastTarget = false;
        Envelope(page);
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

    /// <summary>Any Text left without a font gets the game's. Prefab instances are left to their prefab.</summary>
    private static void ApplyFontEverywhere(GameObject root, bool skipPrefabInstances = false)
    {
        Font font = UIFont.Get();
        foreach (Text t in root.GetComponentsInChildren<Text>(true))
        {
            if (skipPrefabInstances && PrefabUtility.IsPartOfPrefabInstance(t)) continue;
            if (t.font == null) t.font = font;
        }
    }

    private static Sprite RachelPortrait()
    {
        UITheme theme = Resources.Load<UITheme>(UITheme.ResourcePath);
        if (theme != null && theme.rachelPortrait != null) return theme.rachelPortrait;
        return LoadSprite("char_rachel_idle");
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
        if (stretch) Stretch(go);
        return img;
    }

    /// <summary>A picture from Assets/Sprites, drawn whole. Never takes a tap unless told to.</summary>
    private static Image Art(Transform parent, string name, string sprite, PosInfo p, Vector2 size, bool preserveAspect = true)
    {
        Image img = Img(parent, name, Color.white, string.IsNullOrEmpty(sprite) ? null : LoadSprite(sprite));
        Place(img.gameObject, p, size);
        img.preserveAspect = preserveAspect;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Scales a stretched Image's own object to cover its parent at the sprite's shape.</summary>
    private static void Envelope(Image img)
    {
        Stretch(img.gameObject);
        AspectRatioFitter fit = img.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = img.sprite != null ? img.sprite.rect.width / img.sprite.rect.height : 16f / 9f;
    }

    /// <summary>The screen behind a dialog, out of focus. It also swallows every tap meant for what is behind.</summary>
    private static void Backdrop(Transform parent, Sprite blurred)
    {
        GameObject holder = Stretch(Child(parent, "Backdrop"));
        holder.transform.SetAsFirstSibling();
        Image img = Img(holder.transform, "BackdropArt", Color.white, blurred);
        img.raycastTarget = true;
        Envelope(img);
        // All blur twins are 16:9, whichever scene swaps its own in.
        img.GetComponent<AspectRatioFitter>().aspectRatio = 16f / 9f;
    }

    /// <summary>The plain dark wooden board (art 1317x968), for every message box.</summary>
    private static Image DialogBox(Transform parent, Vector2 size)
    {
        Image box = Art(parent, "Box", "ui_levels_board", Center(0, -10), size, false);
        box.raycastTarget = true;
        box.gameObject.AddComponent<UIPopIn>().startScale = 0.85f;
        return box;
    }

    /// <summary>A wooden name plate with a title painted on it, the way the art letters its own banners.</summary>
    private static Text Banner(Transform parent, string name, string text, PosInfo p, Vector2 size, int fontSize)
    {
        Image plate = Art(parent, name, "ui_name_plate", p, size, false);
        return Label(plate.transform, "Text", text, fontSize, Cream, TextAnchor.MiddleCenter, Center(size.x * 0.05f, 0), new Vector2(size.x * 0.78f, size.y * 0.6f), Display, true);
    }

    private static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align, PosInfo p, Vector2 box,
                              Font font = null, bool outline = false)
    {
        return Label(parent, name, text, size, color, align, p.anchor, p.pos, box, new Vector2(0.5f, 0.5f), font, outline);
    }

    private static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align,
                              Vector2 anchor, Vector2 pos, Vector2 box, Vector2 pivot, Font font = null, bool outline = false)
    {
        GameObject go = Child(parent, name);
        Anchor(go, anchor, anchor, pivot, pos, box);
        Text t = go.AddComponent<Text>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.font = font != null ? font : Body;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = true;
        t.raycastTarget = false;
        if (outline)
        {
            // The dark keyline every painted letter in the art has.
            Outline o = go.AddComponent<Outline>();
            o.effectColor = Bark;
            o.effectDistance = new Vector2(2.5f, -2.5f);
        }
        return t;
    }

    /// <summary>The orange wooden plate of OKAY/CANCEL, without its painted word, so any label fits.</summary>
    private static Button Plate(Transform parent, string name, string label, PosInfo p, Vector2 size, int fontSize)
    {
        GameObject go = Child(parent, name);
        Place(go, p, size);
        Image img = go.AddComponent<Image>();
        img.sprite = LoadSprite(ArtPlate);
        img.type = Image.Type.Sliced;
        Button b = go.AddComponent<Button>();
        b.targetGraphic = img;
        b.colors = PressColors();
        go.AddComponent<UIPressScale>();
        Text t = Label(go.transform, "Label", label, fontSize, Cream, TextAnchor.MiddleCenter, Center(0, 0), size, Display, true);
        Stretch(t.gameObject, 36, 14, 36, 22);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 16;
        t.resizeTextMaxSize = fontSize;
        return b;
    }

    /// <summary>A button that is a picture (back arrow, menu disc, OKAY), optionally with an icon laid on it.</summary>
    private static Button IconButton(Transform parent, string name, string background, string icon, PosInfo p, Vector2 size, float iconFraction = 0.6f)
    {
        GameObject go = Child(parent, name);
        Place(go, p, size);
        Image img = go.AddComponent<Image>();
        img.sprite = LoadSprite(background);
        img.preserveAspect = true;
        Button b = go.AddComponent<Button>();
        b.targetGraphic = img;
        b.colors = PressColors();
        go.AddComponent<UIPressScale>();
        if (!string.IsNullOrEmpty(icon))
        {
            Image i = Art(go.transform, "Icon", icon, Center(0, 0), size * iconFraction);
            i.raycastTarget = false;
        }
        return b;
    }

    private static ColorBlock PressColors()
    {
        ColorBlock c = ColorBlock.defaultColorBlock;
        c.highlightedColor = new Color(1f, 0.97f, 0.9f);
        c.pressedColor = new Color(0.85f, 0.8f, 0.72f);
        c.disabledColor = new Color(0.86f, 0.83f, 0.78f, 1f);   // opaque: an answered card must not turn see-through
        return c;
    }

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
