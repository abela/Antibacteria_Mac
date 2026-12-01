using UnityEditor;

namespace AntiBacteria.Clay.EditorTools
{
    /// <summary>AntiBacteria > Clay > Menu Style: how the menu rows are drawn over the house (ClayUi.MenuStyle). Works while playing.</summary>
    public static class ClayMenuStyleMenu
    {
        private const string Plates = "AntiBacteria/Clay/Menu Style/Clay plates", Board = "AntiBacteria/Clay/Menu Style/One board",
            Outline = "AntiBacteria/Clay/Menu Style/Outlined letters", Plain = "AntiBacteria/Clay/Menu Style/Plain (as before)";

        [MenuItem(Plates, false, 60)] private static void SetPlates() => ClayUi.MenuStyle = 1;
        [MenuItem(Plates, true)] private static bool CheckPlates() { Menu.SetChecked(Plates, ClayUi.MenuStyle == 1); return true; }
        [MenuItem(Board, false, 61)] private static void SetBoard() => ClayUi.MenuStyle = 2;
        [MenuItem(Board, true)] private static bool CheckBoard() { Menu.SetChecked(Board, ClayUi.MenuStyle == 2); return true; }
        [MenuItem(Outline, false, 62)] private static void SetOutline() => ClayUi.MenuStyle = 3;
        [MenuItem(Outline, true)] private static bool CheckOutline() { Menu.SetChecked(Outline, ClayUi.MenuStyle == 3); return true; }
        [MenuItem(Plain, false, 63)] private static void SetPlain() => ClayUi.MenuStyle = 0;
        [MenuItem(Plain, true)] private static bool CheckPlain() { Menu.SetChecked(Plain, ClayUi.MenuStyle == 0); return true; }
    }
}
