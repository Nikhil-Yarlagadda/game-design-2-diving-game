using System.Collections;
using UnityEngine;

/// <summary>Plays short interface and interaction cues across scene changes.</summary>
internal sealed class GameSfx : MonoBehaviour
{
    internal enum Cue
    {
        TitleOpen, TerminalClickOption2, OceanInterfaceClick, DayComplete, ObjectInteract, TerminalClick,
        SubmarineAmbience, MineralLabDrips, UnderwaterAmbience, Swimming, TutorialPrompt,
        ProspectingLoading, ProspectingSuccess, MiningMachinePlacement, ItemPickup, LowOxygenBubble, Heartbeat
    }

    /// <summary>Loads the Unity audio asset for a cue using its stable Resources name.</summary>
    internal static AudioClip Load(Cue cue)
    {
        if (cue == Cue.OceanInterfaceClick) cue = Cue.TerminalClickOption2;
        return Resources.Load<AudioClip>("Sfx/" + cue);
    }

    /// <summary>Reads the authored volume, or mutes the cue if the shared settings asset is missing.</summary>
    internal static float Volume(Cue cue) => Resources.Load<SfxSettings>(nameof(SfxSettings))?.GetVolume(cue) ?? 0f;

    /// <summary>Creates a non-spatial source owned by the supplied object, without starting playback.</summary>
    internal static AudioSource CreateSource(GameObject owner, Cue? cue = null, bool loop = false)
    {
        var source = owner.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = loop;
        if (cue is Cue selected) SetCue(source, selected);
        return source;
    }

    /// <summary>Assigns a cue's clip and authored volume without starting playback.</summary>
    internal static void SetCue(AudioSource source, Cue cue)
    {
        source.clip = Load(cue);
        source.volume = Volume(cue);
    }

    /// <summary>Plays a short cue to completion even when its button changes scenes or pauses the game.</summary>
    internal static void Play(Cue cue)
    {
        var voice = new GameObject("SFX " + cue);
        var source = CreateSource(voice, cue);
        if (source.clip == null)
        {
            Destroy(voice);
            return;
        }
        DontDestroyOnLoad(voice);
        source.Play();
        var effect = voice.AddComponent<GameSfx>();
        effect.StartCoroutine(effect.ReleaseWhenFinished(source));
    }

    /// <summary>Releases this voice when Unity finishes playing the clip, even at zero time scale.</summary>
    private IEnumerator ReleaseWhenFinished(AudioSource source)
    {
        yield return new WaitWhile(() => source.isPlaying);
        Destroy(gameObject);
    }
}
