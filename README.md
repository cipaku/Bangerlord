# Bangerlord

Quality-of-life tweaks for **Mount & Blade II: Bannerlord** (War Sails, game v1.5.x). Every feature has an MCM toggle and is **enabled by default**, so installing the mod alone gives you the full experience — no setup needed.

## Features

### Coastal embark (player fleet)
Embark your fleet exactly like NPC parties do: own at least one ship, ride to any coast and click on the water. Sell your last ship and the vanilla cannot-travel cursor returns. The AI behaves exactly as before.

### Prisoner-escape perks work at sea
Vanilla disables or halves three prisoner-escape perks while the party is at sea. With Bangerlord they work at full strength at sea — by default for every party, so AI fleets benefit equally; enable *Prisoner-escape perks work at sea in full for player only* in the options to restrict the effect to your fleet:
- **Mounted Patrols** (Riding) — "land only" in vanilla
- **Keen Sight** (Scouting) — "land only" in vanilla
- **Ransom Broker** (Roguery) — "reduced effect at sea" in vanilla

### Player clan parties form armies (off by default)
Vanilla never lets the AI-led parties of your clan (relatives, companions) form armies — only actual clan leaders can, and your clan's leader is you. With this option enabled they behave exactly like lords of AI clans: when the kingdom is at war and the conditions are right, they raise an army of their own, calling nearby lord parties and spending **your clan's influence** to create and maintain it. Your own party is never drafted, and every vanilla gate (influence cost, food, army quota, distance, strength) still applies. The option starts **off**, so installing the mod leaves clan party behavior vanilla until you turn it on.

### Alt + Take All Troops sends battle troops to clan parties (off by default)
In the post-battle **Aftermath** screen (the screen where you take the troops and prisoners from the army you just defeated), hold **Alt** and press the vanilla **Transfer All Troops** button (or the **Take All Troops** hotkey, whatever key it is bound to): the taken troops are sent to your clan's NPC parties instead of to you. Only the troop button is affected — the prisoner roster has its own button and is untouched. Parties that are in a fight, in a siege or plundering a village are skipped; the nearest eligible party is filled up to its size limit first, then the next one; whatever does not fit stays in your party. Pressing the button **without** Alt keeps the vanilla behavior (troops come to you).

### Alt + Take All Troops evacuates garrisons to clan parties (off by default)
The same **Alt + Transfer All Troops** combo also works on the **Manage Troops** screen of a garrison you own: every garrison troop is sent to your clan's NPC parties instead of to you — an instant evacuation when a doomstack is bearing down on a fief you cannot hold. Militia are not part of the garrison roster and always stay behind; garrison prisoners are not moved; the same eligible-party rules apply (fights, sieges and village raids are skipped, nearest party is filled first, leftovers stay with you).

### Alt + Dismiss All Troops sends troops to clan parties (off by default)
On your own party screen, the **Dismiss All Troops** button (whatever key it is bound to) normally throws every unlocked troop out of your party and out of the game. With this option, hold **Alt** while pressing it and those troops are sent to your clan's NPC parties instead — useful for handing off surplus stacks without talking to each leader. Locked troops and heroes are never touched; pressing the button without Alt keeps the vanilla dismissal.

### Player clan couples conceive while apart (off by default)
Vanilla lets married women of AI clans conceive without meeting their husband: on each daily tick there is a 20% chance the couple counts as "together" no matter where they are. Your clan's women do not get that privilege — they must physically share a settlement, party or army with their spouse, so while you are off campaigning your relatives' marriages stay childless. With this option the married women of your clan get the same 20% daily chance as AI clans (the player character her/himself is covered by the option below). Everything else is vanilla: age window, pregnancy duration, birth chances, the Virile perk.

### Your own marriage conceives while apart (off by default)
Extends the same 20% daily away-chance to the player's own marriage. Only matters when you play a female character — if you play a male character, your wife is already covered by the clan option above.

### Marriage rules (off by default)
AI clans send marriage offers for your clan's members on their own. Two independent rules, both opt-in, apply to offers for your clan's men:

- **Same-culture brides only** — the offered bride must be of your character's culture, even if the clan member himself has a different culture.
- **Brides of childbearing age only** — the offered bride must be at least 18 and at most the configurable maximum bride age (default 40, vanilla has no upper limit and happily offers women past childbearing age).

Blocked offers never appear; the next day another clan or member can roll again. Offers for your clan's women (who leave the clan on marriage anyway) and your own marriage are unaffected. Blocked offers are logged to Bangerlord.log.

### Automatic bride search (off by default)
Once per year, on the first day, every unmarried male NPC of your clan looks for a wife. Candidates are all living unmarried women who pass vanilla marriage suitability (opposite gender, not related, suitable clans) plus whichever bride rules are active above (same culture, childbearing age), and are tried **youngest first**. Each proposal is a paid arrangement: the bride's clan quotes its vanilla price for the match and your clan leader pays it as a gold dowry (like arranging a marriage in the barter screen) — dowries above the 'maximum dowry as % of clan funds' cap (default 10%, slider 5-25%) are rejected and the next-youngest candidate is tried. Marriages and rejections are reported in the message log (bright pink) and Bangerlord.log.

### Companion creator (off by default)
Creates a companion from a vanilla wanderer template with your chosen gender (female by default), culture (your character's culture by default), role template (party leader, trader, governor, melee/ranged/cavalry troop captain — picked by strongest relevant skills), and age (18–40, default 18). Party leader, trader and governor templates get focused role skills scaling with age (vanilla templates are weak or absent for those roles in several cultures); captains keep vanilla template skills. The new companion is hired straight into your clan at the vanilla hiring price and joins your party — if no companion slot is free, creation is refused with a message instead. Found in the **Companion Creator** options group; press **Create companion** there, or use the **Ctrl+Alt+C** hotkey on the campaign map (main toggle required; edge-triggered, map only).

### Auto-answer event popups (off by default)
Event popups (the choices that pause the game with 2-4 options) are answered without ever showing the window or pausing the game. Each answered event, the chosen option and its outcome are written to the message log in a distinct purple so you can see the smasher at work. Three presets:

- **Neutral (least impact)** — always chooses a "Nothing happens" option if the event has one, otherwise the least impactful option (harmful options avoided).
- **Bangerlord (priority list)** — prefers gold (only while your gold is below the configurable threshold), then renown, influence, relations, positive traits (until maxed), troops joining, prisoners, nothing. Options that also carry a harmful effect (wounds, ship loss, ...) are skipped for these categories.
- **Bangertoad (worst outcomes)** — prefers negative trait changes, then the most harmful option available (most effects happening at once), then nothing.

If no option fits the preset, the least impactful option is chosen: harmful options (wounds, ship loss, ...) are avoided when possible, and among the rest the one with the fewest effects wins. Outcomes with a random chance follow their hint text; a few exotic effects (ship damage/repair, settlement stats) are unclassified and only reachable via the fallback. Effects run at the moment the event fires (unpaused) instead of when clicking the popup.

## Requirements

- Mount & Blade II: Bannerlord **v1.5.x** with the **War Sails** DLC (NavalDLC is required)
- Optional: [MCM v5](https://www.nexusmods.com/mountandblade2bannerlord/mods/106) (with ButterLib + UIExtenderEx) for the options menu. Without MCM the mod simply runs with everything enabled.

## Options (Mod Options → Bangerlord)

| Option | Default | Effect when off |
|---|---|---|
| Prisoner-escape perks work at sea in full for player only | OFF | Every party benefits equally (vanilla-fair) |
| Coastal embark (player fleet) | ON | Vanilla rules: only NPC parties sail from coasts |
| Prisoner-escape perks work at sea | ON | Vanilla: perks disabled/halved at sea |
| Player clan parties can form armies | OFF | Vanilla: only clan leaders (for your clan, that is you) can form armies — enable this to let your relatives and companions raise armies too |
| Alt + Take All Troops sends battle troops to clan parties | OFF | Vanilla: Transfer All Troops in the post-battle Aftermath screen always brings the troops to your own party |
| Alt + Take All Troops sends garrison troops to clan parties | OFF | Vanilla: Transfer All Troops on your garrison's Manage Troops screen always brings the troops to your own party |
| Alt + Dismiss All Troops sends troops to clan parties | OFF | Vanilla: Dismiss All Troops on your party screen removes the troops from the game |
| Player clan couples conceive while apart | OFF | Vanilla: your clan's married women must share a settlement, party or army with their spouse to conceive |
| Your own marriage conceives while apart | OFF | Vanilla: you must share a settlement, party or army with your spouse to conceive |
| AI marriage offers: same-culture brides only | OFF | Vanilla: AI clans may offer any bride for your clan's men |
| AI marriage offers: brides of childbearing age only | OFF | Vanilla: AI clans may offer brides of any age |
| Maximum bride age | 40 | Only used while 'brides of childbearing age only' is on |
| Maximum dowry as % of clan funds | 10 | Cap on the dowry the automatic bride search may pay; only used while it is on |
| Automatically look for brides | OFF | Vanilla: your clan's men stay unmarried unless AI clans send offers or you arrange weddings yourself |
| Companion creator enabled | OFF | Pressing Create companion reports that the creator is off |
| Companion gender / culture / role / age | Female / Player's culture / Party leader / 18 | Defaults used by the companion creator button |
| Auto-answer event popups | OFF | Vanilla: event popups appear and pause the game until you pick an option |
| Auto-answer preset | Bangerlord (priority list) | Preset used by the auto-answer option above |
| Gold priority threshold | 50000 | Only affects the Bangerlord preset's gold preference |

All options apply live — no campaign restart needed.

## Install

1. Download the latest zip from [Releases](../../releases).
2. Extract so that `Modules/Bangerlord` sits next to the game's other modules.
3. Enable **Bangerlord** in the launcher.

## Compatibility

- Patches are surgical: only the player-fleet navigation check, the player embark transition guard, and the three perks above are touched. Battle environments, naval battles, food, wages, morale and every other perk/system are untouched.
- Load Bangerlord after Native, SandBoxCore, Sandbox and NavalDLC.

## Building

The project builds game-free on CI via BUTR reference assemblies. To build against your local install:

```
dotnet build src/Bangerlord/Bangerlord.csproj -c Release -p:GameFolder="D:\Steam\steamapps\common\Mount & Blade II Bannerlord"
```
