using System.Globalization;
using SOU.Live.Contracts;

namespace BasicHud.Presentation;

public sealed record RadarMarker(string Key, string Label, double X, double Y, double? Angle, TeamSide? Side, bool Dead, string Kind, string? Elevation = null)
{
    public string MotionKey { get; init; } = "";
    public bool InFlight { get; init; }
    public string? UtilitySymbol { get; init; }
    public bool Observed { get; init; }
    public bool BombCarrier { get; init; }
    public bool Flashed { get; init; }
    public string? Image { get; init; }
    public double Diameter { get; init; } = 3.92;
    public double Scale { get; init; } = .7;
    public double EffectOpacity { get; init; } = 1;
}
public sealed record RadarView(string Label, string? Overview, IReadOnlyList<RadarMarker> Markers, IReadOnlyList<RadarSite>? Sites = null)
{
    public string SampleKey { get; init; } = "";
    public string? Buyzones { get; init; }
    public bool IsBoltobserv { get; init; }
}
public sealed class RadarProjection
{
    private string resetKey = "";
    private string timeline = "";
    private double lastGameTime = double.MinValue;
    private long lastSequence = long.MinValue;
    private long motionGeneration;
    private DateTimeOffset lastRadarReceipt;
    private bool? previousFresh;
    private RoundPhase? previousPhase;
    private string lastFrame = "", blockedFrame = "";
    private readonly Dictionary<string, Vector3State> positions = [];
    private readonly Dictionary<string, Vector3State> deadPositions = [];
    private readonly Dictionary<string, long> playerJumps = [];
    private readonly Dictionary<string, FlashPulse> flashes = [];
    private sealed record FlashPulse(Vector3State Position, TeamSide? Side, DateTimeOffset StartedAt);
    private Dictionary<string, Flight> flights = [], nextFlights = [];
    private long nextFlight;
    private long lastGsiSequence;
    private readonly record struct Flight(Vector3State Position, double? Lifetime, long Id);
    private readonly record struct Target(string Key, string Label, Vector3State Position, Vector3State? Forward,
        TeamSide? Side, bool Dead, string Kind, PlayerState? Player = null, GrenadeState? Grenade = null);

    // GSI can reuse an entity ID. Only a continuous flight may inherit a previous target.
    private long TrackFlight(Target item)
    {
        var lifetime = item.Grenade?.LifetimeSeconds;
        var id = flights.TryGetValue(item.Key, out var previous) && !Teleported(previous.Position, item.Position)
            && !(lifetime < previous.Lifetime) ? previous.Id : ++nextFlight;
        nextFlights[item.Key] = new(item.Position, lifetime, id);
        return id;
    }

    public RadarView Project(BroadcastContext context)
    {
        var game = context.Game;
        var gsiSequence = context.Snapshot?.GsiSequence ?? 0;
        if (gsiSequence > 0 && gsiSequence < lastGsiSequence)
        {
            flights.Clear();
            flashes.Clear();
        }
        lastGsiSequence = gsiSequence;
        var nextReset = $"{context.Snapshot?.SessionId}:{game?.Map}:{game?.RoundNumber}";
        if (resetKey != nextReset || game?.RoundPhase == RoundPhase.FreezeTime && previousPhase != RoundPhase.FreezeTime)
        { positions.Clear(); deadPositions.Clear(); flashes.Clear(); timeline = ""; lastGameTime = double.MinValue; lastSequence = long.MinValue; resetKey = nextReset; blockedFrame = lastFrame; motionGeneration++; }
        previousPhase = game?.RoundPhase;
        var radar = game?.Radar;
        var frame = $"{radar?.ConnectionId}:{radar?.Epoch}:{radar?.Sequence}";
        var fresh = radar is not null && radar.ConnectionId != Guid.Empty && radar.Epoch >= 0 && radar.Sequence >= 0 && double.IsFinite(radar.GameTimeSeconds)
            && frame != blockedFrame && context.Now >= radar.ReceivedAt && context.Now - radar.ReceivedAt < TimeSpan.FromMilliseconds(750);
        if (fresh)
        {
            var nextTimeline = $"{radar!.ConnectionId}:{radar.Epoch}";
            if (nextTimeline != timeline)
            {
                if (timeline.Length != 0) flashes.Clear();
                positions.Clear(); deadPositions.Clear(); timeline = nextTimeline; lastGameTime = double.MinValue; lastSequence = long.MinValue;
            }
            if (radar.GameTimeSeconds < lastGameTime || radar.Sequence < lastSequence)
            {
                if (previousFresh == true) flashes.Clear();
                fresh = false;
            }
            else
            {
                // A forward demo seek can retain connection, epoch and sequence order.
                // Compare source time with receipt time so an ordinary delivery gap is not a seek.
                if (lastGameTime != double.MinValue && radar.GameTimeSeconds - lastGameTime > 1 + Math.Max(0, (radar.ReceivedAt - lastRadarReceipt).TotalSeconds))
                { positions.Clear(); deadPositions.Clear(); flashes.Clear(); motionGeneration++; }
                lastGameTime = radar.GameTimeSeconds; lastSequence = radar.Sequence; lastFrame = frame; lastRadarReceipt = radar.ReceivedAt;
            }
        }
        if (previousFresh != fresh)
        {
            positions.Clear(); deadPositions.Clear(); motionGeneration++;
            previousFresh = fresh;
        }
        var raw = new List<Target>();
        var activeIds = context.Players.Take(64).Where(player => player.SteamId is not null).Select(player => player.SteamId!).ToHashSet(StringComparer.Ordinal);
        foreach (var old in positions.Keys.Where(id => !activeIds.Contains(id)).ToArray()) positions.Remove(old);
        foreach (var old in deadPositions.Keys.Where(id => !activeIds.Contains(id)).ToArray()) deadPositions.Remove(old);
        foreach (var old in playerJumps.Keys.Where(id => !activeIds.Contains(id)).ToArray()) playerJumps.Remove(old);
        foreach (var player in context.Players.Take(64))
        {
            var hlae = fresh && player.SteamId is { } id && !radar!.Players.IsDefault ? radar.Players.FirstOrDefault(item => item.SteamId == id) : null;
            // Like NYXIA: a fresh HLAE frame is one coherent source. Missing pawns do not jump to older GSI poses.
            var position = fresh ? hlae?.Position : player.Position;
            var forward = fresh ? hlae?.Forward : player.Forward;
            var dead = (hlae?.Health ?? player.Health) is <= 0;
            var key = player.SteamId;
            if (key is null || !Finite(position)) continue;
            if (dead)
            {
                if (!deadPositions.TryGetValue(key, out var death)) { death = positions.GetValueOrDefault(key) ?? position!; deadPositions[key] = death; }
                position = death;
            }
            else
            {
                if (game?.Phase == MatchPhase.Warmup || game?.Mode == GameMode.Deathmatch) deadPositions.Remove(key);
                if (deadPositions.TryGetValue(key, out var death)) { position = death; dead = true; }
                else
                {
                    // Cut a teleport instead of sweeping a marker across the map.
                    if (positions.TryGetValue(key, out var previous) && Teleported(previous, position!))
                        playerJumps[key] = playerJumps.GetValueOrDefault(key) + 1;
                    positions[key] = position!;
                }
            }
            raw.Add(new("player:" + key, player.ObserverSlot is >= 0 and <= 9 ? player.ObserverSlot.ToString()! : "?", position!, forward, player.Side, dead, "player", player));
        }
        var bombState = game?.Bomb?.State is null or BombStatus.Unknown ? game?.RoundBomb : game.Bomb.State;
        if (Finite(game?.Bomb?.Position) && bombState is BombStatus.Dropped or BombStatus.Planting or BombStatus.Planted or BombStatus.Defusing or BombStatus.Defused)
            raw.Add(new("bomb", "B", game!.Bomb!.Position!, null, null, false, bombState == BombStatus.Defused ? "bomb-defused" : "bomb"));
        if (game?.Grenades is { IsDefault: false } grenades)
        {
            var flames = 0;
            foreach (var grenade in grenades.Take(64))
            {
                var owner = context.Players.FirstOrDefault(player => player.SteamId == grenade.OwnerSteamId);
                // Upstream src/gsi.js distinguishes deployed smoke by effecttime, but flash by lifetime.
                var kind = grenade.Type == GrenadeKind.Smoke && grenade.EffectTimeSeconds is > 0 ? "smoke" :
                    grenade.Type == GrenadeKind.Flashbang && grenade.LifetimeSeconds is >= 1.4 ? "flash" : "grenade";
                if (kind == "flash" && Finite(grenade.Position))
                {
                    // Remember the ID for this round after expiry: replayed snapshots cannot restart the pulse.
                    if (flashes.Count < 128) flashes.TryAdd(grenade.Id, new(grenade.Position!, owner?.Side, context.Now));
                }
                else if (Finite(grenade.Position) && grenade.Type != GrenadeKind.Inferno)
                    raw.Add(new("grenade:" + grenade.Id, grenade.Type?.ToString() ?? "?", grenade.Position!, null, owner?.Side, false, kind, Grenade: grenade));
                if (grenade.Flames is { IsDefault: false } points)
                    foreach (var point in points.Where(point => Finite(point.Position)).Take(Math.Max(0, 256 - flames)))
                    {
                        raw.Add(new($"grenade:{grenade.Id}:flame:{point.Id}", "Flame", point.Position, null, owner?.Side, false, "flame"));
                        flames++;
                    }
            }
        }
        foreach (var (id, flash) in flashes)
            if (context.Now >= flash.StartedAt && context.Now - flash.StartedAt < TimeSpan.FromMilliseconds(2200))
                raw.Add(new("flash:" + id, "Flashbang", flash.Position, null, flash.Side, false, "flash"));
        var overview = context.ResolveMedia(context.Text("radar", "overview"));
        var calibrated = overview is not null && context.Text("radar", "mapName") == game?.Map &&
            Read(context, "minX", out var minX) && Read(context, "maxX", out var maxX) &&
            Read(context, "minY", out var minY) && Read(context, "maxY", out var maxY) && maxX > minX && maxY > minY;
        var observedPosition = game?.ObservedPlayer?.Position ?? context.Players.FirstOrDefault(player => player.SteamId is not null && player.SteamId == game?.ObservedPlayer?.SteamId)?.Position;
        double? observedZ = Finite(observedPosition) ? observedPosition!.Z : null;
        if (fresh && game?.ObservedPlayer?.SteamId is { } observedId && !radar!.Players.IsDefault && radar.Players.FirstOrDefault(player => player.SteamId == observedId)?.Position is { } observedHlae && Finite(observedHlae)) observedZ = observedHlae.Z;
        var selected = context.RadarCatalog.Select(game?.Map, observedZ);
        // Keep the existing height-dependent marker appearance independently of map artwork.
        var appearance = calibrated ? null : context.BoltRadarCatalog.Find(game?.Map);
        var bolt = appearance;
        RadarLayer? layer = null;
        RadarMap? combinedMap = null;
        if (!calibrated && selected is { } automatic && context.ResolveAsset(automatic.Map.CompositeImage ?? automatic.Layer.Image) is { } automaticImage)
        { overview = automaticImage; layer = automatic.Layer; bolt = null; combinedMap = automatic.Map.CompositeImage is null ? null : automatic.Map; }
        else if (bolt is not null)
        {
            overview = context.ResolveAsset(bolt.Image);
            if (overview is null) bolt = null;
        }
        double x0 = 0, x1 = 1, y0 = 0, y1 = 1;
        if (calibrated)
        {
            Read(context, "minX", out x0); Read(context, "maxX", out x1); Read(context, "minY", out y0); Read(context, "maxY", out y1);
        }
        else if (layer is not null)
        {
            x0 = layer.PosX; x1 = layer.PosX + layer.Width * layer.Scale;
            y1 = layer.PosY; y0 = layer.PosY - layer.Height * layer.Scale;
        }
        else if (raw.Count > 0)
        {
            x0 = raw.Min(item => item.Position.X) - 256; x1 = raw.Max(item => item.Position.X) + 256;
            y0 = raw.Min(item => item.Position.Y) - 256; y1 = raw.Max(item => item.Position.Y) + 256;
        }
        var objectSpace = calibrated ? FormattableString.Invariant($"{overview}:{x0:R}:{y0:R}:{x1:R}:{y1:R}") : overview;
        var objectEpoch = $"{motionGeneration}:{timeline}:{objectSpace}:{context.Snapshot?.Freshness}";
        var markers = raw.Where(item => combinedMap is null || combinedMap.Layers.Any(floor => floor.Contains(item.Position.Z))).Select(item =>
        {
            var markerLayer = combinedMap?.Layers.FirstOrDefault(floor => floor.Contains(item.Position.Z)) ?? layer;
            var point = bolt is not null ? BoltRadarCatalog.Project(bolt, item.Position) : combinedMap is not null && markerLayer is not null
                ? markerLayer.Project(item.Position.X, item.Position.Y, true) : ((item.Position.X - x0) / (x1 - x0) * 100, (y1 - item.Position.Y) / (y1 - y0) * 100);
            var player = item.Player;
            var grenade = item.Kind == "grenade" ? item.Grenade : null;
            var inFlight = context.Snapshot?.Freshness is not (DataFreshness.Stale or DataFreshness.Disconnected or DataFreshness.Waiting)
                && (item.Kind == "bomb" && bombState == BombStatus.Dropped ||
                    grenade is not null && grenade.Velocity is not { X: 0, Y: 0, Z: 0 } && grenade.EffectTimeSeconds is not > 0);
            var flight = inFlight ? TrackFlight(item) : 0;
            var splitIndex = !inFlight || bolt is null ? -1 : Array.FindIndex(bolt.Metadata!.Splits, split => item.Position.Z > split.Bounds!.Bottom && item.Position.Z < split.Bounds.Top);
            var projectile = grenade?.Type switch { GrenadeKind.Smoke => "smoke", GrenadeKind.Flashbang => "flashbang", GrenadeKind.HighExplosive => "frag", GrenadeKind.Molotov or GrenadeKind.Incendiary or GrenadeKind.Firebomb => "firebomb", _ => null };
            var image = projectile is not null && item.Side is TeamSide.CounterTerrorists or TeamSide.Terrorists ? context.ResolveAsset($"assets/boltobserv/img/projectile-img-{projectile}-{(item.Side == TeamSide.CounterTerrorists ? "CT" : "T")}.webp") : null;
            var diameter = item.Kind switch { "smoke" => 300, "flame" => 100, "flash" => 290, _ => 0 };
            var worldUnits = combinedMap is not null && markerLayer is not null ? markerLayer.Width * markerLayer.Scale / markerLayer.CanvasScale
                : bolt?.Metadata?.Resolution * 1024 ?? (layer?.Width * layer?.Scale ?? (x1 - x0));
            return new RadarMarker(item.Key, item.Label, point.Item1, point.Item2,
            Finite(item.Forward) && (item.Forward!.X != 0 || item.Forward.Y != 0) ? Math.Atan2(-item.Forward.Y, item.Forward.X) * 180 / Math.PI : null,
            item.Side, item.Dead, item.Kind, combinedMap is not null ? null : layer?.MinZ is { } minZ && item.Position.Z < minZ ? "lower" : layer?.MaxZ is { } maxZ && item.Position.Z >= maxZ ? "higher" : null)
            {
                MotionKey = player is null
                    ? $"{objectEpoch}:{markerLayer?.Id}:{splitIndex}:{item.Kind}:{item.Label}:{(item.Key == "bomb" ? bombState : null)}:{flight}"
                    : $"{resetKey}:{motionGeneration}:{timeline}:{(fresh ? "hlae" : "gsi")}:{overview}:{(layer is not null && selected is { } current ? current.Map.Layers.FirstOrDefault(floor => floor.Contains(item.Position.Z))?.Id : null)}:{(appearance is null ? -1 : Array.FindIndex(appearance.Metadata!.Splits, split => item.Position.Z > split.Bounds!.Bottom && item.Position.Z < split.Bounds.Top))}:{item.Dead}:{item.Key}:{(player.SteamId is { } motionId ? playerJumps.GetValueOrDefault(motionId) : 0)}",
                InFlight = inFlight,
                UtilitySymbol = grenade?.Type switch
                {
                    GrenadeKind.Decoy => "utility-decoy",
                    GrenadeKind.Smoke => "utility-smokegrenade",
                    GrenadeKind.Flashbang => "utility-flashbang",
                    GrenadeKind.HighExplosive => "utility-hegrenade",
                    GrenadeKind.Molotov or GrenadeKind.Firebomb => "utility-molotov",
                    GrenadeKind.Incendiary => "utility-incgrenade",
                    _ => null
                },
                Observed = player?.SteamId is { } id && id == game?.ObservedPlayer?.SteamId,
                BombCarrier = player is not null && !item.Dead && bombState is not (BombStatus.Dropped or BombStatus.Planted or BombStatus.Defusing or BombStatus.Defused or BombStatus.Exploded)
                    && (game?.Bomb?.PlayerSteamId is { } carrier && bombState is BombStatus.Carried or BombStatus.Planting
                        ? carrier == player.SteamId : EquipmentPresentation.HasBomb(player, game)),
                Flashed = player?.Flashed is > 31,
                Image = image,
                Scale = item.Dead || appearance is null ? .7 : BoltRadarCatalog.MarkerScale(appearance, item.Position.Z),
                Diameter = diameter > 0 && double.IsFinite(worldUnits) && worldUnits > 0 ? diameter / worldUnits * 100 : item.Kind == "grenade" ? 4 : 3.92,
                EffectOpacity = item.Kind == "flash" && flashes.TryGetValue(item.Key[6..], out var flash) ? FlashOpacity(context.Now - flash.StartedAt) : 1
            };
        }).Where(item => item.X is >= 0 and <= 100 && item.Y is >= 0 and <= 100).OrderBy(item => item.Kind == "player" ? item.Observed ? 3 : item.Dead ? 1 : 2 : 0).ToArray();
        (flights, nextFlights) = (nextFlights, flights);
        nextFlights.Clear();
        var label = calibrated ? "Custom overview" : bolt is not null ? $"{bolt.Name} · Boltobserv" : layer is not null && selected is { } chosen ? $"{chosen.Map.Name} · Calibrated overview" : "Relative positions · map unavailable";
        var sites = combinedMap is not null ? combinedMap.Layers.SelectMany(floor => (floor.Sites ?? combinedMap.Sites)
            .Select(site => new RadarSite(site.Label, site.X * floor.CanvasScale + floor.CanvasX, site.Y * floor.CanvasScale + floor.CanvasY))).ToArray()
            : layer?.Sites ?? (layer is not null ? selected?.Map.Sites : null);
        return new($"{label} · {(fresh ? "HLAE" : "GSI")}", calibrated || layer is not null || bolt is not null ? overview : null, markers, sites)
        {
            SampleKey = fresh ? $"hlae:{frame}" : $"gsi:{context.Snapshot?.SessionId}:{context.Snapshot?.Revision}",
            IsBoltobserv = bolt is not null,
            Buyzones = bolt is not null && (game?.RoundPhase == RoundPhase.FreezeTime || game?.Countdown?.Phase is CountdownPhase.FreezeTime or CountdownPhase.Warmup || game?.Phase == MatchPhase.Warmup) ? context.ResolveAsset(bolt.Buyzones) : null
        };
    }
    private static bool Teleported(Vector3State previous, Vector3State next)
    {
        var x = next.X - previous.X; var y = next.Y - previous.Y; var z = next.Z - previous.Z;
        return x * x + y * y + z * z > 256 * 256;
    }
    private static double FlashOpacity(TimeSpan age) => age.TotalMilliseconds < 100 ? 0 : age.TotalMilliseconds < 1200 ? .8 : Math.Clamp((2200 - age.TotalMilliseconds) / 1000 * .8, 0, .8);
    private static bool Read(BroadcastContext context, string name, out double value) => double.TryParse(context.Text("radar", name), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value) && Math.Abs(value) < 100_000_000;
    private static bool Finite(Vector3State? vector) => vector is not null && double.IsFinite(vector.X) && double.IsFinite(vector.Y) && double.IsFinite(vector.Z) && Math.Abs(vector.X) < 100_000_000 && Math.Abs(vector.Y) < 100_000_000 && Math.Abs(vector.Z) < 100_000_000;
}
