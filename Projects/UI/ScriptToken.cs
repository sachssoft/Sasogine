using Sachssoft.Engine.Controls.Brushes;

namespace Sachssoft.Engine.Controls;
/// <summary>
/// A cached line fragment with a premeasured horizontal offset.
/// </summary>
public readonly record struct ScriptToken(int Line, int Start, string Text, ScriptTokenKind Kind, float Offset)
{
    /// <summary>
    /// Gets an optional highlighter foreground brush overriding the editor palette.
    /// </summary>
    public Brush? Foreground { get; init; }
}
