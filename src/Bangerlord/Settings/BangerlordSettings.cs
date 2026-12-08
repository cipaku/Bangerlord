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

    private bool _coastalEmbark = true;
    private bool _perksWorkAtSea = true;

    [SettingPropertyBool("Coastal embark (player fleet)",
        Order = 0,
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
        Order = 1,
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
