using UnityEngine;
using Cue = GameSfx.Cue;

/// <summary>Stores the editable playback mix for all game sound effects.</summary>
public sealed class SfxSettings : ScriptableObject
{
    [Header("Scene and interface")]
    [SerializeField, Range(0f, 1f)] private float titleOpen;
    [SerializeField, Range(0f, 1f)] private float dayComplete;
    [SerializeField, Range(0f, 1f), Tooltip("Option 2 for menus, map, inventory, and room navigation.")]
    private float interfaceClick;
    [SerializeField, Range(0f, 1f), Tooltip("Option 2 for the ocean HUD and excursion inventory.")]
    private float oceanInterfaceClick;
    [SerializeField, Range(0f, 1f), Tooltip("Option 1 for controls inside the terminal.")]
    private float terminalClick;
    [SerializeField, Range(0f, 1f)] private float objectInteract;

    [Header("Ambience and movement")]
    [SerializeField, Range(0f, 1f)] private float submarineAmbience;
    [SerializeField, Range(0f, 1f)] private float mineralLabDrips;
    [SerializeField, Range(0f, 1f)] private float underwaterAmbience;
    [SerializeField, Range(0f, 1f)] private float swimming;

    [Header("Excursion feedback")]
    [SerializeField, Range(0f, 1f)] private float tutorialPrompt;
    [SerializeField, Range(0f, 1f)] private float prospectingLoading;
    [SerializeField, Range(0f, 1f)] private float prospectingSuccess;
    [SerializeField, Range(0f, 1f)] private float miningMachinePlacement;
    [SerializeField, Range(0f, 1f)] private float itemPickup;
    [SerializeField, Range(0f, 1f)] private float lowOxygenBubble;
    [SerializeField, Range(0f, 1f)] private float heartbeat;

    /// <summary>Returns the authored linear volume for a playback cue, where zero mutes it.</summary>
    internal float GetVolume(Cue cue) => cue switch
    {
        Cue.TitleOpen => titleOpen,
        Cue.DayComplete => dayComplete,
        Cue.TerminalClickOption2 => interfaceClick,
        Cue.OceanInterfaceClick => oceanInterfaceClick,
        Cue.TerminalClick => terminalClick,
        Cue.ObjectInteract => objectInteract,
        Cue.SubmarineAmbience => submarineAmbience,
        Cue.MineralLabDrips => mineralLabDrips,
        Cue.UnderwaterAmbience => underwaterAmbience,
        Cue.Swimming => swimming,
        Cue.TutorialPrompt => tutorialPrompt,
        Cue.ProspectingLoading => prospectingLoading,
        Cue.ProspectingSuccess => prospectingSuccess,
        Cue.MiningMachinePlacement => miningMachinePlacement,
        Cue.ItemPickup => itemPickup,
        Cue.LowOxygenBubble => lowOxygenBubble,
        Cue.Heartbeat => heartbeat,
        _ => throw new System.ArgumentOutOfRangeException(nameof(cue))
    };
}
