using System;
using System.Collections.Generic;
using Bangerlord.Diagnostics;
using Bangerlord.Settings;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.BarterSystem;
using TaleWorlds.CampaignSystem.BarterSystem.Barterables;
using TaleWorlds.Library;

namespace Bangerlord.Patches;

/// <summary>
/// Once per in-game year (first daily clan tick of a new year) every unmarried
/// male NPC of the player clan looks for a bride: candidates pass vanilla
/// marriage suitability plus the active MCM bride rules (player culture,
/// childbearing age limit), are tried youngest first, and receive a vanilla
/// AI-style barter proposal. The proposal is a real vanilla barter deal: the
/// bride's side gets a gold dowry to cover their asking price, and the deal
/// only goes through if BOTH sides come out even - otherwise the proposal is
/// "rejected" (nothing happens) and the next-youngest candidate is tried.
/// </summary>
internal static class AutoBrideSearchPatch
{
    private const float MinChildbearingAge = 18f;

    private static readonly Color MessageColor = Color.ConvertStringToColor("#FF69B4FF");

    private static int _lastRunYear;
    private static bool _yearInitialized;

    public static void Apply(Harmony harmony)
    {
        CampaignEvents.DailyTickClanEvent.AddNonSerializedListener(typeof(AutoBrideSearchPatch), OnDailyTickClan);
        Debug.Print("[Bangerlord] AutoBrideSearchPatch applied");
    }

    private static void OnDailyTickClan(Clan consideringClan)
    {
        try
        {
            if (consideringClan != Clan.PlayerClan)
            {
                return;
            }

            int year = CampaignTime.Now.GetYear;
            if (!_yearInitialized)
            {
                // First tick after load: only record the current year so a
                // mid-year load does not trigger a search; the search runs on
                // the first daily tick of every NEW in-game year.
                _yearInitialized = true;
                _lastRunYear = year;
                return;
            }

            if (year == _lastRunYear)
            {
                return;
            }

            _lastRunYear = year;
            if (!McmBridge.TryGetAutoBrideSearch())
            {
                return;
            }

            RunBrideSearch();
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Auto bride search error: " + e);
        }
    }

    private static void RunBrideSearch()
    {
        Clan playerClan = Clan.PlayerClan;
        Hero payer = playerClan?.Leader;
        if (payer == null)
        {
            return;
        }

        List<Hero> grooms = new List<Hero>();
        foreach (Hero hero in playerClan.Heroes)
        {
            if (hero != null && !hero.IsFemale && hero != Hero.MainHero && hero.CanMarry())
            {
                grooms.Add(hero);
            }
        }

        if (grooms.Count == 0)
        {
            return;
        }

        // One shared pool, sorted youngest first; per-groom filters are applied later.
        List<Hero> brides = new List<Hero>();
        foreach (Hero hero in Hero.AllAliveHeroes)
        {
            if (hero != null && hero.IsFemale && hero.CanMarry() && hero.Clan != null && hero.Clan != playerClan)
            {
                brides.Add(hero);
            }
        }

        brides.Sort((a, b) => a.Age.CompareTo(b.Age));

        int married = 0;
        foreach (Hero groom in grooms)
        {
            foreach (Hero bride in brides)
            {
                // A proposal can marry the groom and then throw afterwards;
                // never keep proposing for a groom who is no longer unmarried.
                if (groom.Spouse != null || !groom.CanMarry())
                {
                    break;
                }

                if (!IsBrideAllowed(groom, bride))
                {
                    continue;
                }

                if (ProposeMarriage(groom, bride, payer, out int dowry))
                {
                    married++;
                    string line = "Auto bride search: " + groom.Name + " of your clan married "
                        + bride.Name + " of clan " + bride.Clan.Name
                        + " (youngest suitable bride; dowry paid: " + dowry + " denars).";
                    InformationManager.DisplayMessage(new InformationMessage(line, MessageColor));
                    ModLog.Info("[Bangerlord] " + line);
                    break;
                }
            }
        }

        string summary = "Auto bride search (year " + CampaignTime.Now.GetYear + "): "
            + married + " of " + grooms.Count + " unmarried male clan member(s) got married.";
        InformationManager.DisplayMessage(new InformationMessage(summary, MessageColor));
        ModLog.Info("[Bangerlord] " + summary);
    }

    private static bool IsBrideAllowed(Hero groom, Hero bride)
    {
        if (bride == groom || bride.Clan == groom.Clan)
        {
            return false;
        }

        if (groom.Clan != null && bride.Clan != null && groom.Clan.IsAtWarWith(bride.Clan))
        {
            return false;
        }

        if (!Campaign.Current.Models.MarriageModel.IsCoupleSuitableForMarriage(groom, bride))
        {
            return false;
        }

        if (McmBridge.TryGetBrideSameCulture() && bride.Culture != Hero.MainHero.Culture)
        {
            return false;
        }

        if (McmBridge.TryGetBrideAgeLimit()
            && (bride.Age < MinChildbearingAge || bride.Age > McmBridge.TryGetBrideMaxAge()))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Sends a vanilla-style AI barter proposal for this couple: the marriage
    /// itself plus a gold dowry pool from the player clan's leader. Vanilla's
    /// AI barter logic balances the deal (adds dowry to cover the bride's
    /// side's asking price) and applies it only when both sides value it at
    /// zero or more; otherwise nothing happens and we report "rejected".
    /// </summary>
    private static bool ProposeMarriage(Hero groom, Hero bride, Hero payer, out int dowry)
    {
        dowry = 0;
        try
        {
            Clan brideClan = bride.Clan;
            Hero brideLeader = brideClan?.Leader;
            if (brideLeader == null || payer == null || payer.Gold <= 0)
            {
                return false;
            }

            MarriageBarterable marriage = new MarriageBarterable(brideLeader, null, bride, groom);
            GoldBarterable gold = new GoldBarterable(payer, brideLeader, null, null, payer.Gold);

            BarterData data = new BarterData(payer, brideLeader, null, null, null, 0, isAiBarter: true);
            data.AddBarterGroup(new DefaultsBarterGroup());
            marriage.SetIsOffered(true);
            data.AddBarterable<DefaultsBarterGroup>(marriage, isContextDependent: true);
            data.AddBarterable<DefaultsBarterGroup>(gold, isContextDependent: true);

            Campaign.Current.BarterManager.ExecuteAIBarter(data, groom.Clan, brideClan, payer, brideLeader);

            if (groom.Spouse == bride && bride.Spouse == groom)
            {
                dowry = gold.CurrentAmount;
                return true;
            }

            if (McmBridge.TryGetVerboseDiagnostics())
            {
                ModLog.Info("[Bangerlord] Auto bride search: proposal for " + groom.Name + " to "
                    + bride.Name + " (clan " + brideClan.Name + ") was rejected.");
            }

            return false;
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Auto bride proposal error: " + e);
            ModLog.Info("[Bangerlord] Auto bride proposal error: " + e);
            return false;
        }
    }
}
