using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Sachssoft.Engine.Controls;

public sealed partial class FolderSelectorDialog
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "FolderSelectorDialog";

    /// <inheritdoc/>
    protected override bool SelectsDirectory => true;
}
