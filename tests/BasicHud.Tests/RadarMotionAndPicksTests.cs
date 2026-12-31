using BasicHud.Presentation;
using SOU.Live.Contracts;

static class RadarMotionAndPicksTests
{
    public static void Run(Action<bool, string> check)
    {
        var now = DateTimeOffset.UtcNow;
        var session = Guid.NewGuid();
        var player = new PlayerState("one", "One", TeamSide.CounterTerrorists, null, 100) { Position = new(900, 900, 0), ObserverSlot = 1 };
        var missing = player with { SteamId = "two", ObserverSlot = 2 };
        var radar = new RadarState(Guid.NewGuid(), 1, 1, 10, now, [new("one", 1, new(0, 0, 0), new(1, 0, 0), 100)]);
        var game = new GameState("de_test", MatchPhase.Live, 1, RoundPhase.Live, null, null, player, [player, missing]) { Radar = radar };
        BroadcastContext Context(GameState state, DateTimeOffset time) => new(new(2, session, 1, now, DataFreshness.Live, state), null, MetadataCatalog.Empty, time, _ => null);
        var projection = new RadarProjection();
        var first = projection.Project(Context(game, now));
        check(first.Markers.Count == 1 && first.Markers[0].Key == "player:one", "fresh HLAE suppresses missing pawns rather than mixing older GSI positions");
        var moving = game with { Radar = radar with { Sequence = 2, GameTimeSeconds = 10.05, Players = [new("one", 1, new(100, 0, 0), new(1, 0, 0), 100)] }, Players = [missing, player] };
        var next = projection.Project(Context(moving, now.AddMilliseconds(50)));
        check(next.Markers.Single().MotionKey == first.Markers.Single().MotionKey, "ordinary radar movement and roster reordering preserve marker identity for linear interpolation");
        check(next.SampleKey != first.SampleKey && projection.Project(Context(moving, now.AddMilliseconds(75))).SampleKey == next.SampleKey,
            "radar sample identity follows actual source frames rather than presentation clock ticks");
        var teleport = moving with { Radar = moving.Radar! with { Sequence = 3, GameTimeSeconds = 10.1, ReceivedAt = now.AddMilliseconds(100), Players = [new("one", 1, new(600, 0, 0), new(1, 0, 0), 100)] } };
        var teleported = projection.Project(Context(teleport, now.AddMilliseconds(100)));
        var afterTeleport = teleport with { Radar = teleport.Radar! with { Sequence = 4, GameTimeSeconds = 10.15, ReceivedAt = now.AddMilliseconds(150), Players = [new("one", 1, new(610, 0, 0), new(1, 0, 0), 100)] } };
        var continued = projection.Project(Context(afterTeleport, now.AddMilliseconds(150)));
        check(teleported.Markers.Single().MotionKey != next.Markers.Single().MotionKey && continued.Markers.Single().MotionKey == teleported.Markers.Single().MotionKey,
            "teleports replace only the discontinuous trajectory, then resume stable marker identity");
        var seek = afterTeleport with { Radar = afterTeleport.Radar! with { Sequence = 5, GameTimeSeconds = 30, ReceivedAt = now.AddMilliseconds(200) } };
        var sought = projection.Project(Context(seek, now.AddMilliseconds(200)));
        check(sought.Markers.Single().MotionKey != continued.Markers.Single().MotionKey,
            "a forward demo seek cuts interpolation even when connection, epoch and sequence remain ordered");
        var freeze = seek with { RoundPhase = RoundPhase.FreezeTime, Radar = seek.Radar! with { Sequence = 6, ReceivedAt = now.AddMilliseconds(250) } };
        var frozen = projection.Project(Context(freeze, now.AddMilliseconds(250)));
        check(frozen.Markers.Single().MotionKey != sought.Markers.Single().MotionKey, "freeze creates a fresh trajectory without moving through old round coordinates");
        var normalGapProjection = new RadarProjection();
        var beforeGap = normalGapProjection.Project(Context(game, now));
        var afterGap = game with { Radar = radar with { Sequence = 2, GameTimeSeconds = 12, ReceivedAt = now.AddSeconds(2) } };
        check(normalGapProjection.Project(Context(afterGap, now.AddSeconds(2))).Markers.Single().MotionKey == beforeGap.Markers.Single().MotionKey,
            "equal source/receipt clock gaps are not misclassified as demo seeks");
        var deathmatchProjection = new RadarProjection();
        var deathmatch = game with { Mode = GameMode.Deathmatch };
        _ = deathmatchProjection.Project(Context(deathmatch, now));
        var killed = deathmatch with { Radar = radar with { Sequence = 2, GameTimeSeconds = 10.05, Players = [radar.Players[0] with { Health = 0 }] } };
        var death = deathmatchProjection.Project(Context(killed, now.AddMilliseconds(50)));
        var respawned = deathmatchProjection.Project(Context(deathmatch with { Radar = radar with { Sequence = 3, GameTimeSeconds = 10.1 } }, now.AddMilliseconds(100)));
        check(death.Markers.Single().Dead && !respawned.Markers.Single().Dead && death.Markers.Single().MotionKey != respawned.Markers.Single().MotionKey,
            "deathmatch respawn starts a new live trajectory instead of moving a cached death marker");
        var floors = BoltRadarCatalog.Bind(new()
        {
            SchemaVersion = 1,
            Maps = [new()
        {
            Map = "de_test", Name = "Split map", Image = "assets/boltobserv/maps/de_test/radar.png",
            Buyzones = "assets/boltobserv/maps/de_test/buyzones.png", Logos = "assets/boltobserv/maps/de_test/logos.png",
            Metadata = new() { Resolution = 4, Version = new() { Format = 4 }, Offset = new() { X = 1000, Y = 1000 },
                Splits = [new() { Bounds = new() { Bottom = 0, Top = 1000 }, Offset = new() { X = 40, Y = 0 } }] }
        }]
        });
        var floorProjection = new RadarProjection();
        var lower = game with { Radar = radar with { Players = [radar.Players[0] with { Position = new(0, 0, -10) }] } };
        var upper = game with { Radar = radar with { Sequence = 2, GameTimeSeconds = 10.05, Players = [radar.Players[0] with { Position = new(0, 0, 10) }] } };
        BroadcastContext FloorContext(GameState state, DateTimeOffset time) => Context(state, time) with { BoltRadarCatalog = floors, ResolveAsset = path => path };
        var lowerMarker = floorProjection.Project(FloorContext(lower, now)).Markers.Single();
        var upperMarker = floorProjection.Project(FloorContext(upper, now.AddMilliseconds(50))).Markers.Single();
        check(upperMarker.MotionKey != lowerMarker.MotionKey && Math.Abs(upperMarker.X - lowerMarker.X - 40) < .001,
            "an original composite-map floor transition cuts movement across split offsets even for a small world-space step");
        var objects = new RadarProjection();
        var smoke = new GrenadeState("throw", GrenadeKind.Smoke, "one", new(0, 0, -10), new(1, 2, 3), .3, null);
        var carrier = player with { Weapons = [new("c4", "weapon_c4", WeaponCategory.Bomb, WeaponStatus.Holstered, null, null, null, null)] };
        var thrown = lower with { Players = [carrier], Grenades = [smoke], Bomb = new(BombStatus.Dropped, null, smoke.Position, null) };
        RadarView Objects(GameState state) => objects.Project(FloorContext(state, now));
        RadarMarker Throw(GrenadeState grenade) => Objects(thrown with { Grenades = [grenade] }).Markers.Single(m => m.Key == "grenade:throw");
        var start = Objects(thrown);
        var shifted = smoke with { Position = new(.0001, .0002, -10) };
        var travel = Objects(thrown with { Grenades = [shifted], Bomb = thrown.Bomb! with { Position = shifted.Position } });
        check(start.Markers.All(m => !m.BombCarrier) && travel.Markers.Count(m => m.InFlight) == 2 &&
            travel.Markers.Where(m => m.InFlight).All(m => start.Markers.Any(s => s.MotionKey == m.MotionKey && s.X != m.X && s.Y != m.Y)),
            "C4 drop overrides stale inventory and tiny object changes retain flight identity without a player sample");
        var initial = start.Markers.Single(m => m.Kind == "grenade");
        check(Throw(smoke with { Position = new(0, 0, 10) }).MotionKey != initial.MotionKey,
            "a projectile crossing a composite floor boundary cuts its screen path");
        var jumped = Throw(smoke with { Position = new(400, 0, -10) });
        var returned = Throw(smoke);
        check(returned.MotionKey != jumped.MotionKey && returned.MotionKey != initial.MotionKey &&
            Throw(smoke with { LifetimeSeconds = .1 }).MotionKey != returned.MotionKey, "teleports and reused grenade IDs start fresh trajectories");
        check(Throw(smoke with { Velocity = new(0, 0, 0) }) is { InFlight: false } &&
            Throw(smoke with { EffectTimeSeconds = .1 }) is { Kind: "smoke", InFlight: false }, "landing and deployment use direct positions");
        var pickup = Objects(thrown with { Bomb = new(BombStatus.Carried, "one", null, null), Grenades = [] });
        check(pickup.Markers is [{ BombCarrier: true }] && Objects(thrown).Markers.Single(m => m.Key == "bomb").MotionKey !=
            start.Markers.Single(m => m.Key == "bomb").MotionKey, "pickup removes ground C4 and the next drop has no previous target");
        var airborne = new[] { GrenadeKind.HighExplosive, GrenadeKind.Flashbang, GrenadeKind.Smoke, GrenadeKind.Decoy,
            GrenadeKind.Molotov, GrenadeKind.Incendiary, GrenadeKind.Firebomb };
        check(airborne.All(type => Throw(smoke with { Type = type, Velocity = null }) is { InFlight: true, UtilitySymbol: not null }),
            "each utility type supports position-only samples and has visible artwork");
        var interrupted = FloorContext(thrown, now);
        check(objects.Project(interrupted with { Snapshot = interrupted.Snapshot! with { Freshness = DataFreshness.Stale } }).Markers.All(m => !m.InFlight),
            "stale data cancels object motion immediately");
        var live = Objects(thrown);
        check(Objects(thrown with { RoundNumber = 2 }).Markers.Where(m => m.InFlight).All(m => live.Markers.All(s => s.MotionKey != m.MotionKey)),
            "a round boundary resets every active object");
        var stale = projection.Project(Context(moving, now.AddMilliseconds(751)));
        check(stale.Markers.Count == 2 && stale.Markers[0].MotionKey != next.Markers[0].MotionKey, "expired HLAE falls back as a whole frame and resets movement across source boundaries");
        var map = new ManagedMatchMap("map", "Mirage", "de_mirage", 1);
        var match = new ManagedMatch("match", "Match", 3, new("A", "Alpha", "ALP", null, 0), new("B", "Bravo", "BRA", null, 0), new(TeamSide.CounterTerrorists, TeamRecognitionStatus.Manual, "B", 0, 0), new(TeamSide.Terrorists, TeamRecognitionStatus.Manual, "A", 0, 0)) { Maps = [map], Vetos = [new("map", "Mirage", "de_mirage", MapDecisionKind.Pick, "A", 3, 1)] };
        check(MatchPresentation.MapPick(match, map) == ("PICK · ALP", "Picked by Alpha"), "series pick comes from the explicit veto team identity independently of current CT/T sides");
        check(MatchPresentation.MapPick(match with { Vetos = [match.Vetos[0] with { Type = MapDecisionKind.Decider, TeamId = null }] }, map).Label == "DECIDER", "explicit decider is not invented as a team pick");
        check(MatchPresentation.MapPick(match with { Vetos = [] }, map).Label == "Pick unknown" && MatchPresentation.MapPick(match with { Vetos = [match.Vetos[0] with { TeamId = "foreign" }] }, map).Label == "Pick unassigned", "missing pick and foreign team assignment remain unresolved");
        check(MatchPresentation.MapPick(match with { Vetos = [match.Vetos[0], match.Vetos[0] with { TeamId = "B" }] }, map).Label == "Pick unknown", "conflicting veto decisions cannot silently select a pick team");
    }
}
