using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Squashes a button a little while a finger is on it, so a press feels
/// physical. Writes the scale only while it is moving, so it never fights
/// another animation at rest. Unscaled time: works on the pause menu.
/// </summary>
public class UIPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float pressedScale = 0.93f;
    public float speed = 18f;

    private Selectable selectable;
    private float target = 1f;
    private float current = 1f;

    void Awake()
    {
        selectable = GetComponent<Selectable>();
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (selectable != null && !selectable.IsInteractable()) return;
        target = pressedScale;
    }

    public void OnPointerUp(PointerEventData e) { target = 1f; }
    public void OnPointerExit(PointerEventData e) { target = 1f; }

    void Update()
    {
        if (Mathf.Abs(current - target) < 0.001f) return;
        current = Mathf.MoveTowards(current, target, speed * 0.1f * Time.unscaledDeltaTime);
        transform.localScale = Vector3.one * current;
    }

    void OnDisable()
    {
        target = current = 1f;
        transform.localScale = Vector3.one;
    }
}
