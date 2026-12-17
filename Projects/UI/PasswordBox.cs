using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A dedicated masked editor. Passwords are normal managed strings. Clipboard copy and cut are disabled.
/// </summary>
public partial class PasswordBox : TextBox
{
    /// <summary>
    /// Occurs when the password changes.
    /// </summary>
    public event EventHandler? PasswordChanged
    {
        add => TextChanged += value;
        remove => TextChanged -= value;
    }

    /// <summary>
    /// Creates a password editor.
    /// </summary>
    public PasswordBox() : base()
    {
        ConfigIsPassword = true;
        ConfigAcceptsReturn = false;
    }

    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    public string Password
    {
        get => Text;
        set => Text = value;
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "PasswordBox";

    /// <inheritdoc/>
    internal override void Prepare()
    {
        base.Prepare();
        ConfigIsPassword = true;
        ConfigAcceptsReturn = false;
    }
}
