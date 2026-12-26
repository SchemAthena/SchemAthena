namespace Schemathena.Core;

public record VersionPreview(string Version, string? Since, ChangeEntry Entry, Snapshot Now, string Summary);
