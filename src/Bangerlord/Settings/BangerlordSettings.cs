using System;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;

namespace Bangerlord.Settings;

public sealed class BangerlordSettings : AttributeGlobalSettings<BangerlordSettings>
{
    public BangerlordSettings()
    {
        CreateCompanionNow = Bangerlord.Patches.CompanionCreator.CreateFromSettings;
    }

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
    private bool _brideSameCulture = false;
    private bool _brideAgeLimit = false;
    private int _brideMaxAge = 40;
    private bool _autoBrideSearch = false;
    private int _brideMaxDowryPercent = 10;
    private bool _coastalEmbark = true;
    private bool _perksWorkAtSea = true;
    private bool _autoAnswerEvents = false;
    private bool _companionCreatorEnabled = false;
    private int _companionAge = 18;
    private Dropdown<string> _companionGender = new Dropdown<string>(new[] { "Female", "Male" }, 0);
    private Dropdown<string> _companionCulture = new Dropdown<string>(new[]
    {
        "Player's culture", "Battania", "Sturgia", "Nord", "Khuzait", "Empire", "Vlandia", "Aserai"
    }, 0);
    private Dropdown<string> _companionRole = new Dropdown<string>(new[]
    {
        "Party leader", "Trader", "Governor", "Melee troop captain", "Ranged troop captain", "Cavalry troop captain"
    }, 0);
    private Action _createCompanionNow;
    private int _goldPriorityThreshold = 50000;
    private Dropdown<string> _autoAnswerPreset = new Dropdown<string>(new[]
    {
        "Neutral (least impact)",
        "Bangerlord (priority list)",
        "Bangertoad (worst outcomes)"
    }, 1);

    [SettingPropertyBool("Prisoner-escape perks work at sea in full for player only",
        Order = 1,
        RequireRestart = false,
        HintText = "At sea, the prisoner perks (Mounted Patrols, Keen Sight, Ransom Broker) work only for your party; other parties keep vanilla sea behavior. On land vanilla applies them to everyone anyway. Disabled by default.")]
    [SettingPropertyGroup("Perks", GroupOrder = 2)]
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
        HintText = "Lets you embark like NPC parties: own a ship, ride to a coast, click the water. Enabled by default.")]
    [SettingPropertyGroup("Sea travel", GroupOrder = 1)]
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
        Order = 0,
        RequireRestart = false,
        HintText = "Mounted Patrols, Keen Sight and Ransom Broker keep full strength at sea instead of being disabled or halved. Enabled by default.")]
    [SettingPropertyGroup("Perks", GroupOrder = 2)]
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
        HintText = "Your relatives' and companions' parties form and lead armies like AI lords, spending your clan's influence. Your own party is never drafted. Disabled by default.")]
    [SettingPropertyGroup("Clan", GroupOrder = 3)]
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
        HintText = "Hold Alt while pressing Transfer All Troops in the post-battle Aftermath screen: taken troops go to your clan's NPC parties instead of you. Busy parties (fighting, sieging, raiding) are skipped, nearest is filled first, leftovers stay with you. Disabled by default.")]
    [SettingPropertyGroup("Troops", GroupOrder = 5)]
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
        HintText = "Hold Alt while pressing Transfer All Troops on your garrison's Manage Troops screen: garrison troops go to your clan's NPC parties — instant evacuation. Militia stay behind, garrison prisoners are not moved. Disabled by default.")]
    [SettingPropertyGroup("Troops", GroupOrder = 5)]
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
        HintText = "Hold Alt while pressing Dismiss All Troops on your party screen: dismissed troops go to your clan's NPC parties instead of being deleted. Locked troops and heroes are never touched. Without Alt, vanilla dismissal. Disabled by default.")]
    [SettingPropertyGroup("Troops", GroupOrder = 5)]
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

    [SettingPropertyBool("Auto-answer event popups",
        Order = 0,
        RequireRestart = false,
        HintText = "Answers event popups (the choices that pause the game) without showing them, then writes the event, choice and outcome to the message log in purple. If no option fits the preset, the least impactful option is picked. Disabled by default.")]
    [SettingPropertyGroup("Events Smasher and Auto Trait Farmer", GroupOrder = 6)]
    public bool AutoAnswerEvents
    {
        get => _autoAnswerEvents;
        set
        {
            if (_autoAnswerEvents != value)
            {
                _autoAnswerEvents = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyDropdown("Auto-answer preset",
        Order = 1,
        RequireRestart = false,
        HintText = "Neutral (least impact): always picks a 'Nothing happens' option if the event has one, otherwise the least impactful option (harmful options avoided). Bangerlord: prefers gold (while below the gold threshold), then renown, influence, relations, positive traits until maxed, troops joining, prisoners, nothing. Bangertoad: prefers negative trait changes, then the most harmful option available, then nothing.")]
    [SettingPropertyGroup("Events Smasher and Auto Trait Farmer", GroupOrder = 6)]
    public Dropdown<string> AutoAnswerPreset
    {
        get => _autoAnswerPreset;
        set
        {
            if (value != null && !ReferenceEquals(value, _autoAnswerPreset))
            {
                _autoAnswerPreset = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyInteger("Gold priority threshold",
        0,
        100000000,
        "0",
        Order = 2,
        RequireRestart = false,
        HintText = "Bangerlord preset prefers gold-earning options only while your gold is below this amount.")]
    [SettingPropertyGroup("Events Smasher and Auto Trait Farmer", GroupOrder = 6)]
    public int GoldPriorityThreshold
    {
        get => _goldPriorityThreshold;
        set
        {
            if (_goldPriorityThreshold != value)
            {
                _goldPriorityThreshold = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("AI marriage offers: same-culture brides only",
        Order = 0,
        RequireRestart = false,
        HintText = "AI clans only send marriage offers for your clan's men when the offered bride is of your character's culture, even if the clan member himself has a different culture. Offers for your clan's women and your own marriage are unaffected. Disabled by default.")]
    [SettingPropertyGroup("Marriage rules", GroupOrder = 4)]
    public bool BrideSameCulture
    {
        get => _brideSameCulture;
        set
        {
            if (_brideSameCulture != value)
            {
                _brideSameCulture = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("AI marriage offers: brides of childbearing age only",
        Order = 1,
        RequireRestart = false,
        HintText = "AI clans only send marriage offers for your clan's men when the offered bride is at least 18 and at most the maximum bride age set below. Vanilla has no upper limit and happily offers women past childbearing age. Disabled by default.")]
    [SettingPropertyGroup("Marriage rules", GroupOrder = 4)]
    public bool BrideAgeLimit
    {
        get => _brideAgeLimit;
        set
        {
            if (_brideAgeLimit != value)
            {
                _brideAgeLimit = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyInteger("Maximum bride age",
        18,
        45,
        "0",
        Order = 2,
        RequireRestart = false,
        HintText = "Maximum age of the bride for AI marriage offers while 'brides of childbearing age only' is enabled. Vanilla's childbearing window ends at 45.")]
    [SettingPropertyGroup("Marriage rules", GroupOrder = 4)]
    public int BrideMaxAge
    {
        get => _brideMaxAge;
        set
        {
            if (_brideMaxAge != value)
            {
                _brideMaxAge = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Automatically look for brides",
        Order = 5,
        RequireRestart = false,
        HintText = "Once per year, on the first day, every unmarried male NPC of your clan searches for a bride: candidates pass vanilla suitability plus the active bride rules above and are tried youngest first. The bride's clan quotes its price for the match and your clan leader pays it as a gold dowry (like arranging a marriage in the barter screen); dowries above the maximum dowry percentage below are rejected and the next-youngest candidate is tried. Disabled by default.")]
    [SettingPropertyGroup("Marriage rules", GroupOrder = 4)]
    public bool AutoBrideSearch
    {
        get => _autoBrideSearch;
        set
        {
            if (_autoBrideSearch != value)
            {
                _autoBrideSearch = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyInteger("Maximum dowry as % of clan funds",
        5,
        25,
        "0",
        Order = 6,
        RequireRestart = false,
        HintText = "While the automatic bride search is on, the dowry paid for a bride cannot exceed this percentage of your clan funds (your clan leader's gold). A bride whose price is higher is rejected and the next-youngest candidate is tried.")]
    [SettingPropertyGroup("Marriage rules", GroupOrder = 4)]
    public int BrideMaxDowryPercent
    {
        get => _brideMaxDowryPercent;
        set
        {
            if (_brideMaxDowryPercent != value)
            {
                _brideMaxDowryPercent = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyBool("Verbose diagnostics",
        Order = 0,
        RequireRestart = false,
        HintText = "When enabled, writes detailed party-screen diagnostics to Documents\\Mount and Blade II Bannerlord\\Bangerlord.log. Leave off unless troubleshooting.")]
    [SettingPropertyGroup("Diagnostics", GroupOrder = 7)]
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
        Order = 3,
        RequireRestart = false,
        HintText = "Gives your clan's married women the same 20% daily chance AI-clan wives have to conceive without meeting their husband. Disabled by default.")]
    [SettingPropertyGroup("Marriage rules", GroupOrder = 4)]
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
        Order = 4,
        RequireRestart = false,
        HintText = "Same away-chance for your own marriage. Only matters for a female character — a male character's wife is already covered by the option above. Disabled by default.")]
    [SettingPropertyGroup("Marriage rules", GroupOrder = 4)]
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

    [SettingPropertyBool("Companion creator enabled",
        Order = 0,
        RequireRestart = false,
        HintText = "Master switch for the companion creator below. When on, the Create button (or Ctrl+Alt+C on the campaign map) spawns a companion from a vanilla wanderer template and hires them straight into your clan (vanilla hiring price), if a companion slot is free. Disabled by default.")]
    [SettingPropertyGroup("Companion Creator", GroupOrder = 0)]
    public bool CompanionCreatorEnabled
    {
        get => _companionCreatorEnabled;
        set
        {
            if (_companionCreatorEnabled != value)
            {
                _companionCreatorEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyDropdown("Gender",
        Order = 1,
        RequireRestart = false,
        HintText = "Gender of the created companion. Female by default.")]
    [SettingPropertyGroup("Companion Creator", GroupOrder = 0)]
    public Dropdown<string> CompanionGender
    {
        get => _companionGender;
        set
        {
            if (value != null && !ReferenceEquals(value, _companionGender))
            {
                _companionGender = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyDropdown("Culture",
        Order = 2,
        RequireRestart = false,
        HintText = "Culture of the created companion. 'Player's culture' (default) uses your character's culture at creation time.")]
    [SettingPropertyGroup("Companion Creator", GroupOrder = 0)]
    public Dropdown<string> CompanionCulture
    {
        get => _companionCulture;
        set
        {
            if (value != null && !ReferenceEquals(value, _companionCulture))
            {
                _companionCulture = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyDropdown("Template role",
        Order = 3,
        RequireRestart = false,
        HintText = "Role template used to pick the wanderer template by its strongest relevant skills. Party leader by default.")]
    [SettingPropertyGroup("Companion Creator", GroupOrder = 0)]
    public Dropdown<string> CompanionRole
    {
        get => _companionRole;
        set
        {
            if (value != null && !ReferenceEquals(value, _companionRole))
            {
                _companionRole = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyInteger("Age",
        18,
        40,
        "0",
        Order = 4,
        RequireRestart = false,
        HintText = "Age of the created companion. 18 (the minimum adult age) by default. Party leader/Trader/Governor gain focused role skills scaling with age; captains keep vanilla template skills.")]
    [SettingPropertyGroup("Companion Creator", GroupOrder = 0)]
    public int CompanionAge
    {
        get => _companionAge;
        set
        {
            if (_companionAge != value)
            {
                _companionAge = value;
                OnPropertyChanged();
            }
        }
    }

    [SettingPropertyButton("Create companion",
        Order = 5,
        RequireRestart = false,
        Content = "Create",
        HintText = "Creates a companion with the settings above and hires them into your clan at the vanilla hiring price, joining your party. Fails with a message if no companion slot is free.")]
    [SettingPropertyGroup("Companion Creator", GroupOrder = 0)]
    public Action CreateCompanionNow
    {
        get => _createCompanionNow;
        set => _createCompanionNow = value;
    }
}
