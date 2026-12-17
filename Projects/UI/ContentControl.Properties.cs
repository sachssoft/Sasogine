namespace Sachssoft.Engine.Controls;

public partial class ContentControl
{
    /// <summary>
    /// Gets or sets the source content. Controls are presented directly; other values are converted to text when assigned.
    /// </summary>
    /// <remarks>Reassign an object to refresh its text representation. Null removes the presenter.</remarks>
    public object? Content
    {
        get => _storedContent;
        set
        {
            VerifyTreeMutation();
            // Convert before changing state: a failing ToString must preserve the existing content.
            string? text = value is null or Control ? null : value as string ?? value.ToString() ?? string.Empty;
            TextBlock? textPresenter = text is null ? null : _textPresenter ?? CreateTextPresenter(text);
            Control? next = value as Control ?? textPresenter;

            if (!ReferenceEquals(next, _contentPresenter) && next is not null)
                ValidateChild(next);
            bool changed = !ReferenceEquals(_storedContent, value);
            _storedContent = value;
            _textPresenter = textPresenter;
            SetOwnedControl(ref _contentPresenter, next, ContentPresenterChangedArgs, ShowsContent);

            if (textPresenter is not null)
                textPresenter.Text = text!;

            if (changed)
                NotifyPropertyChanged(ContentStorageArgs);
        }
    }

    /// <summary>
    /// Gets the actual child presenting the content, or null when content is null.
    /// </summary>
    public Control? ContentPresenter => _contentPresenter;

    /// <summary>
    /// Gets or sets horizontal content alignment.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public LayoutAlignment ContentHorizontalAlignment
    {
        get => ConfigContentHorizontalAlignment;
        set => ConfigContentHorizontalAlignment = value;
    }

    /// <summary>
    /// Gets or sets vertical content alignment.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public LayoutAlignment ContentVerticalAlignment
    {
        get => ConfigContentVerticalAlignment;
        set => ConfigContentVerticalAlignment = value;
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ContentControl";

    /// <summary>Gets whether owned content participates in layout and traversal. Hidden content retains its parent.</summary>
    protected virtual bool ShowsContent => true;

    /// <summary>Gets or sets the effective horizontal content alignment and notifies listeners when it changes.</summary>
    internal LayoutAlignment ConfigContentHorizontalAlignment
    {
        get => _styleContentHorizontalAlignment.Value;
        set
        {
            if (_styleContentHorizontalAlignment.SetLocal(value))
                NotifyPropertyChanged(ContentHorizontalAlignmentChangedArgs);
        }
    }

    /// <summary>Gets or sets the effective vertical content alignment and notifies listeners when it changes.</summary>
    internal LayoutAlignment ConfigContentVerticalAlignment
    {
        get => _styleContentVerticalAlignment.Value;
        set
        {
            if (_styleContentVerticalAlignment.SetLocal(value))
                NotifyPropertyChanged(ContentVerticalAlignmentChangedArgs);
        }
    }
}
