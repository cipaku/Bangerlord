using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace Bangerlord.Settings;

public sealed class BangerlordSettings : AttributeGlobalSettings<BangerlordSettings>
{
    public override string Id => "Bangerlord_v1";
    public override string DisplayName => "Bangerlord";
    public override string FolderName => "Bangerlord";
    public override string FormatType => "json";

    private bool _perksPlayerOnly = false;
    private bool _clanPartiesFormArmies = false;
    private bool _clanTroopRouting = false;
    private bool _garrisonTroopRouting = false;
    private bool _dismissTroopRouting = false;
    private bool _verboseDiagnostics = false;
    private bool _clanPregnancyApart = false;
    private bool _mainHeroPregnancyApart = false;
    private bool _coastalEmbark = true;
    private bool _perksWorkAtSea = true;

    [SettingPropertyBool("Apply prisoner perks to the player party only",
        Order = 0,
        RequireRestart = false,
        HintText = "When enabled, the prisoner perks at sea (Mounted Patrols, Keen Sight, Ransom Broker) only take effect for the player's own party; AI parties keep vanilla behavior at sea. When disabled, every party benefits equally. Disabled by default.")]
    [SettingPropertyGroup("Perks", GroupOrder = 1)]
    public bool PerksPlayerOnly
    {
        get => _perksPlayerOnly;
        set
        {
            if (_perksPlayerOnly != value)
            {
                _perksPlayerOnly = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Coastal embark (player fleet)",
        Order = 0,
        RequireRestart = false,
        HintText = "When enabled, the player can embark a fleet exactly like NPC parties: own at least one ship, go to any coast and click on the water. With no ships owned, the vanilla cannot-travel cursor is shown. Enabled by default.")]
    [SettingPropertyGroup("Sea travel", GroupOrder = 0)]
    public bool CoastalEmbark
    {
        get => _coastalEmbark;
        set
        {
            if (_coastalEmbark != value)
            {
                _coastalEmbark = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Prisoner-escape perks work at sea",
        Order = 1,
        RequireRestart = false,
        HintText = "When enabled, Mounted Patrols, Keen Sight and Ransom Broker reduce prisoner escape chance at full strength while the party is at sea, instead of being disabled or halved. Enabled by default.")]
    [SettingPropertyGroup("Perks", GroupOrder = 1)]
    public bool PerksWorkAtSea
    {
        get => _perksWorkAtSea;
        set
        {
            if (_perksWorkAtSea != value)
            {
                _perksWorkAtSea = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Player clan parties can form armies",
        Order = 0,
        RequireRestart = false,
        HintText = "When enabled, parties of your clan led by relatives or companions form and lead armies exactly like lords of AI clans do, spending your clan's influence to raise and maintain them. Your own party is never drafted into their armies. Requires your clan to be in a kingdom. Disabled by default.")]
    [SettingPropertyGroup("Clan", GroupOrder = 2)]
    public bool ClanPartiesFormArmies
    {
        get => _clanPartiesFormArmies;
        set
        {
            if (_clanPartiesFormArmies != value)
            {
                _clanPartiesFormArmies = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Alt + Take All Troops sends troops to clan parties",
        Order = 0,
        RequireRestart = false,
        HintText = "When enabled, holding Alt while pressing the Transfer All Troops button (or the Take All Troops hotkey, whatever key it is bound to) in the post-battle Aftermath screen sends the taken troops to your clan's NPC parties instead of to you. Parties that are in a fight, in a siege or plundering a village are skipped, the nearest eligible party is filled first, and troops that do not fit anywhere stay in your party. Disabled by default.")]
    [SettingPropertyGroup("Troops", GroupOrder = 3)]
    public bool ClanTroopRouting
    {
        get => _clanTroopRouting;
        set
        {
            if (_clanTroopRouting != value)
            {
                _clanTroopRouting = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Alt + Take All Troops sends garrison troops to clan parties",
        Order = 1,
        RequireRestart = false,
        HintText = "When enabled, holding Alt while pressing the Transfer All Troops button (or the Take All Troops hotkey) on the Manage Troops screen of a garrison you own sends all garrison troops to your clan's NPC parties instead of to you, letting you evacuate a fief you cannot defend. Militia are not part of the garrison roster and always stay behind; garrison prisoners are not moved. Disabled by default.")]
    [SettingPropertyGroup("Troops", GroupOrder = 3)]
    public bool GarrisonTroopRouting
    {
        get => _garrisonTroopRouting;
        set
        {
            if (_garrisonTroopRouting != value)
            {
                _garrisonTroopRouting = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Alt + Dismiss All Troops sends troops to clan parties",
        Order = 2,
        RequireRestart = false,
        HintText = "When enabled, holding Alt while pressing the Dismiss All Troops button (the button that normally discards your unlocked troops, whatever key it is bound to) on your party screen sends those troops to your clan's NPC parties instead of removing them from the game. Locked troops and heroes are never touched; the nearest eligible party is filled first and troops that do not fit stay with you. Without Alt the button keeps dismissing as in vanilla. Disabled by default.")]
    [SettingPropertyGroup("Troops", GroupOrder = 3)]
    public bool DismissTroopRouting
    {
        get => _dismissTroopRouting;
        set
        {
            if (_dismissTroopRouting != value)
            {
                _dismissTroopRouting = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Verbose diagnostics",
        Order = 0,
        RequireRestart = false,
        HintText = "When enabled, writes detailed party-screen diagnostics to Documents\\Mount and Blade II Bannerlord\\Bangerlord.log. Leave off unless troubleshooting.")]
    [SettingPropertyGroup("Diagnostics", GroupOrder = 4)]
    public bool VerboseDiagnostics
    {
        get => _verboseDiagnostics;
        set
        {
            if (_verboseDiagnostics != value)
            {
                _verboseDiagnostics = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Player clan couples conceive while apart",
        Order = 1,
        RequireRestart = false,
        HintText = "Vanilla lets married women of AI clans conceive without meeting their husband (a 20% daily chance counts as being together), but your clan's women must actually share a settlement, party or army with their spouse. When enabled, the wives of your clan get the same 20% daily chance as AI clans, so they keep having children even while you and your lords are campaigning. Disabled by default.")]
    [SettingPropertyGroup("Clan", GroupOrder = 2)]
    public bool ClanPregnancyApart
    {
        get => _clanPregnancyApart;
        set
        {
            if (_clanPregnancyApart != value)
            {
                _clanPregnancyApart = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Your own marriage conceives while apart",
        Order = 2,
        RequireRestart = false,
        HintText = "Extends the same 20% daily away-chance to the player's own marriage. Only matters when you play a female character — if you play a male character, your wife is already covered by the clan option above. Disabled by default.")]
    [SettingPropertyGroup("Clan", GroupOrder = 2)]
    public bool MainHeroPregnancyApart
    {
        get => _mainHeroPregnancyApart;
        set
        {
            if (_mainHeroPregnancyApart != value)
            {
                _mainHeroPregnancyApart = value;
                OnPropertyChanged();
            }
        }
    }
}
