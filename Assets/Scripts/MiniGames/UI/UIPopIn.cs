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

    void OnEnable()
    {
        StopAllCoroutines();
        StartCoroutine(Play());
    }

    void OnDisable()
    {
        transform.localScale = Vector3.one;
    }

    private IEnumerator Play()
    {
        Transform t = transform;
        t.localScale = Vector3.one * startScale;
        float wait = delay + staggerPerSibling * t.GetSiblingIndex();
        for (float e = 0; e < wait; e += Time.unscaledDeltaTime) yield return null;

        for (float e = 0; e < duration; e += Time.unscaledDeltaTime)
        {
            float k = e / duration;
            // ease-out-back: a small overshoot, like a sticker pressed on
            float c = 1.7f;
            float eased = 1f + (c + 1f) * Mathf.Pow(k - 1f, 3) + c * Mathf.Pow(k - 1f, 2);
            t.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, eased);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
