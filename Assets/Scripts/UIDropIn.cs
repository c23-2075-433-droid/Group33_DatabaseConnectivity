using System.Collections;
using UnityEngine;

/// <summary>
/// Drops a banner in from above the screen each time it is switched on: it
/// falls, dips a little past its place, comes back up to rest, and swings
/// once on the way like a sign on two ropes. The level select's titles use it
/// so the screen builds top-down - banner first, then the tiles pop in under
/// it.
///
/// Starts from just above the top edge, worked out from the canvas each time
/// rather than a fixed distance: the canvas scales with Expand, so a 4:3
/// tablet shows more height than the 1080 reference and a fixed drop would
/// start on screen there.
///
/// Moves anchoredPosition only while it plays and puts back exactly the
/// position it found, also if switched off midway. Unscaled time.
/// Presentation only.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class UIDropIn : MonoBehaviour
{
    [Tooltip("Seconds to wait, above the screen, before falling.")]
    public float delay = 0f;
    [Tooltip("Seconds from the top edge to resting in place.")]
    public float duration = 0.5f;
    [Tooltip("How far past its place it dips, as a share of the fall. 0 lands dead.")]
    [Range(0f, 3f)] public float overshoot = 1.1f;
    [Tooltip("The swing as it lands, in degrees. 0 for none.")]
    public float swingDegrees = 2.5f;

    private RectTransform rect;
    private Vector2 home;

    void Awake()
    {
        rect = (RectTransform)transform;
        home = rect.anchoredPosition;
    }

    void OnEnable()
    {
        StopAllCoroutines();
        StartCoroutine(Play());
    }

    void OnDisable()
    {
        if (rect == null) return;
        rect.anchoredPosition = home;
        rect.localRotation = Quaternion.identity;
    }

    private IEnumerator Play()
    {
        float fall = DistanceToClearTop();
        rect.anchoredPosition = home + Vector2.up * fall;
        rect.localRotation = Quaternion.identity;

        for (float e = 0f; e < delay; e += Step()) yield return null;

        for (float e = 0f; e < duration; e += Step())
        {
            float k = e / duration;

            // ease-out-back: fast fall, a short dip past the mark, back up
            float c = overshoot;
            float eased = 1f + (c + 1f) * Mathf.Pow(k - 1f, 3) + c * Mathf.Pow(k - 1f, 2);
            rect.anchoredPosition = home + Vector2.up * (fall * (1f - eased));

            // The swing only after it has mostly arrived - a sign does not
            // sway in free fall - and dying away to nothing at the end.
            float swing = k < 0.5f ? 0f : Mathf.Sin((k - 0.5f) * Mathf.PI * 4f) * (1f - k) * 2f;
            rect.localRotation = Quaternion.Euler(0f, 0f, swingDegrees * swing);
            yield return null;
        }

        rect.anchoredPosition = home;
        rect.localRotation = Quaternion.identity;
    }

    /// <summary>
    /// Unscaled time, but never more than a short frame at once. The frame a
    /// scene finishes loading can take half a second, and on raw unscaled
    /// time the whole drop would pass inside it - the banner would simply be
    /// there when the screen lit up. (SceneFader runs on Time.deltaTime, which
    /// Unity also caps after a long frame, so its fade-in is still under way.)
    /// One twentieth is loose enough that a phone running at 20 fps or better
    /// plays the drop at full speed.
    /// </summary>
    private static float Step() => Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);

    /// <summary>
    /// How far up this has to start for its bottom edge to sit above the top
    /// of the screen. Assumes what the level select has: a full-screen parent
    /// and a centre anchor, so anchoredPosition is measured from mid-screen.
    /// </summary>
    private float DistanceToClearTop()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        RectTransform root = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        float halfScreen = root != null ? root.rect.height * 0.5f : 540f;

        float bottomEdge = home.y - rect.rect.height * rect.pivot.y;
        return Mathf.Max(0f, halfScreen - bottomEdge) + 20f;
    }
}
