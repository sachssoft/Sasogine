using Sachssoft.Engine.Components.Services;
using Sachssoft.Engine.Packages;

using var first = CreatePackage();
using var second = CreatePackage();
var service = new PackageContextService<PackageContainer>();
var events = new List<string>();
PackageChangedEventArgs<PackageContainer>? changing = null;

service.PackageChanging += (sender, args) =>
{
    Require(ReferenceEquals(sender, service), "Changing sender must be the service.");
    Require(ReferenceEquals(service.CurrentPackage, args.OldPackage), "Changing must run before replacing the package.");
    changing = args;
    events.Add("Changing");
};
service.PackageChanged += (sender, args) =>
{
    Require(ReferenceEquals(sender, service), "Changed sender must be the service.");
    Require(ReferenceEquals(service.CurrentPackage, args.NewPackage), "Changed must run after replacing the package.");
    Require(ReferenceEquals(changing, args), "Both events must receive the same change data.");
    events.Add("Changed");
};

Require(!service.HasPackage && service.CurrentPackage is null, "The initial context must be empty.");
service.SetPackage(null);
Require(events.Count == 0, "Clearing an empty context must not notify listeners.");
service.SetPackage(first);
Require(service.HasPackage && ReferenceEquals(service.CurrentPackage, first) && changing?.OldPackage is null &&
    ReferenceEquals(changing?.NewPackage, first), "Activating the first package failed.");
service.SetPackage(first);
Require(events.Count == 2, "Setting the same package must not notify listeners again.");
service.SetPackage(second);
Require(ReferenceEquals(changing?.OldPackage, first) && ReferenceEquals(changing?.NewPackage, second), "Replacing the package failed.");
service.SetPackage(null);
Require(!service.HasPackage && service.CurrentPackage is null && ReferenceEquals(changing?.OldPackage, second) &&
    changing?.NewPackage is null, "Clearing the context failed.");
Require(events.SequenceEqual(new[] { "Changing", "Changed", "Changing", "Changed", "Changing", "Changed" }), "Unexpected event order.");
using var metadata = first.OpenMetadata();
Require(metadata.ReadByte() == 1, "Changing the context must not dispose package storage.");
Console.WriteLine("Package context checks passed: activation, replacement, clearing, no-op, typed events, event order and storage ownership.");

static PackageContainer CreatePackage()
{
    var stream = new MemoryStream();
    PackageContainer.Write(stream, "TEST"u8, new Version(1, 0), new byte[] { 1 }, new Dictionary<string, ReadOnlyMemory<byte>>());
    stream.Position = 0;
    return PackageContainer.Open(stream, "TEST"u8);
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
