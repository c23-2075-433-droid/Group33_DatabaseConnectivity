using System.Collections;
using UnityEngine;

/// <summary>
/// Makes a trampoline's mat dip under a landing and spring back.
///
/// The mat is painted into the background, so it cannot bend. Over it sits
/// one drawing of the same mat already dipped (park_trampoline_dip, from
/// Tools/make_trampoline_dip.py), invisible until Dip() is called. Dip()
/// fades it in fast as the feet press down, holds it while they are down,
/// lets it go as they push off, and gives a small after-wobble as the mat
/// settles - so the painted flat mat shows through again.
///
/// Wire Dip(strength) to the moment of touching down: in Parke Scene 1 the
/// landing steps' PathSequence.Step.onStart, with a deeper strength for a
/// higher fall.
/// </summary>
public class MatDip : MonoBehaviour
{
    [Tooltip("The dipped-mat drawing. Starts invisible.")]
    public SpriteRenderer target;

    [Tooltip("Seconds for the mat to sink as the feet press in.")]
    public float pressTime = 0.08f;

    [Tooltip("Seconds it stays down - while the feet are sunk into it.")]
    public float holdTime = 0.08f;

    [Tooltip("Seconds to spring back up as he pushes off.")]
    public float releaseTime = 0.18f;

    [Tooltip("How deep the after-wobble goes, as a share of the dip.")]
    [Range(0f, 1f)] public float wobble = 0.25f;

    [Tooltip("Seconds the after-wobble takes, down and back.")]
    public float wobbleTime = 0.24f;

    private Coroutine running;

    private void Awake()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        SetAmount(0f);
    }

    private void OnDisable()
    {
        running = null;
        SetAmount(0f);
    }

    /// <summary>Dips the mat. strength 1 is the drawing's full depth.</summary>
    public void Dip(float strength)
    {
        if (!isActiveAndEnabled) return;
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Run(Mathf.Clamp01(strength)));
    }

    private IEnumerator Run(float strength)
    {
        float from = Amount();
        // In: quick, slowing as the mat takes the weight.
        for (float t = 0f; t < pressTime; t += Time.deltaTime)
        {
            float k = t / pressTime;
            SetAmount(Mathf.Lerp(from, strength, 1f - (1f - k) * (1f - k)));
            yield return null;
        }
        SetAmount(strength);
        if (holdTime > 0f) yield return new WaitForSeconds(holdTime);

        // Back up: eased both ends, the mat throwing him off.
        for (float t = 0f; t < releaseTime; t += Time.deltaTime)
        {
            float k = t / releaseTime;
            SetAmount(strength * (1f - k * k * (3f - 2f * k)));
            yield return null;
        }

        // A last small dip and back as it settles.
        for (float t = 0f; t < wobbleTime; t += Time.deltaTime)
        {
            SetAmount(strength * wobble * Mathf.Sin(Mathf.PI * t / wobbleTime));
            yield return null;
        }
        SetAmount(0f);
        running = null;
    }

    private float Amount() => target != null ? target.color.a : 0f;

    private void SetAmount(float a)
    {
        if (target == null) return;
        Color c = target.color;
        c.a = a;
        target.color = c;
    }
}
