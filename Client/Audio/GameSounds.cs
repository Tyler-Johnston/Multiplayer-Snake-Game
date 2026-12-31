using Microsoft.Xna.Framework;
using Shared.Components;
using Shared.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Client.Audio
{
    /// <summary>
    /// Plays sounds for what happens during a game.
    /// </summary>
    public class GameSounds
    {
        // Eating again within this time continues the streak
        private const double StreakSeconds = 1.5;
        private const double LeadCooldownSeconds = 10;
        // Other snakes can't be heard beyond this distance
        private const float HearingDistance = 1200;

        // Orbs in a streak go up these notes and back down, over and over.
        // They are a semitone below the recording, to be in the same key as the music.
        private static readonly int[] Melody = { -1, 1, 3, 6, 8, 6, 3, 1 };
        // Long streaks fade into the background
        private const float StreakFade = 0.04f;
        private const float QuietestStreak = 0.5f;

        private Entity m_player;
        private int m_score;
        private int m_kills;
        private int m_streak = 0;
        private bool m_leading;
        private double m_sinceEating = double.MaxValue;
        private double m_sinceLead = double.MaxValue;

        public void playerSpawned(Entity player)
        {
            m_player = player;
            m_score = player.get<Score>().score;
            m_kills = player.get<KillCount>().killCount;
            m_leading = false;
            Sounds.play(Sound.Spawn);
        }

        public void snakeDied(Entity snake)
        {
            if (snake == m_player)
            {
                Sounds.play(Sound.Impact);
                Sounds.play(Sound.Death);
            }
            else if (m_player != null)
            {
                // Still heard from where the player died while waiting to play again
                Vector2 offset = snake.get<Position>().position - m_player.get<Position>().position;
                float volume = 1 - offset.Length() / HearingDistance;
                if (volume > 0)
                {
                    Sounds.play(Sound.OtherDeath, volume, pan: offset.X / HearingDistance);
                }
            }
        }

        /// <param name="snakes">Every living snake</param>
        public void update(TimeSpan elapsedTime, IEnumerable<Entity> snakes)
        {
            m_sinceEating += elapsedTime.TotalSeconds;
            m_sinceLead += elapsedTime.TotalSeconds;

            if (m_player == null || !snakes.Contains(m_player))
            {
                return;
            }

            int score = m_player.get<Score>().score;
            if (score > m_score)
            {
                m_streak = m_sinceEating < StreakSeconds ? m_streak + 1 : 0;
                m_sinceEating = 0;
                Sounds.play(Sound.Eat, Math.Max(1 - StreakFade * m_streak, QuietestStreak), Melody[m_streak % Melody.Length]);
            }
            m_score = score;

            int kills = m_player.get<KillCount>().killCount;
            if (kills > m_kills)
            {
                Sounds.play(Sound.Kill);
            }
            m_kills = kills;

            var others = snakes.Where(snake => snake != m_player).ToList();
            // Being alone counts as leading, so that someone joining isn't announced
            bool leading = others.All(snake => snake.get<Score>().score < score);
            if (leading && !m_leading && others.Count > 0 && m_sinceLead > LeadCooldownSeconds)
            {
                m_sinceLead = 0;
                Sounds.play(Sound.Lead);
            }
            m_leading = leading;
        }
    }
}
