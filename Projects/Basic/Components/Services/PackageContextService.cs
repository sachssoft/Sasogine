using Sachssoft.Engine.Packages;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Components.Services
{
    /// <summary>
    /// Manages the current package context and notifies listeners when
    /// the active package changes.
    /// </summary>
    /// <typeparam name="TPackage">The application-specific package reference type.</typeparam>
    public class PackageContextService<TPackage> : IComponentService
        where TPackage : class
    {
        /// <summary>
        /// Occurs before the active package changes.
        /// </summary>
        public event EventHandler<PackageChangedEventArgs<TPackage>>? PackageChanging;

        /// <summary>
        /// Occurs after the active package has changed.
        /// </summary>
        public event EventHandler<PackageChangedEventArgs<TPackage>>? PackageChanged;

        /// <summary>
        /// Gets the currently active package.
        /// </summary>
        public TPackage? CurrentPackage { get; private set; }

        /// <summary>
        /// Gets a value indicating whether an active package is available.
        /// </summary>
        [MemberNotNullWhen(true, nameof(CurrentPackage))]
        public bool HasPackage => CurrentPackage != null;

        /// <summary>
        /// Sets the active package.
        /// </summary>
        /// <param name="package">
        /// The package to activate, or <see langword="null"/> to clear the
        /// current package.
        /// </param>
        public void SetPackage(TPackage? package)
        {
            if (ReferenceEquals(CurrentPackage, package))
                return;

            var lastPackage = CurrentPackage;
            var eventArgs = new PackageChangedEventArgs<TPackage>(lastPackage, package);

            OnPackageChanging(eventArgs);

            CurrentPackage = package;

            OnPackageChanged(eventArgs);
        }

        /// <summary>
        /// Raises the <see cref="PackageChanging"/> event.
        /// </summary>
        /// <param name="e">
        /// The event data describing the package change.
        /// </param>
        private void OnPackageChanging(PackageChangedEventArgs<TPackage> e)
        {
            PackageChanging?.Invoke(this, e);
        }

        /// <summary>
        /// Raises the <see cref="PackageChanged"/> event.
        /// </summary>
        /// <param name="e">
        /// The event data describing the package change.
        /// </param>
        private void OnPackageChanged(PackageChangedEventArgs<TPackage> e)
        {
            PackageChanged?.Invoke(this, e);
        }
    }
}
