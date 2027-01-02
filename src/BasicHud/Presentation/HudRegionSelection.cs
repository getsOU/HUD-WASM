using SOU.Hud.Sdk;
using SOU.Live.Contracts;

namespace BasicHud.Presentation;

public enum HudArea { Resources, Shell, Scoreboard, Mvp, History, Radar, Series, Killfeed, CtRoster, TRoster, Player, Observed, Waiting, Sponsors, Production, Presentation, Result, Cameras }

/// <summary>Presentation dependencies only; the frame is read after a selection changes.</summary>
public sealed class HudRegionSelection(HudSessionSnapshot<HudOptions> frame, object?[] dependencies)
{
    public HudSessionSnapshot<HudOptions> Frame { get; } = frame;
    public object?[] Dependencies { get; } = dependencies;
    public static IEqualityComparer<HudRegionSelection> Comparer { get; } = new SelectionComparer();

    public static bool ResourcesChanged(HudArea area, string? playerKey, HudV3Graph? graph, BroadcastContext? previous, BroadcastContext current)
    {
        if (previous is null || !Equals(previous.ResolveMedia, current.ResolveMedia)) return true;
        // Containers pass resources to their independently subscribed descendants.
        if (area is HudArea.Shell or HudArea.CtRoster or HudArea.TRoster) return !ReferenceEquals(previous, current);
        if (area == HudArea.Radar) return !ReferenceEquals(previous.RadarCatalog, current.RadarCatalog)
            || !ReferenceEquals(previous.BoltRadarCatalog, current.BoltRadarCatalog) || !Equals(previous.ResolveAsset, current.ResolveAsset);
        if (area == HudArea.Cameras)
        {
            var cameraMatch = current.Match ?? graph?.ManagedMatch ?? graph?.GameMatch;
            bool RosterChanged(string team) => !(previous.Metadata.Rosters.GetValueOrDefault(team) ?? [])
                .SequenceEqual(current.Metadata.Rosters.GetValueOrDefault(team) ?? []);
            return !PlayercamPool.Sources(previous.Metadata, cameraMatch).SequenceEqual(PlayercamPool.Sources(current.Metadata, cameraMatch))
                || previous.Metadata.LeftTeamId != current.Metadata.LeftTeamId || previous.Metadata.RightTeamId != current.Metadata.RightTeamId
                || cameraMatch is { } managed && (RosterChanged(managed.TeamA.Id) || RosterChanged(managed.TeamB.Id));
        }
        if (area is HudArea.Presentation or HudArea.Mvp) return !ReferenceEquals(previous.Metadata, current.Metadata);
        if (area == HudArea.Killfeed)
        {
            var killMatch = graph?.ManagedMatch ?? graph?.GameMatch;
            string? Name(MetadataCatalog metadata, string? id) => id is not null && metadata.Matches(killMatch) && metadata.Players.TryGetValue(id, out var profile)
                ? HudView.Text(profile.Name, "") : null;
            if (graph?.KillOrder is { Keys.IsDefault: false } order)
                foreach (var key in order.Keys)
                    if (graph.GetKill(key) is { } kill)
                        foreach (var participant in new[] { kill.Killer, kill.Assister, kill.Victim, kill.TradedKill?.Victim })
                            if (Name(previous.Metadata, participant?.SteamId) != Name(current.Metadata, participant?.SteamId)) return true;
            return false;
        }
        if (area is not (HudArea.Player or HudArea.Observed)) return false;
        var steamId = (area == HudArea.Observed ? graph?.ObservedPlayer : playerKey is null ? null : graph?.Player(playerKey))?.Identity.SteamId;
        var match = graph?.ManagedMatch ?? graph?.GameMatch;
        if (area == HudArea.Observed && !PlayercamPool.Sources(previous.Metadata, match).SequenceEqual(PlayercamPool.Sources(current.Metadata, match))) return true;
        (string?, string?, string?) Profile(MetadataCatalog metadata) => steamId is not null && metadata.Matches(match) && metadata.Players.TryGetValue(steamId, out var profile)
            ? (profile.Name, profile.Avatar, area == HudArea.Observed ? PlayercamUrls.Viewer(profile.Camera) : null) : (null, null, null);
        return Profile(previous.Metadata) != Profile(current.Metadata);
    }

    public static HudRegionSelection Select(HudSessionSnapshot<HudOptions> state, HudArea area, string? playerKey = null)
    {
        var graph = state.Game;
        var info = graph?.Info;
        var panel = state.Panel;
        var values = new List<object?> { state.Ready, graph?.SessionId };
        void Match() { values.Add(graph?.ManagedMatch); values.Add(graph?.GameMatch); }
        void Field(string section, string name) => values.Add(panel?.Get(section, name)?.GetRawText());
        void Section(string section)
        {
            if (panel?.Values.TryGetValue(section, out var fields) == true)
                foreach (var field in fields.OrderBy(field => field.Key, StringComparer.Ordinal)) { values.Add(field.Key); values.Add(field.Value.GetRawText()); }
            if (panel?.References.TryGetValue(section, out var references) == true)
                foreach (var field in references.OrderBy(field => field.Key, StringComparer.Ordinal)) { values.Add(field.Key); values.Add(field.Value); }
        }
        void Player(HudPlayerPartsV3? player, bool pose = false)
        {
            values.Add(player?.Identity); values.Add(player?.Vitals); values.Add(player?.Equipment);
            values.Add(player?.Weapons); values.Add(player?.Statistics);
            if (pose) values.Add(player?.Pose);
        }
        void OrderedObjects(HudObjectKindV3 kind, HudOrderV3? order)
        {
            values.Add(order);
            if (graph is not null && order is not null && !order.Keys.IsDefault)
                foreach (var key in order.Keys) values.Add(graph.GetObject(kind, key));
        }
        switch (area)
        {
            case HudArea.Resources:
                Match();
                foreach (var team in new[] { state.Options?.Match?.Left, state.Options?.Match?.Right })
                {
                    values.Add(team?.Id);
                    if (team?.SteamIds is { IsDefault: false } ids) foreach (var id in ids) values.Add(id);
                    values.Add(null);
                }
                if (state.Options?.Players is { } profiles)
                    foreach (var profile in profiles.OrderBy(profile => profile.Key, StringComparer.Ordinal)) { values.Add(profile.Key); values.Add(profile.Value); }
                break;
            case HudArea.Shell:
                foreach (var name in new[] { "scene", "horizontalPlayercards", "hideRosters", "hideObservedPlayer", "hideRadar", "hideKillfeed", "hideRoundHistory", "hideSeries", "hideSponsors" }) Field("display", name);
                values.Add(graph?.ObservedPlayer is not null);
                values.Add((graph?.ManagedMatch ?? graph?.GameMatch)?.PresentationResult is not null); break;
            case HudArea.Cameras:
                Match(); values.Add(info?.Map); values.Add(graph?.ObservedPlayer?.Identity.SteamId);
                foreach (var name in new[] { "scene", "agentsOnly", "hideObservedPlayer", "hideRosters" }) Field("display", name);
                break;
            case HudArea.Scoreboard:
                values.Add(graph?.Freshness);
                values.Add(info?.Map); values.Add(info?.Phase); values.Add(info?.RoundNumber); values.Add(info?.RoundPhase);
                values.Add(info?.Ct); values.Add(info?.T); values.Add(info?.RoundBomb); values.Add(graph?.Clock);
                if (graph?.Clock?.Bomb is { PlayerSteamId: { } defuser }
                    && BombClockView.SourceState(graph.Clock.Bomb.State, info?.RoundBomb, graph.Clock.Countdown?.Phase) == BombStatus.Defusing)
                    values.Add(graph.Players.Values.FirstOrDefault(player => player.Identity.SteamId == defuser)?.Equipment.DefuseKit);
                values.Add(state.Options?.Caption); Match(); Field("display", "caption"); Field("display", "hideSeries"); Field("branding", "logo"); break;
            case HudArea.History:
                values.Add(info?.RoundWins); values.Add(info?.RoundNumber); values.Add(info?.RoundPhase); values.Add(info?.Phase);
                values.Add(info?.RoundBomb); values.Add(graph?.Clock?.Countdown?.Phase); values.Add(graph?.Clock?.Bomb?.State); Match(); break;
            case HudArea.Mvp:
                values.Add(graph?.Freshness); values.Add(info?.Map); values.Add(info?.Phase); values.Add(info?.RoundNumber);
                values.Add(info?.RoundPhase); values.Add(info?.RoundWinner); Match(); Field("display", "agentsOnly"); Field("display", "portraitAlignment");
                values.Add(graph?.Roster);
                if (graph is not null)
                    foreach (var player in graph.Players.OrderBy(player => player.Key, StringComparer.Ordinal))
                    { values.Add(player.Key); values.Add(player.Value.Identity); values.Add(player.Value.Statistics); }
                break;
            case HudArea.Series:
                values.Add(info?.Map); values.Add(info?.Phase); values.Add(info?.RoundPhase);
                values.Add(info?.RoundBomb); values.Add(graph?.Clock?.Countdown?.Phase); values.Add(graph?.Clock?.Bomb?.State); Match(); break;
            case HudArea.CtRoster:
            case HudArea.TRoster:
                var side = area == HudArea.CtRoster ? TeamSide.CounterTerrorists : TeamSide.Terrorists;
                values.Add(side == TeamSide.CounterTerrorists ? info?.Ct?.Name : info?.T?.Name); Match();
                if (graph?.Roster is { Players.IsDefault: false } roster)
                    foreach (var key in roster.Players)
                    {
                        var identity = graph.Player(key)?.Identity;
                        if (identity?.Side == side) { values.Add(key); values.Add(identity); }
                    }
                break;
            case HudArea.Player:
            case HudArea.Observed:
                values.Add(graph?.Freshness); values.Add(info?.Map); values.Add(info?.RoundNumber);
                if (area == HudArea.Player) { values.Add(info?.RoundPhase); values.Add(info?.Phase); }
                values.Add(area == HudArea.Observed ? (object?)graph?.Roster?.Observed
                    : graph?.Player(playerKey ?? "")?.Identity.SteamId is { Length: > 0 } steamId && graph.ObservedPlayer?.Identity.SteamId == steamId);
                Match(); Field("display", "agentsOnly"); Field("display", "portraitAlignment");
                Player(area == HudArea.Observed ? graph?.ObservedPlayer : playerKey is null ? null : graph?.Player(playerKey));
                break;
            case HudArea.Radar:
                values.Add(info?.Map); values.Add(info?.RoundNumber); values.Add(info?.RoundPhase); values.Add(info?.Phase);
                values.Add(info?.Mode); values.Add(graph?.Freshness);
                values.Add(graph?.Roster); values.Add(graph?.Radar); values.Add(info?.RoundBomb);
                var bomb = graph?.Clock?.Bomb;
                values.Add(bomb?.State); values.Add(bomb?.PlayerSteamId); values.Add(bomb?.Position);
                values.Add(graph?.Clock?.Countdown?.Phase is CountdownPhase.FreezeTime or CountdownPhase.Warmup);
                if (graph is not null)
                {
                    foreach (var player in graph.Players.OrderBy(player => player.Key, StringComparer.Ordinal))
                    {
                        values.Add(player.Key); values.Add(player.Value.Identity); values.Add(player.Value.Vitals); values.Add(player.Value.Pose);
                        values.Add(player.Value.Equipment.Weapons is { IsDefault: false } weapons && weapons.Any(w => w.Type == WeaponCategory.Bomb));
                    }
                    if (graph.Radar is { Players.IsDefault: false } radar)
                        foreach (var key in radar.Players) values.Add(graph.GetRadarPlayer(key));
                }
                OrderedObjects(HudObjectKindV3.Grenade, graph?.GrenadeOrder); Section("radar"); break;
            case HudArea.Killfeed:
                values.Add(info?.Map); Match(); Field("display", "hideTrades"); OrderedObjects(HudObjectKindV3.Kill, graph?.KillOrder); break;
            case HudArea.Waiting:
                values.Add(graph?.Info is not null); break;
            case HudArea.Sponsors: Match(); Section("branding"); Field("display", "hideSponsors"); break;
            case HudArea.Production: Section("production"); break;
            case HudArea.Result:
                values.Add((graph?.ManagedMatch ?? graph?.GameMatch)?.PresentationResult);
                Field("production", "title"); Field("production", "subtitle"); Field("branding", "logo");
                break;
            case HudArea.Presentation:
                // Presentation views consume broad statistics, but not motion or provider timestamps.
                values.Add(info is null ? null : info with { Provider = null }); Match();
                values.Add(graph?.Roster); values.Add(graph?.Freshness); values.Add(graph?.Clock);
                if (graph is not null) foreach (var player in graph.Players.OrderBy(player => player.Key, StringComparer.Ordinal)) { values.Add(player.Key); Player(player.Value); }
                foreach (var section in new[] { "production", "feature", "branding", "display", "recordingEconomy", "recordingCompare", "recordingSides", "recordingMultikills", "recordingBuys", "recordingEvidence" }) Section(section);
                break;
        }
        return new(state, values.ToArray());
    }

    private sealed class SelectionComparer : IEqualityComparer<HudRegionSelection>
    {
        public bool Equals(HudRegionSelection? x, HudRegionSelection? y) => ReferenceEquals(x, y) || x is not null && y is not null && x.Dependencies.SequenceEqual(y.Dependencies);
        public int GetHashCode(HudRegionSelection value) { var hash = new HashCode(); foreach (var item in value.Dependencies) hash.Add(item); return hash.ToHashCode(); }
    }
}

public sealed record HudRegionPresentation(HudV3Graph? Graph, BroadcastContext Context, DisplayOptions Options)
{
    public PlayerState? Player(string key)
    {
        if (Graph?.Roster is not { Players.IsDefault: false } roster) return null;
        var index = roster.Players.IndexOf(key);
        return index >= 0 && index < Context.Players.Count ? Context.Players[index] : null;
    }
}
