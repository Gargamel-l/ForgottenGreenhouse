using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Wish;

namespace ForgottenGreenhouse
{
    public sealed partial class Greenhouse
    {
        private void AddMiraSocialMenuPatches()
        {
            harmony.Patch(AccessTools.Method(typeof(Relationships), "SetupRelationshipPanel"),
                postfix: new HarmonyMethod(typeof(Greenhouse), "ShowMiraRelationshipRow"));
        }

        private static void ShowMiraRelationshipRow(RelationshipPanel ___relationshipPanelPrefab, Transform ___panel,
            Sprite ___marriedIcon, Sprite ___datingIcon, Dictionary<string, RelationshipPanel> ___relationshipPanels)
        {
            if (active == null || GameSave.Instance == null || GameSave.Instance.CurrentSave == null) return;

            RelationshipPanel row;
            ___relationshipPanels.TryGetValue(MiraKey, out row);
            if (!GameSave.Instance.GetProgressBoolCharacter(MiraMetKey))
            {
                if (row != null) row.gameObject.SetActive(false);
                return;
            }

            if (row == null)
            {
                row = Instantiate(___relationshipPanelPrefab, ___panel);
                ___relationshipPanels[MiraKey] = row;
                row.npcNameTMP.text = MiraName;
                row.npcImage.sprite = active.art.QuestPortrait;
                row.npcImage.SetNativeSize();
                row.keepsakeImage.gameObject.SetActive(false);
                row.keepSakeCompleteImage.enabled = false;
                if (row.keepsakeNavElement != null) row.keepsakeNavElement.gameObject.SetActive(false);

                row.SetMagazine(true, active.art.Book, MiraName, MiraGiftPreferencesText);
                if (row.magazineInfoText != null)
                {
                    row.magazineInfoText.keyText = string.Empty;
                    row.magazineInfoText.keyDescription = string.Empty;
                    row.magazineInfoText.text = "Подарки для Миры";
                }
            }

            if (!row.gameObject.activeSelf) row.gameObject.SetActive(true);
            float points;
            GameSave.CurrentCharacter.Relationships.TryGetValue(MiraKey, out points);
            float hearts = points / 5f;
            int unlockedHearts = Mathf.RoundToInt(MiraRelationshipCap / 5f);
            for (int i = 0; i < row.hearts.Count; i++)
            {
                var heart = row.hearts[i];
                heart.fillAmount = Mathf.Clamp01(hearts - i);
                Transform cell = heart.transform.parent;
                if (cell != null && cell.childCount > 1)
                    cell.GetChild(1).gameObject.SetActive(i >= unlockedHearts);
            }

            row.SetGifted(MiraGiftedToday);
            SetMiraRelationshipIcon(row, ___marriedIcon, ___datingIcon);
        }

        private static void SetMiraRelationshipIcon(RelationshipPanel row, Sprite marriedIcon, Sprite datingIcon)
        {
            bool married = MiraMarried;
            bool engaged = MiraEngaged;
            bool inRelationship = married || engaged || MiraDating;
            row.marriedCompleteImage.enabled = inRelationship;
            row.marriedImage.gameObject.SetActive(inRelationship);
            if (!inRelationship) return;

            row.marriedImage.sprite = married ? marriedIcon : datingIcon;
            Popup status = row.marriedImage.GetComponent<Popup>();
            if (status != null)
            {
                status.keyText = string.Empty;
                status.text = married ? "Брак с Мирой" : engaged ? "Помолвка с Мирой" : "Свидания с Мирой";
            }
        }

        private static void ShowMiraRelationshipChange(float before, float after)
        {
            int previous = Mathf.FloorToInt(before);
            int change = Mathf.FloorToInt(after) - previous;
            RelationshipHUD hud = RelationshipHUD.Instance;
            if (hud != null)
            {
                if (change > 0) hud.AddRelationshipLevel(previous, change);
                else if (change < 0) hud.SubtractRelationshipLevel(previous, -change);
            }
            if (Player.Instance != null) Player.Instance.GetRelationshipStats();
        }
    }
}
