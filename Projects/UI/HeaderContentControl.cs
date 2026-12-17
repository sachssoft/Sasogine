using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>Provides shared header and body content presentation independently of header placement.</summary>
/// <remarks>HeaderContent is the only assignable header value. Its host is retained for the control's lifetime;
/// HeaderContentPresenter exposes the actual presented control without exposing a replaceable host slot.</remarks>
public abstract partial class HeaderContentControl : ContentControl
{
    /// <summary>Identifies changes to HeaderContent.</summary>
    private static readonly PropertyChangedEventArgs HeaderContentArgs = new(nameof(HeaderContent));

    /// <summary>Identifies changes to HeaderContentPresenter.</summary>
    private static readonly PropertyChangedEventArgs HeaderPresenterArgs = new(nameof(HeaderContentPresenter));

    /// <summary>Retains the header host for the lifetime of the control.</summary>
    private readonly ContentControl _headerHost;

    /// <summary>Creates a header-bearing control with a persistent header host.</summary>
    /// <param name="headerHost">The host presenting header content; its layout ownership is determined by the derived control.</param>
    /// <exception cref="ArgumentNullException">The header host is null.</exception>
    protected HeaderContentControl(ContentControl headerHost)
    {
        ArgumentNullException.ThrowIfNull(headerHost);
        _headerHost = headerHost;
        _headerHost.PropertyChanged += OnHeaderPropertyChanged;
    }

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

    /// <summary>Called after the header host's source content changes.</summary>
    protected virtual void OnHeaderContentChanged()
    {
    }

    /// <summary>Updates the presented header and notifies listeners when its content changes.</summary>
    /// <param name="sender">The header content host raising the event.</param>
    /// <param name="notification">The changed property notification.</param>
    private void OnHeaderPropertyChanged(object? sender, PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName == nameof(Content))
        {
            OnHeaderContentChanged();
            NotifyPropertyChanged(HeaderContentArgs);
        }
        else if (notification.PropertyName == nameof(ContentPresenter))
            NotifyPropertyChanged(HeaderPresenterArgs);
    }

    /// <inheritdoc/>
    public override void Remove(Control child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (ReferenceEquals(_headerHost, child) || ReferenceEquals(HeaderContentPresenter, child))
            HeaderContent = null;
        else
            base.Remove(child);
    }

    /// <inheritdoc/>
    public override void Clear()
    {
        base.Clear();
        HeaderContent = null;
    }
}
