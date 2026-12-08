using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;

namespace Bangerlord.Patches;

internal static class PerkHelperPatch
{
    public static void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(PerkHelper), nameof(PerkHelper.AddPerkBonusForParty)),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(PerkHelperPatch), nameof(AddPerkBonusForPartyPrefix))));
    }

    private static void AddPerkBonusForPartyPrefix(PerkObject perk, ref BattleEnvironment battleEnvironment)
    {
        if (!Settings.McmBridge.TryGetPerksWorkAtSea())
        {
            return;
        }

        if (perk == DefaultPerks.Riding.MountedPatrols
            || perk == DefaultPerks.Scouting.KeenSight
            || perk == DefaultPerks.Roguery.RansomBroker)
        {
            battleEnvironment = BattleEnvironment.Land;
        }
    }
}
