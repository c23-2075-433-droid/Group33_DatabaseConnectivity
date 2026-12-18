using UnityEngine;

/// <summary>
/// Eases a zoomed-in camera to a point on cue, never past the edge of the
/// background.
///
/// Built for Parke Scene 1. The whole playground fits the screen at the usual
/// orthographic 5.4, but Kylo is then a small figure in it. Making him bigger
/// in the world would make him too big for the equipment - standing on the
/// tower deck, his head would go through its roof. So the camera comes closer
/// instead, and moves to whatever he is about to do: wire FocusOn to each
/// word's onShown, with a marker at that piece of equipment.
///
/// The clamp is worked out at run time from the camera's own aspect, because
/// phones are wider than 16:9 and a wider screen has less room to pan.
///
/// ZOOM. ZoomTo eases the orthographic size to a closer framing for a
/// moment that deserves it (Parke's "Sakay": Kylo getting on the carabao),
/// ZoomBack eases it back to the size the scene started with. The size
/// eases on its own SmoothDamp, at its own pace, so a zoom and a pan
/// together read as one camera move; the clamp follows the size as it
/// changes, so a zoom never shows past the painting either. FocusOn does
/// not change the zoom - so the next word's pan cannot leave it zoomed in,
/// call ZoomBack (Parke does at the end of the ride, and again on the next
/// word as a safety).
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFocus : MonoBehaviour
{
    [Tooltip("The background whose edges the camera must not show past.")]
    public SpriteRenderer bounds;

    [Tooltip("Roughly how long a move takes, in seconds.")]
    public float smoothTime = 0.6f;

    [Tooltip("Roughly how long a zoom takes, in seconds.")]
    public float zoomTime = 0.8f;

    private Camera cam;
    private Vector3 goal;
    private Vector3 velocity;
    private float baseSize, goalSize, sizeVelocity;

    void Awake()
    {
        cam = GetComponent<Camera>();
        goal = transform.position;
        baseSize = goalSize = cam.orthographicSize;
    }

    /// <summary>Starts easing the camera to an orthographic size (smaller is closer).</summary>
    public void ZoomTo(float size)
    {
        if (size > 0.01f) goalSize = size;
    }

    /// <summary>Starts easing the camera back to the size the scene started with.</summary>
    public void ZoomBack()
    {
        goalSize = baseSize;
    }

    void Start()
    {
        // The first framing is a cut, not a pan in from nowhere.
        transform.position = Clamped(goal);
    }

    /// <summary>Starts moving the camera to centre on spot.</summary>
    public void FocusOn(Transform spot)
    {
        if (spot == null) return;
        goal = new Vector3(spot.position.x, spot.position.y, transform.position.z);
    }

    void LateUpdate()
    {
        if (cam != null && !Mathf.Approximately(cam.orthographicSize, goalSize))
        {
            cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, goalSize,
                                                    ref sizeVelocity, zoomTime);
            if (Mathf.Abs(cam.orthographicSize - goalSize) < 0.0005f) cam.orthographicSize = goalSize;
        }
        // Clamped after the ease as well as before: while a zoom grows the
        // view, the eased position lags behind the clamp and would show past
        // the painting's edge for a moment.
        transform.position = Clamped(Vector3.SmoothDamp(transform.position, Clamped(goal),
                                                        ref velocity, smoothTime));
    }

    private Vector3 Clamped(Vector3 p)
    {
        if (bounds == null || cam == null) return p;
        Bounds b = bounds.bounds;
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        p.x = halfW * 2f >= b.size.x ? b.center.x : Mathf.Clamp(p.x, b.min.x + halfW, b.max.x - halfW);
        p.y = halfH * 2f >= b.size.y ? b.center.y : Mathf.Clamp(p.y, b.min.y + halfH, b.max.y - halfH);
        return p;
    }
}
