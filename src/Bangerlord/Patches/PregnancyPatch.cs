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
// (option 1) and to the player's own marriage (option 2, relevant when playing a
// female character), so they conceive exactly like AI-clan couples.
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
            if (__result || hero == null)
            {
                return;
            }

            if (spouse == null || !spouse.IsAlive)
            {
                return;
            }

            bool clanOption = Settings.McmBridge.TryGetClanPregnancyApart();
            bool mainHeroOption = Settings.McmBridge.TryGetMainHeroPregnancyApart();
            if (!clanOption && !mainHeroOption)
            {
                return;
            }

            bool covered = hero == Hero.MainHero
                ? mainHeroOption
                : hero.Clan == Clan.PlayerClan && clanOption;
            if (covered && MBRandom.RandomFloat < 0.2f)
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
