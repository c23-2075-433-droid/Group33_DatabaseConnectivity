using UnityEngine;

/// <summary>
/// Puts the player somewhere else on cue, and hides or shows them.
///
/// Parke Scene 1 needs this for "Talon": Kylo jumps ON the trampoline, so the
/// real player (the one with physics, whose Jump() is a real hop) has to be
/// standing there first. A UnityEvent cannot set a position by itself, and
/// walking him there would spend PlayerMovement's one walkTarget.
///
/// Hide() turns off the drawing only, not the GameObject. VoiceCommand lives
/// on the player, so switching the whole object off would also switch off
/// the thing listening for the next word.
///
/// Wire Hide() and Apply() to objectives in SceneObjectiveController.
/// </summary>
public class MoveToSpot : MonoBehaviour
{
    [Tooltip("What moves - usually the player.")]
    public Transform target;

    [Tooltip("Where it goes. Its position is the target's new centre.")]
    public Transform spot;

    /// <summary>Stops drawing the target, leaving everything on it running.</summary>
    public void Hide()
    {
        SpriteRenderer sr = target != null ? target.GetComponent<SpriteRenderer>() : null;
        if (sr != null) sr.enabled = false;
    }

    /// <summary>Moves the target to the spot, at rest, and draws it again.</summary>
    public void Apply()
    {
        if (target == null || spot == null) return;

        Rigidbody2D rb = target.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = spot.position;
        }
        target.position = spot.position;

        SpriteRenderer sr = target.GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = true;
    }
}
