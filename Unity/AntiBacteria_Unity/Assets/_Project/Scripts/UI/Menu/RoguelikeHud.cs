using System.Collections.Generic;
using AntiBacteria.Core;
using AntiBacteria.Gameplay.Roguelike;
using AntiBacteria.Rendering;
using UnityEngine;
using UnityEngine.UI;

namespace AntiBacteria.UI.Menu
{
    /// <summary>
    /// Roguelike HUD on the menu canvas: "LV 3" and the XP bar at the bottom centre, the perks taken (icon
    /// + rank pips) along the bottom left, and "ROOM CLEAR!" / "Go through the gate" when a room is done.
    /// Pinned to the screen edges like the HUD, not to the 320x180 menu layout.
    /// </summary>
    public class RoguelikeHud : MonoBehaviour
    {
        private const float BarW = 26f, PillW = 46f;
        private const float Box = 9f, BoxStep = 10f;

        private UISkin skin;
        private RectTransform top, perksRow;
        private LiveText levelLabel, clearTitle, clearHint;
        private Image barFill;
        private readonly List<GameObject> perkIcons = new List<GameObject>();
        private float clearLeft, flashLeft;
        private PaletteGraphic barTint;
        private const int PerColumn = 12;

        public static RoguelikeHud Create(UISkin skin, RectTransform root)
        {
            var go = new GameObject("RoguelikeHud", typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.transform.SetAsFirstSibling(); // under every menu
            var h = go.AddComponent<RoguelikeHud>();
            h.skin = skin;

            // LV + XP bar, top right under the vitamins (the whole arena is on screen, the HUD lives in the margins).
            h.top = UIFactory.Rect(rt, "XpBar", 0f, 0f, PillW, 8f, new Vector2(1f, 1f));
            UIFactory.Pill(skin, h.top, "Backing", 0f, 0f, PillW, 8f);
            h.levelLabel = LiveText.Create(skin, h.top, "Level", 3f, -4f, () => Loc.Get(WordIDs.Lv) + " " + RoguelikeRun.Level,
                TMPro.HorizontalAlignmentOptions.Left, role: PaletteRole.Accent);
            UIFactory.Image(h.top, "BarBack", skin.pixel, PillW - BarW - 3f, 3.5f, BarW, 1f, PaletteRole.PanelEdge);
            h.barFill = UIFactory.Image(h.top, "Fill", skin.pixel, PillW - BarW - 3f, 3.5f, 1f, 1f, PaletteRole.Accent);
            PinToScreenCorner.Pin(h.top, new Vector2(1f, 1f), new Vector2(4f, 11f));
            h.barTint = h.barFill.GetComponent<PaletteGraphic>();

            // Perks taken: a column of rarity-edged boxes on the right, under the XP bar.
            h.perksRow = UIFactory.Rect(rt, "Perks", 0f, 0f, 60f, 140f, new Vector2(1f, 1f));
            PinToScreenCorner.Pin(h.perksRow, new Vector2(1f, 1f), new Vector2(4f, 22f));

            // Above the player (the camera keeps them in the middle of the screen).
            h.clearTitle = LiveText.Create(skin, rt, "RoomClear", 160f, 34f, () => Loc.Get(WordIDs.RoomClear).ToUpperInvariant(),
                scale: 2, role: PaletteRole.Accent, maxWidth: 300f);
            h.clearHint = LiveText.Create(skin, rt, "GateHint", 160f, 58f, () => Loc.Get(WordIDs.GoThroughGate));
            h.clearTitle.gameObject.SetActive(false);
            h.clearHint.gameObject.SetActive(false);

            RoguelikeRun.Changed += h.Redraw;
            RoguelikeRoom.RoomCleared += h.OnRoomCleared;
            XpOrb.PickedUp += h.OnOrb;
            h.Redraw();
            return h;
        }

        private void OnDestroy()
        {
            RoguelikeRun.Changed -= Redraw;
            RoguelikeRoom.RoomCleared -= OnRoomCleared;
            XpOrb.PickedUp -= OnOrb;
        }

        /// <summary>An XP orb landed: the bar flashes white for a moment.</summary>
        private void OnOrb() => flashLeft = 0.12f;

        private void OnRoomCleared()
        {
            clearLeft = 2.5f;
            clearTitle.gameObject.SetActive(true);
            clearHint.gameObject.SetActive(true);
            clearTitle.Refresh();
            clearHint.Refresh();
        }

        private void Update()
        {
            if (barTint != null)
            {
                if (flashLeft > 0f) flashLeft -= Time.unscaledDeltaTime;
                barTint.Set(flashLeft > 0f ? PaletteRole.Foreground : PaletteRole.Accent, false);
            }
            if (clearLeft <= 0f) return;
            clearLeft -= Time.unscaledDeltaTime;
            bool show = clearLeft > 0f;
            clearTitle.gameObject.SetActive(show);
            clearHint.gameObject.SetActive(show);
        }

        public void Redraw()
        {
            levelLabel.Refresh();
            float w = UIFactory.Snap(BarW * RoguelikeRun.Xp01);
            barFill.enabled = w >= 0.5f;
            barFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0.5f, w), 1f);

            foreach (GameObject g in perkIcons) Destroy(g);
            perkIcons.Clear();
            int n = 0;
            foreach (PerkInfo p in Perks.All)
            {
                int r = RoguelikeRun.Rank(p.id);
                if (r == 0) continue;
                // A column down the right edge; when it is full the next column goes to its left.
                float x = 60f - Box - (n / PerColumn) * BoxStep, y = (n % PerColumn) * BoxStep;
                n++;
                var holder = UIFactory.Rect(perksRow, "Perk" + p.id, x, y, Box, Box, new Vector2(0f, 1f));
                UIFactory.Pill(skin, holder, "Box", 0f, 0f, Box, Box, PaletteRole.Panel, PerkCards.RarityRole(p.rarity));
                // the 9 px icon at world pixel size (half a unit per pixel), then the rank as dots under it
                RectTransform iconRt = UIFactory.Rect(holder, "Icon", 2.5f, 1.5f, 4.5f, 4.5f, new Vector2(0f, 1f));
                var icon = iconRt.gameObject.AddComponent<Image>();
                icon.sprite = PerkIcons.Get(p.id);
                icon.material = skin.paletteMaterial;
                icon.raycastTarget = false;
                for (int i = 0; i < r; i++) UIFactory.Image(holder, "Pip", skin.pixel, 2.5f + i * 1f, 7f, 0.5f, 0.5f, PaletteRole.Accent);
                perkIcons.Add(holder.gameObject);
            }
        }
    }
}
