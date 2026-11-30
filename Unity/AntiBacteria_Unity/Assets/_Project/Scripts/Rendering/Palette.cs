using UnityEngine;

namespace AntiBacteria.Rendering
{
    /// <summary>
    /// One of the game's three-colour palettes (Docs/ArtDirection/StyleGuide.md).
    /// Every sprite is authored in index colours and recoloured from the active palette.
    /// </summary>
    [CreateAssetMenu(menuName = "AntiBacteria/Palette", fileName = "Palette")]
    public class Palette : ScriptableObject
    {
        [Tooltip("Name shown in the settings / palette picker.")]
        public string displayName = "Classic";

        [Tooltip("Index 0: the microscope field.")]
        public Color background = new Color32(0x0b, 0x0b, 0x10, 0xff);

        [Tooltip("Index 1: player, shots, enemy bodies, walls, neutral effects.")]
        public Color foreground = new Color32(0xf2, 0xf2, 0xf2, 0xff);

        [Tooltip("Index 2: danger and reward - enemy cores, enemy bullets, vitamins, hearts.")]
        public Color accent = new Color32(0xff, 0x3b, 0x3b, 0xff);

        [Tooltip("Readable for red-green colour blindness (offered in accessibility options).")]
        public bool colourBlindSafe;

        [Header("Lit style: panels")]
        [Tooltip("Fill of UI panels, cards and pills.")]
        public Color panel = new Color32(0x12, 0x1a, 0x2e, 0xff);
        [Tooltip("Border of UI panels and cards.")]
        public Color panelEdge = new Color32(0x3d, 0x4f, 0x7a, 0xff);

        [Tooltip("The arena wall and its cilia (the lit style draws them in this instead of the foreground).")]
        public Color membrane = new Color32(0x3d, 0x55, 0x90, 0xff);
        [Tooltip("Floor decoration (microbes, specks) and the counting grid on the floor.")]
        public Color floorDetail = new Color32(0x1a, 0x26, 0x44, 0xff);

        [Header("Lit style: rarity (perk cards, perk slots)")]
        public Color rare = new Color32(0x8f, 0xa4, 0xff, 0xff);
        public Color epic = new Color32(0xe4, 0x5a, 0xa0, 0xff);
        public Color legendary = new Color32(0xf0, 0xb8, 0x4a, 0xff);

        [Header("Lit style: light")]
        [Tooltip("Global 2D light colour (how creatures look away from the lamp).")]
        public Color ambient = new Color32(0xb9, 0xc8, 0xe8, 0xff);
        [Range(0f, 2f)] public float ambientIntensity = 0.62f;
        [Tooltip("The lamp that follows the player.")]
        public Color lamp = new Color32(0x9c, 0xc0, 0xff, 0xff);
        [Range(0f, 2f)] public float lampIntensity = 0.9f;
        [Tooltip("The pool of light on the floor around the player (alpha = strength).")]
        public Color lampPool = new Color(0.10f, 0.22f, 0.50f, 0.55f);

        public Color Get(PaletteRole role)
        {
            switch (role)
            {
                case PaletteRole.Background: return background;
                case PaletteRole.Accent: return accent;
                case PaletteRole.Panel: return panel;
                case PaletteRole.PanelEdge: return panelEdge;
                case PaletteRole.Rare: return rare;
                case PaletteRole.Epic: return epic;
                case PaletteRole.Legendary: return legendary;
                default: return foreground;
            }
        }
    }

    public enum PaletteRole
    {
        Background = 0,
        Foreground = 1,
        Accent = 2,
        Panel = 3,
        PanelEdge = 4,
        Rare = 5,
        Epic = 6,
        Legendary = 7,
    }
}
