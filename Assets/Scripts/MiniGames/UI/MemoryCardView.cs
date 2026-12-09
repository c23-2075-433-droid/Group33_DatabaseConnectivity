using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One Hanap-Pares card. Its face is either the word or the picture; its back
/// is a plain coloured cover. Presentation only - HanapParesGame decides when
/// it turns. Lives in Prefabs/MiniGames/MemoryCard.prefab.
/// </summary>
public class MemoryCardView : MonoBehaviour
{
    public Button button;
    [Tooltip("The cover, shown face down. Tinted with the game's colour.")]
    public Image back;
    public bool tintBack = true;
    [Tooltip("Parent of everything shown face up.")]
    public GameObject face;
    public Image faceBackground;
    public MiniGamePictureView picture;
    public Text wordText;
    public Color matchedColor = new Color(0.75f, 0.95f, 0.75f);
    public Color faceColor = Color.white;
    public float flipSeconds = 0.18f;

    public string Word { get; private set; }
    public bool IsPictureCard { get; private set; }
    public bool FaceUp { get; private set; }
    public bool Matched { get; private set; }

    public void Setup(MiniGameWord word, bool pictureCard, string spelling, Color cover, Action<MemoryCardView> onPick)
    {
        Word = word.word;
        IsPictureCard = pictureCard;
        Matched = false;
        if (back != null && tintBack) back.color = cover;
        if (faceBackground != null) faceBackground.color = faceColor;

        if (picture != null)
        {
            picture.gameObject.SetActive(pictureCard);
            if (pictureCard) picture.Show(word);
        }
        if (wordText != null)
        {
            wordText.gameObject.SetActive(!pictureCard);
            wordText.text = spelling;
        }

        SetFace(false);
        if (button != null)
        {
            button.interactable = true;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onPick?.Invoke(this));
        }
    }

    public void Turn(bool faceUp)
    {
        if (FaceUp == faceUp) return;
        StopAllCoroutines();
        if (isActiveAndEnabled) StartCoroutine(Flip(faceUp));
        else SetFace(faceUp);
    }

    public void SetMatched()
    {
        Matched = true;
        StopAllCoroutines();
        transform.localScale = Vector3.one;
        SetFace(true);
        if (faceBackground != null) faceBackground.color = matchedColor;
        if (button != null) button.interactable = false;
    }

    private void SetFace(bool up)
    {
        FaceUp = up;
        if (face != null) face.SetActive(up);
        if (back != null) back.gameObject.SetActive(!up);
    }

    private IEnumerator Flip(bool up)
    {
        FaceUp = up;   // answer at once, so a quick second tap sees the new state
        Transform t = transform;
        Vector3 s = Vector3.one;
        for (float e = 0; e < flipSeconds; e += Time.deltaTime)
        {
            t.localScale = new Vector3(Mathf.Lerp(1f, 0f, e / flipSeconds), 1f, 1f);
            yield return null;
        }
        SetFace(up);
        for (float e = 0; e < flipSeconds; e += Time.deltaTime)
        {
            t.localScale = new Vector3(Mathf.Lerp(0f, 1f, e / flipSeconds), 1f, 1f);
            yield return null;
        }
        t.localScale = s;
    }
}
