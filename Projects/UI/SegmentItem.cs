namespace Sachssoft.Engine.Controls;

/// <summary>Displays the content of a default segment with skin-aware selection and pointer feedback.</summary>
internal sealed class SegmentItem : ContentControl
{
    /// <summary>Creates a default presenter for an item.</summary>
    /// <param name="item">The data to display.</param>
    internal SegmentItem(object? item)
    {
        Content = item;
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "SegmentedControl.Segment";

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        bool pressed = Parent?.Parent is SegmentedControl strip && strip.IsSegmentPressed(this) && IsPointerOver;
        bool available = IsAvailable();
        string state = !available ? (IsItemSelected ? "Checked.Disabled" : "Unchecked.Disabled") :
            pressed ? (IsItemSelected ? "Checked.Pressed" : "Unchecked.Pressed") :
            IsPointerOver ? (IsItemSelected ? "Checked.Hover" : "Unchecked.Hover") :
            IsItemSelected ? "Checked.Normal" : "Unchecked.Normal";
        if (!context.DrawSkinPart(this, "Background", LocalBounds, state))
            context.FillRectangle(LocalBounds, !available ? DisabledBackground : IsItemSelected || pressed ? PressedBackground : IsPointerOver ? HoverBackground : Background);
    }
}
