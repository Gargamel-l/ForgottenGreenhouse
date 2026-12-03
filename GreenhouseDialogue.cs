using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Wish;

namespace ForgottenGreenhouse
{
    internal enum MiraEmotion { Neutral, Happy, Laugh, Sad, Worried, Shy, Angry }

    public sealed partial class Greenhouse
    {
        private const string MiraKey = Id + ".npc";
        private const string MiraName = "Мира";
        private static readonly string[] PageSeparator = { "[]" };
        private DialogueNode greenhouseDialogue;
        private MiraEmotion[] miraPageEmotions;
        private MiraOutfit miraOutfit;
        private bool miraWeddingDialogue;

        private bool TalkingToMira
        {
            get
            {
                return miraPageEmotions != null && DialogueController.Instance != null && DialogueController.Instance.DialogueOnGoing;
            }
        }

        private void AddMiraDialoguePatches()
        {
            Patch(typeof(DialogueController), "LoadBust", "LoadMiraBust");
            Patch(typeof(DialogueController), "TextScroll", "ShowMiraPageEmotion");
            Patch(typeof(DialogueController), "PushDialogue", "ReleaseReplacedDialogue");
            Patch(typeof(DialogueController), "set_DialogueOnGoing", "ReleaseEndedDialogue");
        }

        private static bool LoadMiraBust(DialogueController __instance, string ___npcName, bool isMarriageBust,
            bool isSwimsuitBust, bool isHalloweenBust, int ____dialogueIndex, Image ____bust, ref IEnumerator __result)
        {
            if (active == null || ___npcName != MiraKey) return true;
            active.miraOutfit = MiraCalendar.Select(DayCycle.Instance, isSwimsuitBust, isHalloweenBust, isMarriageBust);
            int page = __instance.DialogueOnGoing ? ____dialogueIndex : 0;
            __result = active.ShowMiraBust(____bust, active.greenhouseDialogue, active.PortraitAtPage(page));
            return false;
        }

        private static void ShowMiraPageEmotion(string ___npcName, int ____dialogueIndex, Image ____bust)
        {
            if (active == null || ___npcName != MiraKey || !active.TalkingToMira || ____bust == null) return;
            // TextScroll starts after the game sets the page index, including when moving backward.
            ____bust.sprite = active.PortraitAtPage(____dialogueIndex);
        }

        private Sprite PortraitAtPage(int page)
        {
            MiraEmotion emotion = MiraEmotion.Neutral;
            if (miraPageEmotions != null && page >= 0 && page < miraPageEmotions.Length)
                emotion = miraPageEmotions[page];
            return art.MiraPortraitFor(miraOutfit, emotion);
        }

        private static void ReleaseReplacedDialogue(DialogueController __instance, DialogueNode dialogue, bool ignoreDialogueOnGoing)
        {
            if (active == null || active.greenhouseDialogue == dialogue
                || (__instance.DialogueOnGoing && !ignoreDialogueOnGoing)) return;
            active.ResetGreenhouseDialogue();
        }

        private static void ReleaseEndedDialogue(bool value)
        {
            if (!value && active != null) active.ResetGreenhouseDialogue();
        }

        private IEnumerator ShowMiraBust(Image image, DialogueNode dialogue, Sprite portrait)
        {
            if (image == null || dialogue != greenhouseDialogue) yield break;
            image.sprite = portrait;
            image.SetNativeSize();
            yield return null;
            if (image == null || dialogue != greenhouseDialogue) yield break;
            image.gameObject.SetActive(true);
            FitPortraitToCanvas(image);
        }

        private static void FitPortraitToCanvas(Image image)
        {
            Canvas canvas = image.canvas;
            if (canvas == null) return;
            var viewport = (RectTransform)canvas.rootCanvas.transform;
            Rect visible = viewport.rect;
            const float margin = 6f;
            if (visible.width <= margin * 2f || visible.height <= margin * 2f) return;

            RectTransform portrait = image.rectTransform;
            var corners = new Vector3[4];
            portrait.GetWorldCorners(corners);
            Vector3 bottomLeft = viewport.InverseTransformPoint(corners[0]);
            Vector3 topRight = viewport.InverseTransformPoint(corners[2]);
            Vector3 extent = topRight - bottomLeft;
            if (extent.x <= 0f || extent.y <= 0f) return;
            float scale = Mathf.Min(1f, Mathf.Min((visible.width - margin * 2f) / extent.x,
                (visible.height - margin * 2f) / extent.y));
            if (scale < 1f)
            {
                portrait.sizeDelta *= scale;
                portrait.GetWorldCorners(corners);
                bottomLeft = viewport.InverseTransformPoint(corners[0]);
                topRight = viewport.InverseTransformPoint(corners[2]);
            }

            float offsetX = Mathf.Clamp(0f, visible.xMin + margin - bottomLeft.x, visible.xMax - margin - topRight.x);
            float offsetY = Mathf.Clamp(0f, visible.yMin + margin - bottomLeft.y, visible.yMax - margin - topRight.y);
            portrait.position += viewport.TransformVector(new Vector3(offsetX, offsetY, 0f));
        }

        private void Show(string speaker, bool portrait, string accept, Action action, params string[] pages)
        {
            Show(speaker, portrait, accept, action, pages, false);
        }

        private void Show(string speaker, bool portrait, string accept, Action action, string[] pages, bool wedding)
        {
            bool accepted = false;
            Dictionary<int, Response> responses = accept == null ? null : new Dictionary<int, Response>
            {
                { 0, MakeResponse(accept, delegate { accepted = true; }) },
                { 1, MakeResponse("Позже", delegate { }) }
            };
            PresentGreenhouseDialogue(speaker, portrait, responses, delegate
            {
                if (accepted && action != null) action();
            }, pages, wedding);
        }

        private void PresentGreenhouseDialogue(string speaker, bool portrait, Dictionary<int, Response> responses,
            Action onFinish, string[] pages, bool wedding = false)
        {
            DialogueController dialogue = DialogueController.Instance;
            if (dialogue == null || dialogue.DialogueOnGoing) return;

            MiraEmotion[] emotions = null;
            List<string> text = portrait ? ParseMiraPages(pages, out emotions) : new List<string>(pages);
            if (text.Count == 0) return;
            var node = new DialogueNode { dialogueText = text };
            if (responses != null) node.responses = responses;

            greenhouseDialogue = node;
            miraPageEmotions = emotions;
            miraWeddingDialogue = wedding;
            if (portrait)
            {
                bool weddingOutfit = wedding || MiraWearsWeddingOutfit;
                if (Inside && visitor != null) room.FacePlayer(visitor, weddingOutfit);
                miraOutfit = MiraCalendar.Select(DayCycle.Instance, false, false, weddingOutfit);
                dialogue.SetDialogueBustVisualsOptimized(speaker + "+" + MiraKey, isMarriageBust: weddingOutfit);
            }
            else
                dialogue.SetDefaultBox(speaker);

            dialogue.PushDialogue(node, delegate
            {
                if (greenhouseDialogue == node) ResetGreenhouseDialogue();
                if (onFinish != null && Inside && visitor == Player.Instance) onFinish();
            });
        }

        private static List<string> ParseMiraPages(string[] pages, out MiraEmotion[] emotions)
        {
            var text = new List<string>(pages.Length);
            var styles = new List<MiraEmotion>(pages.Length);
            foreach (string source in pages)
            {
                // The game's DialogueNode.ProcessText also splits on []. Split before indexing expressions.
                foreach (string part in source.Split(PageSeparator, StringSplitOptions.RemoveEmptyEntries))
                {
                    string page = part;
                    MiraEmotion emotion = MiraEmotion.Neutral;
                    if (page[0] == '[')
                    {
                        int end = page.IndexOf(']');
                        MiraEmotion style;
                        if (end > 1 && Enum.TryParse(page.Substring(1, end - 1), out style)
                            && Enum.IsDefined(typeof(MiraEmotion), style))
                        {
                            emotion = style;
                            page = page.Substring(end + 1).TrimStart();
                        }
                    }
                    if (page.Length == 0) continue;
                    text.Add(page);
                    styles.Add(emotion);
                }
            }
            emotions = styles.ToArray();
            return text;
        }

        private static Response MakeResponse(string label, UnityAction action)
        {
            return new Response { responseText = delegate { return label; }, action = action, enabled = true };
        }

        private void CloseConversation()
        {
            if (greenhouseDialogue == null) return;
            ResetGreenhouseDialogue();
            if (DialogueController.Instance != null && DialogueController.Instance.DialogueOnGoing)
                DialogueController.Instance.CancelDialogue(false);
        }

        private void ResetGreenhouseDialogue()
        {
            greenhouseDialogue = null;
            miraPageEmotions = null;
            miraOutfit = default(MiraOutfit);
            miraWeddingDialogue = false;
        }
    }
}
