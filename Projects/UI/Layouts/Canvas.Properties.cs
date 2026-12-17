using System.ComponentModel;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Components.Tools;
using Sachssoft.Engine.Input;

namespace Sachssoft.Engine.Controls.Layouts;

public partial class Canvas
{
    /// <summary>Gets or sets the selected direct child. Null clears the selection.</summary>
    public CanvasItem? SelectedItem
    {
        get => _selectedItem;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(value, _selectedItem))
                return;
            if (value is not null && !ReferenceEquals(value.Parent, this))
                throw new InvalidOperationException("Only a direct child of this canvas can be selected.");
            FinishGesture(true);
            SetNotify(ref _selectedItem, value, SelectedItemArgs);
        }
    }

    /// <summary>Gets or sets whether selecting and transforming items through input is enabled.</summary>
    public bool IsEditingEnabled
    {
        get => _isEditingEnabled;
        set
        {
            VerifyTreeMutation();
            if (!SetNotify(ref _isEditingEnabled, value, IsEditingEnabledArgs))
                return;
            if (!value)
                FinishGesture(true);
        }
    }

    /// <inheritdoc/>
    protected override string? DefaultStyleName => null;

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;
}
