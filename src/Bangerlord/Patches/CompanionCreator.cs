using System;
using System.Collections.Generic;
using System.Linq;
using Bangerlord.Diagnostics;
using Bangerlord.Settings;
using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Bangerlord.Patches;

/// <summary>
/// Creates a companion from a vanilla wanderer template and hires them into
/// the player clan in one step (mirrors the vanilla tavern hire sequence:
/// spawn in a settlement, pay the vanilla hiring price, join the clan,
/// join the main party). Configured from the MCM "Companion Creator" group.
/// </summary>
internal static class CompanionCreator
{
    private static readonly Color MessageColor = Color.ConvertStringToColor("#7DF9FFFF");

    private static readonly string[] CultureIds = { "battania", "sturgia", "nord", "khuzait", "empire", "vlandia", "aserai" };

    public static void CreateFromSettings()
    {
        try
        {
            BangerlordSettings settings = BangerlordSettings.Instance;
            if (settings == null || Campaign.Current == null || Hero.MainHero == null)
            {
                return;
            }

            if (!settings.CompanionCreatorEnabled)
            {
                Notify("Companion creator is off in the mod options (Companion Creator group).");
                return;
            }

            Clan clan = Clan.PlayerClan;
            if (clan == null || MobileParty.MainParty == null)
            {
                Notify("Companion creation failed: no active clan or party (not in a campaign?).");
                return;
            }
            if (clan.Companions.Count >= clan.CompanionLimit)
            {
                Notify("No free companion slots: freeing a companion first is required before creating another (" + clan.Companions.Count + "/" + clan.CompanionLimit + ").");
                return;
            }

            bool female = settings.CompanionGender.SelectedIndex <= 0;
            CultureObject culture = ResolveCulture(settings);
            int roleIndex = settings.CompanionRole.SelectedIndex;
            int age = settings.CompanionAge;

            CharacterObject template = PickTemplate(culture, female, roleIndex);
            if (template == null)
            {
                Notify("Companion creation failed: no suitable wanderer template found.");
                ModLog.Info("[Bangerlord] Companion creator: no template found (culture=" + culture?.StringId + ", female=" + female + ", role=" + roleIndex + ").");
                return;
            }

            Settlement settlement = Hero.MainHero.CurrentSettlement
                ?? MobileParty.MainParty?.CurrentSettlement
                ?? PickTown(culture)
                ?? PickTown(null);
            if (settlement == null)
            {
                Notify("Companion creation failed: no settlement available to spawn in.");
                return;
            }

            // Funds pre-check: the vanilla hiring price depends only on the
            // template's equipment/level and the spawn town's prices, so it can
            // be computed exactly before creating anything. The post-creation
            // check below remains as a safety net if inputs drift.
            int estimatedPrice = EstimateHiringPrice(template, settlement);
            if (estimatedPrice > 0 && Hero.MainHero.Gold < estimatedPrice)
            {
                Notify("Companion creation cancelled: hiring price " + estimatedPrice + " denars exceeds your gold (" + Hero.MainHero.Gold + "). No companion was created.");
                ModLog.Info("[Bangerlord] Companion creator: pre-check failed, hiring price " + estimatedPrice + " unaffordable (gold " + Hero.MainHero.Gold + ").");
                return;
            }

            Hero hero = HeroCreator.CreateSpecialHero(template, settlement, null, null, age);
            if (hero == null)
            {
                Notify("Companion creation failed.");
                return;
            }

            // CreateSpecialHero discards the requested age for Wanderer
            // templates (vanilla replaces it with template.Age + Random(5)).
            // Age derives solely from BirthDay, so set it directly to honor
            // the slider. (Ignored when life/death cycle is disabled in
            // campaign options, where Age returns the template's default age.)
            try
            {
                AccessTools.Field(typeof(Hero), "_birthDay")?.SetValue(hero, HeroHelper.GetRandomBirthDayForAge(age));
            }
            catch (Exception)
            {
            }

            ApplyRoleProfile(hero, roleIndex, age);

            hero.ChangeState(Hero.CharacterStates.Active);
            AdjustEquipments(hero);
            EnterSettlementAction.ApplyForCharacterOnly(hero, settlement);

            int price = Campaign.Current.Models.CompanionHiringPriceCalculationModel.GetCompanionHiringPrice(hero);
            if (price > 0 && Hero.MainHero.Gold < price)
            {
                // Not hired, not created: remove the just-spawned hero again so
                // a failed creation leaves nothing behind.
                DisableHeroAction.Apply(hero);
                Notify("Companion creation cancelled: hiring price " + price + " denars exceeds your gold (" + Hero.MainHero.Gold + "). No companion was created.");
                ModLog.Info("[Bangerlord] Companion creator: creation cancelled, hiring price " + price + " unaffordable (gold " + Hero.MainHero.Gold + ").");
                return;
            }

            if (price > 0)
            {
                GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, hero, price);
            }

            AddCompanionAction.Apply(clan, hero);
            AddHeroToPartyAction.Apply(hero, MobileParty.MainParty, true);

            string roleName = RoleName(roleIndex);
            string line = "Created companion " + hero.Name + " (" + (hero.IsFemale ? "Female" : "Male") + ", " + hero.Culture?.Name + ", " + roleName + ", age " + Math.Round(hero.Age) + ")"
                + (price > 0 ? " - hiring price " + price + " denars paid." : " - joined your clan.");
            Notify(line);
            ModLog.Info("[Bangerlord] Companion creator: " + line);
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Companion creation error: " + e);
            ModLog.Info("[Bangerlord] Companion creation error: " + e);
            try { Notify("Companion creation failed (see Bangerlord.log)."); }
            catch (Exception) { }
        }
    }

    /// <summary>
    /// Focused skill floors for the non-combat roles, whose vanilla wanderer
    /// templates are weak or absent per culture (e.g. Battania female
    /// Leadership/Steward are 0 in the template data). Primary skill scales
    /// with requested age (130 at 18, +4/year, cap 210); secondaries are
    /// fractions of it. Floors only: a template value above the floor is kept.
    /// Captains (roles 3-5) keep pure vanilla template skills, which are
    /// already strong for combat skills.
    /// </summary>
    private static void ApplyRoleProfile(Hero hero, int roleIndex, int age)
    {
        int primary = Math.Min(210, 130 + Math.Max(0, age - 18) * 4);
        try
        {
            switch (roleIndex)
            {
                case 0: // Party leader
                    RaiseSkill(hero, DefaultSkills.Leadership, primary);
                    RaiseSkill(hero, DefaultSkills.Tactics, primary * 3 / 4);
                    RaiseSkill(hero, DefaultSkills.Steward, primary * 3 / 5);
                    // No surgeon assigned -> leader is the effective surgeon
                    // (MobileParty.EffectiveSurgeon), so Medicine drives his
                    // party's surgery chance and survival bonuses.
                    RaiseSkill(hero, DefaultSkills.Medicine, primary * 3 / 5);
                    break;
                case 1: // Trader
                    RaiseSkill(hero, DefaultSkills.Trade, primary);
                    RaiseSkill(hero, DefaultSkills.Roguery, primary * 3 / 5);
                    RaiseSkill(hero, DefaultSkills.Charm, primary / 2);
                    break;
                case 2: // Governor
                    RaiseSkill(hero, DefaultSkills.Steward, primary);
                    RaiseSkill(hero, DefaultSkills.Leadership, primary * 3 / 5);
                    RaiseSkill(hero, DefaultSkills.Trade, primary / 2);
                    RaiseSkill(hero, DefaultSkills.Charm, primary / 2);
                    break;
            }
        }
        catch (Exception e)
        {
            Debug.Print("[Bangerlord] Companion role profile failed: " + e);
        }
    }

    private static void RaiseSkill(Hero hero, SkillObject skill, int floor)
    {
        if (hero.GetSkillValue(skill) < floor)
        {
            hero.SetSkillValue(skill, floor);
        }
    }

    private static void AdjustEquipments(Hero hero)
    {
        // Vanilla spawns run the companion behavior's private equipment
        // adjustment (random modifiers on battle + civilian gear) after
        // creation; mirror it via reflection so gear matches vanilla.
        try
        {
            CompanionsCampaignBehavior behavior = Campaign.Current?.GetCampaignBehavior<CompanionsCampaignBehavior>();
            var method = HarmonyLib.AccessTools.Method(typeof(CompanionsCampaignBehavior), "AdjustEquipments");
            method?.Invoke(behavior, new object[] { hero });
        }
        catch (Exception)
        {
        }
    }

    /// <summary>
    /// Replicates DefaultCompanionHiringPriceCalculationModel.GetCompanionHiringPrice
    /// from the template + spawn settlement, so affordability can be checked
    /// before any hero is created: half the town price of the template's battle
    /// and civilian equipment, plus level*10, with the same two perk factors
    /// vanilla applies (Paid in Promise, Great Investor).
    /// </summary>
    private static int EstimateHiringPrice(CharacterObject template, Settlement settlement)
    {
        Town town = settlement?.Town;
        if (town == null)
        {
            town = SettlementHelper.FindNearestTownToMobileParty(MobileParty.MainParty, MobileParty.NavigationType.All, null);
        }
        if (town == null)
        {
            return 0;
        }

        float itemPriceSum = 0f;
        for (int i = 0; i < 12; i++)
        {
            EquipmentElement element = template.Equipment[i];
            if (element.Item != null)
            {
                itemPriceSum += town.GetItemPrice(element, null, false);
            }
        }
        for (int i = 0; i < 12; i++)
        {
            EquipmentElement element = template.FirstCivilianEquipment[i];
            if (element.Item != null)
            {
                itemPriceSum += town.GetItemPrice(element, null, false);
            }
        }

        ExplainedNumber price = new ExplainedNumber(itemPriceSum / 2f, false, null);
        price.Add(template.Level * 10f, null);
        if (Hero.MainHero.IsPartyLeader && Hero.MainHero.GetPerkValue(DefaultPerks.Steward.PaidInPromise))
        {
            price.AddFactor(DefaultPerks.Steward.PaidInPromise.PrimaryBonus, DefaultPerks.Steward.PaidInPromise.Name);
        }
        if (Hero.MainHero.PartyBelongedTo != null)
        {
            // BattleEnvironment value 2 is vanilla's "use party's current
            // environment" sentinel in PerkHelper (see price model IL).
            PerkHelper.AddPerkBonusForParty(DefaultPerks.Trade.GreatInvestor, MobileParty.MainParty, false, ref price, (BattleEnvironment)2);
        }
        return (int)price.ResultNumber;
    }

    private static CultureObject ResolveCulture(BangerlordSettings settings)
    {
        int idx = settings.CompanionCulture.SelectedIndex;
        if (idx <= 0)
        {
            return Hero.MainHero.Culture;
        }
        string id = CultureIds[Math.Min(idx - 1, CultureIds.Length - 1)];
        return MBObjectManager.Instance.GetObjectTypeList<CultureObject>().FirstOrDefault(c => c.StringId == id)
            ?? Hero.MainHero.Culture;
    }

    private static CharacterObject PickTemplate(CultureObject culture, bool female, int roleIndex)
    {
        List<CharacterObject> pool = MBObjectManager.Instance.GetObjectTypeList<CharacterObject>()
            .Where(t => t.IsTemplate && t.Occupation == Occupation.Wanderer)
            .ToList();
        if (pool.Count == 0)
        {
            return null;
        }

        List<CharacterObject> candidates = pool.Where(t => t.Culture == culture && t.IsFemale == female).ToList();
        if (candidates.Count == 0)
        {
            candidates = pool.Where(t => t.Culture == culture).ToList();
        }
        if (candidates.Count == 0)
        {
            candidates = pool.Where(t => t.IsFemale == female).ToList();
        }
        if (candidates.Count == 0)
        {
            candidates = pool;
        }

        int best = candidates.Max(t => RoleScore(t, roleIndex));
        List<CharacterObject> top = candidates.Where(t => RoleScore(t, roleIndex) == best).ToList();
        return top[MBRandom.RandomInt(top.Count)];
    }

    private static int RoleScore(CharacterObject template, int roleIndex)
    {
        switch (roleIndex)
        {
            case 1: // Trader
                return template.GetSkillValue(DefaultSkills.Trade) + template.GetSkillValue(DefaultSkills.Roguery) / 2;
            case 2: // Governor
                return template.GetSkillValue(DefaultSkills.Steward) + template.GetSkillValue(DefaultSkills.Leadership) / 2 + template.GetSkillValue(DefaultSkills.Trade) / 2;
            case 3: // Melee troop captain
                return Math.Max(template.GetSkillValue(DefaultSkills.OneHanded),
                    Math.Max(template.GetSkillValue(DefaultSkills.TwoHanded), template.GetSkillValue(DefaultSkills.Polearm)))
                    + template.GetSkillValue(DefaultSkills.Athletics) / 2;
            case 4: // Ranged troop captain
                return Math.Max(template.GetSkillValue(DefaultSkills.Bow),
                    Math.Max(template.GetSkillValue(DefaultSkills.Crossbow), template.GetSkillValue(DefaultSkills.Throwing)));
            case 5: // Cavalry troop captain
                return template.GetSkillValue(DefaultSkills.Riding)
                    + Math.Max(template.GetSkillValue(DefaultSkills.OneHanded), template.GetSkillValue(DefaultSkills.Polearm)) / 2;
            default: // Party leader
                return Math.Max(template.GetSkillValue(DefaultSkills.Leadership), template.GetSkillValue(DefaultSkills.Tactics))
                    + template.GetSkillValue(DefaultSkills.Steward) / 2;
        }
    }

    private static string RoleName(int roleIndex)
    {
        switch (roleIndex)
        {
            case 1: return "Trader";
            case 2: return "Governor";
            case 3: return "Melee troop captain";
            case 4: return "Ranged troop captain";
            case 5: return "Cavalry troop captain";
            default: return "Party leader";
        }
    }

    private static Settlement PickTown(CultureObject culture)
    {
        List<Settlement> towns = TaleWorlds.CampaignSystem.Settlements.Town.AllTowns
            .Select(t => t.Settlement)
            .Where(s => s != null && (culture == null || s.Culture == culture))
            .ToList();
        if (towns.Count == 0)
        {
            return null;
        }
        return towns[MBRandom.RandomInt(towns.Count)];
    }

    private static void Notify(string text)
    {
        InformationManager.DisplayMessage(new InformationMessage(text, MessageColor));
    }
}
