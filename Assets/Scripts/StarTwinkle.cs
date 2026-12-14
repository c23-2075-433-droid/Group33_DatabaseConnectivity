using System.Collections;
using UnityEngine;

/// <summary>
/// One twinkle from an earned star, straight after it has popped in: a quick
/// swell past full size with a small twist, then back to rest. The stars of a
/// tile pop in left to right, so their twinkles run left to right too and the
/// page sparkles across - a small reward for the stars a child went back for.
///
/// Only a lit star twinkles. A grey one is a promise, not a prize, and
/// sparkling it would say the opposite. LevelSelectController sets
/// <see cref="lit"/> from the stars the scene was finished with.
///
/// Waits for UIPopIn on the same object to finish, then owns the scale and
/// rotation only while it plays, so the two never write at once. Leaves both
/// exactly at rest. Unscaled time, capped per frame like UIPopIn's, so the
/// long frame a scene loads on cannot swallow it. Presentation only.
/// </summary>
public class StarTwinkle : MonoBehaviour
{
    [Tooltip("Set by LevelSelectController: twinkle only an earned star.")]
    public bool lit;

    [Tooltip("Seconds after the pop has settled before twinkling.")]
    public float delay = 0.05f;
    public float duration = 0.35f;
    [Tooltip("How much bigger at the peak. 0.3 is thirty percent.")]
    public float swell = 0.3f;
    [Tooltip("How far it twists at the peak, in degrees.")]
    public float twistDegrees = 18f;

    private UIPopIn pop;

    void Awake()
    {
        pop = GetComponent<UIPopIn>();
    }

    void OnEnable()
    {
        StopAllCoroutines();
        if (lit) StartCoroutine(Play());
    }

    void OnDisable()
    {
        transform.localRotation = Quaternion.identity;
    }

    private IEnumerator Play()
    {
        // One frame first: UIPopIn may not have started yet this frame, and
        // reading Playing before it does would twinkle a star still hidden.
        yield return null;
        while (pop != null && pop.Playing) yield return null;

        for (float e = 0f; e < delay; e += Step()) yield return null;

        Transform t = transform;
        for (float e = 0f; e < duration; e += Step())
        {
            // The screen is leaving and the star shrinking away: that owns
            // the scale now, so stop here without writing it back to 1.
            if (pop != null && pop.Playing)
            {
                t.localRotation = Quaternion.identity;
                yield break;
            }

            float k = e / duration;

            // Up and back down once, quick at the start like a glint.
            float bump = Mathf.Sin(Mathf.Sqrt(k) * Mathf.PI);
            t.localScale = Vector3.one * (1f + swell * bump);

            // A twist one way and a little back, gone by the end.
            float twist = Mathf.Sin(k * Mathf.PI * 2f) * (1f - k);
            t.localRotation = Quaternion.Euler(0f, 0f, twistDegrees * twist);
            yield return null;
        }

        t.localScale = Vector3.one;
        t.localRotation = Quaternion.identity;
    }

    private static float Step() => Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
}
