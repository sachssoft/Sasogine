using Microsoft.Xna.Framework;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>Arranges the message, semantic icon and response buttons within the dialog body.</summary>
internal sealed class MessageBoxLayout : ContainerControl
{
    /// <summary>Retains the message label.</summary>
    private readonly Label _message;

    /// <summary>Retains the dialog supplying the semantic icon and skin style.</summary>
    private readonly MessageBox _owner;

    /// <summary>Retains the response button panel.</summary>
    private readonly WrapPanel _buttons;

    /// <summary>Creates a layout that owns the message and response panel.</summary>
    /// <param name="owner">The message box providing the icon and skin style.</param>
    /// <param name="message">The label presenting the message body.</param>
    /// <param name="buttons">The panel hosting response buttons.</param>
    internal MessageBoxLayout(MessageBox owner, Label message, WrapPanel buttons) : base()
    {
        _owner = owner;
        _message = message;
        _buttons = buttons;
        Add(message);
        Add(buttons);
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        _message.Measure(context, new Size2(MathF.Max(0, available.Width - 48), MathF.Max(0, available.Height - 48)));
        _buttons.Measure(context, available);
        return new Size2(340, 130);
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 b)
    {
        float buttonHeight = float.Max(34, _buttons.DesiredSize.Height);
        float buttonWidth = float.Min(b.Width, _buttons.DesiredSize.Width);
        _message.Arrange(new Bounds2(b.X + 48, b.Y, MathF.Max(0, b.Width - 48), MathF.Max(0, b.Height - buttonHeight - 12)), true);
        _buttons.Arrange(new Bounds2(b.Right - buttonWidth, b.Bottom - buttonHeight, buttonWidth, buttonHeight), true);
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        string state = _owner.Icon switch
        {
            MessageBoxIcon.Warning => "Warning",
            MessageBoxIcon.Error => "Error",
            MessageBoxIcon.Question => "Question",
            _ => "Information"
        };
        var bounds = new Bounds2(0, 4, 32, 32);
        if (context.DrawSkinPart(_owner, "MessageGlyph", bounds, state))
            return;

        string region = _owner.Icon switch
        {
            MessageBoxIcon.Warning => "message_warning",
            MessageBoxIcon.Error => "message_error",
            MessageBoxIcon.Question => "message_question",
            _ => "message_information"
        };

        if (!context.DrawSkinRegion(region, bounds))
            DrawFallbackIcon(context, bounds, _owner.Icon);
    }

    /// <summary>Draws a semantic icon when neither a skin part nor a registered region is available.</summary>
    /// <param name="context">The active drawing context.</param>
    /// <param name="bounds">The icon rectangle in local coordinates.</param>
    /// <param name="icon">The semantic meaning of the icon.</param>
    private static void DrawFallbackIcon(ControlDrawContext context, Bounds2 bounds, MessageBoxIcon icon)
    {
        Color background = icon switch
        {
            MessageBoxIcon.Warning => new Color(153, 94, 12),
            MessageBoxIcon.Error => new Color(183, 47, 47),
            MessageBoxIcon.Question => new Color(89, 84, 150),
            _ => new Color(33, 99, 167)
        };

        context.FillRectangle(bounds, background);
        float x = bounds.X;
        float y = bounds.Y;

        void Line(float x1, float y1, float x2, float y2) =>
            context.DrawLine(new Vector2(x + x1, y + y1), new Vector2(x + x2, y + y2), Color.White, 2.5f);

        void Dot(float top) => context.FillRectangle(new Bounds2(x + 14.5f, y + top, 3, 3), Color.White);

        switch (icon)
        {
            case MessageBoxIcon.Warning:
                Line(16, 7, 16, 20);
                Dot(24);
                break;
            case MessageBoxIcon.Error:
                Line(9, 9, 23, 23);
                Line(23, 9, 9, 23);
                break;
            case MessageBoxIcon.Question:
                Line(10, 11, 12, 8);
                Line(12, 8, 20, 8);
                Line(20, 8, 23, 12);
                Line(23, 12, 20, 16);
                Line(20, 16, 16, 19);
                Line(16, 19, 16, 21);
                Dot(25);
                break;
            default:
                Dot(6);
                Line(16, 13, 16, 25);
                break;
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
    }
}
