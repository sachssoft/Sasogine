namespace Sachssoft.Sasogine.ScriptingTests;

/// <summary>Reports invariant failures in the executable regression suite.</summary>
internal static class Check
{
    /// <summary>Fails the regression run when the supplied condition is false.</summary>
    /// <param name="condition">Invariant to verify.</param>
    /// <param name="message">Diagnostic for a failed invariant.</param>
    public static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    /// <summary>Verifies that an operation throws the expected exception type.</summary>
    /// <typeparam name="TException">Expected exception type.</typeparam>
    /// <param name="action">Operation to execute.</param>
    /// <returns>The observed exception.</returns>
    public static TException Throws<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException error)
        {
            return error;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }
}
