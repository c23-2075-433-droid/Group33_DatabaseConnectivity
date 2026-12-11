using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Squashes a button a little while a finger is on it and lets it spring
/// back - the Almanac's "press" feel, on top of the colour tint every plate
/// on the menu already has. Touch and mouse alike; nothing to set up.
/// </summary>
public class AlmanacPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float pressedScale = 0.92f;

    private Vector3 rest;
    private bool down;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (down) return;
        down = true;
        rest = transform.localScale;
        transform.localScale = rest * pressedScale;
    }

    public void OnPointerUp(PointerEventData eventData) => Release();
    public void OnPointerExit(PointerEventData eventData) => Release();

    void OnDisable() => Release();

    private void Release()
    {
        if (!down) return;
        down = false;
        transform.localScale = rest;
    }
}
