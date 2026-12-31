# GearHider

A lightweight, standalone client-side **SPT 5.0** (`SP-Tushonka`) mod that lets you hide the visual models of equipped gear slots with a single click in your inventory UI—without affecting armor protection, durability, weight, or storage capacity.

> **Fika Compatibility:** `Unknown` (Untested in multiplayer. This is a client-only visual mod; it is not required on Fika Headless clients.)

---

## Features
- **Visual-Only Gear Hiding:** Uses Tarkov's native `forceRenderingOff` per slot renderer so functional gear (visors, NVGs, armor protection, containers) keeps working normally.
- **8 Supported Wearable Slots:**
  - `Headwear`, `Earpiece`, `FaceCover`, `Eyewear`, `ArmorVest`, `TacticalVest`, `Backpack`, `ArmBand`
- **In-Game Inventory Eye Toggle:** Adds a clean eye icon button to the top-left corner of each supported equipment slot in the Character/Inventory screen (`EquipmentTab` & `ContainersPanel`) for instant one-click toggling.
- **Works Everywhere:**
  - **In-Raid Local Player** (only affects your character; AI Scavs/PMCs remain untouched—works great with third-person mods such as `crazee.thirdpersonoverhaul`)
  - **Inventory Character Preview** (`PlayerModelView`)
  - **Hideout Gear Rack Mannequins** (compatible alongside custom avatar/VRM mannequin mods)
- **Live F12 Configuration:** Toggle individual slots, global enable, or scope filters (`ApplyToRaidPlayer`, `ApplyToInventoryPreview`, `ApplyToHideoutMannequins`) in real time.
- **Zero External Dependencies:** Single standalone DLL with procedurally generated UI icons.

---

## Requirements
- **SPT 5.0.0+** (`SP-Tushonka` / EFT `1.3.5.1.48982`, `.NET 10` / `BepInXDX`)
- *(Optional)* **BepInEx.ConfigurationManager** (for pressing `F12` in-game to tweak scope settings)

---

## Installation
1. Download the release archive and extract it into your SPT directory so `GearHider.dll` is placed in:
   ```text
   <SPT_Directory>/BepInEx/plugins/GearHider/GearHider.dll
   ```
2. Launch the game and open your **Character / Inventory** tab.
3. Click the eye icon on the top-left corner of any equipment slot to toggle its visibility.

---

## Building from Source
1. Install **.NET 10 SDK**.
2. Ensure `NuGet.Config` includes `https://nuget.sp-tushonka.com/v3/index.json` and `https://api.nuget.org/v3/index.json`.
3. Update `<SptDir>` in `GearHider.csproj` if you want automatic post-build deployment.
4. Run `dotnet build`.

---

## License
- Licensed under the [MIT License](LICENSE).
- Built for [SP-Tushonka (SPT 5.0)](https://github.com/SP-Tushonka).
