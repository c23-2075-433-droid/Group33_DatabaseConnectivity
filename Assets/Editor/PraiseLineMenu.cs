// Assets/Editor/PraiseLineMenu.cs
//
// Tools > SALINLAHI > Say Praise Line - a checkmark that turns Teacher
// Rachel's praise line after a correct answer on or off (PraiseLineSetting).
// For comparing play with and without it. "Tama!", the word's action, the
// score and the next word are not affected either way.
//
// Changing it during Play mode also updates the director in the open scene,
// so the next correct answer already follows the new setting.

using UnityEditor;
using UnityEngine;

public static class PraiseLineMenu
{
    private const string MenuPath = "Tools/SALINLAHI/Say Praise Line";

    [MenuItem(MenuPath, false, 200)]
    private static void Toggle()
    {
        bool on = !PraiseLineSetting.Enabled;
        PraiseLineSetting.Enabled = on;

        if (Application.isPlaying)
        {
            VoicePromptDirector director = Object.FindAnyObjectByType<VoicePromptDirector>();
            if (director != null) director.sayPraiseLine = on;
        }

        Debug.Log("[SALINLAHI] Praise line after a correct answer: " + (on ? "ON" : "OFF"));
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, PraiseLineSetting.Enabled);
        return true;
    }
}
