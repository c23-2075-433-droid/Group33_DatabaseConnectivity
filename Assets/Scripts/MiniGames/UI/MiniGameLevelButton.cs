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

    [Header("Art (used when Tint Background is off)")]
    [Tooltip("The tile when the level is open.")]
    public Sprite openSprite;
    [Tooltip("The tile when locked - the padlock tile.")]
    public Sprite lockedSprite;
    [Tooltip("Multiplied over the locked tile, so it reads as muted.")]
    public Color lockedTint = new Color(0.78f, 0.74f, 0.7f);
    [Tooltip("Optional big number drawn on an open tile. Hidden while locked (the padlock takes its place).")]
    public Text levelDigit;
    [Tooltip("Optional. Shown when the level has all three stars.")]
    public GameObject perfectMark;

    public void Show(int level, string pool, int earnedStars, bool unlocked, Color color, Action onPress)
    {
        if (background != null && tintBackground) background.color = unlocked ? color : lockedColor;
        if (background != null && !tintBackground)
        {
            Sprite tile = unlocked ? openSprite : lockedSprite;
            if (tile != null) background.sprite = tile;
            background.color = unlocked ? Color.white : lockedTint;
        }
        if (levelDigit != null)
        {
            levelDigit.text = level.ToString();
            levelDigit.gameObject.SetActive(unlocked);
        }
        if (perfectMark != null) perfectMark.SetActive(unlocked && earnedStars >= MiniGameRules.MaxStarsPerLevel);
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
