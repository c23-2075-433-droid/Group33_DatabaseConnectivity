using UnityEngine;

/// <summary>
/// A gentle breathing scale. With 'whileEnabled' set it pulses only while that
/// component is on - the microphone pulses while SabihinMoGame shows its
/// listening glow, and rests otherwise - so the game code needs no change.
/// </summary>
public class UIPulse : MonoBehaviour
{
    [Tooltip("Optional. Pulse only while this is enabled (e.g. the mic glow Image).")]
    public Behaviour whileEnabled;
    public float amount = 0.06f;
    public float speed = 6f;

    private bool wasPulsing;

    void Update()
    {
        bool on = whileEnabled == null || (whileEnabled.enabled && whileEnabled.gameObject.activeInHierarchy);
        if (on)
        {
            transform.localScale = Vector3.one * (1f + amount * Mathf.Sin(Time.unscaledTime * speed));
            wasPulsing = true;
        }
        else if (wasPulsing)
        {
            transform.localScale = Vector3.one;
            wasPulsing = false;
        }
    }

    void OnDisable()
    {
        transform.localScale = Vector3.one;
        wasPulsing = false;
    }
}
