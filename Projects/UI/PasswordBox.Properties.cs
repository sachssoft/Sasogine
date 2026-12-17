using System;

namespace Sachssoft.Engine.Controls;

public partial class PasswordBox
{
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
}
