using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace Bangerlord.Patches;

internal static class ArmyCreationPatch
{
    public static void Apply(Harmony harmony)
    {
        MethodInfo target = AccessTools.Method(typeof(DefaultArmyManagementCalculationModel), "CanLordCreateArmy");
        MethodInfo postfix = AccessTools.Method(typeof(ArmyCreationPatch), nameof(CanLordCreateArmyPostfix));
        harmony.Patch(target, postfix: new HarmonyMethod(postfix));
        Debug.Print("[Bangerlord] Patched DefaultArmyManagementCalculationModel.CanLordCreateArmy");
    }

    private static void CanLordCreateArmyPostfix(DefaultArmyManagementCalculationModel __instance, MobileParty mobileParty, ref bool __result, ref MBList<MobileParty> possibleArmyMembers)
    {
        if (__result || !Settings.McmBridge.TryGetClanPartiesFormArmies())
        {
            return;
        }
        Hero leaderHero = mobileParty?.LeaderHero;
        if (leaderHero == null || leaderHero.Clan != Clan.PlayerClan || mobileParty.IsMainParty)
        {
            return;
        }
        if (mobileParty.Army != null || mobileParty.MapEvent != null)
        {
            return;
        }
        if (CanClanPartyCreateArmy(mobileParty, out MBList<MobileParty> members))
        {
            possibleArmyMembers = members;
            __result = true;
        }
    }

    private static bool CanClanPartyCreateArmy(MobileParty mobileParty, out MBList<MobileParty> possibleArmyMembers)
    {
        possibleArmyMembers = new MBList<MobileParty>();
        if (!(mobileParty.MapFaction is Kingdom kingdom)
            || mobileParty.IsCurrentlyAtSea
            || mobileParty.LeaderHero.Clan.Influence <= 100f
            || mobileParty.LeaderHero.Clan.IsUnderMercenaryService
            || !((float)mobileParty.GetNumDaysForFoodToLast() > Campaign.Current.Models.MobilePartyAIModel.NeededFoodsInDaysThresholdForSiege)
            || !kingdom.FactionsAtWarWith.Any(faction => faction.Fiefs.Any())
            || !(mobileParty.PartySizeRatio > Campaign.Current.Models.ArmyManagementCalculationModel.AIMobilePartySizeRatioToCallToArmy))
        {
            return false;
        }
        List<(MobileParty party, float score, int influenceCost)> candidates = new List<(MobileParty, float, int)>();
        foreach (WarPartyComponent warPartyComponent in mobileParty.MapFaction.WarPartyComponents)
        {
            MobileParty candidate = warPartyComponent.MobileParty;
            Hero candidateLeader = candidate.LeaderHero;
            if (!candidate.IsLordParty
                || candidate.Army != null
                || candidate == mobileParty
                || candidateLeader == null
                || candidate.IsMainParty
                || candidateLeader == candidateLeader.MapFaction.Leader
                || !candidateLeader.CanJoinArmy
                || candidate.Ai.DoNotMakeNewDecisions
                || candidate.CurrentSettlement?.SiegeEvent != null
                || candidate.IsDisbanding
                || !((float)candidate.GetNumDaysForFoodToLast() > Campaign.Current.Models.ArmyManagementCalculationModel.MinimumNeededFoodInDaysToCallToArmy)
                || !(candidate.PartySizeRatio > Campaign.Current.Models.ArmyManagementCalculationModel.AIMobilePartySizeRatioToCallToArmy)
                || !candidateLeader.CanLeadParty()
                || candidate.IsInRaftState
                || candidate.MapEvent != null
                || candidate.BesiegedSettlement != null)
            {
                continue;
            }
            IDisbandPartyCampaignBehavior disbandBehavior = Campaign.Current.GetCampaignBehavior<IDisbandPartyCampaignBehavior>();
            if (disbandBehavior != null && disbandBehavior.IsPartyWaitingForDisband(candidate))
            {
                continue;
            }
            float maximumDistanceToCallToArmy = Campaign.Current.Models.ArmyManagementCalculationModel.MaximumDistanceToCallToArmy;
            if (!(DistanceHelper.GetDistanceBetweenMobilePartyToMobileParty(candidate, mobileParty, candidate.NavigationCapability, out _) < maximumDistanceToCallToArmy))
            {
                continue;
            }
            bool duplicate = false;
            foreach ((MobileParty known, _, _) in candidates)
            {
                if (known == candidate)
                {
                    duplicate = true;
                    break;
                }
            }
            if (duplicate)
            {
                continue;
            }
            int influenceCost = Campaign.Current.Models.ArmyManagementCalculationModel.CalculatePartyInfluenceCost(mobileParty, candidate);
            float estimatedStrength = candidate.Party.EstimatedStrength;
            int totalManCount = candidate.Party.MemberRoster.TotalManCount;
            float healthRatio = totalManCount > 0 ? 1f - (float)candidate.Party.MemberRoster.TotalWounded / totalManCount : 0f;
            candidates.Add((candidate, estimatedStrength / ((float)influenceCost + 0.1f) * healthRatio, influenceCost));
        }
        candidates = candidates.OrderBy(candidate => candidate.score).ToList();
        int kingdomPartyCount = kingdom.WarPartyComponents.Count;
        int partiesInArmies = kingdom.Armies.Sum(army => army.Parties.Count);
        int armyQuota = MathF.Ceiling((float)kingdomPartyCount * 0.7f - (float)partiesInArmies);
        if (armyQuota <= 0)
        {
            return false;
        }
        if (armyQuota < candidates.Count)
        {
            candidates.RemoveRange(armyQuota, candidates.Count - armyQuota);
        }
        foreach ((MobileParty party, _, _) in candidates)
        {
            possibleArmyMembers.Add(party);
        }
        if (possibleArmyMembers.Count == 0)
        {
            return false;
        }
        if (kingdom.Settlements.Count == 0)
        {
            return true;
        }
        float totalStrength = mobileParty.Party.GetCustomStrength(BattleSideEnum.Attacker, MapEvent.PowerCalculationContext.Siege);
        foreach (MobileParty member in possibleArmyMembers)
        {
            totalStrength += member.Party.GetCustomStrength(BattleSideEnum.Attacker, MapEvent.PowerCalculationContext.Siege);
        }
        if (totalStrength < 1000f)
        {
            possibleArmyMembers.Clear();
            return false;
        }
        return true;
    }
}
