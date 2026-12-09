using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row of star images, filled left to right. Swap the two sprites for the
/// Canva stars and every star row in Mini Games Mode follows.
/// </summary>
public class MiniGameStars : MonoBehaviour
{
    public Image[] stars = new Image[0];
    public Sprite starOn;
    public Sprite starOff;
    [Tooltip("Used only when there is no Star Off sprite: the On sprite drawn in this colour.")]
    public Color offTint = new Color(1f, 1f, 1f, 0.25f);

    public void Set(int earned)
    {
        if (stars == null) return;
        for (int i = 0; i < stars.Length; i++)
        {
            Image s = stars[i];
            if (s == null) continue;
            bool on = i < earned;
            if (on || starOff == null)
            {
                s.sprite = starOn;
                s.color = on ? Color.white : offTint;
            }
            else
            {
                s.sprite = starOff;
                s.color = Color.white;
            }
        }
    }
}
