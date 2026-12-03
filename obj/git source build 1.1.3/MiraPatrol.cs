using UnityEngine;

namespace ForgottenGreenhouse
{
    internal enum MiraFacing { South, West, East, North }

    internal sealed class MiraPatrol
    {
        private const float Pace = 2.05f;
        private const float GreetingDistance = 1.4f;
        private static readonly int[] WalkCycle = { 1, 0, 2, 0 };

        private struct Waypoint
        {
            internal readonly Vector2 Point;
            internal readonly MiraFacing Look;
            internal readonly float Pause;

            internal Waypoint(float x, float y, MiraFacing look, float pause = 0)
            {
                Point = new Vector2(x, y);
                Look = look;
                Pause = pause;
            }
        }

        private static readonly Waypoint[] Route =
        {
            new Waypoint(0.490f, 0.360f, MiraFacing.South, 1.8f),
            new Waypoint(0.490f, 0.568f, MiraFacing.West),
            new Waypoint(0.235f, 0.568f, MiraFacing.North, 2.2f),
            new Waypoint(0.490f, 0.568f, MiraFacing.South),
            new Waypoint(0.490f, 0.835f, MiraFacing.East, 0.6f),
            new Waypoint(0.603f, 0.835f, MiraFacing.North),
            new Waypoint(0.603f, 0.568f, MiraFacing.East),
            new Waypoint(0.803f, 0.568f, MiraFacing.North, 2.3f),
            new Waypoint(0.603f, 0.568f, MiraFacing.North),
            new Waypoint(0.603f, 0.360f, MiraFacing.East),
            new Waypoint(0.829f, 0.360f, MiraFacing.North, 2.5f)
        };

        private readonly Vector2 projection;
        private readonly Vector2 worldScale;
        private int next = 1;
        private float wait = Route[0].Pause;
        private float walked;

        internal Vector2 Position { get; private set; }
        internal MiraFacing Facing { get; private set; }
        internal int Pose { get; private set; }

        internal MiraPatrol(float width, float height, float vertical)
        {
            projection = new Vector2(width, height);
            worldScale = new Vector2(width, height / vertical);
            Position = Route[0].Point;
            Facing = Route[0].Look;
        }

        internal void Face(Vector2 point)
        {
            Vector2 delta = Vector2.Scale(point - Position, projection);
            if (delta.sqrMagnitude > 0.01f) Facing = DirectionFor(delta);
            Pose = 0;
        }

        internal void Advance(float deltaTime, Vector2 player, bool talking)
        {
            Pose = 0;
            Vector2 playerOffset = Vector2.Scale(player - Position, worldScale);
            if (talking || playerOffset.sqrMagnitude < GreetingDistance * GreetingDistance)
            {
                Face(player);
                return;
            }
            if (deltaTime <= 0) return;

            if (wait > 0)
            {
                wait = Mathf.Max(0, wait - deltaTime);
                return;
            }

            Waypoint goal = Route[next];
            Vector2 delta = goal.Point - Position;
            float remaining = Vector2.Scale(delta, worldScale).magnitude;
            float stride = Pace * Mathf.Min(deltaTime, 0.08f);
            if (stride >= remaining)
            {
                Position = goal.Point;
                Facing = goal.Look;
                wait = goal.Pause;
                walked = 0;
                next = (next + 1) % Route.Length;
                return;
            }

            Position += delta * (stride / remaining);
            Facing = DirectionFor(Vector2.Scale(delta, projection));
            walked += stride;
            Pose = WalkCycle[(int)(walked / 0.22f) % WalkCycle.Length];
        }

        private static MiraFacing DirectionFor(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
                return direction.x < 0 ? MiraFacing.West : MiraFacing.East;
            return direction.y < 0 ? MiraFacing.North : MiraFacing.South;
        }
    }
}
