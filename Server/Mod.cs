using System.Reflection;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;

namespace SillyCatPosters;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.sillycats.posters";
    public string Name { get; init; } = "Silly cat posters";
    public string Author { get; init; } = "MeiMei";
    public List<string>? Contributors { get; init; }
    public Version Version { get; init; } = new("2.0.0");
    public Range SptVersion { get; init; } = new("~4.1.0");
    public bool HasPrepatcher { get; init; } = false;
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; } = new()
    {
        { "com.wtt.commonlib", new Range(">=3.0.0") }
    };
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
}

// Loads the poster items and their spawns
[Injectable(TypePriority = OnLoadOrder.Preload + 2)]
public class SillyCatPostersMod(WTTServerCommonLib.WTTServerCommonLib wttCommon) : IOnLoad
{
    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var assembly = Assembly.GetExecutingAssembly();
        await wttCommon.CustomItemServiceExtended.CreateCustomItems(assembly, Path.Join("db", "CustomItems"));
        // Special spawns for the rare cats
        await wttCommon.CustomLootspawnService.CreateCustomLootSpawns(assembly, Path.Join("db", "CustomLootspawns"));
    }
}
