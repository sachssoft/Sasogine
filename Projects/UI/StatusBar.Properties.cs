using Sachssoft.Engine;
using System;

namespace Sachssoft.Engine.Controls;

public partial class StatusBar
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(StatusBar);

    /// <inheritdoc/>
    protected override bool DrawsDecoration => true;
}
