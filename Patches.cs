using System.Linq;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using Il2CppRendererList = Il2CppSystem.Collections.Generic.List<UnityEngine.Renderer>;
using SearchableSlotView = EFT.UI.DragAndDrop.SearchableSlotView;
using UiSlotView = EFT.UI.DragAndDrop.SlotView;

namespace GearHider;

internal sealed class SlotViewCreateAndParentPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(PlayerBody.SlotView),
            nameof(PlayerBody.SlotView.CreateAndParent),
            [typeof(PlayerBody), typeof(GameObject)]
        );
    }

    [PatchPostfix]
    private static void Postfix(PlayerBody.SlotView __instance, PlayerBody playerBody, GameObject model)
    {
        GearHiderRunner.TrackCandidate(playerBody);
        GearHiderService.ApplyToSlotView(playerBody, __instance);
    }
}

internal sealed class PlayerBodyUpdateRendersPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(PlayerBody),
            nameof(PlayerBody.UpdatePlayerRenders),
            [typeof(EPointOfView), typeof(EPlayerSide)]
        );
    }

    [PatchPostfix]
    private static void Postfix(PlayerBody __instance)
    {
        GearHiderRunner.TrackCandidate(__instance);
        GearHiderService.ApplyToPlayerBody(__instance);
    }
}

internal sealed class PlayerBodySetForceRenderingOffPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(
            typeof(PlayerBody),
            nameof(PlayerBody.SetForceRenderingOff),
            [typeof(Il2CppRendererList), typeof(bool)]
        );
    }

    [PatchPostfix]
    private static void Postfix(PlayerBody __instance, bool forceOff)
    {
        if (!forceOff)
        {
            GearHiderRunner.TrackCandidate(__instance);
            GearHiderService.ApplyToPlayerBody(__instance);
        }
    }
}

internal sealed class UiSlotViewShowPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.GetDeclaredMethods(typeof(UiSlotView))
            .First(m => m.Name == nameof(UiSlotView.Show) && m.GetParameters().Length == 7);
    }

    [PatchPostfix]
    private static void Postfix(UiSlotView __instance, Slot slot)
    {
        SlotUiHelper.AttachOrUpdate(__instance, slot, forcePanelOk: false);
    }
}

internal sealed class SearchableSlotViewShowPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.GetDeclaredMethods(typeof(SearchableSlotView))
            .First(m => m.Name == nameof(SearchableSlotView.Show) && m.GetParameters().Length == 7);
    }

    [PatchPostfix]
    private static void Postfix(SearchableSlotView __instance, Slot slot)
    {
        SlotUiHelper.AttachOrUpdate(__instance, slot, forcePanelOk: false);
    }
}

internal sealed class ContainersPanelShowPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.GetDeclaredMethods(typeof(ContainersPanel))
            .First(m => m.Name == nameof(ContainersPanel.Show) && m.GetParameters().Length == 6);
    }

    [PatchPostfix]
    private static void Postfix(ContainersPanel __instance)
    {
        var views = __instance._slotViews;
        if (views == null)
        {
            Plugin.Log.LogWarning("[UI] ContainersPanel._slotViews가 null입니다.");
            return;
        }

        if (views.TryGetValue(EquipmentSlot.TacticalVest, out var vestView) && vestView != null)
            SlotUiHelper.AttachOrUpdate(vestView, vestView._Slot_k__BackingField, forcePanelOk: true);

        if (views.TryGetValue(EquipmentSlot.Backpack, out var bpView) && bpView != null)
            SlotUiHelper.AttachOrUpdate(bpView, bpView._Slot_k__BackingField, forcePanelOk: true);
    }
}