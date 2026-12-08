using System;
using System.Collections.Generic;
using System.Reflection;
using Bangerlord.Diagnostics;
using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Party;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace Bangerlord.Patches;

internal static class PartyScreenTroopRoutingPatch
{
    private sealed class TakenTroopsRecord
    {
        public CharacterObject Character;
        public int Number;
        public int Wounded;
    }

    private static readonly FieldInfo PartyScreenModeField = AccessTools.Field(typeof(PartyScreenLogic), "_partyScreenMode");
    private static readonly Dictionary<CharacterObject, (int Number, int Wounded)> MainRosterBaseline = new Dictionary<CharacterObject, (int, int)>();
    private static readonly List<TakenTroopsRecord> TakenTroops = new List<TakenTroopsRecord>();
    private static bool _routeOnClose;
    private static bool _dismissRoutingArmed;

    public static void Apply(Harmony harmony)
    {
        MethodInfo transferTarget = AccessTools.Method(typeof(PartyVM), "ExecuteTransferAllOtherTroops");
        MethodInfo transferPrefix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(ExecuteTransferAllOtherTroopsPrefix));
        MethodInfo transferPostfix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(ExecuteTransferAllOtherTroopsPostfix));
        harmony.Patch(transferTarget, new HarmonyMethod(transferPrefix), new HarmonyMethod(transferPostfix));

        MethodInfo closeTarget = AccessTools.Method(typeof(PartyScreenLogic), "OnPartyScreenClosed");
        MethodInfo closePostfix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(OnPartyScreenClosedPostfix));
        harmony.Patch(closeTarget, postfix: new HarmonyMethod(closePostfix));

        MethodInfo dismissTarget = AccessTools.Method(typeof(PartyVM), "ExecuteTransferAllMainTroops");
        MethodInfo dismissPrefix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(ExecuteTransferAllMainTroopsPrefix));
        MethodInfo dismissPostfix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(ExecuteTransferAllMainTroopsPostfix));
        harmony.Patch(dismissTarget, new HarmonyMethod(dismissPrefix), new HarmonyMethod(dismissPostfix));

        MethodInfo dismissDoneTarget = AccessTools.Method(typeof(PartyScreenHelper), "DismissDoneHandler");
        MethodInfo dismissDonePrefix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(DismissDoneHandlerPrefix));
        harmony.Patch(dismissDoneTarget, new HarmonyMethod(dismissDonePrefix));

        MethodInfo initTarget = AccessTools.Method(typeof(PartyScreenLogic), "Initialize");
        MethodInfo initPostfix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(PartyScreenLogicInitializePostfix));
        harmony.Patch(initTarget, postfix: new HarmonyMethod(initPostfix));

        ModLog.Info("[Bangerlord] Patched PartyVM.ExecuteTransferAllOtherTroops, PartyVM.ExecuteTransferAllMainTroops, PartyScreenHelper.DismissDoneHandler and PartyScreenLogic.OnPartyScreenClosed");
    }

    private static void PartyScreenLogicInitializePostfix(PartyScreenLogic __instance)
    {
        try
        {
            if (!Settings.McmBridge.TryGetVerboseDiagnostics())
            {
                return;
            }
            PartyBase leftParty = __instance.LeftOwnerParty;
            Settlement leftSettlement = leftParty?.Settlement;
            MobileParty leftMobileParty = leftParty?.MobileParty;
            TroopRoster leftRoster = __instance.MemberRosters != null && __instance.MemberRosters.Length > 0 ? __instance.MemberRosters[0] : null;
            ModLog.Info("[Bangerlord] Party screen opened: mode=" + GetScreenMode(__instance)
                + ", leftOwner=" + (leftParty != null ? leftParty.Name?.ToString() ?? "non-null" : "null")
                + ", leftSettlement=" + (leftSettlement != null ? leftSettlement.Name?.ToString() ?? "non-null" : "null")
                + ", leftSettlementOwnerIsPlayer=" + (leftSettlement != null && leftSettlement.OwnerClan == Clan.PlayerClan)
                + ", garrisonComponent=" + (leftMobileParty != null && leftMobileParty.GarrisonPartyComponent != null)
                + ", isGarrison=" + (leftMobileParty != null && leftMobileParty.IsGarrison)
                + ", leftRosterCount=" + (leftRoster != null ? leftRoster.Count : -1)
                + ", currentSettlement=" + (Hero.MainHero?.CurrentSettlement?.Name?.ToString() ?? "null"));
        }
        catch (Exception e)
        {
            ModLog.Info("[Bangerlord] Party screen init logging failed: " + e);
        }
    }

    private static void ExecuteTransferAllOtherTroopsPrefix(PartyVM __instance)
    {
        try
        {
            if (_routeOnClose)
            {
                return;
            }
            bool leftAlt = Input.IsKeyDown(InputKey.LeftAlt);
            bool rightAlt = Input.IsKeyDown(InputKey.RightAlt);
            bool clanRouting = Settings.McmBridge.TryGetClanTroopRouting();
            bool garrisonRouting = Settings.McmBridge.TryGetGarrisonTroopRouting();
            if (!clanRouting && !garrisonRouting)
            {
                if (leftAlt || rightAlt)
                {
                    ModLog.Info("[Bangerlord] Alt + Take All Troops pressed but all troop routing options are off");
                }
                return;
            }
            PartyScreenLogic logic = __instance?.PartyScreenLogic;
            TroopRoster mainRoster = MobileParty.MainParty?.MemberRoster;
            if (logic == null || mainRoster == null)
            {
                return;
            }
            if (!TryArm(logic, clanRouting, garrisonRouting, out string context))
            {
                if (leftAlt || rightAlt)
                {
                    ModLog.Info("[Bangerlord] Troop routing not armed: " + context);
                }
                return;
            }
            if (!leftAlt && !rightAlt)
            {
                ModLog.Info("[Bangerlord] Take All Troops pressed on " + context + " without Alt (leftAlt=" + leftAlt + ", rightAlt=" + rightAlt + "); hold Alt to route troops to clan parties");
                return;
            }
            MainRosterBaseline.Clear();
            for (int i = 0; i < mainRoster.Count; i++)
            {
                TroopRosterElement element = mainRoster.GetElementCopyAtIndex(i);
                if (element.Character != null && !element.Character.IsHero)
                {
                    MainRosterBaseline[element.Character] = (element.Number, element.WoundedNumber);
                }
            }
            TakenTroops.Clear();
            _routeOnClose = true;
            ModLog.Info("[Bangerlord] Alt + Take All Troops on " + context + ": troops will be routed to clan parties on Done");
            MBInformationManager.AddQuickInformation(new TextObject("Clan troop routing armed: taken troops go to your clan parties on Done."));
        }
        catch (Exception e)
        {
            ModLog.Info("[Bangerlord] Troop routing prefix failed: " + e);
        }
    }

    private static void ExecuteTransferAllOtherTroopsPostfix(PartyVM __instance)
    {
        try
        {
            if (!_routeOnClose)
            {
                return;
            }
            TroopRoster mainRoster = MobileParty.MainParty?.MemberRoster;
            if (mainRoster == null)
            {
                ResetState();
                return;
            }
            TakenTroops.Clear();
            for (int i = 0; i < mainRoster.Count; i++)
            {
                TroopRosterElement element = mainRoster.GetElementCopyAtIndex(i);
                CharacterObject character = element.Character;
                if (character == null || character.IsHero || element.Number <= 0)
                {
                    continue;
                }
                int baselineNumber = MainRosterBaseline.TryGetValue(character, out (int Number, int Wounded) baseline) ? baseline.Number : 0;
                int takenNumber = element.Number - baselineNumber;
                if (takenNumber <= 0)
                {
                    continue;
                }
                int baselineWounded = MainRosterBaseline.TryGetValue(character, out baseline) ? baseline.Wounded : 0;
                int takenWounded = element.WoundedNumber - baselineWounded;
                TakenTroops.Add(new TakenTroopsRecord
                {
                    Character = character,
                    Number = takenNumber,
                    Wounded = Math.Max(0, takenWounded),
                });
            }
            if (TakenTroops.Count == 0)
            {
                ResetState();
                return;
            }
            int total = 0;
            foreach (TakenTroopsRecord record in TakenTroops)
            {
                total += record.Number;
            }
            ModLog.Info("[Bangerlord] Recorded " + total + " troops for clan-party routing on Done");
        }
        catch (Exception e)
        {
            ModLog.Info("[Bangerlord] Troop routing postfix failed: " + e);
            ResetState();
        }
    }

    private static void ExecuteTransferAllMainTroopsPrefix(PartyVM __instance)
    {
        try
        {
            if (_routeOnClose || !Settings.McmBridge.TryGetDismissTroopRouting())
            {
                return;
            }
            PartyScreenLogic logic = __instance?.PartyScreenLogic;
            TroopRoster mainRoster = MobileParty.MainParty?.MemberRoster;
            if (logic == null || mainRoster == null || logic.LeftOwnerParty != null || GetScreenMode(logic) != PartyScreenHelper.PartyScreenMode.Normal)
            {
                return;
            }
            if (!Input.IsKeyDown(InputKey.LeftAlt) && !Input.IsKeyDown(InputKey.RightAlt))
            {
                ModLog.Info("[Bangerlord] Dismiss All Troops pressed on your party screen without Alt (leftAlt=" + Input.IsKeyDown(InputKey.LeftAlt) + ", rightAlt=" + Input.IsKeyDown(InputKey.RightAlt) + "); hold Alt to send the troops to clan parties instead of dismissing them");
                return;
            }
            MainRosterBaseline.Clear();
            for (int i = 0; i < mainRoster.Count; i++)
            {
                TroopRosterElement element = mainRoster.GetElementCopyAtIndex(i);
                if (element.Character != null && !element.Character.IsHero)
                {
                    MainRosterBaseline[element.Character] = (element.Number, element.WoundedNumber);
                }
            }
            TakenTroops.Clear();
            _dismissRoutingArmed = true;
            _routeOnClose = true;
            ModLog.Info("[Bangerlord] Alt + Dismiss All Troops on your party screen: troops will be sent to clan parties on Done instead of being dismissed");
            MBInformationManager.AddQuickInformation(new TextObject("Clan troop routing armed: dismissed troops go to your clan parties on Done."));
        }
        catch (Exception e)
        {
            ModLog.Info("[Bangerlord] Troop routing dismiss prefix failed: " + e);
        }
    }

    private static void ExecuteTransferAllMainTroopsPostfix(PartyVM __instance)
    {
        try
        {
            if (!_dismissRoutingArmed)
            {
                return;
            }
            TroopRoster leftRoster = __instance?.PartyScreenLogic?.MemberRosters != null && __instance.PartyScreenLogic.MemberRosters.Length > 0
                ? __instance.PartyScreenLogic.MemberRosters[0]
                : null;
            TakenTroops.Clear();
            if (leftRoster != null)
            {
                for (int i = 0; i < leftRoster.Count; i++)
                {
                    TroopRosterElement element = leftRoster.GetElementCopyAtIndex(i);
                    CharacterObject character = element.Character;
                    if (character == null || character.IsHero || element.Number <= 0)
                    {
                        continue;
                    }
                    TakenTroops.Add(new TakenTroopsRecord
                    {
                        Character = character,
                        Number = element.Number,
                        Wounded = Math.Max(0, element.WoundedNumber),
                    });
                }
            }
            if (TakenTroops.Count == 0)
            {
                ModLog.Info("[Bangerlord] Dismiss routing: no transferable troops were moved, staying vanilla");
                ResetState();
                return;
            }
            int total = 0;
            foreach (TakenTroopsRecord record in TakenTroops)
            {
                total += record.Number;
            }
            ModLog.Info("[Bangerlord] Recorded " + total + " dismissed troops for clan-party routing on Done");
        }
        catch (Exception e)
        {
            ModLog.Info("[Bangerlord] Troop routing dismiss postfix failed: " + e);
            ResetState();
        }
    }

    private static void DismissDoneHandlerPrefix(TroopRoster leftMemberRoster)
    {
        if (!_dismissRoutingArmed)
        {
            return;
        }
        try
        {
            TroopRoster mainRoster = MobileParty.MainParty?.MemberRoster;
            if (mainRoster == null)
            {
                return;
            }
            int restored = 0;
            for (int i = 0; i < leftMemberRoster.Count; i++)
            {
                TroopRosterElement element = leftMemberRoster.GetElementCopyAtIndex(i);
                if (element.Character == null || element.Character.IsHero || element.Number <= 0)
                {
                    continue;
                }
                mainRoster.AddToCounts(element.Character, element.Number, false, element.WoundedNumber, 0, true, -1);
                restored += element.Number;
            }
            ModLog.Info("[Bangerlord] Dismiss routing: restored " + restored + " troops to your party for distribution");
        }
        catch (Exception e)
        {
            ModLog.Info("[Bangerlord] Dismiss routing restore failed: " + e);
        }
    }

    private static void OnPartyScreenClosedPostfix(PartyScreenLogic __instance, bool fromCancel)
    {
        if (!_routeOnClose)
        {
            return;
        }
        try
        {
            if (!fromCancel)
            {
                DistributeTakenTroops();
            }
        }
        catch (Exception e)
        {
            ModLog.Info("[Bangerlord] Troop routing distribution failed: " + e);
        }
        finally
        {
            ResetState();
        }
    }

    private static void DistributeTakenTroops()
    {
        MobileParty mainParty = MobileParty.MainParty;
        TroopRoster mainRoster = mainParty?.MemberRoster;
        if (mainRoster == null || TakenTroops.Count == 0)
        {
            return;
        }
        List<MobileParty> recipients = CollectEligibleRecipients(mainParty);
        if (recipients.Count == 0)
        {
            ModLog.Info("[Bangerlord] Troop routing: no eligible clan party found, troops stay with the player");
            MBInformationManager.AddQuickInformation(new TextObject("No eligible clan party could receive the troops; they stayed in your party."));
            return;
        }
        List<(MobileParty Party, float Distance)> byDistance = new List<(MobileParty, float)>(recipients.Count);
        foreach (MobileParty candidate in recipients)
        {
            byDistance.Add((candidate, DistanceTo(candidate, mainParty)));
        }
        byDistance.Sort((a, b) => a.Distance.CompareTo(b.Distance));
        List<MobileParty> sortedRecipients = new List<MobileParty>(byDistance.Count);
        foreach ((MobileParty party, _) in byDistance)
        {
            sortedRecipients.Add(party);
        }
        recipients = sortedRecipients;
        int movedTotal = 0;
        int leftoverTotal = 0;
        foreach (TakenTroopsRecord record in TakenTroops)
        {
            int troopIndex = mainRoster.FindIndexOfTroop(record.Character);
            int available = troopIndex >= 0 ? mainRoster.GetElementNumber(troopIndex) : 0;
            int availableWounded = troopIndex >= 0 ? mainRoster.GetElementWoundedNumber(troopIndex) : 0;
            int toMove;
            int toMoveWounded;
            if (_dismissRoutingArmed)
            {
                toMove = Math.Min(record.Number, Math.Max(0, available));
                if (toMove <= 0)
                {
                    continue;
                }
                toMoveWounded = Math.Min(record.Wounded, Math.Min(Math.Max(0, availableWounded), toMove));
            }
            else
            {
                MainRosterBaseline.TryGetValue(record.Character, out (int Number, int Wounded) baseline);
                toMove = Math.Min(record.Number, Math.Max(0, available - baseline.Number));
                if (toMove <= 0)
                {
                    continue;
                }
                toMoveWounded = Math.Min(record.Wounded, Math.Min(Math.Max(0, availableWounded - baseline.Wounded), toMove));
            }
            int remaining = toMove;
            int remainingWounded = toMoveWounded;
            foreach (MobileParty recipient in recipients)
            {
                if (remaining <= 0)
                {
                    break;
                }
                TroopRoster targetRoster = recipient.MemberRoster;
                int capacity = recipient.Party.PartySizeLimit - targetRoster.TotalManCount;
                if (capacity <= 0)
                {
                    continue;
                }
                int move = Math.Min(remaining, capacity);
                int moveWounded = Math.Min(remainingWounded, move);
                targetRoster.AddToCounts(record.Character, move, false, moveWounded, 0, true, -1);
                remaining -= move;
                remainingWounded -= moveWounded;
            }
            if (remaining == toMove)
            {
                leftoverTotal += remaining;
                continue;
            }
            mainRoster.AddToCounts(record.Character, -(toMove - remaining), false, -(toMoveWounded - remainingWounded), 0, true, -1);
            movedTotal += toMove - remaining;
            leftoverTotal += remaining;
        }
        if (movedTotal > 0)
        {
            TextObject message;
            if (leftoverTotal > 0)
            {
                message = new TextObject("Sent {MOVED} troops to your clan parties; {LEFTOVER} had no room and stayed with you.");
                message.SetTextVariable("LEFTOVER", leftoverTotal);
            }
            else
            {
                message = new TextObject("Sent {MOVED} troops to your clan parties.");
            }
            message.SetTextVariable("MOVED", movedTotal);
            MBInformationManager.AddQuickInformation(message);
            ModLog.Info("[Bangerlord] Routed " + movedTotal + " troops to clan parties (" + leftoverTotal + " stayed with the player)");
        }
        else if (leftoverTotal > 0)
        {
            TextObject message = new TextObject("Your clan parties had no room for the {LEFTOVER} taken troops; they stayed with you.");
            message.SetTextVariable("LEFTOVER", leftoverTotal);
            MBInformationManager.AddQuickInformation(message);
            ModLog.Info("[Bangerlord] Troop routing: no room in any clan party, " + leftoverTotal + " troops stayed with the player");
        }
    }

    private static PartyScreenHelper.PartyScreenMode? GetScreenMode(PartyScreenLogic logic)
    {
        try
        {
            return PartyScreenModeField?.GetValue(logic) is PartyScreenHelper.PartyScreenMode mode ? mode : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool TryArm(PartyScreenLogic logic, bool clanRouting, bool garrisonRouting, out string context)
    {
        bool isPlayerGarrison = IsPlayerGarrisonScreen(logic, out string garrisonName, out string garrisonDebug);
        if (isPlayerGarrison)
        {
            if (garrisonRouting)
            {
                context = "the garrison screen of " + garrisonName;
                return true;
            }
            context = "the garrison screen of " + garrisonName + " but the garrison routing option is off";
            return false;
        }
        if (clanRouting)
        {
            if (IsAftermathContext(logic, out context))
            {
                return true;
            }
            if (Settings.McmBridge.TryGetVerboseDiagnostics())
            {
                context += "; garrison check: " + garrisonDebug;
            }
            return false;
        }
        context = "mode " + GetScreenMode(logic)
            + (Settings.McmBridge.TryGetVerboseDiagnostics() ? ", garrison check: " + garrisonDebug : "")
            + "; the aftermath routing option is off";
        return false;
    }

    private static Settlement ResolveGarrisonSettlement(MobileParty garrisonParty)
    {
        Settlement fromComponent = (garrisonParty?.PartyComponent as GarrisonPartyComponent)?.Settlement;
        if (fromComponent != null)
        {
            return fromComponent;
        }
        Settlement fromCurrent = garrisonParty?.CurrentSettlement;
        if (fromCurrent != null)
        {
            return fromCurrent;
        }
        return garrisonParty?.HomeSettlement;
    }

    private static bool IsPlayerGarrisonScreen(PartyScreenLogic logic, out string garrisonName, out string debugInfo)
    {
        garrisonName = null;
        PartyBase garrison = logic.LeftOwnerParty;
        MobileParty garrisonParty = garrison?.MobileParty;
        Settlement settlement = ResolveGarrisonSettlement(garrisonParty);
        Settlement currentSettlement = Hero.MainHero?.CurrentSettlement;
        PartyScreenHelper.PartyScreenMode? mode = GetScreenMode(logic);
        if (garrison != null)
        {
            bool ownerIsPlayer = settlement != null && settlement.OwnerClan == Clan.PlayerClan;
            debugInfo = "left owner=" + (garrison.Name?.ToString() ?? "non-null")
                + ", settlement=" + (settlement != null ? settlement.Name?.ToString() ?? "non-null" : "null")
                + ", ownerClanIsPlayer=" + ownerIsPlayer
                + ", garrisonComponent=" + (garrisonParty != null && garrisonParty.GarrisonPartyComponent != null)
                + ", isGarrison=" + (garrisonParty != null && garrisonParty.IsGarrison)
                + ", mode=" + mode;
            if (garrisonParty != null && settlement != null && ownerIsPlayer
                && (garrisonParty.GarrisonPartyComponent != null || garrisonParty.IsGarrison))
            {
                garrisonName = settlement.Name?.ToString() ?? "unknown";
                return true;
            }
            return false;
        }
        debugInfo = "left owner=null, currentSettlement=" + (currentSettlement != null ? currentSettlement.Name?.ToString() ?? "non-null" : "null")
            + ", currentSettlementOwnerIsPlayer=" + (currentSettlement != null && currentSettlement.OwnerClan == Clan.PlayerClan)
            + ", currentSettlementHasTown=" + (currentSettlement != null && currentSettlement.Town != null)
            + ", mode=" + mode;
        if (currentSettlement != null && currentSettlement.Town != null
            && currentSettlement.OwnerClan == Clan.PlayerClan
            && (mode == PartyScreenHelper.PartyScreenMode.TroopsManage
                || mode == PartyScreenHelper.PartyScreenMode.Normal
                || mode == null))
        {
            garrisonName = currentSettlement.Name?.ToString() ?? "unknown";
            debugInfo = "left owner=null; armed via current settlement " + garrisonName + " (mode " + mode + ")";
            return true;
        }
        return false;
    }

    private static bool IsAftermathContext(PartyScreenLogic logic, out string context)
    {
        PartyScreenHelper.PartyScreenMode? mode = GetScreenMode(logic);
        if (mode == PartyScreenHelper.PartyScreenMode.Loot)
        {
            context = "the post-battle loot screen (mode Loot)";
            return true;
        }
        PartyBase leftParty = logic.LeftOwnerParty;
        if (leftParty == null)
        {
            context = "mode " + mode + " with no left owner (aftermath-style screen)";
            return true;
        }
        IFaction playerFaction = MobileParty.MainParty?.MapFaction;
        IFaction leftFaction = leftParty.MapFaction;
        if (playerFaction != null && leftFaction != null && playerFaction.IsAtWarWith(leftFaction))
        {
            context = "mode " + mode + " with hostile left owner " + (leftParty.Name?.ToString() ?? "unknown");
            return true;
        }
        context = "mode " + mode + ", left owner " + (leftParty.Name?.ToString() ?? "unknown") + " is not hostile";
        return false;
    }

    private static List<MobileParty> CollectEligibleRecipients(MobileParty mainParty)
    {
        List<MobileParty> recipients = new List<MobileParty>();
        IDisbandPartyCampaignBehavior disbandBehavior = Campaign.Current?.GetCampaignBehavior<IDisbandPartyCampaignBehavior>();
        foreach (WarPartyComponent component in Clan.PlayerClan.WarPartyComponents)
        {
            MobileParty candidate = component?.MobileParty;
            if (candidate == null
                || candidate == mainParty
                || candidate.LeaderHero == null
                || candidate.MapEvent != null
                || candidate.BesiegedSettlement != null
                || candidate.CurrentSettlement?.SiegeEvent != null
                || candidate.DefaultBehavior == AiBehavior.RaidSettlement
                || candidate.IsDisbanding
                || (disbandBehavior != null && disbandBehavior.IsPartyWaitingForDisband(candidate)))
            {
                continue;
            }
            recipients.Add(candidate);
        }
        return recipients;
    }

    private static float DistanceTo(MobileParty party, MobileParty mainParty)
    {
        return DistanceHelper.GetDistanceBetweenMobilePartyToMobileParty(party, mainParty, party.NavigationCapability, out _);
    }

    private static void ResetState()
    {
        MainRosterBaseline.Clear();
        TakenTroops.Clear();
        _routeOnClose = false;
        _dismissRoutingArmed = false;
    }
}
