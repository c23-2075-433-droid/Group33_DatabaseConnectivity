# Mini Games Mode

Three practice games for words the child has already met in Adventure Mode.
The UI is a **placeholder** (flat coloured panels, Fredoka, Unity's default
rounded sprite) until the Canva designs are ready.

```
Main Menu --MINI GAME--> Mini Games (3 cards) --> Level list (5) --> Gameplay --> Results
                              ^  Back                 ^ Back           | Pause: Resume / Restart / Level Selection
                              |                       |                v
                              +------ Mini Games Menu +---- Level Selection / Play Again / Next Level
```

## Setting it up (once, in the Unity editor)

1. **Assets > Refresh**, wait for the compile.
2. **Tools > SALINLAHI > Build Mini Games Scenes.** This makes:
   - `Assets/Resources/MiniGames/MiniGameVocabulary.asset` (regenerated every run)
   - `Assets/Resources/MiniGames/MiniGameCatalog.asset` (made once, then left alone)
   - `Assets/Prefabs/MiniGames/*.prefab` (made once, then left alone)
   - `Assets/Scenes/MiniGames.unity`, `MiniGame_HanapinMo.unity`,
     `MiniGame_SabihinMo.unity`, `MiniGame_HanapPares.unity` (regenerated every run)
   - the four scenes in **Build Settings**
3. Check the Console for the vocabulary report it prints, then open
   `MainMenu` and press Play.

No other Inspector wiring is needed: the Main Menu's existing `miniGamesButton`
reference is used as it is.

To try one game without going through the menu, open its scene and press
Play. It plays the controller's **Editor Test Level** (1-5) and skips the lock
check. In Sabihin Mo! press the microphone, then **Enter** for the right word
or **X** for a wrong one (VoiceCommand's existing Editor keyboard fallback).

## Rules

| Level | Pool | Hanapin Mo! | Sabihin Mo! | Hanap-Pares | Unlocks when |
|---|---|---|---|---|---|
| 1 | Bahay | 5 words, 2 pictures | 5 words, hint button from the start | 3 pairs | Adventure: Bahay finished |
| 2 | Paaralan | 5, 3 pictures | 5 | 4 pairs | Adventure: Paaralan finished |
| 3 | Parke | 8, 4 pictures | 8 | 5 pairs | Adventure: Parke finished |
| 4 | Halo-halo (even share of all 3) | 10, 4 | 10 | 6 pairs | ≥1 star in this game's Levels 1, 2 **and** 3 |
| 5 | All learned words | 15, 4 | 15 | 8 pairs | ≥2 stars in this game's Level 4 |

- Adventure completion is read from the real journey record
  (`LevelProgress.IsLevelComplete`). Each game unlocks on its own stars only.
  A level that has been finished once stays open.
- **Points:** 10 per first-try correct answer or matched pair.
- **Accuracy:** Hanapin/Sabihin = first-try correct ÷ words asked. A retry
  ends the question but does not count; neither does an answer after the
  *Listen* hint has said the word. Hanap-Pares = matches ÷ counted turns.
  A Hanap-Pares miss is free when both cards were new information - the
  first card's partner had never been seen and the second card had never been
  seen. It counts when the child could have known better (the partner was
  already seen, or they turned a card they had already seen). So 3 stars
  means a perfect memory, not a lucky first flip. The HUD's "Tries" shows
  every turn; the results' "Wrong tries" shows only the counted ones.
- **Stars:** 100% = 3, 80-99% = 2, 60-79% = 1, under 60% = 0. Accuracy is
  rounded *down* for display, so 79.9% never shows as 80% beside one star.
- **Microphone trouble is never a wrong answer.** "Nothing heard",
  recogniser errors, "say just the word" (stress unclear) and a blocked
  microphone cost nothing. A word skipped after only technical failures is
  left out of the score entirely and the results screen says how many were.
  A play where every word was left out saves nothing.
- **Saving:** best score, best stars, best accuracy, plays, points earned,
  per level, per profile, written to `players.json` *before* the results
  screen opens. Replays never lower a result and never add stars twice.
- Mini game points and stars **do not** touch `totalPoints`, `sceneStars`
  (so not the leaderboard) or `wordsLearned`.

## Where things live

| Piece | File |
|---|---|
| Rules: stars, accuracy, unlocking, word picking, grid (no Unity, unit-tested) | `Assets/Scripts/MiniGames/MiniGameRules.cs` |
| Save record + merge (no Unity, unit-tested) | `Assets/Scripts/MiniGames/MiniGameRecords.cs` |
| Level table as data (Inspector) | `MiniGameCatalog.cs` → `Resources/MiniGames/MiniGameCatalog.asset` |
| Word → picture index (generated) | `MiniGameVocabulary.cs` → `Resources/MiniGames/MiniGameVocabulary.asset` |
| Choosing a play's words | `MiniGameWordPicker.cs` |
| Progress on the active profile | `MiniGameProgress.cs` (over `PlayerProfileStore`) |
| Game/level handed between scenes | `MiniGameSession.cs` |
| Word clips and Rachel's feedback lines | `MiniGameAudio.cs` |
| Shared gameplay: pause, restart, save, results | `MiniGameController.cs` |
| The three games | `HanapinMoGame.cs`, `SabihinMoGame.cs`, `HanapParesGame.cs` |
| Presentation only | `Assets/Scripts/MiniGames/UI/*` |
| Builder | `Assets/Editor/BuildMiniGameScenes.cs` |
| Tests | `Tools/test_minigame_rules.sh` |

Existing systems reused rather than copied: the word list (read from the 15
scenes' objectives), spelling with stress marks and English meaning
(`NarratorScript.SpellingFor` / `GlossFor`), word recordings and Rachel's
"Tama!" lines (`NarratorVoiceBank`), recognition and validation (`VoiceCommand`
→ `AnswerJudge` → `PronunciationChecker` + `WordVariants`, default settings),
effects (`SoundEffects`), volumes (`VolumeSettings`), profiles
(`PlayerProfileStore`) and the existing `PlayerProfile.miniGames` list.

## Replacing the placeholder UI with Canva art

Gameplay code never refers to a colour, sprite or position, so none of this
needs a code change.

1. Import the PNGs into `Assets/Sprites` as usual.
2. Edit the **prefabs** in `Assets/Prefabs/MiniGames/` - card, level button,
   picture choice, memory card, HUD, pause panel, results panel. Swap Image
   sprites, move things, restyle text. The builder never overwrites an
   existing prefab, so this work is safe across rebuilds.
3. When an Image should show your art instead of the game colour, untick the
   view's **Tint Background / Tint Header / Tint Back** box.
4. Stars and lock: set **Star On / Star Off** on each `MiniGameStars`, and the
   Lock image on the level button. They currently reuse `ui_star_on`,
   `ui_star_off` and `ui_lock`.
5. Game icons and colours: `Resources/MiniGames/MiniGameCatalog.asset` →
   each game's **Icon** and **Color**. An empty icon shows initials.
6. Scene backgrounds and layout outside the prefabs (the Sabihin Mo! picture
   frame and microphone, the Hanapin Mo! replay button, page colour) live in the
   scenes. Once you start editing those by hand, **stop running the builder**,
   or move that piece into a prefab first - the builder regenerates scenes.
7. Words without pictures: select `MiniGameVocabulary.asset`, find the word
   and set its **Picture**. A picture set by hand for a word the builder's
   table has none for survives rebuilds.

`Tools > SALINLAHI > Reset Mini Game Prefabs (loses edits)` puts the
placeholders back.

## Missing assets (from the scenes and Assets/, 9 Dec 2026)

- **No picture (15 of 51):** Ilaw, Linis, Kinig, Tingin, Akyat, Dausdos, Sakay,
  Tulak, Talon, Ngiti, Laro, Ibahagi, Salamat, Pagod, Uwi. These are left out
  of all three games until a picture is added. Kinig has pose frames, but they
  show only Kylo's face and cannot be told apart from other poses.
- **No word recording (2):** Kinig, Tapon (`word_kinig.wav`, `word_tapon.wav`).
  Tapon is therefore left out of Hanapin Mo! (which is audio-only); Sabihin
  Mo! gives it a letter hint but no "Listen" hint.
- **Weak pictures, worth replacing:** Tapon (a bin), Ligpit (packing a
  notebook), Pasok (Kylo from behind), Maligo (Kylo in a towel), Kumusta
  (Kylo waving - shares a look-alike group with Bati, Paalam, Tanong, Sagot),
  Sabon/Sipilyo (very small source images, blurry when enlarged).
- **Usable words per pool:** Bahay 20, Paaralan 19 (20 outside Hanapin Mo!),
  Parke 11, all 35 (36). Every level has enough distinct words for its size.
- No Almanac exists yet (`PlayerProfile.almanacEntries` is unused), so there
  was nothing to integrate with.

## Testing status

- **Automated:** `Tools/compile_check.sh` - both assemblies compile with
  warnings as errors. `Tools/test_minigame_rules.sh` - 2476 checks on stars,
  accuracy, the level table, unlocking, randomised word picking, balanced
  Level 4 mix, distractors, card grid, tally, save merge, and the Hanap-Pares
  free-miss rule (a simulated perfect-memory player gets 3 stars on every
  board size, 1800 shuffled boards).
- **Unity editor / Android device:** not yet run. See the checklist below.

### Manual checklist

- [ ] Main Menu → MINI GAME opens three cards (not a game); Back returns.
- [ ] Each card opens its five levels; Back returns to the cards.
- [ ] New profile: all levels locked; tapping one explains how to open it.
- [ ] Profile that finished Bahay: Level 1 open in all three games, independently.
- [ ] Hanapin Mo!: word plays on each question and on Replay; no label before answering; wrong picture greys out and the word replays; right picture shows spelling + meaning.
- [ ] Sabihin Mo!: mic press → listening; right word → Tama; wrong → retry; hint (Level 1 from the start, else after 2 misses); skip after 3 misses; deny mic permission → message, no wrong answer counted.
- [ ] Hanap-Pares: a blind first miss leaves accuracy at 100%; turning a seen card wrongly lowers it; never 3 cards up; mismatch turns back; board layout fits 3-8 pairs.
- [ ] Pause / Resume / Restart / Level Selection; confirm box after answering.
- [ ] Results values; star thresholds; best score kept after a worse replay; stars total does not grow on replay.
- [ ] Earn 1 star in L1-3 → "Level 4 is now open"; 2 stars in L4 → Level 5.
- [ ] Switch profile → different mini game progress; close and reopen app → kept.
- [ ] Adventure Mode still plays and saves as before; leaderboard totals unchanged by mini games.
- [ ] Android: landscape, 16:9 and 20:9 phones, a 4:3 tablet; airplane mode (Sabihin Mo! depends on the device recogniser, as Adventure does).
