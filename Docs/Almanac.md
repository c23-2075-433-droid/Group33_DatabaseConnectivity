# Vocabulary Almanac

The book of discovered words, opened from the stack of books at the bottom left of the Main Menu.
Screenshots from the editor walkthrough are in `Docs/Almanac/`.

## How it works

| Piece | Where |
|---|---|
| Word list (51 words, chapters 1–3, pictures) | `Resources/MiniGames/MiniGameVocabulary` (shared with Mini Games) |
| Stressed spelling, e.g. BÁNGON | `WordStress.Display` |
| English meaning | `NarratorScript.GlossFor` |
| Word audio | `NarratorVoiceBank` (`word_<x>` clips, the same recordings the levels use) |
| Kahulugan / Halimbawa | `Resources/Almanac/AlmanacText.txt` (new, see below) |
| Catalog, progress, unlock rule | `Scripts/Almanac/AlmanacCatalog.cs` |
| Behaviour | `Scripts/Almanac/AlmanacPanel.cs`, `AlmanacCard.cs`, `AlmanacPressScale.cs` |
| Layout (generated, not hand-placed) | `Editor/AlmanacUIBuilder.cs`, run by `BuildMainMenuScene` or **Tools > SALINLAHI > Add Almanac To Main Menu** |
| Card prefab | `Prefabs/Almanac/AlmanacCard.prefab` (written by the builder) |

### Unlock rule

A word is **discovered** when it is in the active profile's `wordsLearned`. That list is
already filled by `PlayerProfileStore.RecordRun` at the end of every Adventure level, so
the Almanac adds no new progress rule and no new save field. Matching is case- and
space-insensitive, and words counted twice are counted once.

- Counts (overall, per tab) are computed from the vocabulary asset every time the book
  opens; nothing is hard-coded. A learned word that is no longer in the vocabulary is not counted.
- A tab is a word's chapter: Bahay = 1, Paaralan = 2, Parke = 3. A word that appears in
  more than one environment shows in each of them and is still one word in Lahat.
- `almanacEntries`, an existing profile field nothing used before, now records which
  discovered words the child has opened in the book. A discovered word not in it shows a
  NEW star. Existing players will see the star on all their words the first time.
- Mini Games keep no per-word record, so the book shows no "practised" mark.
- Nothing is sent to Supabase; the leaderboard, scoring and speech recognition are untouched.
- The book never says a word was pronounced correctly. It only plays the recording.

### Audio

One AudioSource on the panel. Pressing the speaker stops any clip that is playing and
starts again, so playback never overlaps. It stops when you pick another word, change tab or page, or
close the book. Volume is `VolumeSettings.Narration`; the master volume still applies
through the AudioListener. A word with no clip gets a disabled speaker and "Wala pang
tunog" instead of an error.

## Assets

**Reused as is:** `menu_books` (the opener, and the picture on the hint page),
`badge_bahay / badge_paaralan / badge_parke`, `ui_summary_plaque`, `ui_summary_board`,
`ui_slider_track / fill`, `btn_level_blank / btn_level_locked`, `ui_step_star_on`,
`btn_page_left / right`, `btn_settings_close`, `ui_lock`, the Mini Games word pictures and frames,
the Fredoka and Luckiest Guy fonts, and the word voice-over clips.

**Adapted:** `MenuBlurBackdrop` (the menu blurs behind the book, as it does behind the
other dialogs, with a light dark layer on top); `MiniGamePictureView` (plays the word's
animated frames on the right page); `mg_icon_speaker` from the Mini Games UI (copied, same GUID).

**New:** `Sprites/ui_almanac_book.png`, the open-book frame. It was generated in Canva
("SALINLAHI — Vocabulary Almanac UI", https://www.canva.com/d/blruICJeKKvjkI3).
`Tools/cut_almanac_book.py` removes the white background, because the free plan cannot export
transparent PNGs.

## Missing content

- **No recording:** Kinig, Tapon. Their speaker button is disabled.
- **No picture (15):** Ilaw, Linis, Kinig, Tingin, Akyat, Dausdos, Sakay, Tulak, Talon,
  Ngiti, Laro, Ibahagi, Salamat, Pagod, Uwi. Their cards and pages show the chapter badge instead.
  Adding a picture to the Mini Games vocabulary entry fixes both places.

## Needs teacher validation

Everything below is new Filipino text written for the Almanac and has **not** been checked
by the Filipino teacher yet.

1. **All 51 Kahulugan and Halimbawa rows** in `Resources/Almanac/AlmanacText.txt`. Each row
   is marked `needs-validation`; change it to `validated` once she signs it off. The words
   themselves and their stress marks were validated on 12 Nov; the definitions and examples were not.
2. **The interface copy:**
   - ALMANAC NG MGA SALITA
   - Kabuuang Natuklasan: x/51 (y%)
   - Lahat · Bahay · Paaralan · Parke
   - Pahina x / y
   - Kahulugan: · Halimbawa: · Makikita sa: … · Hanapin ito sa: …
   - Wala pang tunog
   - Pumili ng isang salita sa kaliwang pahina upang makita ang kahulugan nito.
   - Wala ka pang natutuklasang salita. Maglaro sa Adventure upang mapuno ang iyong Almanac!
   - Natuklasan mo na ang lahat ng salita! Ang galing mo!
   - Ipagpatuloy ang iyong pakikipagsapalaran upang matuklasan ang salitang ito! (from the brief)
3. **The stress note** shown on the six minimal-pair words (Tayô, Upô, Bukás, Bása, Báti,
   Pások): "Pansinin ang diin: ibang salita ito kapag iba ang diin."

## Testing done

These were run in the Unity editor's Play mode by a temporary script, which has since been removed.
There is no automated test suite for this, and it **has not been tried on an Android phone**.

- Open/close and the entrance animation work, and the menu is sharp again afterwards. (Escape/Android back is wired up but was not pressed in the test.)
- Real profile (23 learned): the book showed 22/51 (43%), Bahay 22/22, Paaralan 7/21 and Parke 4/23.
- Selecting a word shows its details and plays its clip. Replaying restarts the clip with no overlap.
- Pagination, the locked page with its "Hanapin ito sa" line, and the audio stopping on switch all worked.
- Fresh profile: the book showed 0/51 and the empty-book hint.
- After `RecordRun` with "Lakad", "lakad", " LAKAD " and "Tabo": one word was counted, in every
  tab it belongs to, and it showed NEW. Tabo is not in the vocabulary and was ignored.
