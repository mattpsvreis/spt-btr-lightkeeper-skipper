// SPDX-License-Identifier: GPL-3.0-or-later
using SPTarkov.Server.Core.Models.Spt.Mod;
using SemanticVersioning;
using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;

namespace Dark.BTRLightkeeperSkipper.Server;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.dark.btrlightkeeperskipper.server";
    public string Name { get; init; } = "Skipper - Extended";
    public string Author { get; init; } = "Dark";
    public List<string>? Contributors { get; init; } = ["Kaz", "Terkoiz"];
    public Version Version { get; init; } = new("3.0.0");
    public Range SptVersion { get; init; } = new("~5.0.0");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "GPL-3.0-or-later";
}
