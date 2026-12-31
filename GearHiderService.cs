using System;
using System.Collections.Generic;
using EFT;
using EFT.UI;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace GearHider;

public class GearHiderRunner : MonoBehaviour
{
    public GearHiderRunner(IntPtr ptr) : base(ptr) { }

    private sealed class TrackedEntry
    {
        public PlayerBody Body = null!;
        public float AddedTime;
        public bool ConfirmedTarget;
    }

    private static readonly Dictionary<IntPtr, TrackedEntry> Tracked = new();

    public static void TrackCandidate(PlayerBody? pb)
    {
        if (pb == null) return;
        var ptr = pb.Pointer;
        if (Tracked.ContainsKey(ptr)) return;

        Tracked[ptr] = new TrackedEntry
        {
            Body = pb,
            AddedTime = Time.realtimeSinceStartup,
            ConfirmedTarget = GearHiderService.IsKnownCategory(pb)
        };
    }

    private void LateUpdate()
    {
        if (Tracked.Count == 0) return;

        float now = Time.realtimeSinceStartup;
        List<IntPtr>? toRemove = null;

        foreach (var kv in Tracked)
        {
            var entry = kv.Value;
            var pb = entry.Body;

            if (pb == null)
            {
                toRemove ??= new List<IntPtr>();
                toRemove.Add(kv.Key);
                continue;
            }

            if (!entry.ConfirmedTarget)
            {
                if (GearHiderService.IsKnownCategory(pb))
                {
                    entry.ConfirmedTarget = true;
                }
                else if (now - entry.AddedTime > 2.0f)
                {
                    // 2초가 지나도 로컬 플레이어/미리보기/마네킹이 아니면 AI 봇이므로 추적 해제
                    toRemove ??= new List<IntPtr>();
                    toRemove.Add(kv.Key);
                    continue;
                }
                else
                {
                    continue;
                }
            }

            GearHiderService.ApplyToPlayerBody(pb, ignoreEnableFilter: false);
        }

        if (toRemove != null)
        {
            for (int i = 0; i < toRemove.Count; i++)
                Tracked.Remove(toRemove[i]);
        }
    }
}

internal static class GearHiderService
{
    public static bool IsKnownCategory(PlayerBody? pb)
    {
        if (pb == null) return false;
        if (pb._isYourPlayer) return true;
        if (pb.GetComponentInParent<PlayerModelView>(true) != null) return true;
        return IsHideoutMannequin(pb.transform);
    }

    public static bool ShouldAffect(PlayerBody? pb)
    {
        if (pb == null) return false;

        if (pb._isYourPlayer)
            return Plugin.CfgApplyToRaidPlayer.Value;

        if (pb.GetComponentInParent<PlayerModelView>(true) != null)
            return Plugin.CfgApplyToInventoryPreview.Value;

        if (IsHideoutMannequin(pb.transform))
            return Plugin.CfgApplyToHideoutMannequins.Value;

        return false;
    }

    private static bool IsHideoutMannequin(Transform tf)
    {
        var cur = tf;
        while (cur != null)
        {
            if (cur.name.Contains("equipment_presets_stand", StringComparison.OrdinalIgnoreCase))
                return true;
            cur = cur.parent;
        }
        return false;
    }

    public static void ApplyToPlayerBody(PlayerBody? pb, bool ignoreEnableFilter = false)
    {
        if (pb == null) return;
        bool isTarget = ShouldAffect(pb);
        if (!isTarget && !ignoreEnableFilter) return;

        var slotViews = pb.SlotViews;
        var list = slotViews?._iteration;
        if (list == null) return;

        for (int i = 0; i < list.Count; i++)
        {
            var sv = list[i];
            if (sv == null) continue;
            bool hide = isTarget && Plugin.IsSlotHidden(sv._EquipmentSlot_k__BackingField);
            SetSlotRenderersHidden(sv, hide);
        }
    }

    public static void ApplyToSlotView(PlayerBody? pb, PlayerBody.SlotView? sv)
    {
        if (pb == null || sv == null || !ShouldAffect(pb)) return;
        bool hide = Plugin.IsSlotHidden(sv._EquipmentSlot_k__BackingField);
        SetSlotRenderersHidden(sv, hide);
    }

    public static void RefreshAllActiveBodies()
    {
        var raw = UnityEngine.Object.FindObjectsByType(
            Il2CppType.Of<PlayerBody>(),
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var obj in raw)
        {
            var pb = obj?.TryCast<PlayerBody>();
            if (pb == null || !IsKnownCategory(pb)) continue;

            GearHiderRunner.TrackCandidate(pb);
            ApplyToPlayerBody(pb, ignoreEnableFilter: true);
        }
    }

    private static void SetSlotRenderersHidden(PlayerBody.SlotView sv, bool hide)
    {
        var renderers = sv._renderers;
        if (renderers != null)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r != null && r.forceRenderingOff != hide)
                    r.forceRenderingOff = hide;
            }
        }

        var model = sv._model;
        if (model != null)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && r.forceRenderingOff != hide)
                    r.forceRenderingOff = hide;
            }
        }
    }
}