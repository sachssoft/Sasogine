using Microsoft.Xna.Framework;
using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls;

/// <summary>Displays an inline informational message with a severity indicator.</summary>
public sealed class InfoBar : TextBlock
{
    private InfoBarSeverity _severity;
    private string _title = string.Empty;
    private string _message = string.Empty;

    /// <summary>Creates a wrapping, non-interactive inline message.</summary>
    public InfoBar()
    {
        WrapText = true;
        TextHorizontalAlignment = LayoutAlignment.Start;
        Padding = new Insets2(12);
        IsFocusable = false;
        IsHitTestVisible = false;
    }

    /// <summary>Gets or sets the severity of the message.</summary>
    public InfoBarSeverity Severity
    {
        get => _severity;
        set { _severity = value; InvalidateVisual(); }
    }

    /// <summary>Gets or sets the optional heading.</summary>
    public string Title
    {
        get => _title;
        set { _title = value ?? string.Empty; RefreshText(); }
    }

    /// <summary>Gets or sets the message body.</summary>
    public string Message
    {
        get => _message;
        set { _message = value ?? string.Empty; RefreshText(); }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "InfoBar";

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        var area = new Bounds2(0, 0, Bounds.Width, Bounds.Height);
        Color accent = Severity switch
        {
            InfoBarSeverity.Success => new Color(65, 160, 90),
            InfoBarSeverity.Warning => new Color(210, 155, 50),
            InfoBarSeverity.Error => new Color(200, 70, 70),
            _ => new Color(65, 145, 200)
        };
        if (!context.DrawSkinPart(this, "InfoBar" + Severity, area))
        {
            context.FillRectangle(area, new Color(35, 40, 48));
            context.FillRectangle(new Bounds2(0, 0, 4, area.Height), accent);
        }
        DrawText(context);
    }

    private void RefreshText() => Text = string.IsNullOrEmpty(Title) ? Message : Title + "\n" + Message;
}

