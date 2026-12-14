using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// The save file: every profile on this device, and which one is playing.
///
/// Progress used to live in PlayerPrefs under one key per thing remembered -
/// SALINLAHI_Nickname, SALINLAHI_HighestUnlockedStep, SALINLAHI_Stars_&lt;scene&gt;.
/// That was fine while there was one unnamed player, but it cannot hold a
/// second child's record, and it has nowhere to keep a player id. So the whole
/// lot moved into one JSON file written to Application.persistentDataPath,
/// which on Android is inside the app's own private storage.
///
/// An existing save is NOT thrown away. The first time this runs on a device
/// that has played before, the old PlayerPrefs values are read once and become
/// profile one, keeping the nickname, the journey progress and every scene's
/// stars. See Migrate().
///
/// Ten profiles, which is a classroom's worth of children taking turns on one
/// tablet rather than one family's. The board has three painted rows to show
/// them in, so the list is scrolled past those rows rather than cut down to
/// them - see SlotListScroller. The cap is still a real one: every profile is
/// a save file's worth of stars, words and points, and a list nobody can reach
/// the bottom of is not a feature.
///
/// Nothing here needs a GameObject - it is a file and a list - so it is static
/// for the same reason RunScore and VocabularyMemory are.
/// </summary>
public static class PlayerProfileStore
{
    /// <summary>How many children can share one copy of the game. More than
    /// the board has painted rows for, which is what the scroll bar is for.</summary>
    public const int MaxProfiles = 10;

    /// <summary>Longest nickname kept - NicknameRules.MaxLength, named here
    /// because the profile board and the menu both ask the store.</summary>
    public const int MaxNicknameLength = NicknameRules.MaxLength;

    /// <summary>Most stars one scene can be worth - LevelProgress.MaxStars,
    /// which is what awards them. Named here because this class is where a
    /// figure read from the save file is checked against it.</summary>
    public const int MaxStarsPerScene = LevelProgress.MaxStars;

    private const string FileName = "players.json";
    // 1 -> 2: Bahay's sixth scene, designed but never built, was taken off
    // JourneyMap, so every step index after it moved down by one and a saved
    // position written against the old map now names the wrong step. See
    // MigrateStepNumbering.
    private const int CurrentVersion = 2;

    /// <summary>The index the dropped Bahay scene held on the old map.</summary>
    private const int DroppedStep = 6;

    // The PlayerPrefs keys this replaces. Read once by Migrate(), never written.
    private const string LegacyNicknameKey = "SALINLAHI_Nickname";
    private const string LegacyStepKey = "SALINLAHI_HighestUnlockedStep";
    private const string LegacyLevelKey = "SALINLAHI_HighestUnlockedLevel";
    private const string LegacyStarsPrefix = "SALINLAHI_Stars_";
    private const string MigratedKey = "SALINLAHI_ProfilesMigrated";

    [Serializable]
    private class Book
    {
        public int version = CurrentVersion;
        public string activePlayerId = "";

        /// <summary>This copy of the game, named once. See DeviceId.</summary>
        public string deviceId = "";

        public List<PlayerProfile> players = new List<PlayerProfile>();
    }

    private static Book book;

    private static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);
    private static string BackupPath => Path + ".bak";

    /// <summary>The book in a file, or null if it is missing, empty or not valid JSON.</summary>
    private static Book TryRead(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json)) return null;
            Book read = JsonUtility.FromJson<Book>(json);
            return read != null && read.players != null ? read : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("PlayerProfileStore: could not read " + path + " - " + e.Message);
            return null;
        }
    }

    // ---------- reading ----------

    /// <summary>
    /// The profile playing right now. Never null: a device with no save yet
    /// gets a blank one, so progress recorded before the child has been asked
    /// their name still has somewhere to go. Its nickname is empty until they
    /// answer, which is how the menu knows to ask - see NicknameManager.HasNickname.
    /// </summary>
    public static PlayerProfile Active
    {
        get
        {
            Load();
            PlayerProfile found = Find(book.activePlayerId);
            if (found != null) return found;
            if (book.players.Count > 0)
            {
                book.activePlayerId = book.players[0].playerId;
                Save();
                return book.players[0];
            }
            return Create("");
        }
    }

    /// <summary>Every profile on this device, oldest first.</summary>
    public static IList<PlayerProfile> All
    {
        get { Load(); return book.players.AsReadOnly(); }
    }

    /// <summary>True once at least one profile carries a name the child chose.</summary>
    public static bool HasNamedProfile
    {
        get
        {
            Load();
            foreach (PlayerProfile p in book.players)
            {
                if (!string.IsNullOrWhiteSpace(p.nickname)) return true;
            }
            return false;
        }
    }

    public static bool CanCreate
    {
        get { Load(); return book.players.Count < MaxProfiles; }
    }

    /// <summary>
    /// Every nickname already spoken for on this device, in no order and with
    /// the unnamed profiles left out.
    ///
    /// This is what makes the nickname check work with the tablet in flight
    /// mode, which is the case that matters most: two children taking turns on
    /// one copy of the game are the likeliest pair to pick the same name, and
    /// they are also the pair a server check cannot help - the first child's
    /// name does not exist anywhere outside this file until they finish a
    /// scene. NicknameAvailability asks this before it asks Supabase anything.
    /// </summary>
    public static List<string> NicknamesInUse()
    {
        Load();
        List<string> names = new List<string>();
        foreach (PlayerProfile p in book.players)
        {
            if (!string.IsNullOrWhiteSpace(p.nickname)) names.Add(p.nickname);
        }
        return names;
    }

    /// <summary>
    /// A UUID for this installation, made the first time it is asked for.
    ///
    /// It is what a nickname claim is filed under, so that the device which
    /// claimed a name is allowed to go on using it - a child renaming their
    /// profile from Kylo to Rachel and back again must not be told that Kylo
    /// is taken by the row they put there themselves. A profile's own id would
    /// be the obvious thing to use and cannot be: the name is settled before
    /// the profile it belongs to exists, and a rename happens on whichever
    /// profile the board has chosen rather than on the playing one.
    ///
    /// Deliberately random rather than anything the device already knows about
    /// itself. SystemInfo.deviceUniqueIdentifier would also be stable, and
    /// would also follow the child to every other app that asks for it; this
    /// one means nothing anywhere else and goes away with the save file.
    /// </summary>
    public static string DeviceId
    {
        get
        {
            Load();
            if (!NicknameRules.IsValidPlayerId(book.deviceId))
            {
                book.deviceId = Guid.NewGuid().ToString();
                Save();
            }
            return book.deviceId;
        }
    }

    private static PlayerProfile Find(string playerId)
    {
        if (string.IsNullOrEmpty(playerId)) return null;
        foreach (PlayerProfile p in book.players)
        {
            if (p.playerId == playerId) return p;
        }
        return null;
    }

    // ---------- changing ----------

    /// <summary>
    /// Makes a profile and switches to it. The id is a fresh UUID and is the
    /// one thing about a profile that never changes - not the nickname, which
    /// is exactly why the nickname is not the identity.
    /// </summary>
    public static PlayerProfile Create(string nickname)
    {
        Load();
        PlayerProfile profile = new PlayerProfile
        {
            playerId = Guid.NewGuid().ToString(),
            nickname = Clean(nickname),
            createdAt = Now(),
            lastPlayedAt = Now(),
        };
        book.players.Add(profile);
        book.activePlayerId = profile.playerId;
        Save();
        return profile;
    }

    /// <summary>
    /// Renames a profile. Points, stars, levels and words are untouched: they
    /// hang off the player id, and the id is not what changed.
    /// </summary>
    public static void Rename(PlayerProfile profile, string nickname)
    {
        if (profile == null) return;
        Load();
        profile.nickname = Clean(nickname);
        Save();
    }

    public static void SetActive(PlayerProfile profile)
    {
        if (profile == null) return;
        Load();
        book.activePlayerId = profile.playerId;
        profile.lastPlayedAt = Now();
        Save();
    }

    /// <summary>
    /// Forgets a profile and everything it had played. The leaderboard row it
    /// made is left alone: it belongs to the child, not to this install, and
    /// deleting it from here would mean trusting the client to delete other
    /// people's rows too.
    /// </summary>
    public static void Delete(PlayerProfile profile)
    {
        if (profile == null) return;
        Load();
        book.players.Remove(profile);
        if (book.activePlayerId == profile.playerId)
        {
            book.activePlayerId = book.players.Count > 0 ? book.players[0].playerId : "";
        }
        Save();
    }

    // ---------- what the game records ----------

    /// <summary>Best rating a scene has been finished with, 0 if never.</summary>
    public static int StarsFor(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return 0;
        foreach (SceneStars entry in Active.sceneStars)
        {
            if (entry.scene == sceneName) return entry.stars;
        }
        return 0;
    }

    /// <summary>Keeps the best run rather than the last. Returns true if this
    /// actually raised the rating, which is what makes it worth saving.</summary>
    public static bool RecordStars(string sceneName, int stars)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;

        // Clamped here as well as in LevelProgress, which is the only caller
        // today. A public method that writes to the save file should not be
        // relying on its callers to have checked.
        stars = stars < 0 ? 0 : (stars > MaxStarsPerScene ? MaxStarsPerScene : stars);

        PlayerProfile profile = Active;
        foreach (SceneStars entry in profile.sceneStars)
        {
            if (entry.scene != sceneName) continue;
            if (stars <= entry.stars) return false;
            entry.stars = stars;
            Save();
            return true;
        }
        profile.sceneStars.Add(new SceneStars { scene = sceneName, stars = stars });
        Save();
        return true;
    }

    public static void MarkSceneComplete(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        PlayerProfile profile = Active;
        if (profile.completedScenes.Contains(sceneName)) return;
        profile.completedScenes.Add(sceneName);
        Save();
    }

    /// <summary>
    /// Adds one finished run to the running totals: the points it scored and
    /// the words that were said correctly. Called once per level, by
    /// SessionScoreTracker, at the same moment the result is saved.
    /// </summary>
    public static void RecordRun(int points, IEnumerable<string> wordsPractised)
    {
        PlayerProfile profile = Active;
        if (points > 0) profile.totalPoints += points;
        AddWords(profile, wordsPractised);
        profile.lastPlayedAt = Now();
        Save();
    }

    /// <summary>
    /// Adds words to the learning record without touching points. Called when
    /// a single scene is finished (RunScoreCounter), so the Almanac and the
    /// mini games see a word as soon as the Words Learned board has told the
    /// child they learned it. Saves only if something was actually new.
    /// </summary>
    public static void RecordWordsLearned(IEnumerable<string> words)
    {
        PlayerProfile profile = Active;
        if (AddWords(profile, words) > 0) Save();
    }

    private static int AddWords(PlayerProfile profile, IEnumerable<string> words)
    {
        if (words == null) return 0;
        int added = 0;
        foreach (string word in words)
        {
            if (string.IsNullOrWhiteSpace(word)) continue;
            string trimmed = word.Trim();
            bool seen = false;
            foreach (string known in profile.wordsLearned)
            {
                if (string.Equals(known, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    seen = true;
                    break;
                }
            }
            if (!seen) { profile.wordsLearned.Add(trimmed); added++; }
        }
        return added;
    }

    /// <summary>
    /// Records one finished play of a mini game level, keeping the best of
    /// every figure (see MiniGameRecords.Merge), and saves straight away so a
    /// result survives the app being closed on the results screen.
    ///
    /// Touches nothing but miniGames: not totalPoints, not sceneStars, not
    /// wordsLearned. Mini game points stay off the leaderboard, and practising
    /// a word in a mini game is not the same as having learned it in the story.
    /// </summary>
    public static MiniGameMergeResult RecordMiniGame(string game, int level, int score, int stars, int accuracy)
    {
        if (string.IsNullOrWhiteSpace(game) || level < 1) return new MiniGameMergeResult();
        PlayerProfile profile = Active;
        MiniGameScore entry = MiniGameRecords.Find(profile.miniGames, game, level);
        if (entry == null)
        {
            entry = new MiniGameScore { game = game, level = level };
            profile.miniGames.Add(entry);
        }
        MiniGameMergeResult result = MiniGameRecords.Merge(entry, score, stars, accuracy);
        profile.lastPlayedAt = Now();
        Save();
        return result;
    }

    /// <summary>A mini game level's record on the playing profile, or null if it has never been finished.</summary>
    public static MiniGameScore MiniGameRecord(string game, int level)
    {
        return MiniGameRecords.Find(Active.miniGames, game, level);
    }

    /// <summary>Notes that a discovered word has been opened in the Almanac
    /// (AlmanacCatalog.MarkSeen). Touches nothing but almanacEntries.</summary>
    public static void UnlockAlmanacEntry(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        PlayerProfile profile = Active;
        if (profile.almanacEntries.Contains(key)) return;
        profile.almanacEntries.Add(key);
        Save();
    }

    // ---------- the file ----------

    /// <summary>Writes the file. Public because the leaderboard client changes
    /// a profile's sync bookkeeping and has to be able to keep it.</summary>
    public static void Save()
    {
        if (book == null) return;
        try
        {
            // Written whole to a side file first and then swapped in, keeping
            // the previous save as players.json.bak. A plain WriteAllText that
            // is cut off half way - the tablet's battery dying, or the app
            // being swiped away on the results screen - leaves a half-written
            // file, and a half-written file used to be read as "no save" and
            // then overwritten: every child's progress on that tablet gone.
            string tmp = Path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(book, true));
            if (File.Exists(Path))
            {
                try
                {
                    File.Replace(tmp, Path, BackupPath);
                }
                catch (Exception)
                {
                    // Not every file system supports Replace; copying is not
                    // atomic, but the backup is taken before the save is touched.
                    File.Copy(Path, BackupPath, true);
                    File.Copy(tmp, Path, true);
                    File.Delete(tmp);
                }
            }
            else
            {
                File.Move(tmp, Path);
            }
        }
        catch (Exception e)
        {
            // A save that cannot be written is bad, but a crash on the results
            // screen is worse: the child keeps playing and this run is lost.
            Debug.LogWarning("PlayerProfileStore: could not write " + Path + " - " + e.Message);
        }
    }

    private static void Load()
    {
        if (book != null) return;

        book = new Book();
        Book read = TryRead(Path);
        if (read == null && (File.Exists(Path) || File.Exists(BackupPath)))
        {
            // The save is missing or unreadable. Keep the broken copy for
            // whoever wants to look at it, and fall back to the last good save
            // rather than starting every child on this tablet from nothing.
            try { if (File.Exists(Path)) File.Copy(Path, Path + ".corrupt", true); }
            catch (Exception) { }
            read = TryRead(BackupPath);
            if (read != null)
                Debug.LogWarning("PlayerProfileStore: " + Path + " could not be read; restored the previous save.");
            else
                Debug.LogWarning("PlayerProfileStore: no readable save found, starting fresh.");
        }
        if (read != null) book = read;

        Repair();
        MigrateStepNumbering();
        Migrate();
    }

    /// <summary>
    /// A journey position written against the map that still had Bahay's
    /// sixth scene, read on the map without it.
    ///
    /// Progress is stored as one index into JourneyMap.Steps, so removing a
    /// step silently renames every saved position after it: a child who had
    /// just reached Paaralan's first scene would be read as having reached
    /// its second, and would be handed a scene they had never played. The
    /// indices before the dropped one are untouched, which is why this is a
    /// shift rather than a reset - nobody is sent back to the beginning.
    ///
    /// The step itself was never storable: it had no scene behind it, and
    /// progress only ever moves to a step that can be entered, so there is no
    /// saved value of exactly DroppedStep to decide about. The end-of-journey
    /// sentinel, one past the last step, shifts with everything else.
    /// </summary>
    private static int StepOnOldMap(int step) => step > DroppedStep ? step - 1 : step;

    private static void MigrateStepNumbering()
    {
        if (book.version >= 2) return;

        int moved = 0;
        foreach (PlayerProfile p in book.players)
        {
            int was = p.highestUnlockedStep;
            if (was <= DroppedStep) continue;       // -1 for "never recorded" included
            p.highestUnlockedStep = StepOnOldMap(was);
            moved++;
        }

        book.version = CurrentVersion;
        Save();
        if (moved > 0)
            Debug.Log("PlayerProfileStore: moved " + moved + " saved journey position(s) " +
                       "onto the map without Bahay's sixth scene.");
    }

    /// <summary>
    /// Fills in anything an older or hand-edited file left out, so the rest of
    /// this class never has to test a list for null.
    ///
    /// "Hand-edited" is the word that matters. This file is plain JSON in the
    /// app's storage, so everything read from it is input and is treated as
    /// input: an id that is not a UUID is replaced rather than carried into a
    /// request, and a nickname is put through the same cleaning as one that was
    /// just typed.
    /// </summary>
    private static void Repair()
    {
        if (book.players == null) book.players = new List<PlayerProfile>();
        foreach (PlayerProfile p in book.players)
        {
            // A missing id gets one; so does an id of the wrong shape. The
            // replacement cannot cost a leaderboard row, because a row can
            // only ever have been registered under a real UUID - the function
            // refuses anything else - so the token alongside it was never
            // valid either and goes with it.
            if (!PlayerProfile.IsValidId(p.playerId))
            {
                if (!string.IsNullOrEmpty(p.playerId))
                {
                    Debug.LogWarning("PlayerProfileStore: a profile's id was not a UUID; " +
                                      "giving it a new one.");
                    p.leaderboardToken = "";
                    p.syncedPoints = -1;
                    p.syncedStars = -1;
                    p.syncedNickname = "";
                }
                p.playerId = Guid.NewGuid().ToString();
            }
            p.nickname = Clean(p.nickname);
            if (p.completedScenes == null) p.completedScenes = new List<string>();
            // Only journey scenes can be completed. Older builds recorded any
            // scene that was faded out of, "LevelSelect" included - see SceneFader.
            p.completedScenes.RemoveAll(scene => JourneyMap.IndexOfScene(scene) < 0);
            if (p.sceneStars == null) p.sceneStars = new List<SceneStars>();
            if (p.wordsLearned == null) p.wordsLearned = new List<string>();
            if (p.miniGames == null) p.miniGames = new List<MiniGameScore>();
            p.miniGames.RemoveAll(m => m == null);
            foreach (MiniGameScore m in p.miniGames) MiniGameRecords.Repair(m);
            if (p.almanacEntries == null) p.almanacEntries = new List<string>();
            if (p.leaderboardToken == null) p.leaderboardToken = "";
            if (p.syncedNickname == null) p.syncedNickname = "";

            // Totals are counts of things that happened. A negative one is not
            // a small save-file error to pass along: it is what a tampered file
            // looks like, and it would be submitted to the board as fact.
            if (p.totalPoints < 0) p.totalPoints = 0;
            if (p.sceneStars != null)
            {
                foreach (SceneStars entry in p.sceneStars)
                {
                    if (entry.stars < 0) entry.stars = 0;
                    if (entry.stars > MaxStarsPerScene) entry.stars = MaxStarsPerScene;
                }
            }
        }
    }

    /// <summary>
    /// Carries a pre-profile save over, once.
    ///
    /// Someone who has played this game before has a nickname, a journey
    /// position and a star rating per scene sitting in PlayerPrefs. Updating
    /// the menu must not cost them any of it, so the first run after the
    /// update reads those keys and builds profile one out of them.
    ///
    /// The old keys are left where they are rather than deleted: a flag says
    /// the move has happened, which means an install that is rolled back still
    /// finds its save, and running this twice cannot duplicate a profile.
    /// </summary>
    private static void Migrate()
    {
        if (PlayerPrefs.GetInt(MigratedKey, 0) == 1) return;
        PlayerPrefs.SetInt(MigratedKey, 1);
        PlayerPrefs.Save();

        if (book.players.Count > 0) return;   // a save file already exists

        bool hadNickname = PlayerPrefs.HasKey(LegacyNicknameKey);
        bool hadProgress = PlayerPrefs.HasKey(LegacyStepKey) || PlayerPrefs.HasKey(LegacyLevelKey);
        if (!hadNickname && !hadProgress) return;    // nothing played here before

        PlayerProfile profile = new PlayerProfile
        {
            playerId = Guid.NewGuid().ToString(),
            nickname = Clean(PlayerPrefs.GetString(LegacyNicknameKey, "")),
            createdAt = Now(),
            lastPlayedAt = Now(),
            // Written by a build older than the profile file, so older than
            // the map change as well: the same shift applies.
            highestUnlockedStep = PlayerPrefs.HasKey(LegacyStepKey)
                ? StepOnOldMap(PlayerPrefs.GetInt(LegacyStepKey, -1)) : -1,
        };

        // Stars were keyed by scene name, and the journey knows every scene
        // there is, so the whole lot can be read back without a key list.
        foreach (JourneyMap.Step step in JourneyMap.Steps)
        {
            if (!step.IsPlayable) continue;
            int stars = PlayerPrefs.GetInt(LegacyStarsPrefix + step.sceneName, 0);
            if (stars <= 0) continue;
            profile.sceneStars.Add(new SceneStars { scene = step.sceneName, stars = stars });
            profile.completedScenes.Add(step.sceneName);
        }

        book.players.Add(profile);
        book.activePlayerId = profile.playerId;
        Save();
        Debug.Log("PlayerProfileStore: carried an existing save over into a profile - \"" +
                   profile.DisplayName() + "\", step " + profile.highestUnlockedStep +
                   ", " + profile.sceneStars.Count + " scene(s) rated.");
    }

    /// <summary>
    /// A nickname reduced to what the game will actually keep: no control
    /// characters, no runs of whitespace, and no longer than the input field
    /// allows. The rules live in NicknameRules, which is also where the test
    /// in Tools/test_security_rules.sh asserts against them, and they are the
    /// same three the submit-score function applies server-side.
    ///
    /// Applied to a name read from the save file as well as to one just typed.
    /// The file is input too.
    /// </summary>
    private static string Clean(string nickname) => NicknameRules.Clean(nickname);

    private static string Now() =>
        DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");

    /// <summary>Forgets the loaded copy so the next read comes off disk.
    /// Only for the editor tools and tests - the game never needs it.</summary>
    public static void Unload()
    {
        book = null;
    }
}
