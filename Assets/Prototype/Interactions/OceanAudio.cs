using UnityEngine;
using Cue = GameSfx.Cue;

namespace DivingPrototype
{
    /// <summary>Plays dive ambience, equipment feedback and breathing cues on the ocean player.</summary>
    [RequireComponent(typeof(OceanInteractions), typeof(SwimmerController))]
    internal sealed class OceanAudio : MonoBehaviour
    {
        private OceanInteractions ocean;
        private SwimmerController swimmer;
        private AudioSource ambience, swim, prospecting, heartbeat, effects;
        private AudioClip placement, pickup, reveal, lowOxygen;
        private bool suspended, wasLow;

        /// <summary>Creates scene-owned sources and resolves the clips used by gameplay events.</summary>
        private void Awake()
        {
            ocean = GetComponent<OceanInteractions>();
            swimmer = GetComponent<SwimmerController>();
            ambience = GameSfx.CreateSource(gameObject, Cue.UnderwaterAmbience, loop: true);
            swim = GameSfx.CreateSource(gameObject, Cue.Swimming, loop: true);
            prospecting = GameSfx.CreateSource(gameObject, Cue.ProspectingLoading);
            heartbeat = GameSfx.CreateSource(gameObject, Cue.Heartbeat, loop: true);
            effects = GameSfx.CreateSource(gameObject);
            placement = GameSfx.Load(Cue.MiningMachinePlacement);
            pickup = GameSfx.Load(Cue.ItemPickup);
            reveal = GameSfx.Load(Cue.ProspectingSuccess);
            lowOxygen = GameSfx.Load(Cue.LowOxygenBubble);
        }

        /// <summary>Subscribes to successful world interactions while the component is active.</summary>
        private void OnEnable()
        {
            ocean.MachinePlaced += OnMachinePlaced;
            ocean.PositiveRetrieval += OnPositiveRetrieval;
            ocean.ItemCollected += OnItemCollected;
            ocean.QuestItemCollected += OnQuestItemCollected;
            ocean.SpotRevealed += OnSpotRevealed;
            ocean.ExcursionEnded += StopDiveAudio;
        }

        /// <summary>Unsubscribes and stops playback before the player leaves the scene.</summary>
        private void OnDisable()
        {
            ocean.MachinePlaced -= OnMachinePlaced;
            ocean.PositiveRetrieval -= OnPositiveRetrieval;
            ocean.ItemCollected -= OnItemCollected;
            ocean.QuestItemCollected -= OnQuestItemCollected;
            ocean.SpotRevealed -= OnSpotRevealed;
            ocean.ExcursionEnded -= StopDiveAudio;
            StopDiveAudio();
        }

        /// <summary>Tracks active dive state, including pauses, canceled scans and the breathless grace period.</summary>
        private void LateUpdate()
        {
            if (ocean.LoadoutOpen || ocean.InsideSubmarine || ocean.Incapacitated || ocean.IsTransitioning)
            {
                StopDiveAudio();
                return;
            }

            SetSuspended(Time.timeScale <= 0f || PauseManager.isPaused || SceneChanger.IsTransitioning);
            if (suspended) return;

            SetPlayback(ambience, true);
            SetPlayback(swim, swimmer.IsPropelling);
            SetPlayback(prospecting, ocean.IsProspecting);
            SetPlayback(heartbeat, ocean.Hydrox.IsDepleted);

            bool low = !ocean.Hydrox.IsDepleted && ocean.Hydrox.NormalizedFill <= OceanUiTheme.LowHydroxFraction;
            if (low && !wasLow) PlayEffect(lowOxygen, Cue.LowOxygenBubble);
            wasLow = low;
        }

        /// <summary>Plays or stops a source as its owning gameplay condition changes.</summary>
        private static void SetPlayback(AudioSource source, bool wanted)
        {
            if (!wanted)
            {
                if (source.isPlaying) source.Stop();
            }
            else if (source.clip != null && !source.isPlaying) source.Play();
        }

        /// <summary>Pauses all dive playback without resetting clips while the excursion is covered by an overlay.</summary>
        private void SetSuspended(bool pause)
        {
            if (pause == suspended) return;
            suspended = pause;
            SetPaused(ambience, pause);
            SetPaused(swim, pause);
            SetPaused(prospecting, pause);
            SetPaused(heartbeat, pause);
            SetPaused(effects, pause);
        }

        /// <summary>Suspends or resumes a source without starting any previously stopped clip.</summary>
        private static void SetPaused(AudioSource source, bool pause)
        {
            if (pause) source.Pause();
            else source.UnPause();
        }

        /// <summary>Clears all dive playback and transition state at the end of the excursion.</summary>
        private void StopDiveAudio()
        {
            ambience.Stop();
            swim.Stop();
            prospecting.Stop();
            heartbeat.Stop();
            effects.Stop();
            suspended = wasLow = false;
        }

        /// <summary>Plays the placement cue after the diver successfully deploys a mining machine.</summary>
        private void OnMachinePlaced() => PlayEffect(placement, Cue.MiningMachinePlacement);

        /// <summary>Plays the standard pickup cue when a retrieved machine yields tellurium.</summary>
        private void OnPositiveRetrieval() => PlayEffect(pickup, Cue.ItemPickup);

        /// <summary>Plays one pickup cue for a successful collection, regardless of stack size.</summary>
        private void OnItemCollected(Vector3 position, int count, string itemName, bool isDelivery) => PlayEffect(pickup, Cue.ItemPickup);

        /// <summary>Uses the pickup cue for a physical quest sample.</summary>
        private void OnQuestItemCollected(OceanTarget target, string itemName, bool isPhoto)
        {
            if (!isPhoto) PlayEffect(pickup, Cue.ItemPickup);
        }

        /// <summary>Plays the reveal cue in the same frame that the sweep updates the spot.</summary>
        private void OnSpotRevealed(OceanTarget target)
        {
            prospecting.Stop();
            PlayEffect(reveal, Cue.ProspectingSuccess);
        }

        /// <summary>Plays a recorded world cue through the shared dive effects source.</summary>
        private void PlayEffect(AudioClip clip, Cue cue)
        {
            if (clip != null) effects.PlayOneShot(clip, GameSfx.Volume(cue));
        }
    }
}
