using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One level on a game's level list: number, word pool, stars, and a lock.
/// Locked buttons still take a press - that is how the child is told how to
/// open them. Lives in Prefabs/MiniGames/MiniGameLevelButton.prefab.
/// </summary>
public class MiniGameLevelButton : MonoBehaviour
{
    public Button button;
    [Tooltip("Tinted with the game's colour when open, grey when locked.")]
    public Image background;
    public bool tintBackground = true;
    public Color lockedColor = new Color(0.55f, 0.55f, 0.58f);
    public Text levelNumber;
    public Text poolLabel;
    public MiniGameStars stars;
    [Tooltip("Shown only while locked.")]
    public GameObject lockIcon;

    public void Show(int level, string pool, int earnedStars, bool unlocked, Color color, Action onPress)
    {
        if (background != null && tintBackground) background.color = unlocked ? color : lockedColor;
        if (levelNumber != null) levelNumber.text = "Level " + level;
        if (poolLabel != null) poolLabel.text = pool;
        if (stars != null)
        {
            stars.gameObject.SetActive(unlocked);
            stars.Set(earnedStars);
        }
        if (lockIcon != null) lockIcon.SetActive(!unlocked);

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onPress?.Invoke());
        }
    }
}
