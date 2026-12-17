using Sachssoft.Engine;
using Sachssoft.Engine.Controls.Drawing;
using System;

namespace Sachssoft.Engine.Controls;

public partial class Border
{
    /// <inheritdoc/>
    internal override Bounds2 ContentBounds
    {
        get
        {
            Bounds2 bounds = base.ContentBounds;
            float x = MathF.Min(BorderThickness, bounds.Width / 2f);
            float y = MathF.Min(BorderThickness, bounds.Height / 2f);
            return new Bounds2(bounds.X + x, bounds.Y + y, bounds.Width - 2f * x, bounds.Height - 2f * y);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(Border);
}
