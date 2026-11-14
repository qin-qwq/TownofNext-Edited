using System;
using UnityEngine;

namespace TONE;

[HarmonyPatch]
public class MainMenuButtonHoverAnimation
{
    private static readonly Dictionary<int, MainMenuLiquidGlass> AllButtons = new();
    private static readonly Dictionary<int, PassiveButton> PendingButtons = new();

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start)), HarmonyPrefix]
    private static void Start_Prefix()
    {
        foreach (var glass in AllButtons.Values)
            glass.Dispose();
        AllButtons.Clear();
        PendingButtons.Clear();
    }

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start)), HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void Start_Postfix(MainMenuManager __instance)
    {
        RefreshButtons(GameObject.Find("Main Buttons"));
        if (MainMenuManagerStartPatch.ToneLogo != null)
            RefreshButtons(MainMenuManagerStartPatch.ToneLogo.gameObject);
    }

    public static void RefreshButtons(GameObject obj)
    {
        if (obj == null) return;
        foreach (var button in obj.GetComponentsInChildren<PassiveButton>(true))
            QueueButton(button);
    }

    public static void RegisterButton(PassiveButton button)
    {
        if (button == null) return;
        int instanceId = button.GetInstanceID();
        if (AllButtons.ContainsKey(instanceId)) return;
        var glass = MainMenuLiquidGlass.Create(button);
        if (glass == null) return;

        AllButtons.Add(instanceId, glass);
        // Keep the game's selection, sound and controller listeners intact.
        button.OnMouseOver ??= new();
        button.OnMouseOut ??= new();
        button.OnClick ??= new();
        button.OnMouseOver.AddListener((Action)(() => glass.Hovered = true));
        button.OnMouseOut.AddListener((Action)(() => glass.Hovered = false));
        button.OnClick.AddListener((Action)glass.Press);
    }

    // Wait for the first layout pass and any caller changes before measuring a button.
    public static void QueueButton(PassiveButton button)
    {
        if (button != null) PendingButtons[button.GetInstanceID()] = button;
    }

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.LateUpdate)), HarmonyPostfix]
    private static void Update_Postfix()
    {
        foreach (var button in PendingButtons.Values)
            RegisterButton(button);
        PendingButtons.Clear();

        var camera = Camera.main;
        bool useMouse = OperatingSystem.IsWindows();
        foreach (var glass in AllButtons.Values)
            glass.Update(camera, useMouse);
    }
}