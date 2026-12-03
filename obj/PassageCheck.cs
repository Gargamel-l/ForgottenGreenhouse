
using System;

enum Stop { None, Trail, Door, Exit }
enum Place { Forest, Grounds, Interior }

struct Vector3
{
    public float x, y, z;
    public Vector3(float x, float y, float z = 0) { this.x=x; this.y=y; this.z=z; }
    public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x-b.x, a.y-b.y, a.z-b.z); }
}

struct Vector2
{
    public float x, y;
    public Vector2(float x, float y) { this.x=x; this.y=y; }
    public float sqrMagnitude { get { return x*x+y*y; } }
}

sealed class Transform { public Vector3 position; }
sealed class Player { public readonly Transform transform = new Transform(); }
sealed class Gate { public readonly Transform transform = new Transform(); }
sealed class Room {
    public Stop Passage(Vector3 point) { return (Stop)(int)point.x; }
}

sealed class PassageCheck
{
    private bool forestPassageLocked, blocked;
    private readonly Gate gate = new Gate();
    private const float forestVertical = 0.5f;
    private Stop? lastPassage;
    private Vector3 lastPassagePosition, returnPoint;
    private readonly Room room = new Room();
    private Place CurrentPlace;
    private bool Inside { get { return CurrentPlace != Place.Forest; } }
    private int fades;
    private Place destination;

    private string TravelBlock(Player player) { return blocked ? "blocked" : null; }

    private void StartFade(Player player, Place destination, Vector3 approach)
    {
        fades++;
        this.destination = destination;
        this.returnPoint = approach;
    }

    private void Step(float x, float y = 0f)
    {
        var player = new Player();
        player.transform.position = new Vector3(x, y);
        CheckPassage(player);
    }

    private static void Expect(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine(name);
    }

    public static void Main()
    {
        var forest = new PassageCheck();
        forest.Step(0);
        Expect(forest.fades == 0, "Spawn at trail does not teleport");
        forest.Step(1.05f);
        forest.Step(.8f);
        Expect(forest.fades == 1 && forest.destination == Place.Grounds && forest.returnPoint.x == 1.05f, "Enter forest trail; save a reachable approach point");
        forest.Step(.1f);
        Expect(forest.fades == 1, "Standing in a passage does not trigger again");

        forest.lastPassage = null;
        forest.forestPassageLocked = true;
        forest.Step(1.05f);
        forest.Step(0f);
        Expect(forest.fades == 1 && forest.forestPassageLocked, "Forest arrival blocks immediate return");
        forest.Step(1.7f);
        forest.Step(0f, 1.7f);
        Expect(forest.fades == 2 && !forest.forestPassageLocked, "Moving away rearms the trail and projected Y works");

        var busy = new PassageCheck();
        busy.Step(2f);
        busy.blocked = true;
        busy.Step(0f);
        busy.blocked = false;
        busy.Step(0f);
        Expect(busy.fades == 0, "Closing a busy UI inside the passage does not teleport");
        busy.Step(2f);
        busy.Step(0f);
        Expect(busy.fades == 1, "Reentering after UI closes works");

        var grounds = new PassageCheck {CurrentPlace = Place.Grounds};
        grounds.Step((int)Stop.None);
        grounds.Step((int)Stop.Door);
        Expect(grounds.fades == 1 && grounds.destination == Place.Interior, "Greenhouse door leads indoors");
        grounds.Step((int)Stop.None);
        grounds.Step((int)Stop.Exit);
        Expect(grounds.fades == 2 && grounds.destination == Place.Forest, "South trail leads to forest");

        var hall = new PassageCheck {CurrentPlace = Place.Interior};
        hall.Step((int)Stop.None);
        hall.Step((int)Stop.Exit);
        Expect(hall.fades == 1 && hall.destination == Place.Grounds, "Greenhouse doorway leads to grounds");
    }
        private const float ForestPassageRadius = 0.9f;
        private const float ForestRearmRadius = 1.65f;private void CheckPassage(Player player)
        {
            Vector3 position = player.transform.position;
            if (!Inside && forestPassageLocked)
            {
                // Give an arriving player room to walk past the trail without returning immediately.
                if (AtForestPassage(position, ForestRearmRadius)) return;
                forestPassageLocked = false;
            }

            Stop passage = Inside ? room.Passage(position)
                : AtForestPassage(position, ForestPassageRadius) ? Stop.Trail : Stop.None;
            Stop? previous = lastPassage;
            Vector3 approach = lastPassagePosition;
            lastPassage = passage;
            lastPassagePosition = position;

            if (passage == Stop.None || !previous.HasValue || previous.Value == passage || TravelBlock(player) != null)
                return;

            Place destination = passage == Stop.Door ? Place.Interior
                : passage == Stop.Trail || CurrentPlace == Place.Interior ? Place.Grounds : Place.Forest;
            StartFade(player, destination, approach);
        }
private bool AtForestPassage(Vector3 position, float radius)
        {
            if (gate == null) return false;
            Vector3 offset = position - gate.transform.position;
            return new Vector2(offset.x, offset.y * forestVertical).sqrMagnitude <= radius * radius;
        }}