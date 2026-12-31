using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.Injection;

namespace GearHider;

[BepInPlugin("com.yourname.gearhider", "GearHider", "0.1.0")]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log = null!;

    internal static ConfigEntry<bool> CfgEnabled = null!;
    internal static ConfigEntry<bool> CfgApplyToRaidPlayer = null!;
    internal static ConfigEntry<bool> CfgApplyToInventoryPreview = null!;
    internal static ConfigEntry<bool> CfgApplyToHideoutMannequins = null!;

    private static readonly Dictionary<EquipmentSlot, ConfigEntry<bool>> SlotHideConfigs = new();

    private static readonly EquipmentSlot[] SupportedSlots =
    {
        EquipmentSlot.Headwear,
        EquipmentSlot.Earpiece,
        EquipmentSlot.FaceCover,
        EquipmentSlot.Eyewear,
        EquipmentSlot.ArmorVest,
        EquipmentSlot.TacticalVest,
        EquipmentSlot.Backpack,
        EquipmentSlot.ArmBand,
    };

    public override void Load()
    {
        Log = base.Log;

        CfgEnabled = Config.Bind("1. General", "Enabled", true, "장비 외형 숨기기 전체 활성화");
        CfgApplyToRaidPlayer = Config.Bind("1. General", "ApplyToRaidPlayer", true, "레이드 내 내 캐릭터에 적용");
        CfgApplyToInventoryPreview = Config.Bind("1. General", "ApplyToInventoryPreview", true, "인벤토리 캐릭터 미리보기에 적용");
        CfgApplyToHideoutMannequins = Config.Bind("1. General", "ApplyToHideoutMannequins", true, "은신처 장비 거치대 마네킹에 적용");

        CfgEnabled.SettingChanged += OnSettingChanged;
        CfgApplyToRaidPlayer.SettingChanged += OnSettingChanged;
        CfgApplyToInventoryPreview.SettingChanged += OnSettingChanged;
        CfgApplyToHideoutMannequins.SettingChanged += OnSettingChanged;

        foreach (var slot in SupportedSlots)
        {
            var entry = Config.Bind("2. Hidden Slots", $"Hide_{slot}", false, $"{slot} 외형 숨기기");
            entry.SettingChanged += OnSettingChanged;
            SlotHideConfigs[slot] = entry;
        }

        ClassInjector.RegisterTypeInIl2Cpp<GearHiderSlotButton>();
        AddComponent<GearHiderRunner>();

        new SlotViewCreateAndParentPatch().Enable();
        new PlayerBodyUpdateRendersPatch().Enable();
        new PlayerBodySetForceRenderingOffPatch().Enable();
        new UiSlotViewShowPatch().Enable();
        new SearchableSlotViewShowPatch().Enable();
        new ContainersPanelShowPatch().Enable();

        Log.LogInfo("GearHider loaded!");
    }

    private static void OnSettingChanged(object? sender, EventArgs e)
    {
        GearHiderService.RefreshAllActiveBodies();
        GearHiderSlotButton.RefreshAll();
    }

    internal static bool IsSupportedSlot(EquipmentSlot slot) => SlotHideConfigs.ContainsKey(slot);

    internal static bool IsSlotHidden(EquipmentSlot slot)
    {
        if (!CfgEnabled.Value) return false;
        return SlotHideConfigs.TryGetValue(slot, out var cfg) && cfg.Value;
    }

    internal static void ToggleSlotFromUi(EquipmentSlot slot)
    {
        if (!SlotHideConfigs.TryGetValue(slot, out var cfg)) return;
        if (!CfgEnabled.Value)
            CfgEnabled.Value = true;
        cfg.Value = !cfg.Value;
    }
}