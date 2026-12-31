using System.Net;
using System.Text;
using System.Text.Json;
using BasicHud;
using BasicHud.Presentation;
using SOU.Live.Contracts;

static class CompactTests
{
    public static async Task Run(Action<bool, string> check)
    {
        var document = JsonSerializer.Deserialize(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "radar-catalog.json")), RadarCatalogJson.Default.RadarCatalogDocument)!;
        var catalog = RadarCatalog.Bind(document);
        var dust = catalog.Select("de_dust2", null);
        check(dust is { Map.Name: "Dust II", Layer.Width: 1024, Layer.Height: 1024, Layer.PosX: -2476, Layer.PosY: 3239, Layer.Scale: 4.4 }, "shipped setpos Dust2 overview uses its fixed source calibration");
        check(catalog.Select("DE_DUST2", 0) is null && catalog.Select("de_unknown", 0) is null, "automatic map matching is exact and never guesses unknown geometry");
        var nuke = document.Maps.Single(map => map.Map == "de_nuke");
        var split = nuke.Layers.Select(layer => layer.MinZ).Where(z => z is > -10000).Max()!.Value;
        check(catalog.Select("de_nuke", split - .01)?.Layer.Id != catalog.Select("de_nuke", split)?.Layer.Id, "multilevel radar uses inclusive lower and exclusive upper height boundaries");
        check(catalog.Select("de_nuke", null) is { FloorKnown: false } && catalog.Select("de_dust2", null) is { FloorKnown: true }, "unknown observed height is explicit on multilevel maps only");
        var originalImage = document.Maps[0].Layers[0].Image;
        document.Maps[0].Layers[0].Image = "https://external.invalid/map.png";
        check(ReferenceEquals(RadarCatalog.Bind(document), RadarCatalog.Empty), "catalog cannot direct map images to an external origin");
        document.Maps[0].Layers[0].Image = originalImage;
        var originalComposite = nuke.CompositeImage;
        nuke.CompositeImage = "https://external.invalid/combined.svg";
        check(ReferenceEquals(RadarCatalog.Bind(document), RadarCatalog.Empty), "combined map images cannot escape the local package");
        nuke.CompositeImage = originalComposite;
        var originalCanvasScale = nuke.Layers[0].CanvasScale;
        nuke.Layers[0].CanvasScale = 0;
        check(ReferenceEquals(RadarCatalog.Bind(document), RadarCatalog.Empty), "invalid floor display scales are rejected before projection or effect sizing");
        nuke.Layers[0].CanvasScale = originalCanvasScale;
        var nullImage = JsonSerializer.Deserialize("""{"schemaVersion":1,"maps":[{"map":"de_broken","layers":[{"id":"main","image":null,"width":1024,"height":1024,"scale":4}]}]}""", RadarCatalogJson.Default.RadarCatalogDocument);
        check(ReferenceEquals(RadarCatalog.Bind(nullImage), RadarCatalog.Empty), "malformed null image metadata degrades to an empty catalog instead of failing rendering");
        var player = new PlayerState("1", "Alice &amp; Bob &lt;3", TeamSide.CounterTerrorists, null, 100) { Position = new(-223.2, 986.2, 0), ObserverSlot = 1 };
        var now = DateTimeOffset.UtcNow;
        var game = new GameState("de_dust2", MatchPhase.Live, 1, RoundPhase.Live, new("COUNTER-TERRORISTS", 1), new("TERRORISTS", 0), player, [player]);
        BroadcastContext Context(GameState source) => new(new(2, Guid.NewGuid(), 1, now, DataFreshness.Live, source), null, MetadataCatalog.Empty, now, _ => null) { RadarCatalog = catalog, ResolveAsset = path => path };
        var plot = new RadarProjection().Project(Context(game));
        check(plot.Overview == "assets/radar/de_dust2.svg" && Math.Abs(plot.Markers.Single().X - 50) < .0001 && Math.Abs(plot.Markers.Single().Y - 50) < .0001, "automatic Dust2 projection places real world coordinates on its fixed vector image");
        string[] setposMaps = ["cs_italy", "cs_office", "de_ancient", "de_anubis", "de_cache", "de_cbble", "de_dust2", "de_inferno", "de_mirage", "de_nuke", "de_overpass", "de_train", "de_vertigo"];
        check(document.Maps.Select(map => map.Map).ToHashSet(StringComparer.Ordinal).SetEquals(setposMaps.Append("de_cobblestone")),
            "the radar catalog contains only the thirteen current maps and the Cobblestone alias");
        check(setposMaps.All(map => catalog.Select(map, null)?.Layer.Image.EndsWith(".svg", StringComparison.Ordinal) == true)
            && document.Maps.SelectMany(map => map.Layers).Where(layer => layer.Image.EndsWith(".svg", StringComparison.Ordinal)).Select(layer => layer.Image).Distinct().Count() == 15,
            "all thirteen setpos maps and fifteen distinct vector floors are shipped, including hostage maps and Cobblestone");
        check(catalog.Select("de_cbble", 0) is { Layer.PosX: -3615, Layer.PosY: 2712, Layer.Scale: 4.724792 }
            && catalog.Select("de_cobblestone", 0)?.Layer.Image == catalog.Select("workshop/123/de_cbble", 0)?.Layer.Image,
            "Cobblestone accepts both explicit names and the existing workshop route without guessing geometry");
        var train = catalog.Select("de_train", -51)!.Value;
        check(train.Map is { CompositeImage: null, Layers.Length: 1 } && train.Layer is { Image: "assets/radar/de_train.svg", MinZ: null, MaxZ: null }
            && train.Layer == catalog.Select("de_train", 0)?.Layer && train.Layer.Sites is [{ Label: "B" }, { Label: "A" }],
            "Train uses the complete main drawing and both sites at every height");
        foreach (var (map, height) in new[] { ("de_nuke", -495.0), ("de_vertigo", 11700.0) })
        {
            var upper = catalog.Select(map, height)!.Value.Layer;
            var lower = catalog.Select(map, height - .01)!.Value.Layer;
            check(upper.Id == "main" && lower.Id == "lower" && upper.PosX == lower.PosX && upper.PosY == lower.PosY && upper.Scale == lower.Scale,
                $"{map} selects the exact supplied floor boundary while preserving common world calibration");
        }
        check(catalog.Select("de_nuke", 0)?.Layer.Sites is [{ Label: "A" }]
            && catalog.Select("de_nuke", -500)?.Layer.Sites is [{ Label: "B" }]
            && catalog.Select("de_vertigo", 11699)?.Layer.Sites is [], "site labels follow the drawn floor instead of showing sites from an absent level");
        var boltPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/BasicHud/wwwroot/assets/boltobserv/catalog.json"));
        var legacy = BoltRadarCatalog.Bind(JsonSerializer.Deserialize(File.ReadAllText(boltPath), RadarCatalogJson.Default.BoltRadarDocument));
        var preferred = new RadarProjection().Project(Context(game) with { BoltRadarCatalog = legacy });
        check(preferred.Overview == plot.Overview && preferred.Markers.Single().X == plot.Markers.Single().X && preferred.Markers.Single().Y == plot.Markers.Single().Y
            && preferred.Markers.Single().Scale == BoltRadarCatalog.MarkerScale(legacy.Find("de_dust2")!, 0),
            "setpos artwork and matching coordinates take precedence over Bolt artwork while retaining altitude-dependent marker scale");
        var legacyFallback = new RadarProjection().Project(Context(game) with { BoltRadarCatalog = legacy, ResolveAsset = path => path.EndsWith(".svg", StringComparison.Ordinal) ? null : path });
        check(legacyFallback.IsBoltobserv && legacyFallback.Overview == legacy.Find("de_dust2")?.Image,
            "a failed vector image can still use the existing calibrated legacy fallback");
        var below = player with { Position = new(-223.2, 986.2, -500) };
        var layered = new RadarProjection();
        var onUpper = layered.Project(Context(game with { Map = "de_nuke" }));
        var onLower = layered.Project(Context(game with { Map = "de_nuke", ObservedPlayer = below, Players = [below] }));
        check(onUpper.Overview == "assets/radar/de_nuke_combined.svg" && onLower.Overview == onUpper.Overview
            && onUpper.Markers.Single().MotionKey != onLower.Markers.Single().MotionKey
            && onLower.Sites is [{ Label: "A" }, { Label: "B" }], "both Nuke floors and sites stay visible while the moving player's floor transition cuts its trajectory");
        foreach (var (map, splitZ) in new[] { ("de_nuke", -495.0), ("de_vertigo", 11700.0) })
        {
            var upper = catalog.Select(map, splitZ)!.Value.Layer;
            var lower = catalog.Select(map, splitZ - .01)!.Value.Layer;
            var point = new Vector3State(upper.PosX + 512 * upper.Scale, upper.PosY - 512 * upper.Scale, splitZ + 16);
            var abovePlayer = player with { Position = point };
            var belowPlayer = player with { SteamId = "lower", ObserverSlot = 6, Position = point with { Z = splitZ - 16 } };
            var together = game with { Map = map, ObservedPlayer = abovePlayer, Players = [abovePlayer, belowPlayer] };
            var compositeSession = Guid.NewGuid();
            BroadcastContext Combined(GameState state) => Context(state) with { Snapshot = new(2, compositeSession, 1, now, DataFreshness.Live, state) };
            var combinedProjection = new RadarProjection();
            var both = combinedProjection.Project(Combined(together));
            var upperMarker = both.Markers.Single(m => m.Key == "player:1");
            var lowerMarker = both.Markers.Single(m => m.Key == "player:lower");
            check(both.Overview == $"assets/radar/{map}_combined.svg" && upperMarker.X == lowerMarker.X && upperMarker.Y < 50 && lowerMarker.Y > 50,
                $"{map} separates identical XY positions onto two simultaneously visible floor drawings");
            var observerChanged = combinedProjection.Project(Combined(together with { ObservedPlayer = belowPlayer }));
            check(observerChanged.Overview == both.Overview && observerChanged.Sites!.SequenceEqual(both.Sites!)
                && observerChanged.Markers.All(m => both.Markers.Any(old => old.Key == m.Key && old.X == m.X && old.Y == m.Y && old.MotionKey == m.MotionKey)),
                $"{map} observer cuts preserve both drawings, marker positions and ongoing trajectories");
            var smokeAbove = new GrenadeState("upper", GrenadeKind.Smoke, "1", point, null, null, 1);
            var smokeBelow = new GrenadeState("lower", GrenadeKind.Smoke, "lower", belowPlayer.Position, null, null, 1);
            var effects = new RadarProjection().Project(Combined(together with { Grenades = [smokeAbove, smokeBelow], Bomb = new(BombStatus.Dropped, null, belowPlayer.Position, null) }));
            check(effects.Markers.Single(m => m.Key == "grenade:upper").Y == upperMarker.Y
                && effects.Markers.Single(m => m.Key == "grenade:lower").Y == lowerMarker.Y
                && effects.Markers.Single(m => m.Kind == "bomb").Y == lowerMarker.Y
                && Math.Abs(effects.Markers.Single(m => m.Key == "grenade:lower").Diameter - 300 / (lower.Width * lower.Scale) * 100 * lower.CanvasScale) < .000001,
                $"{map} utility, dropped bombs and world-sized effects use their own floor transform");
            var crossed = combinedProjection.Project(Combined(together with { Players = [abovePlayer, belowPlayer with { Position = point }] }));
            check(crossed.Markers.Single(m => m.Key == "player:lower").MotionKey != lowerMarker.MotionKey
                && crossed.Markers.Single(m => m.Key == "player:1").MotionKey == upperMarker.MotionKey,
                $"{map} a floor crossing resets only the crossing player's movement");
        }
        check(plot.Sites is [{ Label: "A" }, { Label: "B" }], "automatic radar exposes the actual supplied site labels from its catalog");
        var moved = new RadarProjection().Project(Context(game with { Players = [player with { Position = new(-1223.2, 986.2, 0) }] }));
        check(Math.Abs(moved.Markers.Single().X - (50 - 100000.0 / (1024 * 4.4))) < .0001, "map projection remains fixed when players move instead of resizing around them");
        check(new RadarProjection().Project(Context(game with { Players = [player with { Position = new(90000, 0, 0) }] })).Markers.Count == 0, "automatic radar also omits out-of-map positions rather than pinning them to an edge");
        var sourceConflict = new RadarProjection();
        var staleDead = game with { Players = [player with { Health = 0 }], Radar = new(Guid.NewGuid(), 1, 1, 50, now, [new("1", 1, player.Position!, new(1, 0, 0), 100)]) };
        var conflicted = Context(staleDead);
        var recovered = conflicted with { Snapshot = conflicted.Snapshot! with { Game = game, Revision = 2 } };
        check(!sourceConflict.Project(conflicted).Markers.Single().Dead && !sourceConflict.Project(recovered).Markers.Single().Dead, "fresh HLAE health overrides older GSI death without poisoning the round's death cache");
        var imageFailed = new RadarProjection().Project(Context(game) with { ResolveAsset = _ => null });
        check(imageFailed.Overview is null && imageFailed.Label.Contains("map unavailable", StringComparison.Ordinal), "a failed bundled overview returns to an honest fallback");
        var calibration = new HudPanelState(1, JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, JsonElement>>>("""{"radar":{"overview":"/cast-media/custom.png","mapName":"de_dust2","minX":"0","maxX":"1000","minY":"0","maxY":"1000"}}""")!);
        var custom = new RadarProjection().Project(Context(game with { Players = [player with { Position = new(500, 500, 0) }] }) with { Panel = calibration, ResolveMedia = path => path });
        check(custom.Overview == "/cast-media/custom.png" && custom.Label.StartsWith("Custom", StringComparison.Ordinal) && custom.Markers.Single().X == 50 && custom.Sites is null, "explicit valid custom overview overrides the bundled map without borrowing its site geometry");
        check(SourceText.Name(player.Name) == "Alice & Bob <3" && SourceText.Name("&amp;lt;script&amp;gt;") == "&lt;script&gt;", "game names decode exactly one entity layer and remain plain text");
        var view = HudView.From(Context(game).Snapshot);
        check(view.Ct.Name == "CT" && view.T.Name == "T" && view.Observed?.Name == "Alice & Bob <3", "generic source side names become concise labels without losing decoded player names");
        var match = new ManagedMatch("m", "Match", 1, new("a", "Alpha &amp;", "A", null, 0), new("b", "Bravo", "B", null, 0), new(TeamSide.CounterTerrorists, TeamRecognitionStatus.Unknown, null, 0, 0), new(TeamSide.Terrorists, TeamRecognitionStatus.Unknown, null, 0, 0));
        var metadata = MetadataCatalog.Bind(new BrowserMetadata { Match = new() { Left = new() { Id = "a", SteamIds = ["1"] }, Right = new() { Id = "b", SteamIds = ["2"] } }, Players = new() { ["1"] = new() { Name = "Profile &amp;" } } }, match);
        var profileContext = Context(game) with { Snapshot = Context(game).Snapshot! with { ManagedMatch = match }, Metadata = metadata };
        check(profileContext.Name(player) == "Profile &amp;", "library profile names remain unchanged rather than receiving game-source entity decoding");
        var participant = new KillParticipant(9, "1", "Event &amp; name", TeamSide.CounterTerrorists);
        check(profileContext.Name(participant) == profileContext.Name(player), "kill participants and player cards resolve the same match-bound profile by Steam ID");
        check(profileContext.Name(participant with { EntityIndex = 1, SteamId = null }) == "Event & name"
            && profileContext.Name(participant with { SteamId = "2", Name = null }) == "2"
            && profileContext.Name(participant with { SteamId = null, Name = null }) == "—",
            "kill name fallbacks decode the event once and never identify a player from an entity index");
        var blankProfile = MetadataCatalog.Bind(new BrowserMetadata { Match = new() { Left = new() { Id = "a", SteamIds = ["1"] }, Right = new() { Id = "b", SteamIds = ["2"] } }, Players = new() { ["1"] = new() { Name = " " } } }, match);
        check((profileContext with { Metadata = blankProfile }).Name(participant) == "Event & name"
            && (profileContext with { Snapshot = profileContext.Snapshot! with { ManagedMatch = match with { Id = "other-match" } } }).Name(participant) == "Event & name",
            "blank profiles and profiles for another match fall back to the original event name");
        var rifle = new WeaponState("0", "weapon_ak47", WeaponCategory.Rifle, WeaponStatus.Active, null, 20, 30, 80);
        var grenade = new WeaponState("1", "weapon_flashbang", WeaponCategory.Grenade, WeaponStatus.Holstered, null, null, null, 2);
        check(EquipmentPresentation.Key("WEAPON_KNIFE_SURVIVAL_BOWIE") == "knife_survival_bowie" && EquipmentPresentation.Key("../secret") is null && EquipmentPresentation.Label("knife_survival_bowie") == "Knife", "equipment paths accept original safe names while knives keep a short display label");
        check(EquipmentPresentation.Ammo(rifle) == "20 / 80" && EquipmentPresentation.Ammo(grenade) == "", "only firearms display ammunition; utility never receives a fake ammo fraction");
        var utility = EquipmentPresentation.Utility(player with { Weapons = [grenade] });
        check(utility is [{ Name: "flashbang", Count: 2 }], "utility icons preserve the actual supplied stack count");
        check(EquipmentPresentation.Utility(player with { Weapons = [grenade with { AmmoReserve = null }] }) is [{ Count: null }], "missing utility quantities remain unknown instead of becoming one grenade");
        var requests = 0;
        Uri? requestedAddress = null;
        using var http = new HttpClient(new CatalogHandler((request, _) => { requests++; requestedAddress = request.RequestUri; return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "radar-catalog.json")), Encoding.UTF8, "application/json") }); }));
        var loaded = await RadarCatalogLoader.LoadAsync(http, new Uri("http://127.0.0.1/hud-packages/sou-basic-wasm/0.3.0/"), CancellationToken.None);
        check(requests == 1 && requestedAddress?.AbsoluteUri == "http://127.0.0.1/hud-packages/sou-basic-wasm/0.3.0/assets/radar/catalog.json" && loaded.Select("de_dust2", null) is not null, "actual source-generated catalog loader makes one package-local request");
        using var failedHttp = new HttpClient(new CatalogHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))));
        check(ReferenceEquals(await RadarCatalogLoader.LoadAsync(failedHttp, new Uri("http://127.0.0.1/"), CancellationToken.None), RadarCatalog.Empty), "an unavailable optional radar catalog does not fail the HUD");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        check(ReferenceEquals(await RadarCatalogLoader.LoadAsync(http, new Uri("http://127.0.0.1/"), cancelled.Token), RadarCatalog.Empty), "catalog loading observes disposal cancellation");
    }
    sealed class CatalogHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken); }
}
