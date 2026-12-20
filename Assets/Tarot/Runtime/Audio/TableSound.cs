using UnityEngine;
namespace Tarot.Game
{
    public sealed class TableSound
    {
        readonly AudioSource source;
        readonly SoundPalette sounds;
        public bool Enabled { get; private set; }
        public TableSound(AudioSource source, SoundPalette settings)
        {
            this.source = source;
            sounds = settings;
            source.volume = sounds.volume;
            source.loop = true;
            source.clip = sounds.ambience;
        }
        public void Toggle()
        {
            Enabled = !Enabled;
            if (Enabled)
                source.Play();
            else
                source.Stop();
        }
        public void Play(AudioClip clip)
        {
            if (Enabled && clip) source.PlayOneShot(clip);
        }
    }
}
