# China Population Decline

*Made by AI — designed, coded, and tested by an AI assistant (Muse Ember) under human direction.*

A Unity Mod Manager (UMM) code mod for **Terra Invicta 1.0.65** that puts China's
population on a more realistic demographic path:

- **1.30 billion by 1 January 2040**
- **1.25 billion by 1 January 2050**
- After 2050 it keeps declining at about **−0.39%/year** (1.25B → ~1.20B by 2060)

Existing population is never rolled back. The mod only changes future growth, so it
works on existing saves as well as new campaigns (in a new campaign the same anchors
apply from the start, which gives a gentler decline).

## How it works

Vanilla China would keep growing for decades. The vanilla region stat
`annualPopGrowthModifier` cannot hold a realistic path because the game fades that
stat out over 20 years (`fade = max(0, (20 - campaignYearsElapsed) / 20)`), reaching
0 after 2046.

Instead, this mod patches the getter `TIRegionState.annualPopulationGrowth` with a
Harmony postfix. For every region whose nation template's `ISOCodes` contains `"CHN"`
(covers scenario variants such as `2026_CHN` and `CHN`), it replaces the vanilla rate
with the constant annual rate that reaches the next anchor from the *current* total
China population:

- Before 1 Jan 2040: `growth = ln(1300 / currentChinaPopulationMillions) / yearsRemainingTo2040`
- 1 Jan 2040 – 1 Jan 2050: `growth = ln(1250 / currentChinaPopulationMillions) / yearsRemainingTo2050`
- From 1 Jan 2050: constant `ln(1250/1300) / 10 ≈ −0.392%/year`

Because the rate is re-solved from the current population every tick, monthly random
variation (left untouched in `GrowPopulationByMonth()`) and drift from other mods are
gently corrected back toward the anchors. The rate is clamped to ±10%/year and the
remaining time is floored at one month to avoid edge-case spikes. All other effects of
population (GDP per capita, education, UI, …) still run through the game's normal
monthly code; only the rate calculation is replaced, and only for China.

On the author's save (1,488.669M on 1 Dec 2031) the initial rate to 2040 is about
−1.68%/year, then −0.39%/year to 2050.

## Install

Requires [Unity Mod Manager](https://www.nexusmods.com/site/mods/172) (the loader the
game already uses for code mods).

1. Unzip the release archive so that `ChinaPopulationDecline.dll` and `ModInfo.json`
   sit in a folder named `ChinaPopulationDecline` inside the game's
   `Mods\Enabled\` directory, e.g.
   `…\Terra Invicta\Mods\Enabled\ChinaPopulationDecline\`
2. Launch the game and enable **China Population Decline** in UMM.

Do not put any other `.json` files in the mod folder — the game's mod loader parses
every `.json` it finds there. Toggling the mod off in UMM unpatches it and restores
vanilla growth immediately.

## Build from source

Requires Terra Invicta 1.0.65 and the .NET SDK.

```powershell
# Build Release (auto-detects the game under E:\SteamLibrary, or pass -TerraInvictaDir)
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Configuration Release

# Deploy to Mods\Enabled\ChinaPopulationDecline (game must be closed)
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Configuration Release -Deploy

# Package artifacts\ChinaPopulationDecline-0.1.0.zip
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Configuration Release -Package
```

Source layout: `Main.cs` (UMM entry point/toggle), `Patches.cs` (Harmony postfix),
`ChinaPopulationModel.cs` (targets, China identification, growth math),
`ChinaPopulationDecline.csproj` (net48), `ModInfo.json`.

## Verification

Tested live in-game (1.0.65 + UMM, mod active) on a disposable copy of a real save —
the original save was never loaded or modified:

| Date | China population | Beijing annual growth | Note |
| --- | --- | --- | --- |
| 1 Dec 2031 | 1,488.669M | −1.67616%/yr | Patch active from load; US region (Anchorage) still vanilla |
| 4 Jun 2032 | 1,474.492M | −1.66252%/yr | Deterministic path predicts 1,476.02M; −1.5M is accumulated monthly noise, and the re-solved rate matches the model to 9 digits |

A month-by-month simulation of the mod's exact formula from the 1 Dec 2031 starting
population lands at 1,300.03M on 1 Jan 2040 and 1,250.01M on 1 Jan 2050, then
continues at −0.392%/year. A full live run to 2040/2050 was not performed: at max
game speed it takes hours of real time and is repeatedly blocked by combat/mission
prompts, so the anchors are verified by the live rate checks above plus the formula
simulation rather than observed in-game at those dates.

## Assumptions and limitations

- China is identified by the `CHN` ISO code on the nation template. If China is
  annexed, secedes, or changes template identity mid-campaign, the affected regions
  follow their new nation's rules; check behavior in that case.
- All China regions share one net rate computed from the whole nation's population,
  even though their vanilla bases differ.
- China's education/GDP-per-capita/cohesion path no longer drives its demographic
  growth; everything else population-related still uses the population value normally.
- Losses from war, nukes, alien activity, etc. still apply on top of this growth and
  are absorbed by the anchor correction over the remaining time. A catastrophic loss
  very close to an anchor date cannot be fully corrected (rate clamp ±10%/year).
- Post-2050 decline continues indefinitely at −0.392%/year by design; there is no
  flattening or floor.
