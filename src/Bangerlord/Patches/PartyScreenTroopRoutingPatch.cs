using System;
using System.Collections.Generic;
using System.Reflection;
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

    public static void Apply(Harmony harmony)
    {
        MethodInfo transferTarget = AccessTools.Method(typeof(PartyVM), "ExecuteTransferAllOtherTroops");
        MethodInfo transferPrefix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(ExecuteTransferAllOtherTroopsPrefix));
        MethodInfo transferPostfix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(ExecuteTransferAllOtherTroopsPostfix));
        harmony.Patch(transferTarget, new HarmonyMethod(transferPrefix), new HarmonyMethod(transferPostfix));

        MethodInfo closeTarget = AccessTools.Method(typeof(PartyScreenLogic), "OnPartyScreenClosed");
        MethodInfo closePostfix = AccessTools.Method(typeof(PartyScreenTroopRoutingPatch), nameof(OnPartyScreenClosedPostfix));
        harmony.Patch(closeTarget, postfix: new HarmonyMethod(closePostfix));

        Debug.Print("[Bangerlord] Patched PartyVM.ExecuteTransferAllOtherTroops and PartyScreenLogic.OnPartyScreenClosed");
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
                    Debug.Print("[Bangerlord] Alt + Take All Troops pressed but all troop routing options are off");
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
                    Debug.Print("[Bangerlord] Troop routing not armed: " + context);
                }
                return;
            }
            if (!leftAlt && !rightAlt)
            {
                Debug.Print("[Bangerlord] Take All Troops pressed on " + context + " without Alt (leftAlt=" + leftAlt + ", rightAlt=" + rightAlt + "); hold Alt to route troops to clan parties");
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
            Debug.Print("[Bangerlord] Alt + Take All Troops on " + context + ": troops will be routed to clan parties on Done");
            MBInformationManager.AddQuickInformation(new TextObject("Clan troop routing armed: taken troops go to your clan parties on Done."));
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Troop routing prefix failed: " + e);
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
            Debug.Print("[Bangerlord] Recorded " + total + " troops for clan-party routing on Done");
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Troop routing postfix failed: " + e);
            ResetState();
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
            Debug.Print("[Bangerlord] Troop routing distribution failed: " + e);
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
            Debug.Print("[Bangerlord] Troop routing: no eligible clan party found, troops stay with the player");
            MBInformationManager.AddQuickInformation(new TextObject("No eligible clan party could receive the troops; they stayed in your party."));
            return;
        }
        recipients.Sort((a, b) => DistanceTo(a, mainParty).CompareTo(DistanceTo(b, mainParty)));
        int movedTotal = 0;
        int leftoverTotal = 0;
        foreach (TakenTroopsRecord record in TakenTroops)
        {
            int troopIndex = mainRoster.FindIndexOfTroop(record.Character);
            int available = troopIndex >= 0 ? mainRoster.GetElementNumber(troopIndex) : 0;
            int availableWounded = troopIndex >= 0 ? mainRoster.GetElementWoundedNumber(troopIndex) : 0;
            MainRosterBaseline.TryGetValue(record.Character, out (int Number, int Wounded) baseline);
            int toMove = Math.Min(record.Number, Math.Max(0, available - baseline.Number));
            if (toMove <= 0)
            {
                continue;
            }
            int toMoveWounded = Math.Min(record.Wounded, Math.Min(Math.Max(0, availableWounded - baseline.Wounded), toMove));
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
            Debug.Print("[Bangerlord] Routed " + movedTotal + " troops to clan parties (" + leftoverTotal + " stayed with the player)");
        }
        else if (leftoverTotal > 0)
        {
            TextObject message = new TextObject("Your clan parties had no room for the {LEFTOVER} taken troops; they stayed with you.");
            message.SetTextVariable("LEFTOVER", leftoverTotal);
            MBInformationManager.AddQuickInformation(message);
            Debug.Print("[Bangerlord] Troop routing: no room in any clan party, " + leftoverTotal + " troops stayed with the player");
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
        if (IsPlayerGarrisonScreen(logic, out string garrisonName))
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
            return IsAftermathContext(logic, out context);
        }
        context = "mode " + GetScreenMode(logic) + ", left owner is not one of your garrisons and the aftermath routing option is off";
        return false;
    }

    private static bool IsPlayerGarrisonScreen(PartyScreenLogic logic, out string garrisonName)
    {
        garrisonName = null;
        if (GetScreenMode(logic) != PartyScreenHelper.PartyScreenMode.TroopsManage)
        {
            return false;
        }
        PartyBase garrison = logic.LeftOwnerParty;
        Settlement settlement = garrison?.Settlement;
        MobileParty garrisonParty = garrison?.MobileParty;
        if (settlement == null || garrisonParty == null || !garrisonParty.IsGarrison || settlement.OwnerClan != Clan.PlayerClan)
        {
            return false;
        }
        garrisonName = settlement.Name?.ToString() ?? "unknown";
        return true;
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
    }
}
