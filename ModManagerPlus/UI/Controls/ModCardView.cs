using Noesis;

namespace ModManagerPlus
{
    /// <summary>
    /// Retains the controls belonging to one mod card so grid refreshes can update
    /// existing cards instead of rebuilding their complete visual trees.
    /// </summary>
    internal sealed class ModCardView
    {
        public Border Root { get; }
        public TextBox OrderInput { get; }
        public CheckBox EnabledCheckBox { get; }
        public Image Thumbnail { get; }
        public Border DllBadge { get; }
        public ScrollViewer? Description { get; }
        public MenuItem AddToActivePreset { get; }
        public MenuItem RemoveFromActivePreset { get; }
        public ModCardView(
            Border root,
            TextBox orderInput,
            CheckBox enabledCheckBox,
            Image thumbnail,
            Border dllBadge,
            ScrollViewer? description,
            MenuItem addToActivePreset,
            MenuItem removeFromActivePreset)
        {
            Root = root;
            OrderInput = orderInput;
            EnabledCheckBox = enabledCheckBox;
            Thumbnail = thumbnail;
            DllBadge = dllBadge;
            Description = description;
            AddToActivePreset = addToActivePreset;
            RemoveFromActivePreset = removeFromActivePreset;
        }
    }
}
