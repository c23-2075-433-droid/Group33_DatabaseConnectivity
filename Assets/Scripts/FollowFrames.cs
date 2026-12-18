using UnityEngine;

/// <summary>
/// Moves a figure through a list of positions, one per drawing, in step with
/// whatever a PoseSequence is showing on it.
///
/// Built for Parke Scene 1's "Akyat". The climb is twelve drawings of Kylo,
/// each centred on his hips, and he has to go UP the stairs while they play -
/// a PoseSequence alone would climb on the spot. Each frame has a point on
/// the stairs where his hips belong; this glides him towards the point for
/// the frame on screen, so he rises with his legs rather than jumping from
/// step to step.
///
/// It reads the renderer rather than being told by the PoseSequence, so the
/// two cannot drift apart: whatever drawing is up, he heads for its place.
/// A sprite not in the list leaves him where he is.
///
/// CONTINUOUS, NOT STOP-START. With framesPerSecond set, each glide is timed
/// to take exactly one frame: he arrives at a frame's point just as the next
/// drawing comes up, and sets straight off for the one after. A fixed speed
/// instead raced to each point and waited there, so the climb went in
/// jerks - move, stop, move.
///
/// IN FRONT OR BEHIND. sortingOrders, when given, sets the renderer's order
/// for each drawing. The climb uses it to pass him from in front of the
/// tower's railing (on the stairs, outside it) to behind it (over the edge
/// and onto the deck, inside it) - see park_deck_railing.
///
/// NEARER OR FURTHER. scales, when given, is a size for each drawing, as a
/// multiple of the size the figure started at, and the size eases along each
/// glide with the position. The climb uses it for perspective: stepping off
/// the stairs and back into the tower he grows a little smaller, which is
/// also what lets him stand up under its roof.
/// </summary>
public class FollowFrames : MonoBehaviour
{
    [Tooltip("The renderer the PoseSequence draws on. Defaults to this object's own.")]
    public SpriteRenderer target;

    [Tooltip("The drawings, in order. Same length as points.")]
    public Sprite[] keys;

    [Tooltip("Where this object goes while the matching drawing is up, in world space.")]
    public Vector3[] points;

    [Tooltip("World units per second. Fast enough to reach each point before the next drawing comes up.")]
    public float speed = 3.5f;

    [Tooltip("The PoseSequence's frames per second. When above 0, each glide " +
             "takes one frame's time instead of going at a fixed speed, so " +
             "the motion never stops between drawings.")]
    public float framesPerSecond = 0f;

    [Tooltip("Optional: the renderer's sorting order for each drawing. Same " +
             "length as keys, or empty to leave the order alone.")]
    public int[] sortingOrders;

    [Tooltip("Optional: the figure's size for each drawing, as a multiple of " +
             "its starting size. Same length as keys, or empty for no change.")]
    public float[] scales;

    private int lastIndex = -1;
    private float segmentSpeed;
    private Vector3 baseScale;
    private float segmentLength, fromScale = 1f, currentScale = 1f;

    void Awake()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        // Start exactly on the point for the first drawing, not gliding in.
        int i = Index();
        if (i >= 0) transform.position = points[i];
        lastIndex = i;
        ApplyOrder(i);
        currentScale = fromScale = ScaleFor(i);
        ApplyScale();
    }

    void LateUpdate()
    {
        int i = Index();
        if (i < 0) return;

        if (i != lastIndex)
        {
            lastIndex = i;
            ApplyOrder(i);
            float distance = Vector3.Distance(transform.position, points[i]);
            segmentSpeed = framesPerSecond > 0f ? distance * framesPerSecond : speed;
            segmentLength = distance;
            fromScale = currentScale;
        }
        float v = framesPerSecond > 0f ? Mathf.Max(segmentSpeed, 0.01f) : speed;
        transform.position = Vector3.MoveTowards(transform.position, points[i], v * Time.deltaTime);

        if (scales != null && scales.Length > 0)
        {
            float left = Vector3.Distance(transform.position, points[i]);
            float t = segmentLength > 0.0001f ? 1f - left / segmentLength : 1f;
            currentScale = Mathf.Lerp(fromScale, ScaleFor(i), Mathf.Clamp01(t));
            ApplyScale();
        }
    }

    private float ScaleFor(int i)
    {
        if (i < 0 || scales == null || i >= scales.Length) return currentScale;
        return scales[i];
    }

    private void ApplyScale()
    {
        if (scales == null || scales.Length == 0) return;
        transform.localScale = new Vector3(baseScale.x * currentScale,
                                           baseScale.y * currentScale, baseScale.z);
    }

    private void ApplyOrder(int i)
    {
        if (i < 0 || target == null || sortingOrders == null || i >= sortingOrders.Length) return;
        target.sortingOrder = sortingOrders[i];
    }

    private int Index()
    {
        if (target == null || keys == null || points == null) return -1;
        int i = System.Array.IndexOf(keys, target.sprite);
        return i < points.Length ? i : -1;
    }
}
