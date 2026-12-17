namespace Sachssoft.Engine.Controls;

public abstract partial class HeaderContentControl
{
    /// <summary>Gets or sets header data. Controls are presented directly; other values use their text representation.</summary>
    /// <remarks>Null removes the presented header content. Reassign an object to refresh its text representation.</remarks>
    public object? HeaderContent
    {
        get => _headerHost.Content;
        set
        {
            VerifyTreeMutation();
            for (Control? ancestor = this; ancestor is not null; ancestor = ancestor.Parent)
                if (ReferenceEquals(ancestor, value))
                    throw new InvalidOperationException("Header content cannot contain its owner or an ancestor.");
            _headerHost.Content = value;
        }
    }

    /// <summary>Gets the control presenting the header data, or null for empty header data.</summary>
    public Control? HeaderContentPresenter => _headerHost.ContentPresenter;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "HeaderContentControl";

    /// <summary>Gets the persistent host presenting the header data.</summary>
    protected ContentControl HeaderHost => _headerHost;
}
