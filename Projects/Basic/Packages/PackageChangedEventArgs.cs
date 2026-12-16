using System;

namespace Sachssoft.Engine.Packages;

/// <summary>Provides the previous and requested active package references for a package context change.</summary>
/// <typeparam name="TPackage">The application-specific package reference type.</typeparam>
public sealed class PackageChangedEventArgs<TPackage> : EventArgs where TPackage : class
{
    /// <summary>Initializes the data for a package context change.</summary>
    /// <param name="oldPackage">The previously active package, or null if none was active.</param>
    /// <param name="newPackage">The requested active package, or null to clear the context.</param>
    public PackageChangedEventArgs(TPackage? oldPackage, TPackage? newPackage)
    {
        OldPackage = oldPackage;
        NewPackage = newPackage;
    }

    /// <summary>Gets the previously active package, or null if none was active.</summary>
    public TPackage? OldPackage { get; }

    /// <summary>Gets the requested active package, or null if the context is being cleared.</summary>
    public TPackage? NewPackage { get; }
}
