using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pause menu, plus the "are you sure?" step in front of anything that would
/// throw away a level in progress. Presentation only: MiniGameController says
/// what each button does.
/// </summary>
public class MiniGamePausePanel : MonoBehaviour
{
    [Tooltip("Switched on while paused. A child of this object, not this object itself.")]
    public GameObject root;
    public Button resumeButton;
    public Button restartButton;
    public Button levelSelectButton;

    [Header("Confirm")]
    public GameObject confirmRoot;
    public Text confirmMessage;
    public Button confirmYesButton;
    public Button confirmNoButton;

    private Action pendingYes;

    void Awake()
    {
        Hide();
        if (confirmYesButton != null) confirmYesButton.onClick.AddListener(() =>
        {
            Action yes = pendingYes;
            pendingYes = null;
            if (confirmRoot != null) confirmRoot.SetActive(false);
            yes?.Invoke();
        });
        if (confirmNoButton != null) confirmNoButton.onClick.AddListener(() =>
        {
            pendingYes = null;
            if (confirmRoot != null) confirmRoot.SetActive(false);
        });
    }

    public void Wire(Action resume, Action restart, Action levelSelect)
    {
        Bind(resumeButton, resume);
        Bind(restartButton, restart);
        Bind(levelSelectButton, levelSelect);
    }

    public bool IsOpen => root != null && root.activeSelf;

    public void Show()
    {
        if (root != null) root.SetActive(true);
        if (confirmRoot != null) confirmRoot.SetActive(false);
    }

    public void Hide()
    {
        pendingYes = null;
        if (root != null) root.SetActive(false);
        if (confirmRoot != null) confirmRoot.SetActive(false);
    }

    /// <summary>Asks first. With no confirm box in the scene it just goes ahead.</summary>
    public void Confirm(string message, Action yes)
    {
        if (confirmRoot == null) { yes?.Invoke(); return; }
        pendingYes = yes;
        if (confirmMessage != null) confirmMessage.text = message;
        confirmRoot.SetActive(true);
    }

    private static void Bind(Button b, Action a)
    {
        if (b == null) return;
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(() => a?.Invoke());
    }
}
