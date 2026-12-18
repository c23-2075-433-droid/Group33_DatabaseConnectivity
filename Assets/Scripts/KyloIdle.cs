using UnityEngine;

/// <summary>
/// Kylo's idle: what he does while the scene waits for a word.
///
/// Three things, all small, all around the spot he is standing on:
///
///   * He BREATHES - a slow swell, about one percent taller and a touch
///     narrower, once every three seconds or so.
///   * He SWAYS - his weight drifts a fraction of a degree from foot to foot
///     on a slower, uneven rhythm, so the breath never lines up with it into
///     something that reads as a loop.
///   * He BLINKS - every few seconds, at random, now and then twice. The
///     blink is drawn: idle_blink_half_uniform and idle_blink_closed_uniform
///     are standing_uniform itself with only the eye repainted (see
///     Tools/make_idle_blink_frames.py), so nothing else about him changes.
///
/// Everything is pinned at his FEET. Breathing and swaying both scale and
/// turn the figure, which on its own would push his shoes into the ground or
/// lift them off it; after each change the figure is moved back so the point
/// between his soles is exactly where it was. He never drifts from his spot.
///
/// WHEN IT RUNS. Only while he is standing still in his idle drawing. The
/// moment anything else happens to him - a walk, a run, a jump, a pose being
/// animated, a climb, being hidden or moved by MoveToSpot - it stands down,
/// puts his scale and rotation back exactly, and takes away only the tiny
/// nudge it added itself, so whatever moved him keeps its move. When he is
/// still again it re-anchors to wherever he now stands and fades back in over
/// about half a second, so the change between action and idle is never a
/// snap.
///
/// Why not an Animator: PlayerMovement, PoseSequence and WakeUpSequence all
/// set the sprite from code every frame, and an Animator writing the same
/// sprite would fight them. This writes the sprite only while he is showing
/// his idle drawing, and only in LateUpdate - after PlayerMovement has put
/// that drawing back - so it can never cover up an action.
///
/// Works with or without a PlayerMovement. With one (the real player) it also
/// watches his Rigidbody2D and the action flags; without one (a plain sprite
/// standing in for him, like the figures in Parke Scene 1) it watches only
/// that its drawing is up and that nothing has moved it lately.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]   // after FollowFrames and anything else that places him
public class KyloIdle : MonoBehaviour
{
    [Tooltip("The renderer to animate. Defaults to this object's own.")]
    public SpriteRenderer target;

    [Tooltip("The real player, if this is him. Leave empty on a plain figure.")]
    public PlayerMovement player;

    [Header("Drawings")]
    [Tooltip("The drawing he idles in. With a PlayerMovement, its standingSprite " +
             "is used instead, so a change of clothes is followed.")]
    public Sprite restSprite;

    [Tooltip("Eyes half shut. Leave both blink drawings empty for no blinking.")]
    public Sprite blinkHalf;

    [Tooltip("Eyes shut.")]
    public Sprite blinkClosed;

    [Header("Breathing")]
    [Range(0f, 0.04f)] public float breathDepth = 0.012f;
    [Tooltip("Breaths per second.")]
    public float breathRate = 0.3f;

    [Header("Sway")]
    [Range(0f, 2f)] public float swayDegrees = 0.5f;
    [Tooltip("Sways per second - slower than the breath, and not a multiple of it.")]
    public float swayRate = 0.13f;

    [Header("Blinking")]
    public float blinkEveryMin = 2.2f;
    public float blinkEveryMax = 5.0f;
    [Range(0f, 1f)] public float doubleBlinkChance = 0.18f;

    [Header("Feet")]
    [Tooltip("How far above the bottom of the drawing his soles are, in the " +
             "sprite's own units. 0 for a drawing that ends at his shoes.")]
    public float solesAboveBottom = 0f;

    [Header("Easing")]
    [Tooltip("Seconds to fade the idle in after he comes to rest.")]
    public float blendIn = 0.6f;
    [Tooltip("Seconds he must be still before the idle starts.")]
    public float settleTime = 0.15f;

    // Blink timing, in seconds: half shut, shut, half open.
    private const float HalfTime = 0.045f, ClosedTime = 0.075f, OpenTime = 0.05f;
    private const float DoubleGap = 0.12f;

    // Under this much movement in a frame, in world units, counts as still:
    // a body resting on the ground still settles by a hair now and then.
    private const float StillEnough = 0.002f;
    // A walk is any sideways speed; vertically only a real jump or fall
    // counts, not the solver's resting jitter against the ground.
    private const float WalkingSpeed = 0.05f, FallingSpeed = 0.5f;

    private Rigidbody2D body;
    private PathSequence path;

    private bool anchored;
    private Vector3 baseScale;
    private Quaternion baseRotation;
    private Vector3 basePosition;
    private Vector3 feetWorld;
    private Vector3 lastNudge;          // what this added to the position last frame

    private float weight;
    private float still;
    private Vector3 lastSeenPosition;

    private float breathPhase, swayPhase, swayPhase2;
    private float blinkWait;
    private float blinkClock = -1f;     // < 0: not blinking
    private bool blinkTwice;

    private void Awake()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        if (player == null) player = GetComponent<PlayerMovement>();
        body = GetComponent<Rigidbody2D>();
        path = GetComponent<PathSequence>();

        // Out of step with anyone else idling in the scene.
        breathPhase = Random.value * Mathf.PI * 2f;
        swayPhase = Random.value * Mathf.PI * 2f;
        swayPhase2 = Random.value * Mathf.PI * 2f;
        blinkWait = Random.Range(0.8f, blinkEveryMax);
    }

    private void OnEnable()
    {
        anchored = false;
        weight = 0f;
        still = 0f;
        lastSeenPosition = transform.position;
        lastNudge = Vector3.zero;
    }

    private void OnDisable()
    {
        Release();
        if (IsBlinkFrame(Sprite())) Show(Rest());
    }

    private void LateUpdate()
    {
        if (!CanIdle())
        {
            Release();
            if (IsBlinkFrame(Sprite())) Show(Rest());
            still = 0f;
            lastSeenPosition = transform.position;
            return;
        }

        if (!anchored)
        {
            // Wait until he has truly come to rest, so the place he breathes
            // around is where he ends up, not somewhere he is passing through.
            bool moved = (transform.position - lastSeenPosition).sqrMagnitude > StillEnough * StillEnough;
            lastSeenPosition = transform.position;
            still = moved ? 0f : still + Time.deltaTime;
            if (still < settleTime) return;
            Anchor();
        }

        float dt = Time.deltaTime;
        weight = blendIn > 0f ? Mathf.Min(1f, weight + dt / blendIn) : 1f;
        float w = weight * weight * (3f - 2f * weight);     // smoothstep

        Breathe(dt, w);
        Blink(dt, w);
    }

    // --- When ---

    private bool CanIdle()
    {
        if (target == null || !target.enabled) return false;

        Sprite s = Sprite();
        if (s == null || (s != Rest() && !IsBlinkFrame(s))) return false;

        // Carried along a path (Parke's slide): it holds his standing drawing
        // at the start and end, but he is moving, not idling.
        if (path != null && path.IsPlaying) return false;

        if (player != null)
        {
            if (player.IsActionPlaying) return false;
            if (player.currentWakeStage != PlayerMovement.WakeStage.Standing) return false;
        }

        if (body != null && body.bodyType == RigidbodyType2D.Dynamic &&
            (Mathf.Abs(body.linearVelocity.x) > WalkingSpeed ||
             Mathf.Abs(body.linearVelocity.y) > FallingSpeed))
            return false;

        return true;
    }

    // --- Breath and sway ---

    private void Anchor()
    {
        baseScale = transform.localScale;
        baseRotation = transform.localRotation;
        basePosition = transform.position;
        feetWorld = transform.TransformPoint(FeetLocal());
        lastNudge = Vector3.zero;
        weight = 0f;
        anchored = true;
    }

    private void Breathe(float dt, float w)
    {
        breathPhase += dt * breathRate * Mathf.PI * 2f;
        swayPhase += dt * swayRate * Mathf.PI * 2f;
        swayPhase2 += dt * swayRate * 2.37f * Mathf.PI * 2f;

        // A breath in is a little slower than the breath out: a sine bent
        // towards its top, and a faint second harmonic so no two look alike.
        float b = Mathf.Sin(breathPhase);
        float swell = (b + 0.18f * Mathf.Sin(breathPhase * 2f + 0.6f)) * breathDepth * w;

        float lean = (Mathf.Sin(swayPhase) + 0.35f * Mathf.Sin(swayPhase2)) / 1.35f
                     * swayDegrees * w;

        // Taller and very slightly narrower, the way a chest works.
        transform.localScale = new Vector3(baseScale.x * (1f - swell * 0.35f),
                                           baseScale.y * (1f + swell),
                                           baseScale.z);
        transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, lean);

        // Pin the feet: move the figure so the point between his soles is
        // exactly where it was when he came to rest.
        transform.position = basePosition;
        Vector3 feetNow = transform.TransformPoint(FeetLocal());
        lastNudge = feetWorld - feetNow;
        transform.position = basePosition + lastNudge;
    }

    /// <summary>
    /// Stop, leaving him exactly as found: scale and rotation back, and only
    /// this component's own nudge taken off the position - if something moved
    /// him this frame (a teleport onto the trampoline), that move stands.
    /// </summary>
    private void Release()
    {
        if (!anchored) return;
        anchored = false;
        weight = 0f;
        blinkClock = -1f;

        transform.localScale = baseScale;
        transform.localRotation = baseRotation;
        transform.position -= lastNudge;
        lastNudge = Vector3.zero;
    }

    private Vector3 FeetLocal()
    {
        Sprite s = Rest();
        if (s == null) return Vector3.zero;
        Bounds b = s.bounds;
        return new Vector3(b.center.x, b.min.y + solesAboveBottom, 0f);
    }

    // --- Blink ---

    private void Blink(float dt, float w)
    {
        if (blinkHalf == null && blinkClosed == null) return;

        if (blinkClock < 0f)
        {
            if (IsBlinkFrame(Sprite())) Show(Rest());
            if (w < 0.9f) return;               // not while easing in
            blinkWait -= dt;
            if (blinkWait > 0f) return;
            blinkClock = 0f;
            blinkTwice = Random.value < doubleBlinkChance;
        }

        blinkClock += dt;
        float one = HalfTime + ClosedTime + OpenTime;
        float t = blinkClock;
        if (blinkTwice && t > one + DoubleGap) t -= one + DoubleGap;
        float total = blinkTwice ? one * 2f + DoubleGap : one;

        if (blinkClock >= total)
        {
            blinkClock = -1f;
            blinkWait = Random.Range(blinkEveryMin, blinkEveryMax);
            Show(Rest());
            return;
        }

        Sprite frame;
        if (t < HalfTime) frame = blinkHalf;
        else if (t < HalfTime + ClosedTime) frame = blinkClosed;
        else if (t < one) frame = blinkHalf;
        else frame = Rest();                    // the gap of a double blink
        Show(frame != null ? frame : (blinkClosed != null ? blinkClosed : blinkHalf));
    }

    // --- Drawings ---

    private Sprite Rest()
    {
        if (player != null && player.standingSprite != null) return player.standingSprite;
        return restSprite;
    }

    private Sprite Sprite() => target != null ? target.sprite : null;

    private bool IsBlinkFrame(Sprite s) =>
        s != null && (s == blinkHalf || s == blinkClosed);

    private void Show(Sprite s)
    {
        if (target != null && s != null && target.sprite != s) target.sprite = s;
    }
}
