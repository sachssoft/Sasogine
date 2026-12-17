using Sachssoft.Engine;
using Sachssoft.Engine.Components.Definitions.Inspectors;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls.Inspection;

public sealed partial class InspectorView
{
    /// <summary>
    /// Gets or sets trailing menu visibility. Nested inspectors inherit it unless explicitly overridden.
    /// </summary>
    public bool ShowPropertyMenus
    {
        get => _showPropertyMenus;
        set
        {
            if (_localShowPropertyMenus == value)
                return;
            _localShowPropertyMenus = value;
            RefreshPropertyMenuVisibility();
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(InspectorView);

    /// <summary>
    /// Gets or sets the minimum available property-row width for placing its label beside the editor.
    /// Below this logical width the label appears above the editor. Defaults to 420 and inherits
    /// from the containing inspector unless overridden locally or through a style. Zero always uses inline labels.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative or non-finite.</exception>
    [StyleProperty(Category = "Layout")]
    public float LabelInlineMinWidth
    {
        get => _effectiveLabelInlineMinWidth;
        set
        {
            ValidateLabelInlineMinWidth(value);
            if (_labelInlineMinWidth.SetLocal(value))
                RefreshLabelLayout();
        }
    }

    /// <summary>
    /// Gets the explicit value editor factories available when fields are created.
    /// </summary>
    public InspectorEditorRegistry Editors => _editors ?? Workspace?.Registry.InspectorEditors ?? InspectorEditorRegistry.Default;
}
