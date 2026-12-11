using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace Bangerlord.Patches;

// Vanilla gives married women of AI clans a 20% daily "love from afar" chance to conceive
// without sharing a settlement or party with their spouse (PregnancyCampaignBehavior.CheckAreNearby),
// but explicitly excludes the player's clan (hero.Clan != Hero.MainHero.Clan).
// This postfix extends the same 20% chance to married women of the player clan
// (except the player her/himself), so player-clan couples conceive exactly like AI-clan ones.
internal static class PregnancyPatch
{
    public static void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(PregnancyCampaignBehavior), "CheckAreNearby"),
            postfix: new HarmonyMethod(AccessTools.Method(typeof(PregnancyPatch), nameof(CheckAreNearbyPostfix))));
        Debug.Print("[Bangerlord] PregnancyPatch applied");
    }

    private static void CheckAreNearbyPostfix(Hero hero, Hero spouse, ref bool __result)
    {
        try
        {
            if (__result || hero == null || hero == Hero.MainHero)
            {
                return;
            }

            if (spouse == null || !spouse.IsAlive)
            {
                return;
            }

            if (!Settings.McmBridge.TryGetClanPregnancyApart())
            {
                return;
            }

            if (hero.Clan == Clan.PlayerClan && MBRandom.RandomFloat < 0.2f)
            {
                __result = true;
            }
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] CheckAreNearbyPostfix error: " + e);
        }
    }
}
