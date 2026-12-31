using Microsoft.Xna.Framework;

namespace Shared.Components
{
    /// <summary>
    /// The path a snake's head has taken, oldest point first and ending at the
    /// head. The body lies along it, so every piece passes through exactly the
    /// same places as the head. Straight stretches only keep their two ends.
    /// </summary>
    public class Trail : Component
    {
        private readonly List<Vector2> m_points;

        public Trail(IEnumerable<Vector2> points)
        {
            m_points = new List<Vector2>(points);
        }

        public IReadOnlyList<Vector2> points => m_points;

        /// <summary>
        /// Adds where the head is now, and forgets anything further back than maxLength.
        /// </summary>
        public void record(Vector2 head, float maxLength)
        {
            if (head == m_points[^1])
            {
                return;
            }
            if (m_points.Count > 1 && isStraight(m_points[^2], m_points[^1], head))
            {
                m_points[^1] = head;
            }
            else
            {
                m_points.Add(head);
            }

            float length = 0;
            for (int i = m_points.Count - 1; i > 0; i--)
            {
                length += Vector2.Distance(m_points[i], m_points[i - 1]);
                if (length >= maxLength)
                {
                    m_points.RemoveRange(0, i - 1);
                    break;
                }
            }
        }

        /// <summary>
        /// Finds evenly spaced places along the trail, starting one spacing
        /// behind the head. If the trail is too short, the rest wait at its end.
        /// </summary>
        public List<(Vector2 position, float orientation)> sample(float spacing, int count)
        {
            var result = new List<(Vector2, float)>(count);
            int next = m_points.Count - 2;
            Vector2 at = m_points[^1];
            float orientation = 0;
            float needed = spacing;

            while (result.Count < count)
            {
                if (next < 0)
                {
                    result.Add((at, orientation));
                    continue;
                }

                Vector2 back = m_points[next] - at;
                float available = back.Length();
                if (available > 0)
                {
                    orientation = MathF.Atan2(-back.Y, -back.X);
                }
                if (available >= needed)
                {
                    at += back * (needed / available);
                    needed = spacing;
                    result.Add((at, orientation));
                }
                else
                {
                    needed -= available;
                    at = m_points[next];
                    next--;
                }
            }

            return result;
        }

        private static bool isStraight(Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 first = b - a;
            Vector2 second = c - b;
            float cross = first.X * second.Y - first.Y * second.X;
            return Vector2.Dot(first, second) > 0 && MathF.Abs(cross) <= 0.001f * first.Length() * second.Length();
        }
    }
}
