using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using ShoujoKagekiAijoKaren.src.Models.Characters;

namespace ShoujoKagekiAijoKaren.src.KarenMod.Patches;

[HarmonyPatch(typeof(YummyCookie), "IconBaseName", MethodType.Getter)]
public static class YummyCookiePatch
{
    [HarmonyPostfix]
    private static void Postfix(YummyCookie __instance, CharacterModel? ____cachedRandomCharacter,
        ref string __result)
    {
        // Reuse the native gallery selection after its getter has populated the cache.
        var character = __instance.IsCanonical || __instance.Owner == null
            ? ____cachedRandomCharacter
            : __instance.Owner.Character;
        if (character is Karen)
            __result = "yummy_cookie_karen";
    }
}
