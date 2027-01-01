using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SearchableSlotView = EFT.UI.DragAndDrop.SearchableSlotView;
using UiSlotView = EFT.UI.DragAndDrop.SlotView;

namespace GearHider;

internal static class EyeIconFactory
{
    private static Sprite? _openEyeSprite;
    private static Sprite? _closedEyeSprite;

    public static Sprite GetOpenEye() => _openEyeSprite ??= CreateEyeSprite(slashed: false);
    public static Sprite GetClosedEye() => _closedEyeSprite ??= CreateEyeSprite(slashed: true);

    private static Sprite CreateEyeSprite(bool slashed)
    {
        const int size = 24;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        var pixels = new Color32[size * size];
        float cx = (size - 1) * 0.5f;
        float cy = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                float nx = dx / 9.5f;

                bool inEyeBounds = Mathf.Abs(nx) <= 1.0f;
                float curve = inEyeBounds ? (1.0f - nx * nx) * 5.2f : 0f;
                float distToLid = Mathf.Abs(Mathf.Abs(dy) - curve);
                bool isLid = inEyeBounds && distToLid <= 1.35f;

                float pupilDist = Mathf.Sqrt(dx * dx + dy * dy);
                bool isPupil = pupilDist <= 2.9f || (pupilDist >= 4.0f && pupilDist <= 5.0f && Mathf.Abs(dy) <= curve);

                bool isSlash = false;
                if (slashed)
                {
                    float diagDist = Mathf.Abs(dx - dy) / 1.4142f;
                    isSlash = diagDist <= 1.35f && Mathf.Abs(dx) <= 9.0f && Mathf.Abs(dy) <= 9.0f;
                }

                if (isSlash)
                    pixels[y * size + x] = new Color32(255, 255, 255, 255);
                else if (isLid || isPupil)
                    pixels[y * size + x] = slashed
                        ? new Color32(255, 220, 210, 210)
                        : new Color32(245, 245, 245, 235);
                else
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, false);

        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}

public class GearHiderSlotButton : MonoBehaviour
{
    public GearHiderSlotButton(IntPtr ptr) : base(ptr) { }

    private static readonly List<GearHiderSlotButton> ActiveButtons = new();

    private EquipmentSlot _targetSlot;
    private Image? _bgImage;
    private Image? _iconImage;

    private static readonly Color VisibleBg = new(0.10f, 0.10f, 0.10f, 0.65f);
    private static readonly Color HiddenBg = new(0.72f, 0.22f, 0.16f, 0.90f);

    public void Bind(EquipmentSlot slot, Image bgImage, Image iconImage)
    {
        _targetSlot = slot;
        _bgImage = bgImage;
        _iconImage = iconImage;
        if (!ActiveButtons.Contains(this))
            ActiveButtons.Add(this);
        RefreshVisual();
    }

    public void OnClick()
    {
        Plugin.ToggleSlotFromUi(_targetSlot);
    }

    public void RefreshVisual()
    {
        bool hidden = Plugin.IsSlotHidden(_targetSlot);
        if (_bgImage != null)
            _bgImage.color = hidden ? HiddenBg : VisibleBg;
        if (_iconImage != null)
            _iconImage.sprite = hidden ? EyeIconFactory.GetClosedEye() : EyeIconFactory.GetOpenEye();
    }

    public static void RefreshAll()
    {
        for (int i = ActiveButtons.Count - 1; i >= 0; i--)
        {
            var btn = ActiveButtons[i];
            if (btn == null)
            {
                ActiveButtons.RemoveAt(i);
                continue;
            }
            btn.RefreshVisual();
        }
    }

    private void OnDestroy()
    {
        ActiveButtons.Remove(this);
    }
}

internal static class SlotUiHelper
{
    private const string ButtonObjName = "GearHiderEyeBtn";

    private static bool IsLocalPlayerSlot(UiSlotView slotView)
    {
        var uiCtx = slotView.ItemUiContext;
        var ctrl = slotView.ItemController;
        if (uiCtx == null || ctrl == null)
            return true;

        var myInvCtrl = uiCtx._inventoryController;
        if (myInvCtrl == null)
            return true;

        return ctrl.Pointer == myInvCtrl.Pointer;
    }

    public static void AttachOrUpdate(UiSlotView? slotView, Slot? slot, bool forcePanelOk)
    {
        if (slotView == null) return;

        bool shouldShow = false;
        EquipmentSlot eqSlot = default;

        if (slot != null &&
            Enum.TryParse(slot.ID, ignoreCase: false, out eqSlot) &&
            Plugin.IsSupportedSlot(eqSlot))
        {
            bool panelOk = forcePanelOk
                || slotView.GetComponentInParent<EquipmentTab>(true) != null
                || slotView.GetComponentInParent<ContainersPanel>(true) != null;

            if (panelOk && IsLocalPlayerSlot(slotView))
                shouldShow = true;
        }

        Transform targetParent = slotView.transform;
        if (slotView.TryCast<SearchableSlotView>() != null && slotView._slotPlace != null)
            targetParent = slotView._slotPlace;

        var existingTf = targetParent.Find(ButtonObjName) ?? slotView.transform.Find(ButtonObjName);
        if (!shouldShow)
        {
            if (existingTf != null)
                existingTf.gameObject.SetActive(false);
            return;
        }

        GameObject btnGo;
        GearHiderSlotButton logic;
        Image bgImg;
        Image iconImg;

        if (existingTf != null)
        {
            btnGo = existingTf.gameObject;
            if (btnGo.transform.parent != targetParent)
                btnGo.transform.SetParent(targetParent, false);
            btnGo.SetActive(true);
            btnGo.transform.SetAsLastSibling();

            logic = btnGo.GetComponent<GearHiderSlotButton>();
            bgImg = btnGo.GetComponent<Image>();
            iconImg = btnGo.transform.Find("Icon").GetComponent<Image>();
        }
        else
        {
            btnGo = new GameObject(ButtonObjName);
            var rt = btnGo.AddComponent<RectTransform>();
            rt.SetParent(targetParent, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(3f, -3f);
            rt.sizeDelta = new Vector2(19f, 19f);
            rt.SetAsLastSibling();

            bgImg = btnGo.AddComponent<Image>();
            bgImg.raycastTarget = true;

            var iconGo = new GameObject("Icon");
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.SetParent(rt, false);
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(2f, 2f);
            iconRt.offsetMax = new Vector2(-2f, -2f);

            iconImg = iconGo.AddComponent<Image>();
            iconImg.raycastTarget = false;
            iconImg.preserveAspect = true;

            var btn = btnGo.AddComponent<Button>();
            btn.transition = Selectable.Transition.ColorTint;
            btn.targetGraphic = bgImg;

            logic = btnGo.AddComponent<GearHiderSlotButton>();
            btn.onClick.AddListener((UnityAction)logic.OnClick);
        }

        logic.Bind(eqSlot, bgImg, iconImg);
    }
}