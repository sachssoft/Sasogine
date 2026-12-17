using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sachssoft.Engine.Controls;

public partial class TextBox
{
    /// <summary>
    /// Gets or sets the text alignment. Aligns each text line within the available content width.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The alignment is not Start, Center or End.</exception>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment TextHorizontalAlignment
    {
        get => _styleTextHorizontalAlignment.Value;
        set
        {
            VerifyTreeMutation();

            if (value is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleTextHorizontalAlignment.SetLocal(value))
                NotifyPropertyChanged(TextHorizontalAlignmentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the text alignment. Aligns the text block vertically. The default is centered for single-line and top-aligned for multiline editors.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The alignment is not Start, Center or End.</exception>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment TextVerticalAlignment
    {
        get => _styleTextVerticalAlignment.Value ?? (AcceptsReturn ? LayoutAlignment.Start : LayoutAlignment.Center);
        set
        {
            VerifyTreeMutation();

            if (value is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleTextVerticalAlignment.SetLocal(value))
                NotifyPropertyChanged(TextVerticalAlignmentChangedArgs);
        }
    }

    /// <inheritdoc/>
    protected override string FocusVisualState => HasError ? "Focused.Invalid" : "Focused";

    /// <inheritdoc/>
    protected override string DefaultStyleName => "TextBox";

    /// <summary>
    /// Gets or replaces the text, enforcing the configured maximum length.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string Text
    {
        get => ConfigText;
        set => ReplaceAll(value, false);
    }

    /// <summary>
    /// Gets or sets whether user editing is disabled.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsReadOnly
    {
        get => ConfigIsReadOnly;
        set => ConfigIsReadOnly = value;
    }

    /// <summary>
    /// Gets or sets whether the editor accepts line breaks from user input.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool AcceptsReturn
    {
        get => ConfigAcceptsReturn;
        set => ConfigAcceptsReturn = value;
    }

    /// <summary>
    /// Gets or sets whether user input may include tab characters.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool AcceptsTab
    {
        get => ConfigAcceptsTab;
        set => ConfigAcceptsTab = value;
    }

    /// <summary>
    /// Gets or sets whether text is visually masked; masking does not encrypt the stored string.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool IsPassword
    {
        get => ConfigIsPassword;
        set => ConfigIsPassword = value;
    }

    /// <summary>
    /// Gets or sets whether the editor displays its invalid state.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public bool HasError
    {
        get => ConfigHasError;
        set => ConfigHasError = value;
    }

    /// <summary>
    /// Gets or sets the hint displayed when the text is empty.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string Placeholder
    {
        get => ConfigPlaceholder;
        set => ConfigPlaceholder = value;
    }

    /// <summary>
    /// Gets or sets the maximum UTF-16 text length; defaults to 32767.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0, Step = 1)]
    public int MaxLength
    {
        get => ConfigMaxLength;
        set => ConfigMaxLength = value;
    }

    /// <summary>
    /// Gets the current caret index in the text.
    /// </summary>
    public int CaretIndex => _caret;

    /// <summary>
    /// Gets the first index of the selected text.
    /// </summary>
    public int SelectionStart => Math.Min(_caret, _anchor);

    /// <summary>
    /// Gets the length of the selected text in UTF-16 code units.
    /// </summary>
    public int SelectionLength => Math.Abs(_caret - _anchor);

    /// <summary>
    /// Gets the current selected substring, or an empty string when no text is selected.
    /// </summary>
    public string SelectedText => Text.Substring(SelectionStart, SelectionLength);

    /// <summary>Gets or sets the text stored in the style property.</summary>
    internal string ConfigText
    {
        get => _styleText.Value;
        set
        {
            if (_styleText.SetLocal(value))
                NotifyPropertyChanged(TextChangedArgs);
        }
    }

    /// <summary>Gets or sets the is read only stored in the style property.</summary>
    internal bool ConfigIsReadOnly
    {
        get => _styleIsReadOnly.Value;
        set
        {
            if (_styleIsReadOnly.SetLocal(value))
                NotifyPropertyChanged(IsReadOnlyChangedArgs);
        }
    }

    /// <summary>Gets or sets the accepts return stored in the style property.</summary>
    internal bool ConfigAcceptsReturn
    {
        get => _styleAcceptsReturn.Value;
        set
        {
            if (_styleAcceptsReturn.SetLocal(value))
                NotifyPropertyChanged(AcceptsReturnChangedArgs);
        }
    }

    /// <summary>Gets or sets the accepts tab stored in the style property.</summary>
    internal bool ConfigAcceptsTab
    {
        get => _styleAcceptsTab.Value;
        set
        {
            if (_styleAcceptsTab.SetLocal(value))
                NotifyPropertyChanged(AcceptsTabChangedArgs);
        }
    }

    /// <summary>Gets or sets the is password stored in the style property.</summary>
    internal bool ConfigIsPassword
    {
        get => _styleIsPassword.Value;
        set
        {
            if (_styleIsPassword.SetLocal(value))
                NotifyPropertyChanged(IsPasswordChangedArgs);
        }
    }

    /// <summary>Gets or sets the max length stored in the style property.</summary>
    internal int ConfigMaxLength
    {
        get => _styleMaxLength.Value;
        set
        {
            if (_styleMaxLength.SetLocal(value))
                NotifyPropertyChanged(MaxLengthChangedArgs);
        }
    }

    /// <summary>Gets or sets the placeholder stored in the style property.</summary>
    internal string ConfigPlaceholder
    {
        get => _stylePlaceholder.Value;
        set
        {
            if (_stylePlaceholder.SetLocal(value))
                NotifyPropertyChanged(PlaceholderChangedArgs);
        }
    }

    /// <summary>Gets or sets the has error stored in the style property.</summary>
    internal bool ConfigHasError
    {
        get => _styleHasError.Value;
        set
        {
            if (_styleHasError.SetLocal(value))
                NotifyPropertyChanged(HasErrorChangedArgs);
        }
    }
}
