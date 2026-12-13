using System;
using HarmonyLib;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Bangerlord;

public class SubModule : MBSubModuleBase
{
    public const string HarmonyId = "com.bangerlord.core";

    protected override void OnSubModuleLoad()
    {
        base.OnSubModuleLoad();
        try
        {
            Harmony harmony = new Harmony(HarmonyId);
            Patches.NavalPartyNavigationModelPatch.Apply(harmony);
            Patches.CheckTransitionParallelPatch.Apply(harmony);
            Patches.PerkHelperPatch.Apply(harmony);
            Patches.ArmyCreationPatch.Apply(harmony);
            Patches.PartyScreenTroopRoutingPatch.Apply(harmony);
            Patches.PregnancyPatch.Apply(harmony);
            Patches.MarriageOfferRestrictionPatch.Apply(harmony);
            Patches.AutoBrideSearchPatch.Apply(harmony);
            Patches.IncidentAutoAnswerPatch.Apply(harmony);
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Failed to apply patches: " + e);
        }
    }
}
