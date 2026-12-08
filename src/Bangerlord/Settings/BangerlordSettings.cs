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
    private bool _coastalEmbark = true;
    private bool _perksWorkAtSea = true;

    [SettingPropertyBool("Apply prisoner perks to the player party only",
        Order = 0,
        RequireRestart = false,
        HintText = "When enabled, the prisoner perks at sea (Mounted Patrols, Keen Sight, Ransom Broker) only take effect for the player's own party; AI parties keep vanilla behavior at sea. When disabled, every party benefits equally. Disabled by default.")]
    [SettingPropertyGroup("General")]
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
        Order = 1,
        RequireRestart = false,
        HintText = "When enabled, the player can embark a fleet exactly like NPC parties: own at least one ship, go to any coast and click on the water. With no ships owned, the vanilla cannot-travel cursor is shown. Enabled by default.")]
    [SettingPropertyGroup("General")]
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
        Order = 2,
        RequireRestart = false,
        HintText = "When enabled, Mounted Patrols, Keen Sight and Ransom Broker reduce prisoner escape chance at full strength while the party is at sea, instead of being disabled or halved. Enabled by default.")]
    [SettingPropertyGroup("General")]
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
}
