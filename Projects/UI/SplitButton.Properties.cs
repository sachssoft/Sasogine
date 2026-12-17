
using System;
using System.ComponentModel;
using System.Windows.Input;

namespace Sachssoft.Engine.Controls;

public partial class SplitButton
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "SplitButton";

    /// <summary>
    /// Gets the primary button responsible for normal activation
    /// and command execution.
    /// </summary>
    /// <remarks>
    /// Provides access to the primary button's Clicked event,
    /// IsPressed state, and other inherited button properties.
    /// </remarks>
    public Button PrimaryButton => _primary;

    /// <summary>
    /// Gets the secondary button responsible for opening the dropdown menu.
    /// </summary>
    /// <remarks>
    /// The dropdown button operates independently of the primary
    /// command's CanExecute state.
    /// </remarks>
    public DropDownButton DropDown => _arrow;

    /// <summary>
    /// Gets or sets the content displayed by the primary button.
    /// </summary>
    public object? Content
    {
        get => _primary.Content;
        set => _primary.Content = value;
    }

    /// <summary>
    /// Gets the control presenting the primary button's content.
    /// </summary>
    public Control? ContentPresenter => _primary.ContentPresenter;

    /// <summary>
    /// Gets or sets the command executed by the primary button.
    /// </summary>
    /// <remarks>
    /// The command is executed after the primary button's Clicked event.
    /// Its CanExecute result affects only the primary button,
    /// not the dropdown button.
    /// </remarks>
    public ICommand? Command
    {
        get => _primary.Command;
        set => _primary.Command = value;
    }

    /// <summary>
    /// Gets or sets the parameter passed to the primary command.
    /// </summary>
    /// <remarks>
    /// The parameter is used by the primary button when evaluating
    /// CanExecute and executing the command.
    /// </remarks>
    public object? CommandParameter
    {
        get => _primary.CommandParameter;
        set => _primary.CommandParameter = value;
    }

    /// <summary>
    /// Gets or sets the context menu opened by the dropdown button.
    /// </summary>
    /// <remarks>
    /// The menu belongs to the dropdown button and is independent
    /// of the primary button's command.
    /// </remarks>
    public ContextMenu? Menu
    {
        get => _arrow.Menu;
        set => _arrow.Menu = value;
    }
}
