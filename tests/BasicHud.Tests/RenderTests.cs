using BasicHud.Components;
using BasicHud.Presentation;
using BasicHud.Views;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SOU.Live.Contracts;

// Use the actual Razor sources and production _Imports, not a test copy of either component.
// RenderTree is the framework's renderer-test surface; no browser or third-party test runtime.
#pragma warning disable BL0006
static class RenderTests
{
    public static async Task Run(Action<bool, string> check)
    {
        using var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var renderer = new TestRenderer(services, services.GetRequiredService<ILoggerFactory>());
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var startDisplay = renderer.Attach(new ScheduledStart());
            var plannedStart = DateTimeOffset.Parse("2026-11-06T19:00:00+01:00", System.Globalization.CultureInfo.InvariantCulture);
            var delayedStart = new MatchStartView(plannedStart, plannedStart.AddMinutes(45));
            await renderer.Render(startDisplay, new() { [nameof(ScheduledStart.Schedule)] = delayedStart, [nameof(ScheduledStart.Now)] = plannedStart.AddMinutes(10) });
            var localPlanned = TimeZoneInfo.ConvertTime(plannedStart, TimeZoneInfo.Local).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            var localDelayed = TimeZoneInfo.ConvertTime(delayedStart.Delayed!.Value, TimeZoneInfo.Local).ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            check(renderer.HasText(startDisplay, "DELAYED START") && renderer.HasText(startDisplay, "35:00") && renderer.HasText(startDisplay, localDelayed) && renderer.HasText(startDisplay, localPlanned) && renderer.HasElement(startDisplay, "time"), "delayed start display shows the effective countdown with both dates in local time and no timezone suffix");
            await renderer.Render(startDisplay, new() { [nameof(ScheduledStart.Schedule)] = delayedStart with { Planned = null }, [nameof(ScheduledStart.Class)] = "break-clock" });
            check(renderer.HasText(startDisplay, "DELAYED START") && !renderer.HasText(startDisplay, "Originally ") && renderer.HasAttribute(startDisplay, "class", "break-clock is-delayed"), "break-style delayed start works without inventing an original planned time");
            await renderer.Render(startDisplay, new() { [nameof(ScheduledStart.Now)] = delayedStart.Effective!.Value });
            check(!renderer.HasElement(startDisplay, "div") && !renderer.HasElement(startDisplay, "time"), "the entire delayed-start block disappears exactly when the running countdown reaches its target");
            await renderer.Render(startDisplay, new() { [nameof(ScheduledStart.Schedule)] = delayedStart with { Delayed = delayedStart.Delayed!.Value.AddMinutes(10) } });
            check(renderer.HasText(startDisplay, "DELAYED START") && renderer.HasText(startDisplay, "10:00"), "a newly postponed future start reappears after an earlier target elapsed");
            await renderer.Render(startDisplay, new() { [nameof(ScheduledStart.Schedule)] = delayedStart with { Delayed = null } });
            check(!renderer.HasElement(startDisplay, "div") && !renderer.HasElement(startDisplay, "time"), "clearing a delay hides the complete block when the regular start has already elapsed");
            await renderer.Render(startDisplay, new() { [nameof(ScheduledStart.Schedule)] = new MatchStartView(null, null) });
            check(renderer.HasText(startDisplay, "Start time not set") && !renderer.HasElement(startDisplay, "time"), "missing start times omit timestamps rather than displaying a default date");
            var image = renderer.Attach(new ImageTile());
            var roundKills = renderer.Attach(new RoundKillIndicator());
            var roundPlayer = new PlayerState("round-player", "Round player", TeamSide.CounterTerrorists, PlayerActivity.Playing, 100) { RoundKills = 2 };
            await renderer.Render(roundKills, new() { [nameof(RoundKillIndicator.Player)] = roundPlayer, [nameof(RoundKillIndicator.Context)] = BroadcastContext.Empty });
            check(renderer.HasAttribute(roundKills, "aria-label", "Kills this round: 2") && renderer.AttributeValues(roundKills, "data-ui-icon").Count(icon => icon == "kills") == 2 && !renderer.HasText(roundKills, "2") && !renderer.HasDescendantAttribute(roundKills, "class", "round-kill-item new-round-kill"), "initial round kills show one icon per kill with no visible number or invented animation");
            await renderer.Render(roundKills, new() { [nameof(RoundKillIndicator.Player)] = roundPlayer with { RoundKills = 3, Health = 0 } });
            check(renderer.HasAttribute(roundKills, "aria-label", "Kills this round: 3") && renderer.AttributeValues(roundKills, "data-ui-icon").Count(icon => icon == "kills") == 3 && renderer.AttributeValues(roundKills, "class").Count(value => value == "round-kill-item new-round-kill") == 1, "a confirmed increase adds and animates only the new kill icon, retaining earlier kills after death");
            var freezeContext = BroadcastContext.Empty with { Snapshot = new(2, Guid.NewGuid(), 1, DateTimeOffset.UtcNow, DataFreshness.Live, new GameState("de_mirage", MatchPhase.Live, 2, RoundPhase.FreezeTime, new(null, 0), new(null, 0), null, [])) };
            await renderer.Render(roundKills, new() { [nameof(RoundKillIndicator.Context)] = freezeContext });
            check(!renderer.HasElement(roundKills, "span"), "freeze hides round kills even when the source counter has not yet reset");
            foreach (var count in new int?[] { 0, null, -1 })
            {
                await renderer.Render(roundKills, new() { [nameof(RoundKillIndicator.Player)] = roundPlayer with { RoundKills = count }, [nameof(RoundKillIndicator.Context)] = BroadcastContext.Empty });
                check(!renderer.HasElement(roundKills, "span"), $"zero, unknown and invalid round kills have no empty indicator ({count})");
            }
            var observedRoundKills = renderer.Attach(new ObservedPlayer());
            await renderer.Render(observedRoundKills, new() { [nameof(ObservedPlayer.Player)] = roundPlayer, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
            check(!renderer.HasComponent(observedRoundKills, typeof(RoundKillIndicator)), "observer remains free of the playercard round-kill indicator");
            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = "/cast-media/first.png", [nameof(ImageTile.Label)] = "Alpha" });
            check(renderer.HasElement(image, "img"), "actual ImageTile Razor renders its supplied image");
            var imageHandler = renderer.ErrorHandler(image);
            check(imageHandler != 0, "actual product ImageTile registers a native onerror callback, never a literal @onerror attribute");
            await renderer.DispatchEventAsync(imageHandler, null, EventArgs.Empty);
            check(!renderer.HasElement(image, "img") && renderer.HasElement(image, "span") && renderer.HasText(image, "A"), "dispatching the registered image error renders the neutral monogram");
            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = "/cast-media/first.png", [nameof(ImageTile.Label)] = "Alpha" });
            check(!renderer.HasElement(image, "img"), "rerendering the failed source retains the fallback instead of requesting it again");
            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = "/cast-media/second.png", [nameof(ImageTile.Label)] = "Bravo" });
            check(renderer.HasElement(image, "img") && renderer.ErrorHandler(image) != 0, "a changed image source resets the failure and registers its callback");
            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = "/cast-media/live.png", [nameof(ImageTile.Label)] = "Alpha", [nameof(ImageTile.OmitFallback)] = true });
            await renderer.DispatchEventAsync(renderer.ErrorHandler(image), null, EventArgs.Empty);
            check(!renderer.HasElement(image, "img") && !renderer.HasElement(image, "span"), "failed compact live portraits omit their entire image box");
            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = null, [nameof(ImageTile.OmitFallback)] = true });
            check(!renderer.HasElement(image, "img") && !renderer.HasElement(image, "span"), "missing compact live images have no monogram placeholder");
            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = null, [nameof(ImageTile.Label)] = "Bravo", [nameof(ImageTile.OmitFallback)] = false });
            check(renderer.HasText(image, "B"), "presentation images retain neutral monograms independently of compact live omission");

            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = null, [nameof(ImageTile.FallbackSource)] = "assets/agents/ct-1.png", [nameof(ImageTile.Label)] = "Alpha", [nameof(ImageTile.OmitFallback)] = true });
            check(renderer.HasAttribute(image, "src", "assets/agents/ct-1.png") && renderer.HasAttribute(image, "alt", "Alpha (placeholder)"), "missing player images use the local agent and identify it as a placeholder");
            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = "/cast-media/player.png" });
            check(renderer.HasAttribute(image, "src", "/cast-media/player.png"), "a supplied player portrait takes priority over the agent");
            await renderer.DispatchEventAsync(renderer.ErrorHandler(image), null, EventArgs.Empty);
            check(renderer.HasAttribute(image, "src", "assets/agents/ct-1.png"), "a failed supplied portrait falls back to its agent");
            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = "/cast-media/player.png" });
            check(renderer.HasAttribute(image, "src", "assets/agents/ct-1.png"), "ordinary snapshots do not retry a failed supplied portrait");
            await renderer.DispatchEventAsync(renderer.ErrorHandler(image), null, EventArgs.Empty);
            check(!renderer.HasElement(image, "img"), "a failed agent terminates image retries and respects the final fallback policy");
            await renderer.Render(image, new() { [nameof(ImageTile.FallbackSource)] = "assets/agents/t-1.png" });
            check(renderer.HasAttribute(image, "src", "assets/agents/t-1.png"), "a side change resets the agent image even when the supplied portrait is still unavailable");
            await renderer.Render(image, new() { [nameof(ImageTile.Source)] = "/cast-media/new-player.png" });
            check(renderer.HasAttribute(image, "src", "/cast-media/new-player.png"), "a newly supplied player image replaces the fallback immediately");
            var weapon = renderer.Attach(new EquipmentIcon());
            var effectImage = renderer.Attach(new ImageTile());
            await renderer.Render(effectImage, new() { [nameof(ImageTile.Source)] = "/cast-media/portrait.png", [nameof(ImageTile.FallbackSource)] = "assets/agents/ct-1.png", [nameof(ImageTile.Effects)] = new PortraitEffects(true, true, true), [nameof(ImageTile.OmitFallback)] = true });
            check(renderer.HasElement(effectImage, "canvas") && renderer.HasAttribute(effectImage, "data-smoke", "true") && renderer.HasAttribute(effectImage, "data-fire", "true") && renderer.HasAttribute(effectImage, "data-flash", "true"), "actual avatar passes independent simultaneous conditions to the procedural Motion renderer");
            check(renderer.HasAttribute(effectImage, "style", "--avatar-mask:url(\"/cast-media/portrait.png\")") && renderer.HasAttribute(effectImage, "aria-hidden", "true"), "avatar mask uses the actual supplied image and decorative layers stay out of accessibility text");
            await renderer.Render(effectImage, new() { [nameof(ImageTile.Position)] = "center top" });
            check(renderer.HasAttribute(effectImage, "style", "--avatar-position:center top;object-position:center top"), "portrait image and alpha effects share the same top-anchored position");
            await renderer.DispatchEventAsync(renderer.ErrorHandler(effectImage), null, EventArgs.Empty);
            check(renderer.HasAttribute(effectImage, "src", "assets/agents/ct-1.png") && renderer.HasAttribute(effectImage, "style", "--avatar-mask:url(\"assets/agents/ct-1.png\")"), "failed profile image updates both portrait and alpha mask to the agent fallback");
            check(renderer.HasAttribute(effectImage, "style", "--avatar-position:center top;object-position:center top"), "agent fallback preserves the selected portrait alignment");
            await renderer.Render(effectImage, new() { [nameof(ImageTile.Effects)] = PortraitEffects.None });
            check(renderer.HasElement(effectImage, "canvas") && renderer.HasAttribute(effectImage, "data-smoke", "false") && renderer.HasAttribute(effectImage, "data-flash", "false") && renderer.HasAttribute(effectImage, "data-fire", "false"), "cleared live conditions retain the canvas for Motion to reverse from its current intensity");
            await renderer.Render(effectImage, new() { [nameof(ImageTile.EffectsAllowed)] = false });
            check(renderer.HasElement(effectImage, "img") && !renderer.HasElement(effectImage, "canvas"), "dead or stale portraits immediately remove the effect canvas while keeping the image");
            await renderer.Render(effectImage, new() { [nameof(ImageTile.EffectsAllowed)] = true });
            await renderer.Render(effectImage, new() { [nameof(ImageTile.Effects)] = new PortraitEffects(true, false, false) });
            await renderer.DispatchEventAsync(renderer.ErrorHandler(effectImage), null, EventArgs.Empty);
            check(!renderer.HasElement(effectImage, "img") && !renderer.HasAttribute(effectImage, "class", "avatar-effects"), "a failed fallback leaves no orphan avatar effect or image retry loop");
            await renderer.Render(weapon, new() { [nameof(EquipmentIcon.Name)] = "WEAPON_KNIFE_SURVIVAL_BOWIE" });
            check(renderer.HasAttribute(weapon, "src", "assets/weapons/knife_survival_bowie.svg") && renderer.ErrorHandler(weapon) != 0, "equipment Razor uses the original local silhouette with a real error callback");
            await renderer.DispatchEventAsync(renderer.ErrorHandler(weapon), null, EventArgs.Empty);
            check(!renderer.HasElement(weapon, "img") && !renderer.HasElement(weapon, "svg") && renderer.HasText(weapon, "Knife"), "unavailable equipment artwork retains its label without a fabricated replacement icon");

            var status = renderer.Attach(new StatusIcon());
            foreach (var name in new[] { "health", "kills", "armor", "helmet", "kit", "dead", "headshot", "wallbang", "blind", "smoke", "noscope", "flashassist", "fire", "time", "hostage" })
            {
                await renderer.Render(status, new() { [nameof(StatusIcon.Name)] = name, [nameof(StatusIcon.Label)] = name });
                check(renderer.HasDescendantAttribute(status, "data-ui-icon", name) && renderer.HasDescendantAttribute(status, "href", $"assets/icons/hud-ui.svg#{name}") && !renderer.HasElement(status, "img"), $"shared {name} status uses the semantic outline in every HUD view");
            }
            await renderer.Render(status, new() { [nameof(StatusIcon.Name)] = "bomb", [nameof(StatusIcon.Label)] = "Bomb carrier" });
            check(renderer.HasDescendantAttribute(status, "data-ui-icon", "bomb") && !renderer.HasElement(status, "img"), "bomb carrier status uses the shared matchbar bomb outline");
            await renderer.Render(status, new() { [nameof(StatusIcon.Name)] = "health", [nameof(StatusIcon.Label)] = "Health" });
            check(renderer.HasDescendantAttribute(status, "data-ui-icon", "health"), "switching from failed original art to a status outline remains available");
            await renderer.Render(status, new() { [nameof(StatusIcon.Name)] = "future-status", [nameof(StatusIcon.Label)] = "Future status" });
            check(!renderer.HasElement(status, "img") && !renderer.HasElement(status, "svg") && renderer.HasText(status, "Future status"), "unknown status uses its honest label without guessing artwork");

            var uiIcon = renderer.Attach(new HudUiIcon());
            await renderer.Render(uiIcon, new() { [nameof(HudUiIcon.Name)] = "health", [nameof(HudUiIcon.Label)] = "Health" });
            check(renderer.HasElement(uiIcon, "svg") && renderer.HasAttribute(uiIcon, "aria-label", "Health") && renderer.HasAttribute(uiIcon, "stroke", "currentColor")
                && renderer.HasAttribute(uiIcon, "href", "assets/icons/hud-ui.svg#health"), "shared outline uses a local SVG symbol with an accessible label and inherited color");
            await renderer.Render(uiIcon, new() { [nameof(HudUiIcon.Name)] = "bomb", [nameof(HudUiIcon.Label)] = "Bomb carrier" });
            check(renderer.HasDescendantAttribute(uiIcon, "data-ui-icon", "bomb") && renderer.HasElement(uiIcon, "svg"), "outline component shares the matchbar bomb geometry");
            await renderer.Render(uiIcon, new() { [nameof(HudUiIcon.Name)] = "headshot", [nameof(HudUiIcon.Label)] = "Headshot" });
            check(renderer.HasAttribute(uiIcon, "data-ui-icon", "headshot"), "approved custom headshot outline is enabled in the shared icon system");

            var livePlayer = renderer.Attach(new LivePlayerCard());
            var agentPlayer = new PlayerState("agent", "Agent player", TeamSide.CounterTerrorists, null, 100) { ObserverSlot = 0 };
            await renderer.Render(livePlayer, new() { [nameof(LivePlayerCard.Player)] = agentPlayer, [nameof(LivePlayerCard.Context)] = BroadcastContext.Empty });
            check(renderer.HasDescendantAttribute(livePlayer, "src", "assets/agents/ct-0.png"), "actual live roster uses slot zero's CT agent when the manager supplies no portrait");
            await renderer.Render(livePlayer, new() { [nameof(LivePlayerCard.Player)] = agentPlayer with { Health = 5 } });
            check(renderer.HasText(livePlayer, "5") && renderer.HasAttribute(livePlayer, "style", "--player-health:5%")
                && !renderer.HasAttribute(livePlayer, "class", "health-track"), "five HP drives both the number and card-content fill without a second loadout health layer");
            var agentObserved = renderer.Attach(new ObservedPlayer());
            await renderer.Render(agentObserved, new() { [nameof(ObservedPlayer.Player)] = agentPlayer, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
            check(renderer.HasDescendantAttribute(agentObserved, "src", "assets/agents/ct-0.png"), "the observer and roster use the same slot agent");
            await renderer.Render(livePlayer, new() { [nameof(LivePlayerCard.Player)] = agentPlayer with { Side = TeamSide.Terrorists, Health = 0 }, [nameof(LivePlayerCard.Context)] = BroadcastContext.Empty });
            check(renderer.HasDescendantAttribute(livePlayer, "src", "assets/agents/t-0.png"), "a side swap updates the portrait even on a dead-player card");
            await renderer.Render(livePlayer, new() { [nameof(LivePlayerCard.Player)] = new PlayerState("1", "Rogue &lt;script&gt;", TeamSide.CounterTerrorists, null, null), [nameof(LivePlayerCard.Context)] = BroadcastContext.Empty });
            check(renderer.HasText(livePlayer, "Rogue <script>") && !renderer.HasMarkup(livePlayer, "Rogue"), "decoded source names remain actual Razor text, never markup");
            await renderer.Render(livePlayer, new() { [nameof(LivePlayerCard.Player)] = new PlayerState("1", "Dead player", TeamSide.CounterTerrorists, null, 0), [nameof(LivePlayerCard.Context)] = BroadcastContext.Empty });
            check((renderer.HasAttribute(livePlayer, "class", "card-death") || renderer.HasMarkup(livePlayer, "class=\"card-death\"")) && !renderer.HasAttribute(livePlayer, "class", "card-loadout") && !renderer.HasAttribute(livePlayer, "class", "card-health"), "dead reference card retains identity but replaces health and loadout with the death cue");
            check(renderer.HasDescendantAttribute(livePlayer, "data-ui-icon", "kills") && renderer.HasDescendantAttribute(livePlayer, "data-ui-icon", "dead"), "live card opts into Lucide kill/death outlines without replacing the shared status renderer");
            var spotlight = renderer.Attach(new SpotlightView());
            var agentPanel = new HudPanelState(1, new() { ["feature"] = new() { ["player"] = JsonSerializer.SerializeToElement("agent") }, ["display"] = new() { ["agentsOnly"] = JsonSerializer.SerializeToElement(false) } })
            { References = new() { ["feature"] = new() { ["player"] = new("agent", "Agent player", "/cast-media/featured.png", null, false) } } };
            var agentContext = new BroadcastContext(new(2, Guid.NewGuid(), 1, DateTimeOffset.UtcNow, DataFreshness.Live, new GameState(null, MatchPhase.Live, 1, RoundPhase.Live, new("CT", 0), new("T", 0), agentPlayer, [agentPlayer])), agentPanel, MetadataCatalog.Empty, DateTimeOffset.UtcNow, path => path);
            var observerPanel = new HudPanelState(1, new() { ["branding"] = new() { ["sponsors"] = JsonSerializer.SerializeToElement(new[] { "/cast-media/sponsor.png" }) } });
            await renderer.Render(agentObserved, new() { [nameof(ObservedPlayer.Player)] = agentPlayer, [nameof(ObservedPlayer.Context)] = agentContext with { Panel = observerPanel } });
            check(renderer.HasAttribute(agentObserved, "class", "observed-hero") && renderer.HasAttribute(agentObserved, "class", "observed-summary"), "observer reference layout separates the large portrait from its compact information strip");
            check(!renderer.HasDescendantAttribute(agentObserved, "src", "/cast-media/sponsor.png"), "observer card does not duplicate sponsors placed above the killfeed");
            await renderer.Render(spotlight, new() { [nameof(SpotlightView.Context)] = agentContext });
            check(renderer.HasDescendantAttribute(spotlight, "src", "/cast-media/featured.png"), "actual spotlight displays its supplied player image in normal mode");
            agentPanel.Values["display"]["agentsOnly"] = JsonSerializer.SerializeToElement(true);
            await renderer.Render(spotlight, new() { [nameof(SpotlightView.Context)] = agentContext });
            check(!renderer.HasDescendantAttribute(spotlight, "src", "/cast-media/featured.png") && renderer.HasDescendantAttribute(spotlight, "src", "assets/agents/ct-0.png"), "actual spotlight switches its featured image to the side/slot agent on panel changes");
            agentPanel.Values["display"]["agentsOnly"] = JsonSerializer.SerializeToElement(false);
            await renderer.Render(spotlight, new() { [nameof(SpotlightView.Context)] = agentContext });
            check(renderer.HasDescendantAttribute(spotlight, "src", "/cast-media/featured.png"), "disabling agents-only restores the selected image in the existing Razor component");
            var profilePanel = new HudPanelState(1, new() { ["feature"] = new() { ["player"] = JsonSerializer.SerializeToElement("offline-player") } })
            { References = new() { ["feature"] = new() { ["player"] = new("offline-player", "Alice &amp; Bob", null, null, false) } } };
            await renderer.Render(spotlight, new() { [nameof(SpotlightView.Context)] = BroadcastContext.Empty with { Panel = profilePanel } });
            check(renderer.HasDescendantText(spotlight, "Alice &amp; Bob") && !renderer.HasDescendantText(spotlight, "Alice & Bob"), "actual offline spotlight preserves public profile/reference text without game-source decoding");

            var radar = renderer.Attach(new Radar());
            string? failedOverview = null;
            const string overview = "/cast-media/overview.png";
            await renderer.Render(radar, new()
            {
                [nameof(Radar.View)] = new RadarView("Configured overview", overview, []),
                [nameof(Radar.OverviewFailed)] = EventCallback.Factory.Create<string>(new object(), value => failedOverview = value),
            });
            check(renderer.HasElement(radar, "image"), "actual Radar Razor renders its configured SVG overview");
            var overviewHandler = renderer.ErrorHandler(radar);
            check(overviewHandler != 0, "actual product Radar registers a native SVG image onerror callback");
            await renderer.DispatchEventAsync(overviewHandler, null, EventArgs.Empty);
            check(failedOverview == overview, "dispatching the SVG image error invokes OverviewFailed with the actual image identity");
            await renderer.Render(radar, new()
            {
                [nameof(Radar.View)] = new RadarView("Player positions", overview,
                [new("one", "3", 33.12345, 49.98765, 12, TeamSide.CounterTerrorists, false, "player")])
                { SampleKey = "source:42" }
            });
            check(renderer.HasAttribute(radar, "data-radar-x", "33.123") && renderer.HasAttribute(radar, "data-radar-y", "49.988")
                && renderer.HasAttribute(radar, "data-radar-sample", "source:42")
                && renderer.HasDescendantAttribute(radar, "href", "assets/radar-digits.svg#digit-3"),
                "actual radar publishes precise motion targets and the existing Arimo numeral outline without owning animation styles");
            await renderer.Render(radar, new()
            {
                [nameof(Radar.View)] = new RadarView("Utility", overview,
                [new("grenade:1", "Decoy", 10.123456789, 23.987654321, null, null, false, "grenade") { InFlight = true, UtilitySymbol = "utility-decoy" },
                 new("grenade:2", "Smoke", 56.123456, 43.987654, null, null, false, "smoke")])
            });
            check(renderer.HasAttribute(radar, "data-radar-x", "10.123456789") && renderer.HasAttribute(radar, "data-radar-y", "23.987654321")
                && renderer.HasAttribute(radar, "transform", "translate(56.123456 43.987654)")
                && renderer.HasAttribute(radar, "href", "assets/icons/hud-ui.svg#utility-decoy"),
                "flight targets and stationary effects retain fractional precision with decoy artwork");
            await renderer.Render(radar, new() { [nameof(Radar.View)] = new RadarView("Relative positions", null, [new("one", "1", 50, 50, 0, TeamSide.CounterTerrorists, false, "player")]) });
            check(!renderer.HasElement(radar, "svg") && renderer.HasMarkup(radar, "Radar unavailable"), "an unavailable map renders one compact exceptional indicator and no substitute grid or relative markers");

            var referenceGame = new GameState("de_dust2", MatchPhase.Live, 5, RoundPhase.Live, new("CT", 3), new("T", 1), null, [])
            { Countdown = new(CountdownPhase.Live, 90), RoundWins = [new(1, TeamSide.CounterTerrorists, RoundWinReason.TimeExpired)] };
            var referenceMatch = new ManagedMatch("match", "Match", 3, new("a", "Alpha", "A", null, 1), new("b", "Bravo", "B", null, 0),
                new(TeamSide.CounterTerrorists, TeamRecognitionStatus.Recognized, "b", 0, 0), new(TeamSide.Terrorists, TeamRecognitionStatus.Recognized, "a", 0, 0))
            { Maps = [new("inferno", "Inferno", "de_inferno", 2)] };
            BroadcastContext reference = new(new(2, Guid.NewGuid(), 1, null, DataFreshness.Live, referenceGame) { ManagedMatch = referenceMatch }, null, MetadataCatalog.Empty, DateTimeOffset.UtcNow, _ => null);
            var scoreboard = renderer.Attach(new Scoreboard());
            await renderer.Render(scoreboard, new() { [nameof(Scoreboard.Context)] = reference, [nameof(Scoreboard.View)] = HudView.From(reference.Snapshot), [nameof(Scoreboard.Caption)] = "Chosen caption" });
            check(renderer.HasText(scoreboard, "Chosen caption") && renderer.HasText(scoreboard, "ROUND 5") && !renderer.HasText(scoreboard, "de_dust2") && !renderer.HasAttribute(scoreboard, "class", "match-meta"), "actual header renders one caption and central round without diagnostic map/phase/series strip");
            check(renderer.HasAttribute(scoreboard, "aria-label", "Bravo: 0 maps won in best of 3") && renderer.HasAttribute(scoreboard, "aria-label", "Alpha: 1 maps won in best of 3"), "actual side-aligned series marks follow swapped team identities instead of TeamA order");
            var competitionMatch = referenceMatch with { Competition = new("event", "ESEA League", "season", "Season 52", [new("division", "Division 3", CompetitionSectionKind.Division), new("group", "Group B", CompetitionSectionKind.Group)], "Round 4") };
            var competitionContext = reference with { Snapshot = reference.Snapshot! with { ManagedMatch = competitionMatch } };
            await renderer.Render(scoreboard, new() { [nameof(Scoreboard.Context)] = competitionContext });
            check(renderer.HasText(scoreboard, "ESEA League Season 52") && renderer.HasText(scoreboard, "Division 3 | Group B | Round 4"), "scoreboard splits tournament/season from the section path and competition round");
            check(renderer.HasDescendantAttribute(scoreboard, "src", "assets/branding/sou-wordmark.png") && renderer.HasDescendantAttribute(scoreboard, "data-image-fallback", "true"), "scoreboard defaults to the local sOU wordmark between competition fields");
            var logoPanel = new HudPanelState(1, new() { ["branding"] = new() { ["logo"] = JsonSerializer.SerializeToElement("/cast-media/broadcast.png") } });
            await renderer.Render(scoreboard, new() { [nameof(Scoreboard.Context)] = competitionContext with { Panel = logoPanel, ResolveMedia = path => path == "/cast-media/broadcast.png" ? path : null } });
            check(renderer.HasDescendantAttribute(scoreboard, "src", "/cast-media/broadcast.png") && !renderer.HasDescendantAttribute(scoreboard, "src", "assets/branding/sou-wordmark.png"), "scoreboard replaces its center wordmark with the resolved panel broadcast logo");
            await renderer.Render(scoreboard, new() { [nameof(Scoreboard.Context)] = competitionContext with { Panel = logoPanel } });
            check(renderer.HasDescendantAttribute(scoreboard, "src", "assets/branding/sou-wordmark.png"), "unresolvable panel logos restore the packaged wordmark instead of using an unsafe media path");
            await renderer.Render(scoreboard, new() { [nameof(Scoreboard.Context)] = reference });
            check(renderer.HasText(scoreboard, "Chosen caption") && !renderer.HasText(scoreboard, "Division 3 | Group B | Round 4"), "missing competition restores caption fallback without retaining another match's section path");
            var liveBranding = renderer.Attach(new LiveBranding());
            var bombIndicator = renderer.Attach(new BombClock());
            await renderer.Render(bombIndicator, new() { [nameof(BombClock.State)] = new BombClockView("planting", "PLANTING", "bomb", true, false, 0.5) });
            check(!renderer.HasText(bombIndicator, "PLANTING") && renderer.HasAttribute(bombIndicator, "aria-label", "PLANTING")
                && renderer.HasAttribute(bombIndicator, "stroke-dashoffset", "50"), "bomb status keeps accessible labels without visible captions and renders actual progress");
            var finalBombContext = reference with { Snapshot = reference.Snapshot! with { ReceivedAt = reference.Now, Game = reference.Game! with { RoundPhase = RoundPhase.Live, Bomb = new(BombStatus.Planted, null, null, 0.1) } } };
            await renderer.Render(scoreboard, new() { [nameof(Scoreboard.Context)] = finalBombContext });
            await renderer.Render(scoreboard, new() { [nameof(Scoreboard.Context)] = finalBombContext with { Snapshot = finalBombContext.Snapshot! with { Game = finalBombContext.Game! with { Bomb = new(BombStatus.Planted, null, null, null) } } } });
            check(renderer.HasDescendantAttribute(scoreboard, "data-urgency", "critical"), "actual matchbar retains critical styling through a missing final countdown sample");
            var brandingMatch = competitionMatch with
            {
                Competition = competitionMatch.Competition! with
                {
                    Logo = "/cast-media/competition.png",
                    Sponsors = [new("sponsor", "Sponsor", "/cast-media/sponsor.png")]
                }
            };
            var brandingContext = reference with { Snapshot = reference.Snapshot! with { ManagedMatch = brandingMatch }, Panel = observerPanel, ResolveMedia = path => path?.StartsWith("/cast-media/", StringComparison.Ordinal) == true ? path : null };
            await renderer.Render(liveBranding, new() { [nameof(LiveBranding.Context)] = brandingContext });
            check(renderer.HasDescendantAttribute(liveBranding, "src", "/cast-media/competition.png") && renderer.HasDescendantAttribute(liveBranding, "src", "/cast-media/sponsor.png"),
                "live branding renders the actual competition logo and combined competition/panel sponsors");
            check(brandingContext.SponsorImages().Count == 1, "competition and panel sponsor references are deduplicated");
            await renderer.Render(liveBranding, new() { [nameof(LiveBranding.ShowSponsors)] = false });
            check(renderer.HasDescendantAttribute(liveBranding, "src", "/cast-media/competition.png") && !renderer.HasDescendantAttribute(liveBranding, "src", "/cast-media/sponsor.png"),
                "hiding sponsors preserves the competition logo");
            await renderer.Render(liveBranding, new() { [nameof(LiveBranding.Context)] = BroadcastContext.Empty, [nameof(LiveBranding.ShowSponsors)] = true });
            check(!renderer.HasElement(liveBranding, "aside"), "missing competition and sponsor images do not create a branding placeholder");
            var mvpCard = renderer.Attach(new RoundMvp());
            var mvpPlayer = new PlayerState("round-mvp", "Round winner", TeamSide.CounterTerrorists, PlayerActivity.Playing, 100)
            { ObserverSlot = 1, Stats = new(12, 0, 3, 2, 0), RoundKills = 2, RoundDamage = 200 };
            var mvpContext = reference with { Snapshot = reference.Snapshot! with { Game = referenceGame with { Players = [mvpPlayer] } } };
            await renderer.Render(mvpCard, new() { [nameof(RoundMvp.Context)] = mvpContext });
            check(!renderer.HasElement(mvpCard, "section"), "the round MVP component stays absent before an observed award");
            var mvpSnapshot = mvpContext.Snapshot! with { Revision = 2, Game = referenceGame with { RoundPhase = RoundPhase.Over, Players = [mvpPlayer with { Stats = mvpPlayer.Stats with { Mvps = 3 } }] } };
            await renderer.Render(mvpCard, new() { [nameof(RoundMvp.Context)] = mvpContext with { Snapshot = mvpSnapshot } });
            check(renderer.HasAttribute(mvpCard, "aria-label", "Round MVP") && renderer.HasText(mvpCard, "Round winner")
                && renderer.HasText(mvpCard, "2") && renderer.HasText(mvpCard, "200")
                && renderer.HasDescendantAttribute(mvpCard, "src", "assets/agents/ct-1.png"),
                "the actual MVP card renders player identity, completed-round kills/damage and the side/slot portrait fallback");
            var mvpFreeze = mvpSnapshot with { Revision = 3, Game = mvpSnapshot.Game! with { RoundPhase = RoundPhase.FreezeTime } };
            await renderer.Render(mvpCard, new() { [nameof(RoundMvp.Context)] = mvpContext with { Snapshot = mvpFreeze } });
            check(renderer.HasElement(mvpCard, "section") && renderer.HasAttribute(mvpCard, "data-mvp-visible", "false") && renderer.HasAttribute(mvpCard, "aria-hidden", "true"),
                "freeze immediately starts the MVP exit and hides its retained animation frame from accessibility");
            await renderer.Render(mvpCard, new() { [nameof(RoundMvp.Context)] = mvpContext with { Snapshot = null } });
            check(!renderer.HasElement(mvpCard, "section"), "the actual MVP component removes its DOM when the session loses its baseline");
            await renderer.Render(mvpCard, new() { [nameof(RoundMvp.Context)] = mvpContext });
            await renderer.Render(mvpCard, new() { [nameof(RoundMvp.Context)] = mvpContext with { Snapshot = mvpSnapshot } });
            await Task.Delay(400);
            check(renderer.HasElement(mvpCard, "section") && renderer.HasAttribute(mvpCard, "data-mvp-visible", "true") && !renderer.HasAttribute(mvpCard, "aria-hidden", "true"),
                "a cancelled exit cannot remove a newly displayed award after its old cleanup deadline");
            await renderer.Render(mvpCard, new() { [nameof(RoundMvp.Context)] = mvpContext with { Snapshot = null } });
            var series = renderer.Attach(new LiveMapSeries());
            await renderer.Render(series, new() { [nameof(LiveMapSeries.Context)] = reference });
            check(renderer.HasText(series, "Inferno") && !renderer.HasAttribute(series, "aria-current", "step") && !renderer.HasText(series, "Pending"), "actual compact map series does not mark unrelated Inferno current during Dust2 or expose technical status names");
            var history = renderer.Attach(new RoundHistory());
            await renderer.Render(history, new() { [nameof(RoundHistory.Context)] = reference });
            check(!renderer.HasElement(history, "section"), "actual history component has no residual DOM during live combat");
            var frozenReference = reference with { Snapshot = reference.Snapshot! with { Game = referenceGame with { RoundPhase = RoundPhase.FreezeTime, Countdown = new(CountdownPhase.FreezeTime, 12) } } };
            await renderer.Render(history, new() { [nameof(RoundHistory.Context)] = frozenReference });
            check(renderer.HasElement(history, "section") && renderer.HasText(history, "1") && renderer.HasDescendantAttribute(history, "aria-label", "Time expired") && renderer.HasDescendantAttribute(history, "data-ui-icon", "time"), "actual freeze history renders numbered results and the accessible outline result icon");
            await renderer.Render(history, new() { [nameof(RoundHistory.Context)] = reference, [nameof(RoundHistory.Always)] = true });
            check(renderer.HasElement(history, "section"), "statistics history explicitly stays available independently of live-phase gating");

            var held = new WeaponState("held", "weapon_ak47", WeaponCategory.Rifle, WeaponStatus.Active, null, 7, 30, 61);
            var weaponPlayer = new PlayerState("weapon-player", "Player", TeamSide.CounterTerrorists, null, 100) { Weapons = [held] };
            var observedPlayer = renderer.Attach(new ObservedPlayer());
            var inventory = renderer.Attach(new Inventory());
            foreach (var (description, source) in new[] {
                ("dead with stale active rifle", weaponPlayer with { Health = 0 }),
                ("alive with empty inventory", weaponPlayer with { Weapons = [] }),
                ("alive with unavailable inventory", weaponPlayer with { Weapons = null }) })
            {
                await renderer.Render(livePlayer, new() { [nameof(LivePlayerCard.Player)] = source, [nameof(LivePlayerCard.Context)] = BroadcastContext.Empty });
                await renderer.Render(observedPlayer, new() { [nameof(ObservedPlayer.Player)] = source, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
                check(!renderer.HasComponent(livePlayer, typeof(EquipmentIcon)) && !renderer.HasComponent(observedPlayer, typeof(EquipmentIcon)) && !renderer.HasDescendantAttribute(observedPlayer, "class", "ammo") && !renderer.HasDescendantText(observedPlayer, "Unknown weapon"), $"actual live/observer Razor omits active weapon, fallback and ammo for {description}");
                if (source.Health is <= 0 || PlayerPresentation.Weapons(source).Count == 0)
                {
                    await renderer.Render(inventory, new() { [nameof(Inventory.Player)] = source });
                    check(!renderer.HasElement(inventory, "div") && !renderer.HasComponent(inventory, typeof(EquipmentIcon)), $"actual detail inventory omits absent/stale weapon content for {description}");
                }
            }
            var holsteredPlayer = weaponPlayer with { Weapons = [held with { State = WeaponStatus.Holstered }] };
            await renderer.Render(livePlayer, new() { [nameof(LivePlayerCard.Player)] = holsteredPlayer, [nameof(LivePlayerCard.Context)] = BroadcastContext.Empty });
            await renderer.Render(observedPlayer, new() { [nameof(ObservedPlayer.Player)] = holsteredPlayer, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
            check(renderer.HasComponent(livePlayer, typeof(EquipmentIcon)) && !renderer.HasComponent(observedPlayer, typeof(EquipmentIcon)), "actual roster shows a carried holstered rifle while observer keeps its held-weapon area empty");
            var unknownWeaponPlayer = weaponPlayer with { Weapons = [held with { Name = null, Type = WeaponCategory.Unknown, Kind = WeaponKind.Unknown }] };
            await renderer.Render(livePlayer, new() { [nameof(LivePlayerCard.Player)] = unknownWeaponPlayer, [nameof(LivePlayerCard.Context)] = BroadcastContext.Empty });
            await renderer.Render(observedPlayer, new() { [nameof(ObservedPlayer.Player)] = unknownWeaponPlayer, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
            check(!renderer.HasComponent(livePlayer, typeof(EquipmentIcon)) && renderer.HasDescendantText(observedPlayer, "Unknown weapon") && !renderer.HasDescendantAttribute(observedPlayer, "class", "ammo"), "unknown category is not guessed as a roster firearm while observer preserves a supplied unknown held weapon");
            await renderer.Render(livePlayer, new() { [nameof(LivePlayerCard.Player)] = weaponPlayer with { Weapons = [held with { Name = "weapon_future_rifle" }] }, [nameof(LivePlayerCard.Context)] = BroadcastContext.Empty });
            check(renderer.HasComponent(livePlayer, typeof(EquipmentIcon)), "a classified roster rifle with unknown artwork retains its honest fallback");
            await renderer.Render(observedPlayer, new() { [nameof(ObservedPlayer.Player)] = weaponPlayer with { Weapons = [held with { State = WeaponStatus.Reloading }] }, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
            check(renderer.HasComponent(observedPlayer, typeof(EquipmentIcon)) && renderer.HasDescendantAttribute(observedPlayer, "aria-label", "Loaded rounds: 7, Reserve: 61") && !renderer.HasText(observedPlayer, "RELOAD") && !renderer.HasMarkup(observedPlayer, "RELOAD") && !renderer.HasAttribute(observedPlayer, "class", "reload"), "reloading preserves the observer weapon and ammunition without an additional reload label");
            check(!renderer.HasAttribute(observedPlayer, "class", "observed-weapon-name") && !renderer.HasDescendantText(observedPlayer, "AK-47"), "observer has no duplicate weapon label beside its accessible original icon");
            check(renderer.HasDescendantAttribute(observedPlayer, "data-ui-icon", "rounds") && renderer.HasDescendantAttribute(observedPlayer, "data-ui-icon", "magazine"), "loaded rounds and reserve each have their own ammunition icon");
            foreach (var (clip, reserve, expectedParts) in new (int?, int?, string[])[] {
                (null, null, []), (-1, -1, []), (0, 0, ["rounds", "magazine"]), (7, null, ["rounds"]), (null, 61, ["magazine"]) })
            {
                await renderer.Render(observedPlayer, new() { [nameof(ObservedPlayer.Player)] = weaponPlayer with { Weapons = [held with { AmmoClip = clip, AmmoReserve = reserve }] }, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
                var ammoIcons = renderer.AttributeValues(observedPlayer, "data-ui-icon").Where(name => name is "rounds" or "magazine");
                check(ammoIcons.SequenceEqual(expectedParts) && renderer.HasDescendantAttribute(observedPlayer, "class", "ammo") == (expectedParts.Length > 0), $"observer only shows supplied nonnegative ammunition fields ({clip}, {reserve}), retaining a real zero");
            }
            await renderer.Render(observedPlayer, new() { [nameof(ObservedPlayer.Player)] = weaponPlayer with { Armor = 54, Helmet = false }, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
            check(renderer.HasDescendantAttribute(observedPlayer, "data-ui-icon", "armor") && !renderer.HasDescendantAttribute(observedPlayer, "data-ui-icon", "health") && !renderer.HasDescendantText(observedPlayer, "54"), "observer shows armor as an icon and health as a number, without the health icon or armor amount");
            await renderer.Render(observedPlayer, new() { [nameof(ObservedPlayer.Player)] = weaponPlayer with { Armor = 0, Helmet = true }, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
            check(!renderer.HasDescendantAttribute(observedPlayer, "data-ui-icon", "armor") && !renderer.HasDescendantAttribute(observedPlayer, "data-ui-icon", "helmet"), "no armor means no stale armor or helmet icon beside health");
            await renderer.Render(observedPlayer, new() { [nameof(ObservedPlayer.Player)] = weaponPlayer with { Health = 0 }, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
            check(!renderer.HasComponent(observedPlayer, typeof(EquipmentIcon)) && !renderer.HasDescendantAttribute(observedPlayer, "class", "ammo"), "transition from armed/reloading to dead clears the rendered current weapon and ammunition immediately");
            var utility = renderer.Attach(new UtilityIcons());
            await renderer.Render(utility, new() { [nameof(UtilityIcons.Player)] = weaponPlayer with { Weapons = [held with { Name = "weapon_flashbang", Type = WeaponCategory.Grenade, AmmoReserve = 2 }] } });
            check(renderer.AttributeValues(utility, "data-ui-icon").SequenceEqual(new[] { "utility-flashbang", "utility-flashbang" }) && !renderer.HasDescendantText(utility, "2"), "compact utility preserves two flashbangs as two outline icons instead of a number");
            foreach (var name in new[] { "hegrenade", "flashbang", "smokegrenade", "decoy", "molotov", "incgrenade" })
            {
                await renderer.Render(observedPlayer, new() { [nameof(ObservedPlayer.Player)] = weaponPlayer with { Weapons = [held with { Name = "weapon_" + name, Type = WeaponCategory.Grenade, AmmoReserve = 1 }] }, [nameof(ObservedPlayer.Context)] = BroadcastContext.Empty });
                check(renderer.HasDescendantAttribute(observedPlayer, "data-ui-icon", "utility-" + name) && !renderer.HasDescendantAttribute(observedPlayer, "class", "ammo"), $"held {name} uses the same outline as the utility row without firearm ammunition");
            }
            var utilityIcon = renderer.Attach(new UtilityIcon());
            await renderer.Render(utilityIcon, new() { [nameof(UtilityIcon.Name)] = "weapon_future_grenade" });
            check(renderer.HasDescendantAttribute(utilityIcon, "src", "assets/weapons/future_grenade.svg"), "unknown grenade keys preserve the existing equipment image/text fallback");
            await renderer.Render(inventory, new() { [nameof(Inventory.Player)] = weaponPlayer with { Weapons = [held with { AmmoClip = 0, AmmoReserve = null }, held with { Name = "weapon_flashbang", Type = WeaponCategory.Grenade, AmmoReserve = 2 }] } });
            check(renderer.HasDescendantAttribute(inventory, "src", "assets/weapons/ak47.svg") && renderer.AttributeValues(inventory, "data-ui-icon").SequenceEqual(new[] { "rounds", "utility-flashbang", "utility-flashbang" }) && renderer.HasDescendantAttribute(inventory, "aria-label", "Loaded rounds: 0"), "detail inventory shares utility and ammunition outlines, preserving a real zero, absent reserve and two flashbangs");
            var detailCard = renderer.Attach(new PlayerCard());
            await renderer.Render(detailCard, new() { [nameof(PlayerCard.Player)] = weaponPlayer with { Armor = 100, Helmet = false, DefuseKit = true, Money = null }, [nameof(PlayerCard.Context)] = BroadcastContext.Empty });
            check(renderer.HasDescendantAttribute(detailCard, "data-ui-icon", "armor") && renderer.HasDescendantAttribute(detailCard, "data-ui-icon", "kit") && renderer.HasDescendantAttribute(detailCard, "data-ui-icon", "kills") && !renderer.HasDescendantAttribute(detailCard, "data-ui-icon", "helmet") && !renderer.HasDescendantText(detailCard, "ARM") && !renderer.HasDescendantText(detailCard, "HELM"), "presentation card shares Kevlar, kit and K/D symbols without obsolete equipment badges or guessed helmet");
            var cameraUrl = "https://getsou.cam/playercams/view#" + new string('a', 32) + ":" + new string('b', 64);
            var cameraPlayer = agentPlayer with { SteamId = "camera-player" };
            var cameraMatch = new ManagedMatch("camera-render", "Camera render", 1, new("A", "Alpha", "A", null, 0), new("B", "Bravo", "B", null, 0),
                new(TeamSide.CounterTerrorists, TeamRecognitionStatus.Manual, "A", 0, 0), new(TeamSide.Terrorists, TeamRecognitionStatus.Manual, "B", 0, 0));
            var cameraMetadata = MetadataCatalog.Bind(new BrowserMetadata { Match = new() { Left = new() { Id = "A", SteamIds = [cameraPlayer.SteamId!] }, Right = new() { Id = "B", SteamIds = [] } }, Players = new() { [cameraPlayer.SteamId!] = new() { Camera = cameraUrl } } }, cameraMatch);
            var cameraContext = agentContext with { Panel = null, Metadata = cameraMetadata, Snapshot = agentContext.Snapshot! with { ManagedMatch = cameraMatch, Game = agentContext.Game! with { ObservedPlayer = cameraPlayer, Players = [cameraPlayer] } } };
            await renderer.Render(agentObserved, new() { [nameof(ObservedPlayer.Player)] = cameraPlayer, [nameof(ObservedPlayer.Context)] = cameraContext });
            check(renderer.HasAttribute(agentObserved, "data-playercam-target", cameraPlayer.SteamId!) && renderer.HasDescendantAttribute(agentObserved, "src", "assets/agents/ct-0.png"), "observer provides the actual camera target and retains its portrait fallback");
            var cameraLayer = renderer.Attach(new PlayerCameraLayer());
            await renderer.Render(cameraLayer, new() { [nameof(PlayerCameraLayer.Context)] = cameraContext });
            check(renderer.HasDescendantAttribute(cameraLayer, "data-playercam-active", "true") && renderer.HasDescendantAttribute(cameraLayer, "src", cameraUrl)
                && renderer.HasDescendantAttribute(cameraLayer, "referrerpolicy", "no-referrer") && renderer.HasDescendantAttribute(cameraLayer, "allow", "autoplay; camera 'none'; microphone 'none'"), "shared layer selects the actual observer and keeps the playback-only receiver restrictions");
            await renderer.Render(cameraLayer, new() { [nameof(PlayerCameraLayer.Context)] = cameraContext with { Metadata = MetadataCatalog.Empty } });
            check(!renderer.HasDescendantAttribute(cameraLayer, "data-playercam-player", cameraPlayer.SteamId!), "removing camera metadata tears down the shared receiver");
            var roster = renderer.Attach(new CameraRosterView());
            await renderer.Render(roster, new() { [nameof(CameraRosterView.Context)] = cameraContext });
            check(renderer.HasDescendantAttribute(roster, "data-roster-player", cameraPlayer.SteamId!) && renderer.HasDescendantAttribute(roster, "data-playercam-target", cameraPlayer.SteamId!) && !renderer.HasElement(roster, "iframe"), "roster uses the verified team player and portrait target without creating duplicate receivers");
            await renderer.Render(roster, new() { [nameof(CameraRosterView.Right)] = true });
            check(!renderer.HasDescendantAttribute(roster, "data-roster-player", cameraPlayer.SteamId!), "right roster cannot include a left team player");
            var feed = renderer.Attach(new Killfeed());
            var longName = "Complete player name without any abbreviation or ellipsis";
            var entry = new KillFeedEntry(1, Guid.NewGuid(), 1, 100, new(1, "killer", longName, TeamSide.CounterTerrorists), new(3, "victim", longName + " victim", TeamSide.Terrorists), new(2, "assist", longName + " assist", TeamSide.Terrorists), "weapon_ak47", WeaponKind.Ak47, true, true, true, true, true, true);
            await renderer.Render(feed, new() { [nameof(Killfeed.Entries)] = new[] { new KillView("key", entry) } });
            check(renderer.HasAttribute(feed, "class", "kill-assist t") && renderer.HasText(feed, longName + " assist") && renderer.HasText(feed, longName + " victim"), "actual killfeed preserves full participant names and the assister's own side");
            check(renderer.AltTexts(feed).SequenceEqual(new[] { "AK-47" }) && renderer.AttributeValues(feed, "data-ui-icon").SequenceEqual(new[] { "flashassist", "blind", "smoke", "noscope", "wallbang", "headshot" }), "killfeed uses ordered outline modifiers while preserving the original white weapon silhouette");
            await renderer.Render(feed, new() { [nameof(Killfeed.Entries)] = new[] { new KillView("key", entry with { Assister = null }) } });
            check(!renderer.AttributeValues(feed, "data-ui-icon").Contains("flashassist"), "a missing assister does not leave an unattached flash-assist icon");
            await renderer.Render(feed, new() { [nameof(Killfeed.Entries)] = new[] { new KillView("utility", entry with { Weapon = "weapon_hegrenade" }) } });
            check(renderer.HasDescendantAttribute(feed, "data-ui-icon", "utility-hegrenade") && !renderer.AltTexts(feed).Any(), "grenade kill methods use the same utility outline as inventory and playercards");
            var killMetadata = MetadataCatalog.Bind(new BrowserMetadata
            {
                Match = new() { Left = new() { Id = "a", SteamIds = ["killer"] }, Right = new() { Id = "b", SteamIds = ["victim", "assist"] } },
                Players = new() { ["killer"] = new() { Name = "Profile killer &amp;" }, ["victim"] = new() { Name = "Profile victim" }, ["assist"] = new() { Name = "Profile assist" } }
            }, referenceMatch);
            await renderer.Render(feed, new() { [nameof(Killfeed.Entries)] = new[] { new KillView("key", entry) }, [nameof(Killfeed.Context)] = reference with { Metadata = killMetadata } });
            check(new[] { "Profile killer &amp;", "Profile victim", "Profile assist" }.All(name => renderer.HasText(feed, name) && renderer.HasAttribute(feed, "title", name))
                && !renderer.HasText(feed, longName), "actual killfeed applies managed names to killer, victim and assist text and tooltips without decoding profile text");
            await renderer.Render(feed, new() { [nameof(Killfeed.Context)] = BroadcastContext.Empty, [nameof(Killfeed.Entries)] = new[] { new KillView("key", entry with { Killer = null, Assister = null }) } });
            check(renderer.HasDescendantAttribute(feed, "data-ui-icon", "world") && !renderer.HasText(feed, "WORLD") && renderer.HasText(feed, longName + " victim"), "anonymous kills use a neutral environment source and retain victim names");
            foreach (var bombWeapon in new[] { "c4", "weapon_c4", "planted_c4", "weapon_planted_c4" })
            {
                await renderer.Render(weapon, new() { [nameof(EquipmentIcon.Name)] = bombWeapon });
                check(renderer.HasDescendantAttribute(weapon, "data-ui-icon", "bomb") && !renderer.HasElement(weapon, "img"), "bomb inventory spelling uses the shared outline: " + bombWeapon);
                await renderer.Render(feed, new() { [nameof(Killfeed.Entries)] = new[] { new KillView("bomb", entry with { Killer = null, Assister = null, Weapon = bombWeapon, WeaponKind = WeaponKind.Unknown }) } });
                check(renderer.AttributeValues(feed, "data-ui-icon").Count(icon => icon == "bomb") == 1 && !renderer.HasText(feed, "WORLD"), "anonymous bomb kills show one bomb source without duplicate method artwork: " + bombWeapon);
            }
            await renderer.Render(feed, new() { [nameof(Killfeed.Entries)] = new[] { new KillView("bomb-kind", entry with { Killer = null, Weapon = "world", WeaponKind = WeaponKind.C4 }) } });
            check(renderer.HasDescendantAttribute(feed, "data-ui-icon", "bomb") && !renderer.HasText(feed, "WORLD"), "typed SDK C4 identity identifies bomb deaths even with a generic weapon name");
            var trade = entry with { TradedKill = entry with { Victim = entry.Assister!, TradedKill = entry } };
            await renderer.Render(feed, new() { [nameof(Killfeed.Context)] = reference with { Metadata = killMetadata }, [nameof(Killfeed.Entries)] = new[] { new KillView("key", trade) } });
            check(renderer.AttributeValues(feed, "data-kill-role").SequenceEqual(new[] { "killer", "assister", "traded", "victim" })
                && renderer.HasAttribute(feed, "class", "kill-trade t")
                && renderer.AttributeValues(feed, "data-ui-icon").Count(icon => icon == "trade") == 1
                && renderer.HasAttribute(feed, "title", "Möglicher Trade für Profile assist"),
                "trade renders only the immediate SDK victim after assist, with its resolved name and possible-trade tooltip");
            await renderer.Render(feed, new() { [nameof(Killfeed.Entries)] = new[] { new KillView("key", trade with { Assister = null }) } });
            check(renderer.AttributeValues(feed, "data-kill-role").SequenceEqual(new[] { "killer", "traded", "victim" }), "unassisted trades immediately follow the killer");
            var hideTrades = new HudPanelState(1, new() { ["display"] = new() { ["hideTrades"] = JsonSerializer.SerializeToElement(true) } });
            await renderer.Render(feed, new() { [nameof(Killfeed.Context)] = reference with { Panel = hideTrades } });
            check(!renderer.AttributeValues(feed, "data-kill-role").Contains("traded") && !renderer.AttributeValues(feed, "data-ui-icon").Contains("trade"), "display panel hides the whole trade indicator without hiding the kill row");
            await renderer.Render(feed, new() { [nameof(Killfeed.Context)] = BroadcastContext.Empty, [nameof(Killfeed.Entries)] = new[] { new KillView("key", trade with { TradedKill = entry with { Victim = new(1, "", "", TeamSide.Unknown) } }) } });
            check(renderer.HasAttribute(feed, "title", "Möglicher Trade für —"), "a trade with an unknown teammate uses the existing unknown-name fallback");
        });
        if (renderer.Exception is { } exception) throw new InvalidOperationException("Actual component render or event failed.", exception);
    }

    sealed class TestRenderer(IServiceProvider services, ILoggerFactory logger) : Renderer(services, logger)
    {
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public Exception? Exception { get; private set; }
        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => Task.CompletedTask;
        protected override void HandleException(Exception exception) => Exception = exception;
        public int Attach(IComponent component) => AssignRootComponentId(component);
        public Task Render(int id, Dictionary<string, object?> parameters) => RenderRootComponentAsync(id, ParameterView.FromDictionary(parameters));
        public bool HasElement(int id, string name) => Frames(id).Any(frame => frame.FrameType == RenderTreeFrameType.Element && frame.ElementName == name);
        public bool HasText(int id, string text) => Frames(id).Any(frame => frame.FrameType == RenderTreeFrameType.Text && frame.TextContent == text);
        public string[] AltTexts(int id) => Descendants(id).Where(frame => frame.FrameType == RenderTreeFrameType.Attribute && frame.AttributeName == "alt").Select(frame => frame.AttributeValue?.ToString() ?? "").ToArray();
        public string[] AttributeValues(int id, string name) => Descendants(id).Where(frame => frame.FrameType == RenderTreeFrameType.Attribute && frame.AttributeName == name).Select(frame => frame.AttributeValue?.ToString() ?? "").ToArray();
        public bool HasAttribute(int id, string name, string value) => Frames(id).Any(frame => frame.FrameType == RenderTreeFrameType.Attribute && frame.AttributeName == name && Equals(frame.AttributeValue, value));
        public bool HasComponent(int id, Type type) => Frames(id).Any(frame => frame.FrameType == RenderTreeFrameType.Component && frame.ComponentType == type);
        public bool HasMarkup(int id, string text) => Frames(id).Any(frame => frame.FrameType == RenderTreeFrameType.Markup && frame.MarkupContent.Contains(text, StringComparison.Ordinal));
        public bool HasDescendantAttribute(int id, string name, string value) => Descendants(id).Any(frame => frame.FrameType == RenderTreeFrameType.Attribute && frame.AttributeName == name && Equals(frame.AttributeValue, value));
        public bool HasDescendantText(int id, string text) => Descendants(id).Any(frame => frame.FrameType == RenderTreeFrameType.Text && frame.TextContent == text);
        private IEnumerable<RenderTreeFrame> Descendants(int id)
        {
            foreach (var frame in Frames(id))
            {
                yield return frame;
                if (frame.FrameType == RenderTreeFrameType.Component)
                    foreach (var child in Descendants(frame.ComponentId)) yield return child;
            }
        }
        public ulong ErrorHandler(int id)
        {
            var attributes = Frames(id).Where(frame => frame.FrameType == RenderTreeFrameType.Attribute).ToArray();
            if (attributes.Any(frame => frame.AttributeName == "@onerror")) return 0;
            return attributes.SingleOrDefault(frame => frame.AttributeName == "onerror").AttributeEventHandlerId;
        }
        RenderTreeFrame[] Frames(int id)
        {
            var range = GetCurrentRenderTreeFrames(id);
            return range.Array.Take(range.Count).ToArray();
        }
    }
}
#pragma warning restore BL0006
