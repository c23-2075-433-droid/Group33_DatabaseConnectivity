using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows a word's picture - mirrored if the word says so, and playing its
/// Adventure pose frames as a small loop when it has them. Used by the
/// picture choices, the memory cards and Sabihin Mo!'s big picture.
/// </summary>
public class MiniGamePictureView : MonoBehaviour
{
    public Image image;
    [Tooltip("Play the word's frames as a loop when it has any. Off = always the still picture.")]
    public bool animate = false;
    public float framesPerSecond = 3f;

    private Coroutine loop;

    public void Show(MiniGameWord word)
    {
        if (image == null) image = GetComponent<Image>();
        if (image == null) return;
        Stop();

        image.sprite = word != null ? word.picture : null;
        image.enabled = image.sprite != null;
        image.preserveAspect = true;
        Vector3 s = image.rectTransform.localScale;
        s.x = Mathf.Abs(s.x) * (word != null && word.flipPicture ? -1f : 1f);
        image.rectTransform.localScale = s;

        if (animate && word != null && word.frames != null && word.frames.Length > 1 && isActiveAndEnabled)
            loop = StartCoroutine(Loop(word.frames));
    }

    public void Stop()
    {
        if (loop != null) StopCoroutine(loop);
        loop = null;
    }

    private IEnumerator Loop(Sprite[] frames)
    {
        int i = 0;
        float wait = 1f / Mathf.Max(0.5f, framesPerSecond);
        while (true)
        {
            if (frames[i] != null) image.sprite = frames[i];
            i = (i + 1) % frames.Length;
            yield return new WaitForSeconds(wait);
        }
    }

    void OnDisable() { Stop(); }
}
