// Assets/Editor/BuildParkeScene1.cs
//
// One-click scene builder for Parke Scene 1 ("Park").
// Teaches four words: Akyat, Dausdos, Sakay, Talon.
//
// It used to be "Walking to the Park" (Lakad, Takbo, Tingin, Tuwa, Pasok).
// The script for Level 3 now opens the level at the playground itself, with
// the four action words. Scene 2 still teaches these four as well, alongside
// Tulak - that repeat is known and is Scene 2's to sort out, not this file's.
//
// LEVEL 3's FIRST SCENE: it starts the run (RunScoreCounter.resetOnStart) and
// fades into Scene 2.
//
// ITS OWN BACKGROUND. park_play_background, not park_background: Scenes 2-5
// place everything by coordinates measured off park_background, so replacing
// that file would move every one of them. This one was generated in Canva for
// these four words - a wooden tower with stairs (Akyat), a slide off it
// (Dausdos), spring riders and swings (Sakay), and a trampoline in the middle
// of the lawn (Talon) - and fitted to 1680x944, the same as Paaralan's. The
// raw export is kept as Art/park_play_background_raw.png.
//
// IT IS NOW 3360x1888, TWICE THAT. The camera here is zoomed (CameraOrtho),
// so a 1080p screen shows only about 577 rows of the 1680x944 painting and
// stretched them nearly 2x - it looked like 480p. There is no larger Canva
// original, so it was upscaled with Real-ESRGAN (realesrgan-ncnn-vulkan
// v0.2.5.0): a 70/30 blend of realesrgan-x4plus-anime (taken down to 2x)
// and realesr-animevideov3 at 2x - the first for crisp linework, the second
// to keep the distant trees from looking over-inked. Same picture, same
// composition and colours, just real detail at the size it is shown. The
// 1680x944 version is kept as Art/park_play_background_1680.png.
//
// Its pixels-per-unit went from 169 to 338 with it, so it covers exactly the
// same world area and every coordinate below is unchanged. Those coordinates
// were measured in the 1680-wide painting, and still are: one world unit is
// 87.4 of ITS pixels (174.8 of the new file's). Imported without mipmaps,
// with a 4096 cap and high-quality compression - at 2048 Unity would have
// quietly shrunk it back down, and Normal compression put blocks in the sky.
//
// WHAT EACH WORD DOES:
//
//   Akyat     he climbs the stairs onto the tower deck - eleven drawn
//             frames (akyat_1..12_uniform, Tools/make_akyat_frames.py)
//             played by a PoseSequence while FollowFrames carries him up
//             the steps; the stairs light up as he sets off
//   Dausdos   he goes DOWN the slide: from where the climb left him on the
//             deck he walks across behind the yellow tube, sits at the top
//             of the blue slide, slides down it - leaning back, then arms
//             up - and stands up at its foot, into his idle. Four drawn
//             frames (dausdos_1..4_uniform, Tools/make_dausdos_frames.py,
//             generated in Canva from his own sprites) carried along the
//             slide by a PathSequence; the chute lights up as he goes
//   Sakay     he walks from the foot of the slide to the carabao spring
//             rider, stops beside its flank facing its head, leans in with
//             his palms on its back, pushes up with his knee over it, lifts
//             himself onto the saddle, settles, and sits with his hands on
//             his thighs - never on its horns; the camera eases in on the
//             two of them while he gets on, and back out once he is sat.
//             Five drawn frames (sakay_1..5_uniform,
//             Tools/make_sakay_frames.py, generated in Canva from his own
//             sprites, facing LEFT like the carabao) carried by a
//             PathSequence
//   Talon     he gets down off the carabao, walks left to the trampoline
//             and hops in, bounces high with his knees tucked, bounces
//             again lower, and stands on the mat - four drawn jump frames
//             (talon_1..4_uniform, Tools/make_talon_frames.py, Canva, from
//             his own sprites) carried by a PathSequence, facing left
//
// He starts at the FOOT OF THE STAIRS, not on the lawn, so the climb begins
// where he is standing rather than somewhere he would have to be moved to -
// on the sand just in front of the bottom step, both shoes well inside the
// sand's edge. (He used to stand on the sand's far rim, level with the
// stairs' feet, where against the bushes behind him he looked like he was
// hovering.)
//
// HIS IDLE. Whenever he is waiting for a word he is never a still picture:
// KyloIdle breathes him, sways his weight a fraction and blinks him, all
// pinned at his feet so he never leaves his spot - on the real player, and
// on each stand-in figure while it waits (at the slide's foot, on the
// carabao, on the tower deck). The blink drawings are standing_uniform with
// only the eye repainted (Tools/make_idle_blink_frames.py). This scene only:
// Bahay and Paaralan are not touched.
//
// The climber and the figures on the other equipment are plain sprites
// switched on and off; the real player is HIDDEN from Akyat on rather than
// switched off, because VoiceCommand lives on him - see MoveToSpot.
//
// Every position below was measured off the painting (1680 px across the
// view, so one world unit is 944 / 10.8 = 87.4 px) and checked by laying the
// real sprites over it before committing.
//
// Sprites expected in Assets/Sprites/:
//   park_play_background, standing_uniform, sitting_desk_uniform, prop_bag,
//   akyat_1..12_uniform, walk_frame_1..4_uniform, fx_gleam, ui_arrow,
//   ui_word_badge, badge_parke, idle_blink_half_uniform,
//   idle_blink_closed_uniform
//
// Run via: Tools > SALINLAHI > Build Parke Scene 1

using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BuildParkeScene1
{
    private const string SpriteFolder = "Assets/Sprites/";
    private const string ScenePath = "Assets/Scenes/Chapter3_Level1_Parke.unity";
    private const string NextScene = "Chapter3_Level2_Palaruan";

    private const float ViewHeight = 10.8f;           // camera is orthographic 5.4
    private const float ViewWidth = 19.2f;

    // The front lawn, where the trampoline is.
    private const float GroundY = -2.60f;
    // The sand in front of the tower stairs, where he starts. Not the sand's
    // far rim at -0.66, where he used to stand: there his shoes met the line
    // of the grass and bushes behind and he read as floating.
    private const float StairsFootY = -0.86f;

    // Taller than Paaralan Scene 1's 2.8-unit figure would be wrong here: the
    // tower deck is only 2.1 units above its sand. 1.8 keeps him shorter than
    // the swing frame and still readable on a phone, and is the size the
    // climbing frames are drawn at, so the swap into them does not jump.
    private const float KyloHeight = 1.80f;
    private const float SeatedHeight = 1.35f;

    private const float StartX = -8.40f;             // just in front of the bottom step
    private const float BagX = -9.00f;               // dropped behind him, on the sand

    // Where his HIPS go for each of the twelve climbing frames: the foot of
    // the stairs, up the steps, over the deck's edge, and standing on the deck
    // (whose floor is at y 1.45). The frames are centred on his hips - see
    // Tools/make_akyat_frames.py - so these are the frames' own positions.
    // Measured by laying the frames over the painting. The first three - he
    // looks up and reaches, still on the sand - stand him where he starts:
    // soles on StairsFootY (they are 0.645, 0.635 and 0.674 below the hips).
    private static readonly Vector2[] ClimbHips =
    {
        new Vector2(-8.40f, -0.215f), new Vector2(-8.36f, -0.225f), new Vector2(-8.30f, -0.186f),
        new Vector2(-8.18f, 0.25f), new Vector2(-7.89f, 0.54f), new Vector2(-7.61f, 0.88f),
        new Vector2(-7.32f, 1.22f), new Vector2(-7.09f, 1.57f), new Vector2(-6.81f, 1.72f),
        new Vector2(-6.61f, 1.94f - 0.925f * (1f - 0.94f)),
        new Vector2(-6.30f, DeckFloorY + 0.317f * 0.86f),
        new Vector2(-6.12f, DeckFloorY + KyloHeight * 0.5f * DeckScale),
    };
    // His size at each frame, as a multiple of KyloHeight: full size on the
    // stairs, then smaller as he steps back off them into the tower. The
    // painting's tower is short for him - its roof's bottom edge is 1.5
    // units above the deck and he is 1.8 tall, so standing up there at full
    // size his hair went through the roof. 0.82 puts the top of his hair
    // just under the eave (2.92 against its 2.96), and easing into it over
    // the last three frames reads as him moving further away, not shrinking.
    // Frame 10's point is lowered to match, so the foot still on the stair
    // stays planted as he gets smaller.
    private const float DeckScale = 0.82f;
    private static readonly float[] ClimbScales =
    {
        1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0.94f, 0.86f, DeckScale,
    };
    // The deck floor he stands on, inside the railing: behind the blue bar
    // along the climbing wall's top (world y 1.44 to 1.61), which hides his
    // shoes from the front.
    //
    // The last two points were wrong before. The crouch (akyat_11) sat 0.18
    // above the floor, so he hovered, then dropped as he stood. And the
    // climb ended on akyat_12, a Canva redraw with his chin tipped up to the
    // sky - he finished every climb looking upward. Now the crouch's soles
    // (0.317 below its hips) are on the floor, and the climb ends on
    // standing_uniform itself - his idle drawing, so the idle carries on from
    // it with no change of pose. Its point is its CENTRE (standing_uniform is
    // centred on his middle, not his hips): the floor plus half his height.
    // The glide between the two is him standing up out of the crouch.
    private const float DeckFloorY = 1.44f;

    // In front of the tower's railing while he is on the stairs (frames 1-10,
    // outside it), behind it from the crouch on (inside it, on the deck) -
    // see park_deck_railing and RailingOrder.
    private const int ClimberOutsideOrder = 10, ClimberInsideOrder = 0;
    private const int InsideFromFrame = 10;      // 0-based: akyat_11, the crouch

    // The front of the deck's railing, cut out of the background (Tools/
    // cut_park_deck_railing.py) and laid exactly over it: invisible until he
    // is behind it. Its centre, in the 3360x1888 background's own pixels.
    private static readonly Vector2 RailingCentrePx = new Vector2(637.5f, 599.5f);
    private const int RailingOrder = 5;
    // A climb is slower than a walk: twelve frames at this rate is about two seconds.
    private const float ClimbFramesPerSecond = 6f;

    // THE CAMERA IS ZOOMED IN. At the usual 5.4 the whole playground fits and
    // Kylo is a sixth of the screen - too small. He cannot just be made
    // bigger: the tower's roof is 1.5 units above its deck, so a bigger boy
    // standing up there puts his head through it. So the camera comes closer
    // instead (Kylo is about 1.6 times bigger on screen) and CameraFocus pans
    // it to each word's equipment as the word comes up. It never shows past
    // the painting's edge, whatever the phone's shape.
    private const float CameraOrtho = 3.3f;
    private static readonly Vector2 FocusAkyat = new Vector2(-7.3f, 0.9f);   // the stairs and deck
    private static readonly Vector2 FocusDausdos = new Vector2(-2.5f, 0.2f); // deck and slide
    private static readonly Vector2 FocusSakay = new Vector2(5.0f, -0.3f);   // the spring riders
    private static readonly Vector2 FocusTalon = new Vector2(2.2f, -1.3f);   // the trampoline

    // The word badges, scaled down with the zoom so they stay the size they
    // were on screen at 5.4 (0.01 x 3.3 / 5.4).
    private const float PromptCanvasScale = 0.0061f;

    // Kylo's art, imported without mipmaps. With them, Unity draws a sprite
    // shrunk to a fraction of its size from a smaller, softer copy - which is
    // why he looked blurred. The project's own importer turns mipmaps off for
    // new art; these older ones, and the frames copied from them, had it on.
    private static readonly string[] KyloSprites =
    {
        "standing_uniform", "sitting_desk_uniform",
        "akyat_1_uniform", "akyat_2_uniform", "akyat_3_uniform", "akyat_4_uniform",
        "akyat_5_uniform", "akyat_6_uniform", "akyat_7_uniform", "akyat_8_uniform",
        "akyat_9_uniform", "akyat_10_uniform", "akyat_11_uniform", "akyat_12_uniform",
        "idle_blink_half_uniform", "idle_blink_closed_uniform",
        "dausdos_1_uniform", "dausdos_2_uniform", "dausdos_3_uniform", "dausdos_4_uniform",
        "sakay_1_uniform", "sakay_2_uniform", "sakay_3_uniform", "sakay_4_uniform", "sakay_5_uniform",
        "talon_1_uniform", "talon_2_uniform", "talon_3_uniform", "talon_4_uniform",
        "walk_frame_1_uniform_left", "walk_frame_2_uniform_left", "walk_frame_3_uniform_left",
        "walk_frame_4_uniform_left", "standing_uniform_left",
        "idle_blink_half_uniform_left", "idle_blink_closed_uniform_left",
    };

    private const float SlideFootX = -0.69f, SlideFootY = -0.95f;

    // --- Dausdos: down the slide ---
    // All in world units, measured on the 2x background (174.8 px a unit)
    // and checked by rendering the whole path over it before it went in.
    //
    // The walkway from the deck to the blue slide's platform, behind the
    // yellow tube. Its floor is a touch above the deck's.
    private const float WalkwayFloorY = 1.48f;
    private const float WalkEndX = -3.30f;          // last step before the platform's corner post
    private const float WalkSeconds = 1.9f;         // about 1.3 units a second, his walking pace...
    private const float WalkSlowX = -3.58f;         // ...to here, then slowing to a stop at WalkEndX
    private const float WalkSlowSeconds = 0.4f;     // starts at his walking pace: 2 x 0.28 / 0.4
    private const float CrouchEndX = -3.15f;        // behind the platform's corner post
    // akyat_11, the crouch he uses here as on the deck, has its soles this
    // far below its hips (see ClimbHips).
    private const float ClimbCrouchSole = 0.317f;
    // Where his SEAT is on the slide, top to bottom, with his size and tilt
    // there. Seat, not pivot: the slide drawings are centred on his hips,
    // and the seat - the underside of his shorts - is what has to stay on
    // the slide, whatever the tilt. SlideSeatOffset converts. He grows from
    // his deck size to his full size as he comes down it, towards the camera.
    //
    // ON THE BED, NOT THE RIM. The slide is painted in perspective, seen from
    // its right: its far rim is the bright edge along the top, its near rim
    // the edge above the dark outer wall below, and the bed - where a child
    // sits - is the light band between them. These points are the middle of
    // that band, measured column by column on the background (far rim e.g.
    // 0.44 and near rim -0.45 at x -2.1). They used to follow the far rim,
    // which put him up to 0.35 above the bed: floating beside the slide
    // rather than sitting in it.
    //
    // The slide starts under the platform's corner post and its first stretch
    // runs behind the yellow tube - so at the top he sits partly behind the
    // tube (see TubeFrontCentrePx), which is where the slide really is.
    private static readonly Vector2 SeatTop = new Vector2(-2.92f, 1.12f);      // sat at the top
    private static readonly Vector2 SeatUpper = new Vector2(-2.70f, 0.62f);    // leaning back, off he goes
    private static readonly Vector2 SeatMiddle = new Vector2(-2.15f, 0.07f);   // arms up, the steep part
    private static readonly Vector2 SeatLower = new Vector2(-1.70f, -0.31f);   // the slope eases off
    private static readonly Vector2 SeatExit = new Vector2(-1.35f, -0.45f);    // sat up on the flat lip
    // His tilt there, degrees (negative = leaning forward, clockwise). The
    // steep part of the bed falls at about 47 degrees; the drawings have his
    // legs at 0 (sitting), 33 (leaning back) and 37 (arms up) below level,
    // so each is turned by the difference to lay his legs along the bed.
    // Lower down the bed levels out (about 32 degrees, then flat) and so
    // does he. At -6 throughout, as before, his legs stuck out above it.
    private const float TiltTop = -15f, TiltUpper = -14f, TiltMiddle = -10f,
                        TiltLower = -2f, TiltExit = 0f;
    // Each slide drawing's seat, from its hips, in world units at scale 1 -
    // printed by Tools/make_dausdos_frames.py.
    private static readonly Vector2[] SlideSeatOffset =
    {
        new Vector2(0.032f, -0.103f),   // dausdos_1, sitting
        new Vector2(-0.016f, -0.127f),  // dausdos_2, leaning back
        new Vector2(-0.039f, -0.132f),  // dausdos_3, arms up
    };
    // dausdos_4, crouched on the ground: the middle of its soles, from its hips.
    private static readonly Vector2 LandSoles = new Vector2(0.220f, -0.371f);
    // The hop off the lip: where his soles pass on the way down to the
    // ground, between the lip (feet hanging just past it) and the ground.
    private static readonly Vector2 HopVia = new Vector2(-0.80f, -0.74f);
    // The whole run down the slide, top to lip, as ONE movement: seconds.
    private const float SlideSeconds = 1.75f;
    private const float LandX = -0.72f;
    // In front of everything on the slide; behind the walkway while crossing it.
    private const int SliderFrontOrder = 10;

    // The walkway between deck and slide, cut out of the background like the
    // deck railing (Tools/cut_park_deck_railing.py): the yellow tube, the
    // tower's right post and the platform's railing, so he walks BEHIND
    // them. Its centre in the background's pixels.
    private static readonly Vector2 CorridorCentrePx = new Vector2(956.5f, 560.0f);
    // The yellow tube where it passes in front of the top of the blue slide
    // (Tools/cut_park_deck_railing.py, tube_front). Above the slider, so
    // sitting at the top of the slide he is behind the tube's edge.
    private static readonly Vector2 TubeFrontCentrePx = new Vector2(1081.5f, 797.0f);
    private const int TubeFrontOrder = 12;
    private const float RiderX = 6.64f, RiderY = -0.87f;     // the carabao spring rider

    // --- Sakay: onto the carabao ---
    // World units, measured on the background. The carabao FACES LEFT: head
    // and horns at x 6.1-6.7, the dark saddle at x 6.75-7.15 (top about
    // -0.28), the tail at 7.5; its spring's base reaches y -1.27. The
    // jeepney rider he walks past has its base at -1.09.
    //
    // His walk: from where the slide left him, along the front of the sand -
    // in front of both riders' bases, so in front of them - to just right
    // of the saddle, slowing to a stop.
    private static readonly Vector2 RideWalkVia = new Vector2(3.60f, -1.28f);   // feet
    private static readonly Vector2 RideWalkSlow = new Vector2(6.75f, -1.27f);  // feet, then slowing...
    private static readonly Vector2 RideWalkEnd = new Vector2(7.30f, -1.30f);   // ...to a stop here
    private const float RideWalkSpeed = 1.8f;      // a brisk walk, units a second
    private const float RideWalkCycleFps = 10.5f;  // steps to match it
    // Each mount drawing's points, from its hips, world units at scale 1 -
    // printed by Tools/make_sakay_frames.py (facing left: forward is -x).
    private static readonly Vector2 MountSoles = new Vector2(-0.071f, -0.734f);  // sakay_1, palms on its back
    private static readonly Vector2 PushHands = new Vector2(0.235f, -0.051f);    // sakay_2, palm by his hip
    private static readonly Vector2 LiftSeat = new Vector2(0.058f, -0.065f);     // sakay_3, back of his shorts
    private static readonly Vector2 SettleSeat = new Vector2(0.077f, -0.082f);   // sakay_4
    private static readonly Vector2 RideSeat = new Vector2(0.082f, -0.085f);     // sakay_5
    // Where things go, measured on the carabao in the painting. Its saddle
    // runs x 6.78-7.13; its top is -0.32 at the front, -0.28 at the
    // middle (6.95), -0.305 at the back (7.10), and its rump drops away
    // behind (-0.355 at 7.20).
    //
    // Sat: the back of his seat at the back of the saddle, a hair into its
    // outline so he rests on it - his thighs then lie along the saddle to
    // its front edge with his knee at about 6.78, clear of its near horn
    // (x 6.1-6.65); his near leg hangs down its side with the foot by its
    // belly (about -0.92), and his hands rest on his thighs.
    private static readonly Vector2 SaddleSeat = new Vector2(7.13f, -0.32f);
    // Getting on: standing beside its flank (RideWalkEnd) his palms reach
    // its back in front of the saddle; then one palm pushes down on its
    // rump behind the saddle, his standing foot still on the sand, as his
    // near knee comes up over its back (behind its horns)...
    private static readonly Vector2 PushHandsAt = new Vector2(7.30f, -0.42f);
    private const float PushRise = 0.04f;          // ...and he rises onto his toes...
    // ...his seat lifts up over its back...
    private static readonly Vector2 LiftAt = new Vector2(7.15f, -0.17f);
    // The camera while he gets on: centred on boy and carabao, and close -
    // the two are the middle of the screen with room round them, nothing cut
    // off (at 1.6 the view is 3.2 units tall, y -1.85 to 1.35; the pair run
    // from his soles at -1.35 to his head at about 0.7). Any closer and the
    // painting's right edge pushes them off centre.
    private static readonly Vector2 FocusRide = new Vector2(6.75f, -0.25f);
    private const float RideZoom = 1.6f;
    private const float RideHoldSeconds = 1.4f;    // sat, zoomed in, before the camera eases out
    private const int RiderOrder = 10;             // in front of both riders' art

    // --- Talon: off the carabao and onto the trampoline ---
    // World units, measured on the background. The trampoline's black mat
    // runs x 0.6-3.85, y -2.0 to -2.85; its blue rim reaches x 4.3 on the
    // right. The stepping stones to its right: red x 5.1-6.0 (top -2.15),
    // yellow and blue below that.
    //
    // He gets off the carabao's near side and lands soft on the sand, walks
    // LEFT across the grass above the stones to the rim, and jumps in: one
    // hop onto the middle of the mat, a big bounce, a smaller one, and he
    // stands. Every jump drawing
    // (talon_1..4_uniform, Tools/make_talon_frames.py, generated in Canva
    // from his own sprites) is placed by its soles.
    // Getting off: a small shift back in the saddle first, and where his feet
    // land on the sand - beside its rump, where he stood to get on, just
    // clear of its spring's base (x 6.55-6.95, bottom -1.27).
    private static readonly Vector2 DismountShift = new Vector2(0.03f, 0.01f);
    private static readonly Vector2 DismountLand = new Vector2(7.32f, -1.30f);    // feet
    // His walk to the rim, one curve through these: away from the carabao
    // along the sand's edge, bending down over the grass, above the stones.
    private static readonly Vector2 TalonWalkBend = new Vector2(6.55f, -1.45f);  // feet
    private static readonly Vector2 TalonWalkVia = new Vector2(5.80f, -1.75f);   // feet
    // Ground per walk drawing: at his steady 1.8 units a second this is the
    // 10.5 drawings a second the other walks step at; slower, he steps
    // slower, so his feet do not slide.
    private const float TalonStride = 0.17f;
    // Ease.Walk's average speed as a share of its top speed:
    // 1 - (0.18 + 0.26) / 2, PathSequence.WalkSpeedUp and WalkSlowDown.
    private const float TalonWalkAverage = 0.78f;
    private static readonly Vector2 TalonRim = new Vector2(4.55f, -2.30f);       // feet, at the rim
    private static readonly Vector2 TalonMat = new Vector2(2.30f, -2.48f);       // feet, mid-mat
    private const float TalonHopApex = 1.05f;      // the hop in, above the rim
    private const float TalonBigBounce = 1.45f;    // then the big bounce...
    private const float TalonSmallBounce = 0.65f;  // ...and a smaller one
    private const float MatGive = 0.09f;           // how far the mat sinks under him - as deep as the drawn dip
    // The dipped mat's centre in the background's pixels
    // (Tools/make_trampoline_dip.py), and its order: over the painting,
    // under him (he is at RiderOrder).
    private static readonly Vector2 MatDipCentrePx = new Vector2(2067.0f, 1383.0f);
    private const int MatDipOrder = 1;
    // How deep each landing dips the mat: the hop in, the big bounce's fall,
    // the small bounce's.
    private const float DipHopIn = 0.8f, DipBig = 1f, DipSmall = 0.6f;
    // Each jump drawing's soles, from its hips (printed by the cutter).
    private static readonly Vector2 CrouchSoles = new Vector2(-0.131f, -0.436f);  // talon_1
    private static readonly Vector2 TakeOffSoles = new Vector2(0.086f, -0.953f);  // talon_2
    private static readonly Vector2 TuckSoles = new Vector2(-0.270f, -0.390f);    // talon_3
    private static readonly Vector2 FallSoles = new Vector2(0.013f, -0.936f);     // talon_4
    private const float TrampolineX = 2.17f;

    private const float StairsX = -7.55f, StairsY = 0.37f;
    private const float ChuteX = -2.29f, ChuteY = 0.37f;

    [MenuItem("Tools/SALINLAHI/Build Parke Scene 1")]
    public static void BuildScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[SALINLAHI] Stop Play mode first - this rebuilds the scene, which Unity doesn't allow while the game is running.");
            return;
        }

        SpriteImportFixer.Verify(new[]
        {
            "park_play_background", "standing_uniform", "sitting_desk_uniform",
            "prop_bag", "fx_gleam", "ui_arrow", "ui_word_badge", "badge_parke",
            "akyat_1_uniform", "akyat_6_uniform", "akyat_11_uniform", "park_deck_railing",
            "sakay_1_uniform", "sakay_5_uniform", "talon_1_uniform", "talon_3_uniform",
            "walk_frame_1_uniform_left", "standing_uniform_left", "park_trampoline_dip",
            "idle_blink_half_uniform", "idle_blink_closed_uniform",
            "dausdos_1_uniform", "dausdos_4_uniform", "park_slide_corridor", "park_tube_front",
        }, "Parke Scene 1");
        SharpenImports();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Zoomed in, and moved to each word's equipment by CameraFocus - see
        // the note on CameraOrtho.
        GameObject camGO = new GameObject("Main Camera");
        Camera cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = CameraOrtho;
        cam.transform.position = new Vector3(FocusAkyat.x, FocusAkyat.y, -10);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGO.tag = "MainCamera";
        camGO.AddComponent<AudioListener>();

        // --- The playground, scaled from its own bounds to fill the view ---
        GameObject bg = new GameObject("Background_Parke");
        SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
        bgSr.sprite = LoadSprite("park_play_background");
        bgSr.sortingLayerName = "Background";
        bgSr.sortingOrder = 0;
        if (bgSr.sprite != null && bgSr.sprite.bounds.size.y > 0.0001f)
        {
            float s = Mathf.Max(ViewHeight / bgSr.sprite.bounds.size.y,
                                ViewWidth / bgSr.sprite.bounds.size.x);
            bg.transform.localScale = new Vector3(s, s, 1f);
        }

        // The deck railing he climbs in behind - see RailingCentrePx. A child
        // of the background, in its pixels, so it lands on the very pixels
        // it was cut from whatever scale the background is drawn at.
        CreateCutout(bg, bgSr, "Deck_Railing_Front", "park_deck_railing", RailingCentrePx, RailingOrder);
        // And the walkway he crosses to the slide - see CorridorCentrePx.
        CreateCutout(bg, bgSr, "Slide_Walkway_Front", "park_slide_corridor", CorridorCentrePx, RailingOrder);
        // And the tube in front of the slide's top - see TubeFrontCentrePx.
        CreateCutout(bg, bgSr, "Slide_Tube_Front", "park_tube_front", TubeFrontCentrePx, TubeFrontOrder);
        // The trampoline's mat, dipped (Tools/make_trampoline_dip.py): faded
        // in under Talon's landings by MatDip. Under him, over the painting.
        SpriteRenderer dipSr = CreateCutout(bg, bgSr, "Trampoline_Mat_Dip", "park_trampoline_dip",
                                            MatDipCentrePx, MatDipOrder);
        MatDip matDip = dipSr.gameObject.AddComponent<MatDip>();
        matDip.target = dipSr;
        dipSr.color = new Color(1f, 1f, 1f, 0f);

        CameraFocus focus = camGO.AddComponent<CameraFocus>();
        focus.bounds = bgSr;
        Transform focusAkyat = CreateMarker("Focus_Akyat", FocusAkyat);
        Transform focusDausdos = CreateMarker("Focus_Dausdos", FocusDausdos);
        Transform focusSakay = CreateMarker("Focus_Sakay", FocusSakay);
        Transform focusTalon = CreateMarker("Focus_Talon", FocusTalon);
        Transform focusRide = CreateMarker("Focus_Ride", FocusRide);

        // --- His bag, put down on the grass: nobody climbs a slide in one ---
        CreateProp("Prop_Bag", "prop_bag", BagX, 0.55f, StairsFootY);

        // --- The real player: on the lawn, and the only one that can jump ---
        GameObject playerGO = new GameObject("player_character");
        playerGO.tag = "Player";
        playerGO.transform.position = new Vector3(StartX, StairsFootY, 0f);

        SpriteRenderer playerSr = playerGO.AddComponent<SpriteRenderer>();
        playerSr.sprite = LoadSprite("standing_uniform");
        playerSr.sortingLayerName = "Player";
        playerSr.sortingOrder = 0;
        FitHeight(playerGO, playerSr, KyloHeight, StairsFootY);

        Rigidbody2D playerRb = playerGO.AddComponent<Rigidbody2D>();
        playerRb.gravityScale = 3f;
        playerRb.freezeRotation = true;

        // The full height of the art in its own units, so his feet - not his
        // middle - are what rest on the ground.
        BoxCollider2D playerCol = playerGO.AddComponent<BoxCollider2D>();
        if (playerSr.sprite != null)
            playerCol.size = new Vector2(playerSr.sprite.bounds.size.x * 0.5f,
                                         playerSr.sprite.bounds.size.y);

        PlayerMovement player = playerGO.AddComponent<PlayerMovement>();
        player.standingSprite = LoadSprite("standing_uniform");
        player.walkFrames = UniformWalkFrames();
        player.currentWakeStage = PlayerMovement.WakeStage.Standing;
        // About a third of his height: a bounce, not a launch off the screen.
        player.jumpForce = 6.0f;

        // His idle, while he waits for the first word and again after
        // Talon once he has landed on the trampoline.
        AddIdle(playerGO, player, "standing_uniform", true);

        VoiceCommand voiceCommand = playerGO.AddComponent<VoiceCommand>();
        voiceCommand.player = player;

        // Where Talon puts him: standing on the trampoline's mat.
        GameObject trampolineSpot = new GameObject("TrampolineSpot");
        // Centred, as FitHeight centres him: feet on the lawn.
        trampolineSpot.transform.position = new Vector3(TrampolineX, GroundY + KyloHeight * 0.5f, 0f);
        MoveToSpot stage = playerGO.AddComponent<MoveToSpot>();
        stage.target = playerGO.transform;
        stage.spot = trampolineSpot.transform;

        // --- The three places he turns up, as plain sprites ---
        GameObject climber = CreateClimber(playerSr.sprite);
        GameObject slider = CreateSlider(playerSr.sprite);
        GameObject onRider = CreateRider(playerSr.sprite, focus, focusRide, focusSakay);
        // Each stand-in idles while it waits for the next word. The climber
        // only once the climb is over and he stands on the deck: the idle
        // keys on the drawing, so it stays out of the way while the frames
        // play. Seated and deck poses have no blink drawings, so they breathe
        // and sway only; the seated one a little less, as a seated body does.
        // The slider idles at the slide's foot once the slide is over -
        // KyloIdle stands down while its PathSequence plays.
        AddIdle(slider, null, "standing_uniform", true);
        AddIdle(climber, null, "standing_uniform", true);
        // Sat on the carabao he breathes and sways once he has settled -
        // KyloIdle stands down while the getting-on plays.
        KyloIdle riderIdle = AddIdle(onRider, null, "sakay_5_uniform", false);
        riderIdle.breathDepth = 0.009f;
        riderIdle.swayDegrees = 0.3f;

        climber.SetActive(false);
        slider.SetActive(false);
        onRider.SetActive(false);

        // Two floors: the sand at the stairs, where he starts, and the lawn,
        // where MoveToSpot puts him for Talon. The sand stops short of the
        // lawn's ground so the two never overlap.
        CreateGround("Ground_Stairs", StairsFootY, -11f, -5.5f);
        CreateGround("Ground_Lawn", GroundY, -3f, 11f);

        CreateWall("Wall_Left", -9.3f);
        CreateWall("Wall_Right", 9.3f);

        // --- What lights up ---
        TimedOverlay gleamAkyat = CreateGleamAt("Gleam_Akyat", StairsX, StairsY, 2.6f);
        TimedOverlay gleamDausdos = CreateGleamAt("Gleam_Dausdos", ChuteX, ChuteY, 3.0f);
        TimedOverlay gleamSakay = CreateGleamAt("Gleam_Sakay", RiderX, -0.55f, 1.9f);
        TimedOverlay gleamTalon = CreateGleamAt("Gleam_Talon", TrampolineX, GroundY + 0.3f, 2.8f);
        // Talon's stand-in: off the carabao and onto the trampoline, landing
        // with the gleam. Switched on by Talon (it starts switched off).
        GameObject jumper = CreateJumper(playerSr.sprite, gleamTalon, matDip);

        // --- Word prompts ---
        GameObject uiRoot = new GameObject("UI_WordPrompts_Canvas");
        Canvas canvas = uiRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.overrideSorting = true;
        canvas.sortingLayerName = "UI";
        canvas.sortingOrder = 10;
        uiRoot.transform.position = Vector3.zero;
        uiRoot.transform.localScale = Vector3.one * PromptCanvasScale;
        uiRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(4000, 1200);
        uiRoot.AddComponent<GraphicRaycaster>();

        if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // Given in WORLD units and converted, so changing the canvas scale does
        // not move them. Each badge sits by the thing it names: right of the
        // stairs, the top of the chute, over the carabao, and to the right of
        // the trampoline - not over it, where his head lands.
        GameObject pAkyat = CreatePromptUI(uiRoot.transform, "Prompt_Akyat", "Akyat", OnCanvas(-5.6f, -1.6f));
        GameObject pDausdos = CreatePromptUI(uiRoot.transform, "Prompt_Dausdos", "Dausdos", OnCanvas(-1.2f, 1.3f));
        GameObject pSakay = CreatePromptUI(uiRoot.transform, "Prompt_Sakay", "Sakay", OnCanvas(6.6f, 0.75f));
        GameObject pTalon = CreatePromptUI(uiRoot.transform, "Prompt_Talon", "Talon", OnCanvas(4.4f, -1.6f));

        // --- Objectives: climb, slide, ride, jump ---
        // Each word's onShown moves the camera to its equipment, before Rachel
        // starts introducing it.
        var akyat = MakeObjective("Akyat", pAkyat);
        UnityEventTools.AddObjectPersistentListener<Transform>(akyat.onShown, focus.FocusOn, focusAkyat);
        UnityEventTools.AddPersistentListener(akyat.onCorrect, stage.Hide);
        // Switching the climber on starts the climb (playOnEnable), and the
        // controller waits for its PoseSequence before asking Dausdos.
        UnityEventTools.AddBoolPersistentListener(akyat.onCorrect, climber.SetActive, true);
        UnityEventTools.AddPersistentListener(akyat.onCorrect, gleamAkyat.Play);

        var dausdos = MakeObjective("Dausdos", pDausdos);
        UnityEventTools.AddObjectPersistentListener<Transform>(dausdos.onShown, focus.FocusOn, focusDausdos);
        // The slider starts exactly where the climber stopped, so swapping one
        // for the other does not show; switching it on starts the slide
        // (playOnEnable), and the controller waits for it before Sakay.
        UnityEventTools.AddBoolPersistentListener(dausdos.onCorrect, climber.SetActive, false);
        UnityEventTools.AddBoolPersistentListener(dausdos.onCorrect, slider.SetActive, true);
        UnityEventTools.AddPersistentListener(dausdos.onCorrect, gleamDausdos.Play);

        var sakay = MakeObjective("Sakay", pSakay);
        UnityEventTools.AddObjectPersistentListener<Transform>(sakay.onShown, focus.FocusOn, focusSakay);
        UnityEventTools.AddBoolPersistentListener(sakay.onCorrect, slider.SetActive, false);
        UnityEventTools.AddBoolPersistentListener(sakay.onCorrect, onRider.SetActive, true);
        UnityEventTools.AddPersistentListener(sakay.onCorrect, gleamSakay.Play);

        // Off the carabao and onto the trampoline (CreateJumper). The real
        // player stays hidden, as since Akyat: it still listens for words.
        var talon = MakeObjective("Talon", pTalon);
        UnityEventTools.AddObjectPersistentListener<Transform>(talon.onShown, focus.FocusOn, focusTalon);
        // The ride zooms back out by itself; this makes sure the camera can
        // never be left close-up whatever happens to the ride.
        UnityEventTools.AddPersistentListener(talon.onShown, focus.ZoomBack);
        // The rider hands over to the jumper, who starts sat exactly where
        // the rider is; the gleam comes when he lands on the mat.
        UnityEventTools.AddBoolPersistentListener(talon.onCorrect, onRider.SetActive, false);
        UnityEventTools.AddBoolPersistentListener(talon.onCorrect, jumper.SetActive, true);

        SceneObjectiveController controller = uiRoot.AddComponent<SceneObjectiveController>();
        controller.voiceCommand = voiceCommand;
        controller.playerMovement = player;
        controller.objectives = new[] { akyat, dausdos, sakay, talon };
        // The slide takes about six seconds and the walk to the carabao and
        // getting on about nine, the climb two; the default four would ask
        // the next word while he is still on the way.
        controller.maxActionWait = 12f;

        VoiceUIBuilder.BuildVoiceUI(voiceCommand, controller);
        // Still needed in the scene: SceneResultPanel looks the fader up at
        // run time to fade out of whichever button is pressed.
        SceneFaderBuilder.Build();

        // --- Level 3's first scene, so it starts the run ---
        GameObject runScoreGO = new GameObject("RunScore");
        RunScoreCounter runScore = runScoreGO.AddComponent<RunScoreCounter>();
        runScore.voiceCommand = voiceCommand;
        runScore.objectiveController = controller;
        runScore.resetOnStart = true;   // a fresh level, so a fresh total

        // --- The scene's summary, whose Next button hands on ---
        SceneResultPanelBuilder.Build(controller, voiceCommand, NextScene);

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();

        Debug.Log("[SALINLAHI] Parke Scene 1 built and saved to " + ScenePath +
                   ". Words: Akyat, Dausdos, Sakay, Talon. " +
                   "It starts Level 3's run and fades into " + NextScene + ".");
    }

    /// <summary>
    /// Scales a figure so it stands worldHeight tall with its feet on feetY,
    /// from the sprite's own bounds - so the standing (745 px) and seated
    /// (580 px) art share the scene without one sinking into the grass.
    /// </summary>
    private static void FitHeight(GameObject go, SpriteRenderer sr, float worldHeight, float feetY)
    {
        float s = 1f;
        if (sr.sprite != null && sr.sprite.bounds.size.y > 0.0001f)
            s = worldHeight / sr.sprite.bounds.size.y;
        go.transform.localScale = new Vector3(s, s, 1f);
        go.transform.position = new Vector3(go.transform.position.x,
                                             feetY + worldHeight * 0.5f, 0f);
    }

    /// <summary>
    /// The figure that climbs: akyat_1..11 on a PoseSequence, which plays
    /// them as soon as the figure is switched on and rests on standing_uniform
    /// - his idle drawing, standing on the deck, facing forward - and a
    /// FollowFrames that carries him up the stairs as they play, gliding
    /// without a stop from each frame's place to the next, and passing him
    /// behind the deck's railing once he is over the edge.
    ///
    /// The frames are drawn at standing_uniform's pixel size, so the scale
    /// that makes standing_uniform KyloHeight tall makes them the same boy.
    /// </summary>
    private static GameObject CreateClimber(Sprite standing)
    {
        var frames = new Sprite[12];
        for (int i = 0; i < 11; i++) frames[i] = LoadSprite("akyat_" + (i + 1) + "_uniform");
        frames[11] = standing;

        GameObject go = new GameObject("Kylo_Climb");
        go.transform.position = new Vector3(ClimbHips[0].x, ClimbHips[0].y, 0f);
        float s = standing != null && standing.bounds.size.y > 0.0001f
            ? KyloHeight / standing.bounds.size.y : 1f;
        go.transform.localScale = new Vector3(s, s, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingLayerName = "Player";
        sr.sortingOrder = ClimberOutsideOrder;

        PoseSequence climb = go.AddComponent<PoseSequence>();
        climb.target = sr;
        climb.frames = new Sprite[11];
        System.Array.Copy(frames, climb.frames, 11);
        climb.destinationSprite = frames[11];
        climb.framesPerSecond = ClimbFramesPerSecond;
        climb.playOnEnable = true;

        FollowFrames follow = go.AddComponent<FollowFrames>();
        follow.target = sr;
        follow.keys = frames;
        follow.points = new Vector3[ClimbHips.Length];
        for (int i = 0; i < ClimbHips.Length; i++)
            follow.points[i] = new Vector3(ClimbHips[i].x, ClimbHips[i].y, 0f);
        follow.framesPerSecond = ClimbFramesPerSecond;
        follow.scales = ClimbScales;
        follow.sortingOrders = new int[frames.Length];
        for (int i = 0; i < frames.Length; i++)
            follow.sortingOrders[i] = i >= InsideFromFrame ? ClimberInsideOrder : ClimberOutsideOrder;
        return go;
    }

    /// <summary>
    /// Dausdos: Kylo from where the climb left him on the deck, across the
    /// walkway behind the yellow tube, down the blue slide and onto his feet
    /// at its foot - see the constants under "Dausdos: down the slide".
    ///
    /// One PathSequence. Every step names its drawing, where his pivot ends
    /// up, his size and tilt there, how long it takes and how it eases. The
    /// slide steps speed up into the slope (In), run steady down it, and
    /// slow on the flat lip (Out), so he travels like something sliding
    /// rather than gliding. Steps that change drawings also move the pivot
    /// to the new drawing's own point (the standing drawing is centred on
    /// his middle, the rest on his hips) so he does not jump.
    /// </summary>
    private static GameObject CreateSlider(Sprite standing)
    {
        Sprite[] walk = UniformWalkFrames();
        Sprite crouch = LoadSprite("akyat_11_uniform");
        Sprite sit = LoadSprite("dausdos_1_uniform");
        Sprite lean = LoadSprite("dausdos_2_uniform");
        Sprite armsUp = LoadSprite("dausdos_3_uniform");
        Sprite land = LoadSprite("dausdos_4_uniform");

        float s = standing != null && standing.bounds.size.y > 0.0001f
            ? KyloHeight / standing.bounds.size.y : 1f;
        float half = KyloHeight * 0.5f;
        // Exactly the climber's last point: on the deck, at his deck size.
        Vector3 start = new Vector3(ClimbHips[ClimbHips.Length - 1].x, DeckFloorY + half * DeckScale, 0f);
        Vector3 crouchAt = new Vector3(CrouchEndX, WalkwayFloorY + ClimbCrouchSole * DeckScale, 0f);
        Vector3 landSoles = new Vector3(LandX + LandSoles.x, SlideFootY, 0f);

        GameObject go = new GameObject("Kylo_Slide");
        go.transform.position = start;
        go.transform.localScale = new Vector3(s, s, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = standing;
        sr.sortingLayerName = "Player";
        sr.sortingOrder = ClimberInsideOrder;

        PathSequence path = go.AddComponent<PathSequence>();
        path.target = sr;
        path.playOnEnable = true;
        path.steps = new[]
        {
            // On the deck, at his deck size, behind the railing.
            Step(standing, start, DeckScale, 0f, 0f, PathSequence.Ease.Linear, ClimberInsideOrder),
            Step(standing, start, DeckScale, 0f, 0.3f, PathSequence.Ease.Linear),
            // Across the walkway behind the tube.
            WalkStep(walk, new Vector3(WalkSlowX, WalkwayFloorY + half * DeckScale, 0f), DeckScale,
                     WalkSeconds, PathSequence.Ease.Linear),
            WalkStep(walk, new Vector3(WalkEndX, WalkwayFloorY + half * DeckScale, 0f), DeckScale,
                     WalkSlowSeconds, PathSequence.Ease.Out),
            // Crouches by the slide, behind the corner post - in the same
            // instant as the drawing changes (melting from the last walk
            // drawing), so his soles stay on the floor.
            Step(crouch, crouchAt, DeckScale, 0f, 0f, PathSequence.Ease.Linear),
            Step(crouch, crouchAt, DeckScale, 0f, 0.12f, PathSequence.Ease.Linear),
            // ...and sits down onto its top: the slide is in front of the
            // platform and its post, so from here on he is too - all but the
            // tube, which crosses in front of the slide's top.
            SeatStep(sit, 0, SeatTop, 0.84f, TiltTop, 0.35f, PathSequence.Ease.InOut, SliderFrontOrder),
            SeatStep(sit, 0, SeatTop, 0.84f, TiltTop, 0.22f, PathSequence.Ease.Linear),
            // Down the slide in ONE movement (flow): a smooth curve through
            // the same points as before, one speed rising from rest and
            // falling to rest on the lip, the tilt and size curving with it,
            // and each pose melting into the next. The four steps share
            // SlideSeconds by the length of their piece; their own
            // durations only add up to it.
            Flow(SeatStep(lean, 1, SeatUpper, 0.87f, TiltUpper, SlideSeconds * 0.24f, PathSequence.Ease.InOut)),
            Flow(SeatStep(armsUp, 2, SeatMiddle, 0.93f, TiltMiddle, SlideSeconds * 0.33f, PathSequence.Ease.InOut)),
            Flow(SeatStep(lean, 1, SeatLower, 0.97f, TiltLower, SlideSeconds * 0.26f, PathSequence.Ease.InOut)),
            Flow(SeatStep(sit, 0, SeatExit, 1f, TiltExit, SlideSeconds * 0.17f, PathSequence.Ease.InOut)),
            // A beat sat on the lip...
            SeatStep(sit, 0, SeatExit, 1f, TiltExit, 0.12f, PathSequence.Ease.Linear),
            // ...then off the end in one curved hop, melting into the crouch,
            // feet down onto the ground...
            Flow(Anchored(land, LandSoles, new Vector3(HopVia.x, HopVia.y, 0f), 0.2f, PathSequence.Ease.InOut)),
            Flow(Anchored(land, LandSoles, landSoles, 0.25f, PathSequence.Ease.InOut)),
            Anchored(land, LandSoles, landSoles, 0.12f, PathSequence.Ease.Linear),
            // ...and up: standing_uniform with his soles where the crouch's
            // were, the crouch melting away into it, and the idle after.
            Step(standing, new Vector3(SlideFootX, SlideFootY + half, 0f), 1f, 0f, 0f, PathSequence.Ease.Linear),
        };
        return go;
    }

    /// <summary>
    /// Sakay: from where the slide left him (standing at its foot) to sat on
    /// the carabao - see the constants under "Sakay: onto the carabao".
    ///
    /// Walking right to it with the walk cycle (he comes from the left), he
    /// slows to a stop beside its flank - then the drawing changes to
    /// sakay_1, facing LEFT like the carabao, leaning in with his palms on
    /// its back: he has turned to it. That moment the camera starts easing
    /// in. A palm on its back by his hip, he brings his near knee up over it
    /// and pushes himself up (sakay_2), lifts his seat up over its back and
    /// lowers it onto the saddle in one curve (sakay_3), settles his weight
    /// with a small shift back and forward (sakay_4), and sits up
    /// comfortably, hands resting on his thighs (sakay_5). After a moment
    /// sat there the camera eases back out to the scene's own zoom before
    /// the next word comes up.
    ///
    /// Every getting-on drawing is placed by the part of him that touches
    /// the carabao or the ground - soles on the sand, palm on its back, the
    /// back of his seat on the saddle - so none of them float or sink as the
    /// drawings change. His hands never go near its head or horns.
    /// </summary>
    private static GameObject CreateRider(Sprite standing, CameraFocus focus, Transform focusRide,
                                          Transform focusBack)
    {
        Sprite[] walk = UniformWalkFrames();
        Sprite mount = LoadSprite("sakay_1_uniform");
        Sprite push = LoadSprite("sakay_2_uniform");
        Sprite lift = LoadSprite("sakay_3_uniform");
        Sprite settle = LoadSprite("sakay_4_uniform");
        Sprite ride = LoadSprite("sakay_5_uniform");

        float s = standing != null && standing.bounds.size.y > 0.0001f
            ? KyloHeight / standing.bounds.size.y : 1f;
        float half = KyloHeight * 0.5f;
        // Exactly where the slide left him.
        Vector3 start = new Vector3(SlideFootX, SlideFootY + half, 0f);
        Vector3 Stand(Vector2 feet) => new Vector3(feet.x, feet.y + half, 0f);
        Vector3 At(Vector2 p) => new Vector3(p.x, p.y, 0f);

        GameObject go = new GameObject("Kylo_OnCarabao");
        go.transform.position = start;
        go.transform.localScale = new Vector3(s, s, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = standing;
        sr.sortingLayerName = "Player";
        sr.sortingOrder = RiderOrder;

        Vector2 from = new Vector2(SlideFootX, SlideFootY);
        float legA = Vector2.Distance(from, RideWalkVia) / RideWalkSpeed;
        float legB = Vector2.Distance(RideWalkVia, RideWalkSlow) / RideWalkSpeed;
        // Ease.Out starts at twice its average speed: this long a stop
        // starts at his walking pace.
        float stop = 2f * Vector2.Distance(RideWalkSlow, RideWalkEnd) / RideWalkSpeed;

        PathSequence.Step turn = Anchored(mount, MountSoles, new Vector3(RideWalkEnd.x, RideWalkEnd.y, 0f),
                                          0f, PathSequence.Ease.Linear);
        UnityEventTools.AddObjectPersistentListener<Transform>(turn.onStart, focus.FocusOn, focusRide);
        UnityEventTools.AddFloatPersistentListener(turn.onStart, focus.ZoomTo, RideZoom);

        PathSequence.Step back = Anchored(ride, RideSeat, At(SaddleSeat), 1.2f, PathSequence.Ease.Linear);
        UnityEventTools.AddObjectPersistentListener<Transform>(back.onStart, focus.FocusOn, focusBack);
        UnityEventTools.AddPersistentListener(back.onStart, focus.ZoomBack);

        PathSequence path = go.AddComponent<PathSequence>();
        path.target = sr;
        path.playOnEnable = true;
        path.steps = new[]
        {
            Step(standing, start, 1f, 0f, 0f, PathSequence.Ease.Linear, RiderOrder),
            Step(standing, start, 1f, 0f, 0.2f, PathSequence.Ease.Linear),
            // Across to the carabao, in front of the riders' bases...
            RideWalk(walk, Stand(RideWalkVia), legA, PathSequence.Ease.Linear),
            RideWalk(walk, Stand(RideWalkSlow), legB, PathSequence.Ease.Linear),
            RideWalk(walk, Stand(RideWalkEnd), stop, PathSequence.Ease.Out),
            // ...turns to it beside its flank and leans in, palms on its
            // back (the camera starts in)...
            turn,
            Anchored(mount, MountSoles, new Vector3(RideWalkEnd.x, RideWalkEnd.y, 0f), 0.4f, PathSequence.Ease.Linear),
            // ...a palm on its back by his hip, near knee up over it, and he
            // pushes himself up...
            Anchored(push, PushHands, At(PushHandsAt), 0.22f, PathSequence.Ease.InOut),
            Anchored(push, PushHands, At(PushHandsAt + new Vector2(0f, PushRise)), 0.28f, PathSequence.Ease.Out),
            // ...lifts his seat up over its back and lowers it onto the
            // saddle, in one curve...
            Flow(Anchored(lift, LiftSeat, At(LiftAt), 0.3f, PathSequence.Ease.InOut)),
            Flow(Anchored(lift, LiftSeat, At(SaddleSeat + new Vector2(0f, 0.04f)), 0.3f, PathSequence.Ease.InOut)),
            // ...settles his weight in, shifts back a touch and forward to sit
            // square in the middle of the saddle...
            Anchored(settle, SettleSeat, At(SaddleSeat + new Vector2(0.025f, -0.012f)), 0.22f, PathSequence.Ease.Out),
            Anchored(settle, SettleSeat, At(SaddleSeat + new Vector2(-0.01f, 0f)), 0.26f, PathSequence.Ease.InOut),
            // ...and sits up comfortably, hands resting on his thighs.
            Anchored(ride, RideSeat, At(SaddleSeat), 0.3f, PathSequence.Ease.InOut),
            // Sat, close up, for a moment...
            Anchored(ride, RideSeat, At(SaddleSeat), RideHoldSeconds, PathSequence.Ease.Linear),
            // ...then the camera eases back out before the next word.
            back,
        };
        return go;
    }

    /// <summary>
    /// Talon: from sat on the carabao to standing on the trampoline - see the
    /// constants under "Talon: off the carabao and onto the trampoline".
    ///
    /// He gets off the near side: shifts his weight back (sakay_4), lifts his
    /// seat off the saddle as his leg swings back over (sakay_3), lowers
    /// himself down its side with a palm on its rump (sakay_2), and drops
    /// the last bit onto the sand, landing soft in a crouch (talon_1) before
    /// he stands (standing_uniform_left) - all facing left, the way he then
    /// goes. He
    /// walks left to the trampoline's rim, crouches, and hops in onto the
    /// middle of the mat. The mat gives under him and throws him up: a big
    /// bounce with his knees tucked at the top, then a smaller one, and he
    /// stands. Up is quick and slows to the top (Ease.Out), down starts slow
    /// and speeds up (Ease.In), like a real jump; each landing is the
    /// crouch, sunk a touch into the mat and back.
    /// </summary>
    private static GameObject CreateJumper(Sprite standing, TimedOverlay gleam, MatDip mat)
    {
        Sprite[] walk = LeftWalkFrames();
        Sprite standLeft = LoadSprite("standing_uniform_left");
        Sprite push = LoadSprite("sakay_2_uniform");
        Sprite lift = LoadSprite("sakay_3_uniform");
        Sprite settle = LoadSprite("sakay_4_uniform");
        Sprite ride = LoadSprite("sakay_5_uniform");
        Sprite crouch = LoadSprite("talon_1_uniform");
        Sprite takeOff = LoadSprite("talon_2_uniform");
        Sprite tuck = LoadSprite("talon_3_uniform");
        Sprite fall = LoadSprite("talon_4_uniform");

        float s = standing != null && standing.bounds.size.y > 0.0001f
            ? KyloHeight / standing.bounds.size.y : 1f;
        float half = KyloHeight * 0.5f;
        Vector3 Stand(Vector2 feet) => new Vector3(feet.x, feet.y + half, 0f);
        Vector3 At(Vector2 p) => new Vector3(p.x, p.y, 0f);
        Vector2 up(Vector2 p, float h) => new Vector2(p.x, p.y + h);

        GameObject go = new GameObject("Kylo_Trampoline");
        go.SetActive(false);
        // Already where the ride left him, sat in the saddle, so nothing can
        // show him anywhere else before the first step places him.
        go.transform.position = At(SaddleSeat - RideSeat);
        go.transform.localScale = new Vector3(s, s, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ride;
        sr.sortingLayerName = "Player";
        sr.sortingOrder = RiderOrder;

        // The walk to the rim is one curve through its points, at a walker's
        // speed (Ease.Walk: picking up, steady, slowing to a stop - on
        // average 78% of his stride speed); only the total time matters, so
        // each leg's share is just its length.
        float legA = Vector2.Distance(DismountLand, TalonWalkBend);
        float legB = Vector2.Distance(TalonWalkBend, TalonWalkVia);
        float legC = Vector2.Distance(TalonWalkVia, TalonRim);
        float pace = RideWalkSpeed * TalonWalkAverage;

        // Lands: the crouch, sunk into the mat and back up - the mat dipping
        // under him as his feet touch (MatDip), by how far he fell.
        PathSequence.Step[] Land(Vector2 feet, bool withGleam, float dip)
        {
            PathSequence.Step touch = Anchored(crouch, CrouchSoles, At(feet), 0f, PathSequence.Ease.Linear);
            if (withGleam) UnityEventTools.AddPersistentListener(touch.onStart, gleam.Play);
            UnityEventTools.AddFloatPersistentListener(touch.onStart, mat.Dip, dip);
            return new[]
            {
                touch,
                Anchored(crouch, CrouchSoles, At(up(feet, -MatGive)), 0.08f, PathSequence.Ease.Out),
                Anchored(crouch, CrouchSoles, At(feet), 0.1f, PathSequence.Ease.InOut),
            };
        }

        // One jump: off his toes, up to the top tucked, down legs straight.
        PathSequence.Step[] Jump(Vector2 from, Vector2 to, float height, float upTime, float downTime)
        {
            Vector2 mid = Vector2.Lerp(from, to, 0.5f);
            Vector2 lift = Vector2.Lerp(from, to, 0.12f);
            return new[]
            {
                Anchored(takeOff, TakeOffSoles, At(up(lift, 0.25f)), 0.1f, PathSequence.Ease.Linear),
                Anchored(tuck, TuckSoles, At(up(mid, height)), upTime, PathSequence.Ease.Out),
                Anchored(fall, FallSoles, At(to), downTime, PathSequence.Ease.In),
            };
        }

        var steps = new System.Collections.Generic.List<PathSequence.Step>
        {
            // Where the ride left him, sat in the saddle...
            Anchored(ride, RideSeat, At(SaddleSeat), 0f, PathSequence.Ease.Linear),
            Anchored(ride, RideSeat, At(SaddleSeat), 0.15f, PathSequence.Ease.Linear),
            // ...shifts his weight back in the saddle, ready to get off...
            Anchored(settle, SettleSeat, At(SaddleSeat + DismountShift), 0.22f, PathSequence.Ease.InOut),
            // ...lifts his seat up off it as his leg swings back over its
            // back...
            Anchored(lift, LiftSeat, At(LiftAt), 0.28f, PathSequence.Ease.InOut),
            // ...a palm on its rump, his knee coming back across, and he
            // lowers himself down its side...
            Anchored(push, PushHands, At(PushHandsAt + new Vector2(0f, PushRise)), 0.24f, PathSequence.Ease.InOut),
            Anchored(push, PushHands, At(PushHandsAt), 0.14f, PathSequence.Ease.In),
            // ...drops the last bit onto the sand, landing soft with his
            // knees bent...
            Anchored(crouch, CrouchSoles, At(DismountLand), 0.16f, PathSequence.Ease.In),
            Anchored(crouch, CrouchSoles, At(DismountLand + new Vector2(0f, -0.02f)), 0.08f, PathSequence.Ease.Out),
            Anchored(crouch, CrouchSoles, At(DismountLand), 0.12f, PathSequence.Ease.InOut),
            // ...stands up, facing the way he is going, and sets off.
            Step(standLeft, Stand(DismountLand), 1f, 0f, 0f, PathSequence.Ease.Linear),
            Step(standLeft, Stand(DismountLand), 1f, 0f, 0.22f, PathSequence.Ease.Linear),
            // ...walks left over the grass, above the stepping stones, in
            // one smooth curve, his steps keeping pace with the ground...
            Flow(TalonWalk(walk, Stand(TalonWalkBend), legA / pace, PathSequence.Ease.Walk)),
            Flow(TalonWalk(walk, Stand(TalonWalkVia), legB / pace, PathSequence.Ease.Walk)),
            Flow(TalonWalk(walk, Stand(TalonRim), legC / pace, PathSequence.Ease.Walk)),
            // ...crouches at the rim, and hops in.
            Anchored(crouch, CrouchSoles, At(TalonRim), 0f, PathSequence.Ease.Linear),
            Anchored(crouch, CrouchSoles, At(TalonRim), 0.2f, PathSequence.Ease.Linear),
        };
        steps.AddRange(Jump(TalonRim, TalonMat, TalonHopApex, 0.32f, 0.3f));
        steps.AddRange(Land(TalonMat, true, DipHopIn));
        steps.AddRange(Jump(TalonMat, TalonMat, TalonBigBounce, 0.42f, 0.4f));
        steps.AddRange(Land(TalonMat, false, DipBig));
        steps.AddRange(Jump(TalonMat, TalonMat, TalonSmallBounce, 0.28f, 0.26f));
        steps.AddRange(Land(TalonMat, false, DipSmall));
        // Up out of the crouch, standing on the mat, facing the way he came in.
        steps.Add(Step(standLeft, Stand(TalonMat), 1f, 0f, 0f, PathSequence.Ease.Linear));
        steps.Add(Step(standLeft, Stand(TalonMat), 1f, 0f, 0.3f, PathSequence.Ease.Linear));

        PathSequence path = go.AddComponent<PathSequence>();
        path.target = sr;
        path.playOnEnable = true;
        path.crossfade = 0.08f;     // quick changes in the air: a shorter afterimage
        path.steps = steps.ToArray();

        // Stood on the mat he idles, blinking, facing left.
        KyloIdle idle = AddIdle(go, null, "standing_uniform_left", false);
        idle.blinkHalf = LoadSprite("idle_blink_half_uniform_left");
        idle.blinkClosed = LoadSprite("idle_blink_closed_uniform_left");
        return go;
    }

    private static Sprite[] LeftWalkFrames()
    {
        Sprite[] frames = new Sprite[4];
        for (int i = 0; i < 4; i++) frames[i] = LoadSprite("walk_frame_" + (i + 1) + "_uniform_left");
        return frames;
    }

    /// <summary>A step of the walk to the trampoline: a walk cycle tied to
    /// the ground (TalonStride a drawing), so it slows with him.</summary>
    private static PathSequence.Step TalonWalk(Sprite[] frames, Vector3 to, float duration, PathSequence.Ease ease)
    {
        PathSequence.Step step = RideWalk(frames, to, duration, ease);
        step.strideLength = TalonStride;
        return step;
    }

    private static PathSequence.Step RideWalk(Sprite[] frames, Vector3 to, float duration, PathSequence.Ease ease)
    {
        PathSequence.Step step = WalkStep(frames, to, 1f, duration, ease);
        step.cycleFps = RideWalkCycleFps;
        return step;
    }

    private static PathSequence.Step Step(Sprite sprite, Vector3 to, float scale, float angle,
                                          float duration, PathSequence.Ease ease, int order = -1)
    {
        return new PathSequence.Step
        {
            sprites = new[] { sprite }, to = to, scale = scale, angle = angle,
            duration = duration, ease = ease, sortingOrder = order,
        };
    }

    private static PathSequence.Step WalkStep(Sprite[] frames, Vector3 to, float scale, float duration,
                                              PathSequence.Ease ease)
    {
        return new PathSequence.Step
        {
            sprites = frames, cycleFps = 8f, footsteps = true, to = to, scale = scale,
            duration = duration, ease = ease,
        };
    }

    /// <summary>
    /// A slide step given by where his SEAT goes - see SlideSeatOffset. The
    /// seat is the step's anchor, so PathSequence keeps it on the path
    /// whatever his tilt and size.
    /// </summary>
    private static PathSequence.Step SeatStep(Sprite sprite, int drawing, Vector2 seat, float scale,
                                              float angle, float duration, PathSequence.Ease ease,
                                              int order = -1)
    {
        PathSequence.Step step = Step(sprite, new Vector3(seat.x, seat.y, 0f), scale, angle,
                                      duration, ease, order);
        step.anchor = SlideSeatOffset[drawing];
        return step;
    }

    /// <summary>A step at full size, upright, given by where a point of the drawing goes.</summary>
    private static PathSequence.Step Anchored(Sprite sprite, Vector2 anchor, Vector3 to,
                                              float duration, PathSequence.Ease ease)
    {
        PathSequence.Step step = Step(sprite, to, 1f, 0f, duration, ease);
        step.anchor = anchor;
        return step;
    }

    private static PathSequence.Step Flow(PathSequence.Step step)
    {
        step.flow = true;
        return step;
    }

    /// <summary>
    /// A piece of the background laid exactly back over itself, in front of
    /// Kylo (Player layer, above his order), so he can be behind it. A child of
    /// the background, in its pixels, so it lands on the very pixels it was
    /// cut from whatever scale the background is drawn at.
    /// </summary>
    private static SpriteRenderer CreateCutout(GameObject bg, SpriteRenderer bgSr, string name, string sprite,
                                               Vector2 centrePx, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(bg.transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite(sprite);
        sr.sortingLayerName = "Player";
        sr.sortingOrder = order;
        if (bgSr.sprite != null)
        {
            float ppu = bgSr.sprite.pixelsPerUnit;
            Rect r = bgSr.sprite.rect;
            go.transform.localPosition = new Vector3(
                (centrePx.x - r.width * 0.5f) / ppu,
                (r.height * 0.5f - centrePx.y) / ppu, 0f);
        }
        return sr;
    }

    /// <summary>
    /// Gives a figure KyloIdle: breathing, sway and - for the standing
    /// drawing, which has blink drawings made from it - blinking.
    /// </summary>
    private static KyloIdle AddIdle(GameObject go, PlayerMovement player, string restSprite, bool blinks)
    {
        KyloIdle idle = go.AddComponent<KyloIdle>();
        idle.target = go.GetComponent<SpriteRenderer>();
        idle.player = player;
        idle.restSprite = LoadSprite(restSprite);
        if (blinks)
        {
            idle.blinkHalf = LoadSprite("idle_blink_half_uniform");
            idle.blinkClosed = LoadSprite("idle_blink_closed_uniform");
        }
        return idle;
    }

    private static Vector3 OnCanvas(float worldX, float worldY)
    {
        return new Vector3(worldX / PromptCanvasScale, worldY / PromptCanvasScale, 0f);
    }

    private static Transform CreateMarker(string name, Vector2 at)
    {
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(at.x, at.y, 0f);
        return go.transform;
    }

    /// <summary>
    /// Turns mipmaps off on Kylo's art - see KyloSprites. Only reimports a
    /// sprite that still has them, so rebuilding the scene costs nothing once
    /// they are fixed.
    /// </summary>
    private static void SharpenImports()
    {
        foreach (string name in KyloSprites)
        {
            var importer = AssetImporter.GetAtPath(SpriteFolder + name + ".png") as TextureImporter;
            if (importer == null || !importer.mipmapEnabled) continue;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }

    private static void CreateGround(string name, float topY, float fromX, float toX)
    {
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3((fromX + toX) * 0.5f, topY - 0.25f, 0f);
        go.AddComponent<BoxCollider2D>().size = new Vector2(toX - fromX, 0.5f);
    }

    private static GameObject CreateFigure(string name, string spriteFile,
                                            float x, float feetY, float worldHeight)
    {
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(x, 0f, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite(spriteFile);
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 0;
        FitHeight(go, sr, worldHeight, feetY);
        return go;
    }

    private static void CreateProp(string name, string spriteFile, float x, float worldHeight, float baseY)
    {
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(x, 0f, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite(spriteFile);
        sr.sortingLayerName = "Props";
        sr.sortingOrder = 6;
        FitHeight(go, sr, worldHeight, baseY);
    }

    private static TimedOverlay CreateGleamAt(string name, float x, float y, float worldSize)
    {
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(x, y, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite("fx_gleam");
        sr.sortingLayerName = "Props";
        sr.sortingOrder = 40;
        sr.color = new Color(1f, 1f, 1f, 0f);

        float s = 1f;
        if (sr.sprite != null && sr.sprite.bounds.size.y > 0.0001f)
            s = worldSize / sr.sprite.bounds.size.y;
        go.transform.localScale = new Vector3(s, s, 1f);

        TimedOverlay fx = go.AddComponent<TimedOverlay>();
        fx.overlay = sr;
        fx.peakAlpha = 0.9f;
        fx.fadeInDuration = 0.25f;
        fx.holdDuration = 0.5f;
        fx.fadeOutDuration = 0.6f;
        return fx;
    }

    private static Sprite[] UniformWalkFrames()
    {
        return new[]
        {
            LoadSprite("walk_frame_1_uniform"), LoadSprite("walk_frame_2_uniform"),
            LoadSprite("walk_frame_3_uniform"), LoadSprite("walk_frame_4_uniform"),
        };
    }

    private static void CreateWall(string name, float x)
    {
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(x, 0f, 0f);
        go.AddComponent<BoxCollider2D>().size = new Vector2(1f, 20f);
    }

    private static SceneObjectiveController.SceneObjective MakeObjective(string word, GameObject prompt)
    {
        return new SceneObjectiveController.SceneObjective
        {
            word = word,
            promptRoot = prompt,
            instructionClip = VoiceClipLibrary.ForWord(word),
            onCorrect = new UnityEngine.Events.UnityEvent(),
        };
    }

    private static void AddToBuildSettings()
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in scenes) if (s.path == ScenePath) return;
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static GameObject CreatePromptUI(Transform parent, string name, string word, Vector3 localPos)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchoredPosition3D = localPos;
        rootRect.sizeDelta = new Vector2(260, 100);

        GameObject badgeGO = new GameObject("Badge", typeof(RectTransform));
        badgeGO.transform.SetParent(root.transform, false);
        Image badgeImg = badgeGO.AddComponent<Image>();
        badgeImg.sprite = LoadSprite("ui_word_badge");
        badgeGO.GetComponent<RectTransform>().sizeDelta = new Vector2(220, 70);

        GameObject textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(badgeGO.transform, false);
        Text text = textGO.AddComponent<Text>();
        text.text = word;
        text.font = UIFont.Get();
        text.fontSize = 36;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        GameObject arrowGO = new GameObject("Arrow", typeof(RectTransform));
        arrowGO.transform.SetParent(root.transform, false);
        Image arrowImg = arrowGO.AddComponent<Image>();
        arrowImg.sprite = LoadSprite("ui_arrow");
        RectTransform arrowRect = arrowGO.GetComponent<RectTransform>();
        arrowRect.sizeDelta = new Vector2(50, 50);
        arrowRect.anchoredPosition = new Vector2(0, 55);

        root.SetActive(false);
        return root;
    }

    private static Sprite LoadSprite(string spriteFile)
    {
        string path = SpriteFolder + spriteFile + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogWarning("[SALINLAHI] Could not load sprite at " + path);
        return sprite;
    }
}
