using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using System.Collections.Generic;

namespace Client.Audio
{
    public enum Sound
    {
        Eat,
        Kill,
        Lead,
        Spawn,
        Death,
        Impact,
        OtherDeath,
        MenuMove,
        MenuSelect,
        MenuBack,
        MenuType,
        MenuDenied
    }

    /// <summary>
    /// Every sound effect and how loud it is. The files all have about the same
    /// loudness, so the balance between them is set here.
    /// </summary>
    public static class Sounds
    {
        private const float MusicVolume = 0.35f;

        private static readonly Dictionary<Sound, (string file, float volume)> Files = new Dictionary<Sound, (string, float)>
        {
            [Sound.Eat] = ("eat", 0.4f),
            [Sound.Kill] = ("kill", 0.7f),
            [Sound.Lead] = ("lead", 0.6f),
            [Sound.Spawn] = ("spawn", 0.6f),
            [Sound.Death] = ("death", 0.8f),
            [Sound.Impact] = ("impact", 0.5f),
            [Sound.OtherDeath] = ("other-death", 0.5f),
            [Sound.MenuMove] = ("menu-move", 0.3f),
            [Sound.MenuSelect] = ("menu-select", 0.5f),
            [Sound.MenuBack] = ("menu-back", 0.4f),
            [Sound.MenuType] = ("menu-type", 0.3f),
            [Sound.MenuDenied] = ("menu-denied", 0.5f),
        };

        private static readonly Dictionary<Sound, SoundEffect> m_effects = new Dictionary<Sound, SoundEffect>();

        // Kept so that it isn't cleaned up while it plays
        private static SoundEffectInstance m_music;

        public static void load(ContentManager content)
        {
            foreach (var (sound, (file, _)) in Files)
            {
                m_effects[sound] = content.Load<SoundEffect>("Sounds/Effects/" + file);
            }
        }

        /// <summary>
        /// Loops without a gap, which a Song can't.
        /// </summary>
        public static void playMusic(ContentManager content)
        {
            m_music = content.Load<SoundEffect>("Sounds/music").CreateInstance();
            m_music.IsLooped = true;
            m_music.Volume = MusicVolume;
            m_music.Play();
        }

        /// <param name="volume">From 0 to 1, on top of the sound's usual volume</param>
        /// <param name="semitones">How much higher to play it, up to 12</param>
        /// <param name="pan">From -1 for left to 1 for right</param>
        public static void play(Sound sound, float volume = 1, float semitones = 0, float pan = 0)
        {
            m_effects[sound].Play(
                MathHelper.Clamp(volume, 0, 1) * Files[sound].volume,
                MathHelper.Clamp(semitones / 12, -1, 1),
                MathHelper.Clamp(pan, -1, 1));
        }
    }
}
