using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A short piece of animation that moves a figure along a path while it
/// changes drawings: walk here, sit down, slide to there, stand up.
///
/// Built for Parke Scene 1's "Dausdos". PoseSequence plays drawings on the
/// spot and FollowFrames ties one position to each drawing; a slide needs
/// more than either - a walk CYCLE that repeats while he crosses the deck,
/// one sliding drawing held while he travels the whole length of the slide,
/// speeding up down the slope and slowing on the flat, growing a little as
/// he comes towards the camera. So each step here says what to show, where
/// to end up, how big, how long, and how to ease - and the steps run one
/// after another from wherever the figure starts.
///
/// WHERE. A step's "to" is where its ANCHOR ends up: a point of the drawing
/// given as an offset from the pivot - his seat on the slide, say - so that
/// point, not the middle of the picture, is what follows the path whatever
/// the tilt and size. A zero anchor is the pivot itself.
///
/// SMOOTH. Two things kept the first version from looking like one action:
///  - Each glide started and stopped on its own, so his speed jumped at
///    every point and the path bent at each one. FLOW steps next to each
///    other now make ONE movement: a smooth curve through all their points
///    (Catmull-Rom), travelled at one eased speed from end to end (the
///    first flow step's ease), with his size and tilt curving along with it.
///  - Each change of drawing was a cut. Every change between steps now
///    leaves an AFTERIMAGE: the new drawing is there at once, solid, and the
///    old one stays where it was on him, just BEHIND the new one, fading
///    out fast - so the eye sees the pose move, like a smear in a cartoon,
///    instead of a cut. (Behind and quick, not a half-and-half crossfade
///    over it: with poses as different as a crouch and standing, that read
///    as two boys for a moment.) Not inside a walk cycle, which is meant to
///    step.
///
/// WALKING. A walk cycle can be tied to DISTANCE (strideLength) instead of
/// time, so as he speeds up and slows down his steps keep pace with the
/// ground and his feet never slide. Flow steps carry a walk cycle along
/// their curve too, and Ease.Walk is a walker's speed: picks up over his
/// first steps, steady, then slows over the last ones to a stop.
///
/// SceneObjectiveController waits for IsPlaying, so the next word is not
/// asked while he is still on the slide; KyloIdle stands down for it too.
/// IsPlaying stays true until the last crossfade has finished.
/// </summary>
[DisallowMultipleComponent]
public class PathSequence : MonoBehaviour
{
    public enum Ease { Linear, InOut, In, Out, Walk }

    [System.Serializable]
    public class Step
    {
        [Tooltip("One drawing to hold, or several to cycle through (a walk).")]
        public Sprite[] sprites;
        [Tooltip("Drawings per second when cycling.")]
        public float cycleFps = 8f;
        [Tooltip("When cycling: world units travelled per drawing, so the steps keep pace " +
                 "with the ground. 0 cycles by time (cycleFps) instead.")]
        public float strideLength;
        [Tooltip("A footstep sound on every other drawing of a cycle.")]
        public bool footsteps;

        [Tooltip("Where the anchor is at the end of the step, in world space.")]
        public Vector3 to;
        [Tooltip("The point of the drawing that goes to 'to': its offset from the pivot, in " +
                 "world units at the starting size. Zero is the pivot.")]
        public Vector2 anchor;
        [Tooltip("Size at the end of the step, as a multiple of the starting size.")]
        public float scale = 1f;
        [Tooltip("Tilt at the end of the step, in degrees.")]
        public float angle;
        [Tooltip("Seconds. 0 jumps straight there - for changing pivots.")]
        public float duration = 0.3f;
        public Ease ease = Ease.InOut;
        [Tooltip("One continuous movement with the flow steps next to it - see the class notes.")]
        public bool flow;

        [Tooltip("Sorting order from the start of this step. Leave at -1 to keep it.")]
        public int sortingOrder = -1;

        [Tooltip("Called as the step starts - a camera move timed to the action, say.")]
        public UnityEvent onStart = new UnityEvent();
    }

    public SpriteRenderer target;
    public Step[] steps;
    public bool playOnEnable = true;
    [Tooltip("Seconds the old drawing takes to fade out behind the new one. 0 cuts.")]
    public float crossfade = 0.12f;

    public bool IsPlaying { get; private set; }

    private Vector3 baseScale;
    private float scale = 1f, angle;

    private SpriteRenderer ghost;
    private float ghostAge;
    private bool ghostPending;
    private Vector3 ghostPos, ghostScale;
    private Quaternion ghostRot;

    private void Awake()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        if (playOnEnable) Play();
    }

    private void OnDisable()
    {
        IsPlaying = false;
        if (ghost != null) ghost.enabled = false;
    }

    public void Play()
    {
        StopAllCoroutines();
        if (steps == null || steps.Length == 0) return;
        IsPlaying = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        scale = transform.localScale.y / Mathf.Max(0.0001f, baseScale.y);
        angle = transform.localEulerAngles.z;
        if (angle > 180f) angle -= 360f;

        // A walk cycle carries on from one step into the next when both
        // cycle the same drawings (walking on, then slowing to a stop), so
        // it does not restart on his first drawing.
        int frame = 0;
        float frameClock = 0f;
        Sprite[] cycling = null;

        int i = 0;
        while (i < steps.Length)
        {
            if (steps[i].flow)
            {
                int last = i;
                while (last + 1 < steps.Length && steps[last + 1].flow) last++;
                yield return Flow(i, last);
                cycling = null;
                i = last + 1;
                continue;
            }

            Step s = steps[i];
            if (s.sortingOrder >= 0 && target != null) target.sortingOrder = s.sortingOrder;
            s.onStart?.Invoke();

            Vector3 from = AnchorNow(s.anchor);
            float fromScale = scale, fromAngle = angle;
            float t = 0f;
            bool cycles = s.sprites != null && s.sprites.Length > 1;
            if (!cycles || !SameDrawings(cycling, s.sprites))
            {
                frame = 0;
                frameClock = 0f;
                Show(First(s), true);
            }
            cycling = cycles ? s.sprites : null;

            Vector3 was = from;
            while (t < s.duration)
            {
                t += Time.deltaTime;
                float k = Shape(Mathf.Clamp01(t / s.duration), s.ease);
                Vector3 here = Vector3.Lerp(from, s.to, k);
                Place(here, s.anchor,
                      Mathf.Lerp(fromScale, s.scale, k), Mathf.Lerp(fromAngle, s.angle, k));

                if (cycles)
                    Cycle(s, Vector3.Distance(was, here), ref frame, ref frameClock);
                was = here;
                yield return null;
            }

            Place(s.to, s.anchor, s.scale, s.angle);
            i++;
        }

        // Let the last change of drawing finish melting before anyone treats
        // him as standing still.
        while (ghost != null && ghost.enabled) yield return null;
        IsPlaying = false;
    }

    /// <summary>
    /// Steps first..last as one movement - see the class notes. The curve
    /// runs from where the anchor is now through every step's "to"; it is
    /// travelled by DISTANCE, so the ease decides his speed along the whole
    /// of it, not per piece. Each step's drawing shows on the piece leading
    /// to its point.
    /// </summary>
    private IEnumerator Flow(int first, int last)
    {
        int n = last - first + 1;
        var p = new Vector3[n + 1];
        var sc = new float[n + 1];
        var an = new float[n + 1];
        p[0] = AnchorNow(steps[first].anchor);
        sc[0] = scale;
        an[0] = angle;
        float total = 0f;
        for (int k = 0; k < n; k++)
        {
            Step s = steps[first + k];
            p[k + 1] = s.to;
            sc[k + 1] = s.scale;
            an[k + 1] = s.angle;
            total += Mathf.Max(0f, s.duration);
        }

        // Distance along the curve, sampled finely enough to travel it evenly.
        const int Per = 24;
        var length = new float[n * Per + 1];
        Vector3 prev = p[0];
        for (int q = 1; q <= n * Per; q++)
        {
            Vector3 here = Curve(p, (q - 1) / Per, ((q - 1) % Per + 1) / (float)Per);
            length[q] = length[q - 1] + Vector3.Distance(prev, here);
            prev = here;
        }
        float full = length[n * Per];

        Ease ease = steps[first].ease;
        int shown = -1;
        Sprite[] cycling = null;
        int frame = 0;
        float frameClock = 0f;
        Vector3 was = p[0];
        float t = 0f;
        while (true)
        {
            float u = total > 0f ? Shape(Mathf.Clamp01(t / total), ease) : 1f;
            float want = u * full;

            int q = 1;
            while (q < n * Per && length[q] < want) q++;
            float span = length[q] - length[q - 1];
            float f = span > 1e-6f ? Mathf.Clamp01((want - length[q - 1]) / span) : 1f;
            float along = (q - 1 + f) / Per;           // 0..n, in pieces
            int piece = Mathf.Min(n - 1, Mathf.FloorToInt(along));
            float local = along - piece;

            Step s = steps[first + piece];
            bool cycles = s.sprites != null && s.sprites.Length > 1;
            if (piece != shown)
            {
                if (s.sortingOrder >= 0 && target != null) target.sortingOrder = s.sortingOrder;
                s.onStart?.Invoke();
                // A walk cycle carries on from piece to piece; anything else
                // changes drawing with an afterimage.
                if (!cycles || !SameDrawings(cycling, s.sprites))
                {
                    frame = 0;
                    frameClock = 0f;
                    Show(First(s), true);
                }
                cycling = cycles ? s.sprites : null;
                shown = piece;
            }
            Vector3 here = Curve(p, piece, local);
            Place(here, s.anchor, CurveValue(sc, piece, local), CurveValue(an, piece, local));
            if (cycles) Cycle(s, Vector3.Distance(was, here), ref frame, ref frameClock);
            was = here;

            if (t >= total) break;
            t += Time.deltaTime;
            yield return null;
        }
    }

    // --- Where ---

    private Vector3 AnchorNow(Vector2 anchor)
    {
        return transform.position + Turned(anchor, angle) * scale;
    }

    private void Place(Vector3 anchorAt, Vector2 anchor, float newScale, float newAngle)
    {
        scale = newScale;
        angle = newAngle;
        transform.position = anchorAt - Turned(anchor, angle) * scale;
        transform.localScale = new Vector3(baseScale.x * scale, baseScale.y * scale, baseScale.z);
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        PinGhost();
    }

    private static Vector3 Turned(Vector2 v, float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        return new Vector3(v.x * c - v.y * s, v.x * s + v.y * c, 0f);
    }

    /// <summary>Catmull-Rom through the points, on piece i (points i to i+1).</summary>
    private static Vector3 Curve(Vector3[] p, int i, float u)
    {
        int last = p.Length - 1;
        Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[Mathf.Min(last, i + 1)],
                d = p[Mathf.Min(last, i + 2)];
        float u2 = u * u, u3 = u2 * u;
        return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u2 +
                       (3f * b - a - 3f * c + d) * u3);
    }

    private static float CurveValue(float[] v, int i, float u)
    {
        int last = v.Length - 1;
        float a = v[Mathf.Max(0, i - 1)], b = v[i], c = v[Mathf.Min(last, i + 1)],
              d = v[Mathf.Min(last, i + 2)];
        float u2 = u * u, u3 = u2 * u;
        return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u2 +
                       (3f * b - a - 3f * c + d) * u3);
    }

    /// <summary>
    /// Moves a walk cycle on: by the distance travelled when the step has a
    /// stride length, else by time.
    /// </summary>
    private void Cycle(Step s, float moved, ref int frame, ref float clock)
    {
        float each;
        if (s.strideLength > 0f)
        {
            clock += moved;
            each = s.strideLength;
        }
        else
        {
            clock += Time.deltaTime;
            each = 1f / Mathf.Max(0.01f, s.cycleFps);
        }
        while (clock >= each)
        {
            clock -= each;
            frame++;
            if (s.footsteps && frame % 2 == 0) SoundEffects.Footstep();
        }
        Show(s.sprites[frame % s.sprites.Length], false);
    }

    // Ease.Walk: the share of the time spent picking up speed, and slowing.
    private const float WalkSpeedUp = 0.18f, WalkSlowDown = 0.26f;

    private static float Shape(float x, Ease e)
    {
        switch (e)
        {
            case Ease.Walk:
            {
                // Speed rises evenly, holds, falls evenly to nothing.
                float a = WalkSpeedUp, d = WalkSlowDown;
                float top = 1f / (1f - 0.5f * a - 0.5f * d);
                if (x < a) return 0.5f * top * x * x / a;
                if (x <= 1f - d) return top * (0.5f * a + (x - a));
                float r = 1f - x;
                return 1f - 0.5f * top * r * r / d;
            }
            case Ease.In: return x * x;                        // speeding up
            case Ease.Out: return 1f - (1f - x) * (1f - x);    // slowing down
            case Ease.InOut: return x * x * (3f - 2f * x);
            default: return x;
        }
    }

    // --- What ---

    private static bool SameDrawings(Sprite[] a, Sprite[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int k = 0; k < a.Length; k++)
            if (a[k] != b[k]) return false;
        return true;
    }

    private static Sprite First(Step s)
    {
        return s.sprites != null && s.sprites.Length > 0 ? s.sprites[0] : null;
    }

    /// <summary>
    /// Changes the drawing. With fade, the old one is kept on a second
    /// renderer exactly where it was and fades out behind the new one.
    /// </summary>
    private void Show(Sprite next, bool fade)
    {
        if (target == null || next == null || next == target.sprite) return;

        if (fade && crossfade > 0f && target.sprite != null && isActiveAndEnabled)
        {
            EnsureGhost();
            ghost.sprite = target.sprite;
            ghost.flipX = target.flipX;
            ghostPos = transform.position;
            ghostRot = transform.rotation;
            ghostScale = transform.lossyScale;
            ghostPending = true;
            ghostAge = 0f;
            ghost.enabled = true;
            PinGhost();
            UpdateGhost();
        }
        target.sprite = next;
    }

    /// <summary>
    /// The ghost is his child, so it travels on with him, but it keeps the
    /// pose he had when it was made. It is pinned there after every move in
    /// the frame it is made (the move that comes with the new drawing), and
    /// from the next frame on simply rides along.
    /// </summary>
    private void PinGhost()
    {
        if (!ghostPending || ghost == null) return;
        Transform g = ghost.transform;
        g.position = ghostPos;
        g.rotation = ghostRot;
        Vector3 now = transform.lossyScale;
        g.localScale = new Vector3(ghostScale.x / Mathf.Max(1e-6f, now.x),
                                   ghostScale.y / Mathf.Max(1e-6f, now.y), 1f);
    }

    private void LateUpdate()
    {
        if (ghost == null || !ghost.enabled) return;
        ghostPending = false;
        ghostAge += Time.deltaTime;
        UpdateGhost();
    }

    private void UpdateGhost()
    {
        float x = Mathf.Clamp01(ghostAge / Mathf.Max(0.0001f, crossfade));
        Color c = target.color;
        c.a *= (1f - x) * (1f - x) * 0.85f;            // gone quickly, never solid
        ghost.color = c;
        ghost.sortingLayerID = target.sortingLayerID;
        ghost.sortingOrder = target.sortingOrder - 1;
        if (x >= 1f) ghost.enabled = false;
    }

    private void EnsureGhost()
    {
        if (ghost != null) return;
        var go = new GameObject("Crossfade");
        go.transform.SetParent(transform, false);
        ghost = go.AddComponent<SpriteRenderer>();
        ghost.sharedMaterial = target.sharedMaterial;
        ghost.enabled = false;
    }
}
