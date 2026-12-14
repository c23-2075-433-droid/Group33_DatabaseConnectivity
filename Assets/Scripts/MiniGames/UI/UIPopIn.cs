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
