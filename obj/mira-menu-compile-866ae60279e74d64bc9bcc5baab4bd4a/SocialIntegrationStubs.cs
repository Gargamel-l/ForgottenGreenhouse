using BepInEx;
using HarmonyLib;
using UnityEngine;
namespace ForgottenGreenhouse {
    public sealed partial class Greenhouse : BaseUnityPlugin {
        private const string MiraKey = "mod.npc";
        private const string MiraName = "Mira";
        private static Greenhouse active;
        private Harmony harmony;
        private class Art { public Sprite QuestPortrait; public Sprite Book; }
        private Art art;
        private static bool MiraGiftedToday { get { return true; } }
        private static string MiraGiftPreferencesText { get { return "Preferences"; } }
        private static int MiraRelationshipCap { get { return 50; } }
        private static bool MiraMarried { get { return false; } }
        private static bool MiraEngaged { get { return false; } }
        private static bool MiraDating { get { return false; } }
    }
}

