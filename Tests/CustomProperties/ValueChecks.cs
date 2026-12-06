using Sachssoft.Engine.Properties;

namespace Sachssoft.Sasogine.CustomPropertyTests;

/// <summary>Checks independent mutable values and restricted script access.</summary>
internal static class ValueChecks
{
    /// <summary>Exercises nested list copies, invalid assignments, and collection snapshots.</summary>
    internal static void Run()
    {
        var integer = CustomPropertyType.Create<int>("Integer");
        var array = CustomPropertyType.CreateArray<int>("IntegerArray", integer);
        var list = CustomPropertyType.CreateList<int[]>("ArrayList", array);
        var original = new List<int[]> { new[] { 1, 2 } };
        var definition = new CustomPropertyDefinition("Nested", list, original);
        original[0][0] = 50;
        var properties = new CustomPropertyCollection();
        var property = properties.Add(definition);
        Require(((List<int[]>)property.Value)[0][0] == 1, "Definition retained the caller's array.");

        var returned = (List<int[]>)property.Value;
        returned[0][0] = 75;
        Require(((List<int[]>)property.Value)[0][0] == 1, "Reading leaked an inner array.");

        property.Value = new List<int[]> { new[] { 3, 4 } };
        var clone = properties.Clone();
        property.Value = new List<int[]> { new[] { 5, 6 } };
        Require(((List<int[]>)clone["Nested"].Value)[0][0] == 3, "Collection clone shared nested state.");
        property.ResetValue();
        Require(((List<int[]>)property.Value)[0][0] == 1, "Reset did not restore an independent default.");

        bool rejected = false;

        try
        {
            property.Value = new[] { 9 };
        }
        catch (ArgumentException)
        {
            rejected = true;
        }

        Require(rejected && ((List<int[]>)property.Value)[0][0] == 1, "Invalid assignment changed stored data.");
        var registry = new CustomPropertyRegistry(false);
        registry.Register(integer);
        rejected = false;

        try
        {
            registry.Register(integer);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }

        Require(rejected && registry.Get("Integer") == integer, "Duplicate registration changed the registry.");
        Console.WriteLine("Nested custom property value checks passed.");
    }

    /// <summary>Rejects a failed ownership or validation invariant.</summary>
    /// <param name="condition">The invariant result.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
