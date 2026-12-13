using System;
using Bangerlord.Diagnostics;
using Bangerlord.Settings;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace Bangerlord.Patches;

/// <summary>
/// Filters AI-initiated marriage offers for the player clan's men: when enabled,
/// an offer is only let through if the offered bride is of the same culture as
/// the clan member and of childbearing age (18-45, vanilla's pregnancy window).
/// Offers for the player clan's women and the player's own marriage are
/// unaffected.
/// </summary>
internal static class MarriageOfferRestrictionPatch
{
    private const float MinChildbearingAge = 18f;
    private const float MaxChildbearingAge = 45f;

    public static void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(MarriageOfferCampaignBehavior), "CreateMarriageOffer"),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(MarriageOfferRestrictionPatch), nameof(CreateMarriageOfferPrefix))));
        Debug.Print("[Bangerlord] MarriageOfferRestrictionPatch applied");
    }

    private static bool CreateMarriageOfferPrefix(Hero currentOfferedPlayerClanHero, Hero currentOfferedOtherClanHero)
    {
        try
        {
            if (!McmBridge.TryGetSameCultureBrides())
            {
                return true; // option off -> vanilla offers
            }
            if (currentOfferedPlayerClanHero == null || currentOfferedOtherClanHero == null)
            {
                return true;
            }
            // Only offers for male members of the player clan are restricted.
            if (currentOfferedPlayerClanHero == Hero.MainHero
                || currentOfferedPlayerClanHero.IsFemale
                || currentOfferedPlayerClanHero.Clan != Clan.PlayerClan)
            {
                return true;
            }
            Hero bride = currentOfferedOtherClanHero;
            if (bride.Culture != currentOfferedPlayerClanHero.Culture)
            {
                Debug.Print("[Bangerlord] Marriage offer for " + currentOfferedPlayerClanHero.Name
                            + " blocked: bride is of a different culture");
                ModLog.Info("[Bangerlord] Marriage offer for " + currentOfferedPlayerClanHero.Name
                            + " blocked: bride is of a different culture");
                return false;
            }
            if (bride.Age < MinChildbearingAge || bride.Age > MaxChildbearingAge)
            {
                Debug.Print("[Bangerlord] Marriage offer for " + currentOfferedPlayerClanHero.Name
                            + " blocked: bride is not of childbearing age");
                ModLog.Info("[Bangerlord] Marriage offer for " + currentOfferedPlayerClanHero.Name
                            + " blocked: bride is not of childbearing age");
                return false;
            }
            return true; // suitable bride -> vanilla offer
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Marriage offer filter error: " + e);
            return true; // fail safe: vanilla offers
        }
    }
}
