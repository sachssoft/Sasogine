using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Sachssoft.Engine.Controls;

public sealed partial class OpenFileDialog
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "OpenFileDialog";

    /// <inheritdoc/>
    protected override bool SelectsDirectory => false;
}
