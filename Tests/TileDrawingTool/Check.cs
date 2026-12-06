namespace Sachssoft.Sasogine.TileDrawingToolTests;

/// <summary>Reports invariant failures in the executable regression suite.</summary>
internal static class Check
{
    /// <summary>Fails the regression run when the supplied condition is false.</summary>
    /// <param name="condition">The invariant to verify.</param>
    /// <param name="message">The diagnostic for a failed invariant.</param>
    public static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
