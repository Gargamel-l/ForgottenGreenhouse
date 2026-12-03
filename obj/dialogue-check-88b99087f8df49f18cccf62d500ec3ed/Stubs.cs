using System;
using UnityEngine;
using Wish;
namespace ForgottenGreenhouse {
public sealed partial class Greenhouse {
private const string Id = "test";
private static Greenhouse active;
private GreenhouseArt art;
private bool Inside { get { return false; } }
private Player visitor;
private GreenhouseArea room;
private void Patch(Type owner, string method, string prefix) {}
}
internal class GreenhouseArt {
internal Sprite MiraPortraitFor(MiraOutfit outfit, MiraEmotion emotion) { return null; }
}
internal class GreenhouseArea {
internal void FacePlayer(Player player) {}
}
}