using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One game's card on the Mini Games screen: title, picture, what you do, and
/// stars so far out of 15. Presentation only - the menu decides what pressing
/// it means. Lives in Prefabs/MiniGames/MiniGameCard.prefab.
/// </summary>
public class MiniGameCardView : MonoBehaviour
{
    [Tooltip("Tinted with the game's colour. Replace with Canva card art and clear 'Tint Background'.")]
    public Image background;
    public bool tintBackground = true;
    public Image icon;
    [Tooltip("Shown when the game has no icon sprite yet.")]
    public Text iconPlaceholder;
    public Text title;
    public Text description;
    public Text starsLabel;
    public Image starIcon;
    public Button playButton;
    [Tooltip("Optional. The whole card is pressable too.")]
    public Button cardButton;

    public void Show(MiniGameDefinition game, int stars, Action onPlay)
    {
        if (background != null && tintBackground) background.color = game.color;
        bool hasIcon = icon != null && game.icon != null;
        if (icon != null)
        {
            icon.sprite = game.icon;
            icon.enabled = hasIcon;
        }
        if (iconPlaceholder != null)
        {
            iconPlaceholder.gameObject.SetActive(!hasIcon);
            iconPlaceholder.text = Initials(game.title);
            iconPlaceholder.color = game.color;
        }
        if (title != null) title.text = game.title;
        if (description != null) description.text = game.description;
        if (starsLabel != null) starsLabel.text = stars + " / " + MiniGameRules.MaxStarsPerGame;

        foreach (Button b in new[] { playButton, cardButton })
        {
            if (b == null) continue;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => onPlay?.Invoke());
        }
    }

    private static string Initials(string title)
    {
        if (string.IsNullOrEmpty(title)) return "?";
        string letters = "";
        foreach (string part in title.Split(' ', '-'))
            if (part.Length > 0 && char.IsLetter(part[0])) letters += char.ToUpperInvariant(part[0]);
        return letters.Length > 0 ? letters : "?";
    }
}
