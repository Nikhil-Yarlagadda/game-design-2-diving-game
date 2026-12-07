using UnityEngine;
using UnityEngine.SceneManagement;
using Cue = GameSfx.Cue;

/// <summary>Owns ambient loops and scene entry stingers across the active scene lifecycle.</summary>
internal sealed class SceneSoundscape : MonoBehaviour
{
    private AudioSource submarine, drips, titleOcean, entrance;
    private bool suspended;

    /// <summary>Creates one soundscape when the first scene starts, including direct entry in the editor.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartSoundscape()
    {
        var host = new GameObject("Scene Soundscape");
        DontDestroyOnLoad(host);
        host.AddComponent<SceneSoundscape>();
    }

    /// <summary>Prepares the local sources and starts audio for the scene already on screen.</summary>
    private void Awake()
    {
        submarine = GameSfx.CreateSource(gameObject, Cue.SubmarineAmbience, loop: true);
        drips = GameSfx.CreateSource(gameObject, Cue.MineralLabDrips, loop: true);
        titleOcean = GameSfx.CreateSource(gameObject, Cue.UnderwaterAmbience, loop: true);
        entrance = GameSfx.CreateSource(gameObject);
        SceneManager.activeSceneChanged += OnSceneChanged;
        OnSceneChanged(default, SceneManager.GetActiveScene());
    }

    /// <summary>Starts the ambient loops and stinger for the active scene.</summary>
    private void OnSceneChanged(Scene previous, Scene current)
    {
        SetLoop(submarine, current.name is SaveManager.InteriorScene or "Shared Space" or "Sleeping Quarters"
            or "Storage Closet" or "Moonpool" or "Mineral Lab" or "Terminal" or "Shop" or "Contact Management"
            or "AdminTab" or "Local");
        SetLoop(drips, current.name == "Mineral Lab");
        SetLoop(titleOcean, current.name == SaveManager.TitleScene);

        entrance.Stop();
        Cue? stinger = current.name switch
        {
            SaveManager.TitleScene => Cue.TitleOpen,
            SaveManager.ResultScene => Cue.DayComplete,
            _ => null
        };
        if (stinger is Cue cue)
        {
            GameSfx.SetCue(entrance, cue);
            if (entrance.clip != null) entrance.Play();
        }
        else entrance.clip = null;
    }

    /// <summary>Starts a new ambience only when needed, preserving playback through room changes.</summary>
    private void SetLoop(AudioSource source, bool wanted)
    {
        if (!wanted) source.Stop();
        else if (source.clip != null && !source.isPlaying)
        {
            source.Play();
            if (suspended) source.Pause();
        }
    }

    /// <summary>Suspends ambient loops while the game is paused.</summary>
    private void Update()
    {
        bool pause = PauseManager.isPaused;
        if (pause == suspended) return;
        suspended = pause;
        if (pause)
        {
            submarine.Pause();
            drips.Pause();
            titleOcean.Pause();
        }
        else
        {
            submarine.UnPause();
            drips.UnPause();
            titleOcean.UnPause();
        }
    }

    /// <summary>Releases the scene callback when the soundscape is destroyed.</summary>
    private void OnDestroy() => SceneManager.activeSceneChanged -= OnSceneChanged;
}
