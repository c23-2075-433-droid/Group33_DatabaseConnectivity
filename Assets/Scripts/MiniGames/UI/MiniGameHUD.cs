using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The strip across the top of every mini game: which game and level, how far
/// through, points so far, and the pause button. Presentation only.
/// </summary>
public class MiniGameHUD : MonoBehaviour
{
    [Tooltip("Tinted with the game's colour. Replace with Canva art and clear 'Tint Header'.")]
    public Image header;
    public bool tintHeader = true;
    public Text title;
    public Text levelLabel;
    public Text progressLabel;
    public Text scoreLabel;
    public Button pauseButton;

    public void Setup(MiniGameDefinition game, MiniGameLevelSpec spec)
    {
        if (header != null && tintHeader) header.color = game.color;
        if (title != null) title.text = game.title;
        if (levelLabel != null) levelLabel.text = "Level " + spec.level + " - " + MiniGameRules.PoolLabel(spec.pool);
    }

    /// <summary>"Word 2 of 5", "Pairs 3 of 6".</summary>
    public void SetProgress(string text)
    {
        if (progressLabel != null) progressLabel.text = text;
    }

    public void SetScore(int points)
    {
        if (scoreLabel != null) scoreLabel.text = points + " pts";
    }
}
