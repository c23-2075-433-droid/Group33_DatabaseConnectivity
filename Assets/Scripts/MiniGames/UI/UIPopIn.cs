using System.Collections;
using UnityEngine;

/// <summary>
/// Grows the object in from a little smaller each time it is switched on -
/// the card entrance, the dialog boards, the result stars. Runs on unscaled
/// time, so it still plays on the pause menu while the game is frozen.
/// Presentation only.
/// </summary>
public class UIPopIn : MonoBehaviour
{
    [Tooltip("Seconds to wait before growing.")]
    public float delay = 0f;
    [Tooltip("Extra delay per sibling index, so a row comes in one after another.")]
    public float staggerPerSibling = 0f;
    public float duration = 0.28f;
    [Range(0f, 1f)] public float startScale = 0.6f;

    /// <summary>
    /// The scale this pop has reached, for a component that also sizes the
    /// object (LevelButtonMotion) and multiplies its own effect on top rather
    /// than overwrite this one. 1 when nothing is playing.
    /// </summary>
    public float CurrentScale { get; private set; } = 1f;
    /// <summary>True from the moment it is switched on until it has settled.</summary>
    public bool Playing { get; private set; }

    void OnEnable()
    {
        StopAllCoroutines();
        StartCoroutine(Play());
    }

    void OnDisable()
    {
        transform.localScale = Vector3.one;
        CurrentScale = 1f;
        Playing = false;
    }

    /// <summary>
    /// The pop in reverse: after <paramref name="wait"/> seconds, a small
    /// swell and then down to nothing over <paramref name="seconds"/>. For a
    /// screen about to be switched off - it stays at zero until it is, and
    /// switching it back on pops it in again as usual. Returns when it will
    /// have finished, counted from now.
    /// </summary>
    public float PlayOut(float wait, float seconds)
    {
        StopAllCoroutines();
        if (isActiveAndEnabled) StartCoroutine(Out(wait, seconds));
        return wait + seconds;
    }

    private IEnumerator Out(float wait, float seconds)
    {
        // Playing stays true from here until switched off, so whatever waits
        // on this pop (a pulse, a twinkle) keeps out of the way.
        Playing = true;
        float from = CurrentScale;
        for (float e = 0; e < wait; e += Mathf.Min(Time.unscaledDeltaTime, 1f / 20f)) yield return null;

        for (float e = 0; e < seconds; e += Mathf.Min(Time.unscaledDeltaTime, 1f / 20f))
        {
            float k = e / seconds;
            // ease-in-back: the overshoot at the start instead of the end
            float c = 1.7f;
            float eased = k * k * ((c + 1f) * k - c);
            SetScale(Mathf.LerpUnclamped(from, 0f, eased));
            yield return null;
        }
        SetScale(0f);
    }

    private void SetScale(float s)
    {
        CurrentScale = s;
        transform.localScale = Vector3.one * s;
    }

    private IEnumerator Play()
    {
        Transform t = transform;
        Playing = true;
        SetScale(startScale);
        float wait = delay + staggerPerSibling * t.GetSiblingIndex();
        // Capped like UIDropIn's, so the long frame a scene loads on cannot
        // swallow the pop whole, or run it ahead of a banner it waits for.
        for (float e = 0; e < wait; e += Mathf.Min(Time.unscaledDeltaTime, 1f / 20f)) yield return null;

        for (float e = 0; e < duration; e += Mathf.Min(Time.unscaledDeltaTime, 1f / 20f))
        {
            float k = e / duration;
            // ease-out-back: a small overshoot, like a sticker pressed on
            float c = 1.7f;
            float eased = 1f + (c + 1f) * Mathf.Pow(k - 1f, 3) + c * Mathf.Pow(k - 1f, 2);
            SetScale(Mathf.LerpUnclamped(startScale, 1f, eased));
            yield return null;
        }
        SetScale(1f);
        Playing = false;
    }
}
