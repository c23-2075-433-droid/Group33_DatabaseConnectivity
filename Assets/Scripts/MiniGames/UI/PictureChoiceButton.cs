using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One picture answer in Hanapin Mo!. Shows no word until it is answered -
/// the word is what the child is finding by ear. Lives in
/// Prefabs/MiniGames/PictureChoice.prefab.
/// </summary>
public class PictureChoiceButton : MonoBehaviour
{
    public Button button;
    public Image frame;
    public MiniGamePictureView picture;
    [Tooltip("Hidden until the right answer is found, then shows the word.")]
    public Text caption;
    public Color normalColor = Color.white;
    public Color correctColor = new Color(0.55f, 0.9f, 0.55f);
    public Color wrongColor = new Color(0.95f, 0.55f, 0.55f);
    [Tooltip("Optional tick/cross art. Hidden until used.")]
    public GameObject correctMark;
    public GameObject wrongMark;

    public string Word { get; private set; }

    public void Setup(MiniGameWord word, Action<PictureChoiceButton> onPick)
    {
        Word = word != null ? word.word : "";
        if (picture != null) picture.Show(word);
        if (frame != null) frame.color = normalColor;
        if (caption != null) { caption.text = ""; caption.gameObject.SetActive(false); }
        if (correctMark != null) correctMark.SetActive(false);
        if (wrongMark != null) wrongMark.SetActive(false);
        if (button != null)
        {
            button.interactable = true;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onPick?.Invoke(this));
        }
    }

    public void SetInteractable(bool on)
    {
        if (button != null) button.interactable = on;
    }

    public void ShowCorrect(string spelling)
    {
        if (frame != null) frame.color = correctColor;
        if (correctMark != null) correctMark.SetActive(true);
        if (caption != null)
        {
            caption.text = spelling;
            caption.gameObject.SetActive(true);
        }
        StartCoroutine(Pop(1.12f));
    }

    /// <summary>Marks a wrong pick and switches it off, so the child narrows down rather than guessing the same one again.</summary>
    public void ShowWrong()
    {
        if (frame != null) frame.color = wrongColor;
        if (wrongMark != null) wrongMark.SetActive(true);
        SetInteractable(false);
        StartCoroutine(Shake());
    }

    private IEnumerator Pop(float scale)
    {
        Transform t = transform;
        Vector3 start = t.localScale;
        for (float e = 0; e < 0.25f; e += Time.deltaTime)
        {
            float k = Mathf.Sin(e / 0.25f * Mathf.PI);
            t.localScale = start * (1f + (scale - 1f) * k);
            yield return null;
        }
        t.localScale = start;
    }

    private IEnumerator Shake()
    {
        // The frame, not this object: a layout group owns this object's position.
        RectTransform rt = frame != null && frame.transform != transform
            ? frame.rectTransform : (RectTransform)transform;
        Vector2 start = rt.anchoredPosition;
        for (float e = 0; e < 0.3f; e += Time.deltaTime)
        {
            rt.anchoredPosition = start + new Vector2(Mathf.Sin(e * 60f) * 12f * (1f - e / 0.3f), 0f);
            yield return null;
        }
        rt.anchoredPosition = start;
    }
}
