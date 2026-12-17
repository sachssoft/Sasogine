using Microsoft.Xna.Framework;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public partial class Hyperlink
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(Hyperlink);

    /// <summary>Gets or sets whether the link has been activated. Changing the target resets this state.</summary>
    public bool IsVisited { get => _isVisited; set => SetNotify(ref _isVisited, value, IsVisitedArgs); }

    /// <summary>Gets or sets an optional absolute or relative URI; null provides command-only activation.</summary>
    /// <remarks>Changing the original URI text resets IsVisited. The host handles NavigateRequested.</remarks>
    public Uri? NavigateUri
    {
        get => _navigateUri;
        set
        {
            if (_navigateUri?.OriginalString == value?.OriginalString)
                return;
            _navigateUri = value;
            IsVisited = false;
            NotifyPropertyChanged(NavigateUriArgs);
        }
    }

    /// <summary>Gets the current presentation color without changing layout or control properties.</summary>
    internal Color EffectiveTextColor => !IsAvailable() ? DisabledTextColor : IsHeld ? PressedTextColor : IsPointerOver || IsFocused ? HoverTextColor : IsVisited ? VisitedTextColor : TextColor;

    /// <summary>Gets or sets the text color while the link is hovered or keyboard-focused.</summary>
    [StyleProperty(Category = "Typography")]
    public Color HoverTextColor
    {
        get => _hoverTextColor.Value;
        set
        {
            if (_hoverTextColor.SetLocal(value))
                NotifyPropertyChanged(HoverTextColorArgs);
        }
    }

    /// <summary>Gets or sets the text color while activation is held.</summary>
    [StyleProperty(Category = "Typography")]
    public Color PressedTextColor
    {
        get => _pressedTextColor.Value;
        set
        {
            if (_pressedTextColor.SetLocal(value))
                NotifyPropertyChanged(PressedTextColorArgs);
        }
    }

    /// <summary>Gets or sets whether generated text content is underlined. Defaults to true.</summary>
    [StyleProperty(Category = "Typography")]
    public bool Underline
    {
        get => _underline.Value;
        set
        {
            if (_underline.SetLocal(value))
                NotifyPropertyChanged(UnderlineArgs);
        }
    }

    /// <summary>Gets or sets the text color after activation when the link is neither hovered nor held.</summary>
    [StyleProperty(Category = "Typography")]
    public Color VisitedTextColor
    {
        get => _visitedTextColor.Value;
        set
        {
            if (_visitedTextColor.SetLocal(value))
                NotifyPropertyChanged(VisitedTextColorArgs);
        }
    }
}
