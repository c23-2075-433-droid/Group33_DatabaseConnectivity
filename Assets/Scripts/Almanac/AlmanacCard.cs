using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One tile on the Almanac's left page - the reusable prefab at
/// Assets/Prefabs/Almanac/AlmanacCard.prefab. AlmanacPanel makes a page's
/// worth of them and re-binds them as the child changes tab or page, so the
/// tiles are never rebuilt per word.
///
/// Discovered: the plain level tile, the word's picture and its spelling.
/// Not yet: the padlock tile, muted, with nothing about the word on it - not
/// even its picture, which would give the word away.
/// </summary>
public class AlmanacCard : MonoBehaviour
{
    public Button button;
    public Image frame;
    [Tooltip("The word's own picture. Shows the chapter badge when the word has no picture yet.")]
    public Image picture;
    public Text wordLabel;
    [Tooltip("The little star on a word discovered since the book was last opened at it.")]
    public GameObject newBadge;
    [Tooltip("Gold ring drawn while this card is the one on the right-hand page.")]
    public Outline selectedOutline;

    [Header("Art")]
    public Sprite discoveredFrame;
    public Sprite lockedFrame;
    public Color lockedTint = new Color(0.82f, 0.78f, 0.74f, 0.8f);
    public float selectedScale = 1.08f;

    public AlmanacEntry Entry { get; private set; }

    private Action<AlmanacCard> onPressed;

    void Awake()
    {
        if (button != null) button.onClick.AddListener(() => { if (onPressed != null) onPressed(this); });
    }

    public void Bind(AlmanacEntry entry, bool discovered, bool isNew, bool selected,
                     Sprite fallbackPicture, Action<AlmanacCard> pressed)
    {
        Entry = entry;
        onPressed = pressed;
        gameObject.SetActive(entry != null);
        if (entry == null) return;

        if (frame != null)
        {
            frame.sprite = discovered ? discoveredFrame : lockedFrame;
            frame.color = discovered ? Color.white : lockedTint;
        }

        if (picture != null)
        {
            Sprite s = discovered ? (entry.Picture != null ? entry.Picture : fallbackPicture) : null;
            picture.sprite = s;
            picture.enabled = s != null;
            picture.preserveAspect = true;
            Vector3 scale = picture.rectTransform.localScale;
            scale.x = Mathf.Abs(scale.x) * (discovered && entry.Picture != null && entry.word.flipPicture ? -1f : 1f);
            picture.rectTransform.localScale = scale;
        }

        if (wordLabel != null)
        {
            wordLabel.gameObject.SetActive(discovered);
            wordLabel.text = discovered ? entry.Display : "";
        }

        if (newBadge != null) newBadge.SetActive(discovered && isNew);
        SetSelected(selected);
    }

    public void SetSelected(bool selected)
    {
        if (selectedOutline != null) selectedOutline.enabled = selected;
        transform.localScale = Vector3.one * (selected ? selectedScale : 1f);
    }

    public void ClearNew()
    {
        if (newBadge != null) newBadge.SetActive(false);
    }

    void Update()
    {
        // The NEW star breathes, so a fresh word is the first thing the eye
        // lands on. Eight tiles at most; scaling one transform each is nothing.
        if (newBadge != null && newBadge.activeSelf)
        {
            float s = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f);
            newBadge.transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
