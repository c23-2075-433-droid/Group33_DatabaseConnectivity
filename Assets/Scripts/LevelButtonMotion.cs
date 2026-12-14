using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Everything that moves a level tile or place board on the Adventure screens
/// once it has popped in:
///
///   * Pressed, it squashes a little under the finger - the same 0.93 and the
///     same speed as UIPressScale on the Mini Games buttons, so the two parts
///     of the game feel alike.
///   * The next one to play breathes slowly bigger and back, so a child who
///     cannot read the numbers yet still knows where to tap.
///   * A locked one, pressed, shakes its head - a quick wobble that settles -
///     with a soft tick. It used to do nothing at all, and a button that does
///     nothing reads as broken; one that wobbles reads as "not yet".
///
/// Why one component instead of UIPressScale plus a pulse: UIPopIn, the press
/// and the pulse all want localScale, and each writing it outright would cut
/// the others off mid-move. This is the one writer. It multiplies the pop's
/// current scale (UIPopIn.CurrentScale) by its own press and pulse, in
/// LateUpdate so it lands after the pop's coroutine each frame. The wobble is
/// a rotation, so it never touches scale at all.
///
/// Presentation only: never moves the RectTransform's position or size, never
/// blocks or delays a click. Added at run time by LevelSelectController.
/// Unscaled time throughout.
/// </summary>
public class LevelButtonMotion : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Press")]
    public float pressedScale = 0.93f;
    public float pressSpeed = 18f;

    [Header("Next to play")]
    [Tooltip("Breathe to draw the eye. Set by LevelSelectController.")]
    public bool pulse;
    [Tooltip("How much bigger at the top of a breath. 0.06 is six percent.")]
    public float pulseDepth = 0.06f;
    [Tooltip("Breaths per second.")]
    public float pulsesPerSecond = 0.9f;

    [Header("Locked")]
    [Tooltip("How far the wobble swings, in degrees.")]
    public float wobbleDegrees = 9f;
    public float wobbleSeconds = 0.45f;

    private Selectable selectable;
    private UIPopIn pop;

    private float press = 1f;
    private float pressTarget = 1f;
    private float pulseTime;
    private float wobbleTime = -1f;
    private float lastScale = -1f;

    void Awake()
    {
        selectable = GetComponent<Selectable>();
        pop = GetComponent<UIPopIn>();
    }

    void OnEnable()
    {
        press = pressTarget = 1f;
        pulseTime = 0f;
        wobbleTime = -1f;
        lastScale = -1f;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (selectable == null || selectable.IsInteractable()) pressTarget = pressedScale;
        else Wobble();
    }

    public void OnPointerUp(PointerEventData e) { pressTarget = 1f; }
    public void OnPointerExit(PointerEventData e) { pressTarget = 1f; }

    private void Wobble()
    {
        // A tap during a wobble starts it again rather than stacking.
        wobbleTime = 0f;
        SoundEffects.Play(SoundEffects.ClickId, 0.5f);
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        bool popping = pop != null && pop.Playing;

        press = Mathf.MoveTowards(press, pressTarget, pressSpeed * 0.1f * dt);

        float breath = 1f;
        if (pulse && !popping)
        {
            // From rest, up and back: starts at exactly 1 so it picks up
            // seamlessly from the end of the pop.
            pulseTime += dt;
            float wave = 0.5f - 0.5f * Mathf.Cos(pulseTime * pulsesPerSecond * Mathf.PI * 2f);
            breath = 1f + pulseDepth * wave;
        }
        else
        {
            pulseTime = 0f;
        }

        float scale = (pop != null ? pop.CurrentScale : 1f) * press * breath;

        // Writing a transform dirties the canvas, so only when it changed -
        // a tile at rest costs nothing.
        if (!Mathf.Approximately(scale, lastScale))
        {
            transform.localScale = Vector3.one * scale;
            lastScale = scale;
        }

        if (wobbleTime >= 0f)
        {
            wobbleTime += dt;
            float k = wobbleTime / wobbleSeconds;
            if (k >= 1f)
            {
                wobbleTime = -1f;
                transform.localRotation = Quaternion.identity;
            }
            else
            {
                // Two side-to-side shakes, dying away.
                float angle = wobbleDegrees * Mathf.Sin(k * Mathf.PI * 4f) * (1f - k);
                transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    void OnDisable()
    {
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
    }
}
