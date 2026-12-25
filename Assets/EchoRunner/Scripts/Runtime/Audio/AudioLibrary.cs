using UnityEngine;

namespace EchoRunner
{
    public enum Sfx { PulseTap, PulseCharged, Charge, Step, Alert, Growl, Scream, Shard, Resonator, Door, PortalOpen, Spikes, Glass, DecoyThrow, DecoyPing, Hit, Lose, Win, Star, UIClick, UIBack, Transition, Empty, Heartbeat }

    [CreateAssetMenu(menuName = "Echo Runner/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        [System.Serializable] public struct Entry { public Sfx id; public AudioClip clip; [Range(0, 1)] public float volume; }
        public Entry[] entries; public AudioClip ambient, chase;
    }
}
