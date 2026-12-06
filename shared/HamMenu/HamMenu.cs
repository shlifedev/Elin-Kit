namespace HamShared {
    // The submenu every Ham mod shares in the menu the game opens with Esc. Each mod compiles this
    // file into its own DLL, so the mods meet in one submenu by its label and not through a common
    // object: the first mod to reach the menu makes the submenu and the others find it.
    internal static class HamMenu {
        internal const string Label = "Ham";

        // The name under which the game creates its system menu (UIContextMenuManager.Create).
        internal const string SystemMenu = "ContextSystem";

        internal static UIContextMenu In(UIContextMenu systemMenu) { return Child(systemMenu, Label); }

        // The submenu of this menu with this label, made when it is missing.
        internal static UIContextMenu Child(UIContextMenu menu, string label) {
            foreach (var popper in menu.GetComponentsInChildren<UIContextMenuPopper>(true))
                if (popper.id == label && ReferenceEquals(popper.parent, menu) && popper.menu) return popper.menu;
            var child = menu.AddChild(label);
            // The game looks the label up as a text id. Ours is a name and stays as written.
            if (child.popper && child.popper.textName) child.popper.textName.text = label;
            return child;
        }

        // Closes this menu and every menu above it, up to the system menu. A button of the game
        // closes its own menu and the one above it, which leaves the rest open under a dialog or
        // a window the button opens.
        internal static void CloseAll(UIContextMenu menu) {
            while (menu) {
                var above = menu.popper ? menu.popper.parent : null;
                menu.Hide();
                menu = above;
            }
        }
    }
}
