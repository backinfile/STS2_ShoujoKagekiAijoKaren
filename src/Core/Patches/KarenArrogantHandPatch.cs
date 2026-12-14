using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using ShoujoKagekiAijoKaren.src.Core.Models.Cards.relic;
using ShoujoKagekiAijoKaren.src.Core.Vfx;

namespace ShoujoKagekiAijoKaren.src.Core.Patches;

[HarmonyPatch(typeof(NHandCardHolder), nameof(NHandCardHolder.UpdateCard))]
internal static class KarenArrogantHandPatch
{
    private static void Postfix(NHandCardHolder __instance)
    {
        if (__instance.CardNode is not { Model: KarenArrogant model } card || !__instance.IsNodeReady()
            || NonInteractiveMode.IsActive || !LocalContext.IsMe(model.Owner)) return;

        // The holder owns the light. The pooled card never carries it to another pile.
        var light = __instance.GetNodeOrNull<NKarenArrogantHandVfx>(nameof(NKarenArrogantHandVfx));
        if (!KarenVfxQuality.Enabled)
        {
            if (light != null)
            {
                // A same-frame re-enable must not reuse a node queued for deletion.
                __instance.RemoveChild(light);
                light.QueueFree();
            }
            return;
        }

        if (light == null)
        {
            light = new NKarenArrogantHandVfx(__instance, card) { Name = nameof(NKarenArrogantHandVfx) };
            __instance.AddChildSafely(light);
        }
        light.Playable = model.CanPlay();
    }
}

// A cancelled drag never enters the play queue. Keep this cue separate from the later reward.
[HarmonyPatch(typeof(NCardPlayQueue), nameof(NCardPlayQueue.OnLocalCardPlayed))]
internal static class KarenArrogantReleasePatch
{
    private static void Postfix(NCardPlayQueue __instance, CardModel card)
    {
        if (card is not KarenArrogant || NonInteractiveMode.IsActive || !KarenVfxQuality.Enabled
            || SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant
            || __instance.GetCardNode(card) is not { } visual || NCombatRoom.Instance?.Ui is not { } ui) return;

        ui.AddChildSafely(new NKarenArrogantReleaseVfx(visual) { Name = nameof(NKarenArrogantReleaseVfx) });
    }
}
