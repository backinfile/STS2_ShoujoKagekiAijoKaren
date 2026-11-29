using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace ShoujoKagekiAijoKaren.src.Core.Compat;

internal static class CardUpgradeCompat
{
    private static readonly Action<CardModel> Upgrade = BindUpgrade();

    internal static bool UsesNativePartialDowngrade { get; } =
        AccessTools.DeclaredMethod(typeof(CardModel), nameof(CardModel.DowngradeInternal), [typeof(int)]) is not null;

    internal static void UpgradeInternal(CardModel card) => Upgrade(card);

    private static Action<CardModel> BindUpgrade()
    {
        var upgradeWithSilent = AccessTools.DeclaredMethod(typeof(CardModel), nameof(CardModel.UpgradeInternal), [typeof(bool)]);
        if (upgradeWithSilent != null)
        {
            var upgrade = upgradeWithSilent.CreateDelegate<Action<CardModel, bool>>();
            return card => upgrade(card, false);
        }

        var legacyUpgrade = AccessTools.DeclaredMethod(typeof(CardModel), nameof(CardModel.UpgradeInternal), Type.EmptyTypes);
        return legacyUpgrade.CreateDelegate<Action<CardModel>>();
    }
}
