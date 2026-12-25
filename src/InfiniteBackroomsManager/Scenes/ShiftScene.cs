using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using InfiniteBackroomsManager.Audio;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Input;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.UI;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>What to play and where to go afterwards.</summary>
/// <param name="Shift">The career shift, or null for a quick shift.</param>
/// <param name="Rules">Rules of the shift.</param>
/// <param name="Seed">Seed of the shift.</param>
/// <param name="ReturnTo">Scene the result screen goes back to.</param>
public sealed record ShiftSetup(ShiftId? Shift, ShiftRules Rules, int Seed, IScene ReturnTo);

/// <summary>
/// Hosts one <see cref="WorkShift"/>: feeds it commands, turns its events into sound and visual
/// feedback, and draws it. The rules live in Core, not here.
/// </summary>
public sealed class ShiftScene : Scene
{
    private const float EndDelaySeconds = 2f;
    private const float BannerSeconds = 2.6f;

    private readonly ShiftSetup _setup;
    private readonly EventBus _events = new();
    private readonly WorkShift _shift;
    private readonly CatalogForm _form;
    private readonly Menu _pauseMenu;
    private readonly ShiftEffects _effects = new();
    private readonly List<IDisposable> _subscriptions = new();
    private readonly List<LightSpot> _lights = new();

    private IManagerController _controller = null!;
    private bool _paused;
    private float _time;
    private float _endTimer;
    private string? _banner;
    private Color _bannerColor;
    private float _bannerTimer;
    private ShiftResult? _result;

    /// <summary>Creates the shift described by the setup.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What to play.</param>
    public ShiftScene(GameServices services, ShiftSetup setup)
        : base(services)
    {
        _setup = setup;
        _shift = new WorkShift(setup.Rules, _events, setup.Seed);
        _form = new CatalogForm(setup.Rules.Categories);
        _pauseMenu = new Menu { Top = 300f, OnBack = Resume }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), Resume))
            .Add(new ButtonItem(() => Text.Get("pause.restart"), Restart))
            .Add(new ButtonItem(() => Text.Get("pause.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), () => Services.Scenes.Switch(_setup.ReturnTo)));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => _paused;

    /// <inheritdoc />
    public override void Enter()
    {
        // Read again on every entry: the player may have changed the controls in pause → options.
        _controller = ManagerControllerFactory.Create(Services.Settings.Control, Input);
        _effects.MotionEnabled = Services.Settings.VisualEffects;
        ListenToWork();
        ListenToTrouble();
        Listen<ShiftEnded>(ended =>
        {
            _result = ended.Result;
            Services.Audio.Play(ended.Result.Passed ? SoundCue.Passed : SoundCue.Failed);
        });
    }

    /// <inheritdoc />
    public override void Exit()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        var dt = MathF.Min(deltaSeconds, WorkShift.MaxStepSeconds);
        if (_paused)
        {
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        // On the form, Esc and B put the form away; anywhere else, they stop the clock.
        if (_shift.OnForm is null && Input.Pause && _shift.Phase != ShiftPhase.Over)
        {
            _paused = true;
            _pauseMenu.Select(0);
            Services.Audio.Play(SoundCue.MenuBack);
            return;
        }

        if (GameInfo.IsDebugBuild && (Input.DebugForceWin || Input.DebugForceLoss))
        {
            _shift.ForceEnd(Input.DebugForceWin);
        }

        _time += dt;
        var command = _shift.OnForm is null ? _controller.GetCommand(_shift, dt) : _form.Update(Input, Services.Audio);
        _shift.Update(dt, command);
        _effects.Update(dt);
        _bannerTimer = MathF.Max(0f, _bannerTimer - dt);

        if (_result is { } result)
        {
            _endTimer += dt;
            if (_endTimer > EndDelaySeconds)
            {
                Services.Scenes.Switch(new ResultScene(Services, _setup, result));
            }
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        var shake = _effects.ShakeOffset;
        RoomArt.Draw(renderer, _shift, _time, shake);
        DrawPeople(renderer, shake);
        _effects.Draw(renderer);
        if (_shift.BlackoutLeft > 0f)
        {
            DrawBlackout(renderer, shake);
        }

        DrawHint(renderer);
        ShiftHud.Draw(renderer, Text, _shift, _time);
        _form.Draw(renderer, Text, _shift, _time);
        DrawCenterMessages(renderer);

        if (GameInfo.IsDebugBuild)
        {
            const float scale = 0.4f;
            var hint = Text.Get("debug.hint");
            var width = renderer.MeasureWidth(renderer.UiFont, hint, scale) + 16f;
            renderer.FillRect(1280f - width, 700f, width, 20f, Color.Black * 0.65f);
            renderer.DrawText(renderer.UiFont, hint, new Vector2(1272f, 702f), new Color(246, 200, 84), TextAlign.Right, scale);
        }

        if (_paused)
        {
            ScreenDrawing.Dim(renderer);
            renderer.DrawText(renderer.TitleFont, Text.Get("pause.title"), new Vector2(640f, 170f), Color.White, TextAlign.Center, 0.8f);
            _pauseMenu.Draw(renderer);
            renderer.DrawText(renderer.UiFont, Text.Get(ControlSchemes.HelpKey(Services.Settings.Control)), new Vector2(640f, 620f), Color.White, TextAlign.Center, 0.58f);
        }
    }

    /// <summary>Feedback for what the manager does.</summary>
    private void ListenToWork()
    {
        var theme = Services.Renderer.Theme;
        Listen<CountdownTicked>(_ => Services.Audio.Play(SoundCue.Countdown));
        Listen<ShiftStarted>(_ => Services.Audio.Play(SoundCue.Go));
        Listen<ClosingTimeTicked>(_ => Services.Audio.Play(SoundCue.Countdown, pitch: 0.4f));
        Listen<RoomEntered>(_ => _effects.Clear());
        Listen<ItemPickedUp>(_ => Services.Audio.Play(SoundCue.PickUp));
        Listen<ItemTaken>(_ => Services.Audio.Play(SoundCue.PickUp, pitch: -0.2f));
        Listen<ItemStored>(_ => Services.Audio.Play(SoundCue.Store));
        Listen<ItemRepaired>(_ => Services.Audio.Play(SoundCue.Tape));
        Listen<TapePlaced>(_ => Services.Audio.Play(SoundCue.Tape));
        Listen<ItemLabeled>(labeled =>
        {
            Services.Audio.Play(SoundCue.Label);
            _effects.Burst(PlayerOnScreen, CategoryArt.ColorOf(labeled.Label), 10);
        });
        Listen<OrderFilled>(filled =>
        {
            Services.Audio.Play(SoundCue.Deliver);
            _effects.Burst(PlayerOnScreen, theme.Good, 22, 170f);
            ShowBanner(Text.Get(filled.Filled == _shift.Rules.OrdersRequired ? "banner.quota" : "banner.delivered"), theme.Good);
        });
        Listen<OrderReturned>(_ =>
        {
            Services.Audio.Play(SoundCue.Returned);
            ShowBanner(Text.Get("banner.returned"), theme.Bad);
        });
        Listen<ActionDenied>(denied =>
        {
            Services.Audio.Play(SoundCue.Denied);
            ShowBanner(Text.Get($"denied.{denied.Reason}"), theme.Accent);
        });
        Listen<StampUsed>(stamp =>
        {
            Services.Audio.Play(stamp.Hits > 0 ? SoundCue.StampHit : SoundCue.Stamp);
            _effects.Stamp(RoomLayout.ToScreen(stamp.Position), _shift.Rules.StampRadius);
            _effects.Shake(stamp.Hits > 0 ? 9f : 3f);
        });
    }

    /// <summary>Feedback for what the Backrooms do.</summary>
    private void ListenToTrouble()
    {
        var theme = Services.Renderer.Theme;
        Listen<OrderPlaced>(_ => Services.Audio.Play(SoundCue.OrderArrives));
        Listen<OrderMissed>(_ =>
        {
            Services.Audio.Play(SoundCue.Complaint);
            ShowBanner(Text.Get("banner.complaint"), theme.Bad);
        });
        Listen<EntityArrived>(arrived =>
        {
            Services.Audio.Play(SoundCue.Alarm);
            ShowBanner(Text.Format("banner.arrived", Text.Get($"entity.{arrived.Kind}")), theme.Bad);
        });
        Listen<ItemStolen>(stolen =>
        {
            Services.Audio.Play(SoundCue.Trouble);
            ShowBanner(Text.Format("banner.stolen", Text.Get($"side.{stolen.To}")), theme.Bad);
        });
        Listen<ItemMisplaced>(_ =>
        {
            Services.Audio.Play(SoundCue.Trouble, pitch: 0.3f);
            ShowBanner(Text.Get("banner.misplaced"), theme.Bad);
        });
        Listen<ItemGnawed>(_ =>
        {
            Services.Audio.Play(SoundCue.Trouble, pitch: -0.4f);
            ShowBanner(Text.Get("banner.gnawed"), theme.Bad);
        });
        Listen<EntityStopped>(stopped =>
        {
            _effects.Burst(RoomLayout.ToScreen(stopped.Position), new Color(206, 34, 40), 18, 160f);
            ShowBanner(Text.Get(stopped.DroppedItem ? "banner.recovered" : "banner.stamped"), theme.Good);
        });
        Listen<BlackoutChanged>(blackout =>
        {
            Services.Audio.Play(blackout.IsDark ? SoundCue.LightsOut : SoundCue.LightsOn);
            if (blackout.IsDark)
            {
                ShowBanner(Text.Get("banner.blackout"), theme.Accent);
            }
        });
        Listen<HallsShifted>(_ =>
        {
            Services.Audio.Play(SoundCue.HallsShift);
            _effects.Shake(8f);
            ShowBanner(Text.Get("banner.shifted"), theme.Accent);
        });
        Listen<ItemDuplicated>(copy =>
        {
            Services.Audio.Play(SoundCue.Duplicate);
            ShowBanner(Text.Format("banner.duplicated", Text.Get($"category.{copy.Shelf}")), theme.Accent);
        });
    }

    private Vector2 PlayerOnScreen => RoomLayout.ToScreen(_shift.Position);

    private void Listen<TEvent>(Action<TEvent> handler) => _subscriptions.Add(_events.Subscribe(handler));

    /// <summary>Whoever stands lower on the screen is closer, so it is drawn later.</summary>
    private void DrawPeople(Renderer renderer, Vector2 shake)
    {
        var entities = _shift.Crew.Entities.Where(entity => entity.Room == _shift.Room).OrderBy(entity => entity.Position.Y).ToArray();
        foreach (var entity in entities.Where(entity => entity.Position.Y <= _shift.Position.Y))
        {
            DrawEntity(renderer, entity, shake);
        }

        ManagerArt.Draw(renderer, PlayerOnScreen + shake, _shift.Facing, _shift.IsWalking, _shift.Held, _time);
        foreach (var entity in entities.Where(entity => entity.Position.Y > _shift.Position.Y))
        {
            DrawEntity(renderer, entity, shake);
        }
    }

    private void DrawEntity(Renderer renderer, Entity entity, Vector2 shake)
    {
        var center = RoomLayout.ToScreen(entity.Position) + shake;
        EntityArt.Draw(renderer, entity.Kind, center, _time, entity.State == EntityState.Stunned);
        if (entity.Carried is { } item)
        {
            ObjectArt.Draw(renderer, item, center + new Vector2(0f, -42f), _time, 0.8f);
        }

        if (entity.State == EntityState.Working)
        {
            // How much time is left to stop it.
            renderer.FillRect(center.X - 20f, center.Y - 44f, 40f, 7f, Color.Black * 0.6f);
            renderer.FillRect(center.X - 19f, center.Y - 43f, 38f * entity.WorkProgress, 5f, new Color(240, 70, 60));
        }
    }

    /// <summary>The power cut: a lantern around the manager and a faint glow on the emergency exits.</summary>
    private void DrawBlackout(Renderer renderer, Vector2 shake)
    {
        // Fades in and out, so the eyes have time to adapt.
        var age = _shift.Rules.BlackoutSeconds - _shift.BlackoutLeft;
        var amount = Math.Clamp(MathF.Min(age, _shift.BlackoutLeft) * 2.5f, 0f, 1f);
        _lights.Clear();
        _lights.Add(new LightSpot(PlayerOnScreen + shake, 170f));
        foreach (var entity in _shift.Crew.Entities.Where(entity => entity.Room == _shift.Room))
        {
            // Only the eyes: enough to know that something is there.
            _lights.Add(new LightSpot(RoomLayout.ToScreen(entity.Position) + shake + new Vector2(0f, -14f), 20f));
        }

        foreach (var loose in _shift.Inventory.Loose.Where(loose => loose.Room == _shift.Room))
        {
            _lights.Add(new LightSpot(RoomLayout.ToScreen(loose.Position) + shake, 26f));
        }

        renderer.DrawDarkness(RoomLayout.Bounds, 0.95f * amount, _lights);
    }

    /// <summary>What the use button would do, next to the manager and away from the closest shelf.</summary>
    private void DrawHint(Renderer renderer)
    {
        var interaction = _shift.CurrentInteraction;
        if (interaction.Kind == InteractionKind.None || _paused)
        {
            return;
        }

        const float scale = 0.55f;
        var isDenied = interaction.Kind == InteractionKind.Denied;
        var text = isDenied
            ? Text.Get($"denied.{interaction.Reason}")
            : $"[{ControlSchemes.UseButton(Services.Settings.Control)}] {Text.Get($"use.{interaction.Kind}")}";
        var width = renderer.MeasureWidth(renderer.UiFont, text, scale) + 20f;
        var left = Math.Clamp(PlayerOnScreen.X - width / 2f, 8f, 1272f - width);
        var top = _shift.Position.Y < RoomMap.Height / 2f ? PlayerOnScreen.Y + 26f : PlayerOnScreen.Y - 72f;
        renderer.FillRect(left, top, width, 28f, Color.Black * 0.72f);
        renderer.DrawText(renderer.UiFont, text, new Vector2(left + 10f, top + 4f), isDenied ? new Color(200, 190, 170) : new Color(255, 226, 120), TextAlign.Left, scale);
    }

    private void DrawCenterMessages(Renderer renderer)
    {
        var theme = renderer.Theme;
        if (_shift.Phase == ShiftPhase.Countdown)
        {
            var number = ((int)MathF.Ceiling(_shift.CountdownLeft)).ToString(CultureInfo.InvariantCulture);
            renderer.FillRect(0f, 270f, 1280f, 210f, Color.Black * 0.65f);
            renderer.DrawTextCentered(renderer.ScoreFont, number, new Vector2(640f, 350f), new Color(255, 214, 84));
            renderer.DrawTextCentered(renderer.UiFont, Text.Get(ControlSchemes.HelpKey(Services.Settings.Control)), new Vector2(640f, 445f), Color.White, 0.58f);
            return;
        }

        if (_result is { } result)
        {
            var key = result.Cause == EndCause.Fired ? "end.fired" : result.Passed ? "end.passed" : "end.failed";
            renderer.FillRect(0f, 330f, 1280f, 110f, Color.Black * 0.75f);
            renderer.DrawTextCentered(renderer.TitleFont, Text.Get(key), new Vector2(640f, 385f), Bright(result.Passed ? theme.Good : theme.Bad), 0.9f);
            return;
        }

        if (_bannerTimer > 0f && _banner is not null)
        {
            var alpha = MathF.Min(1f, _bannerTimer * 2f);
            var width = renderer.MeasureWidth(renderer.UiFont, _banner, 0.62f) + 40f;
            renderer.FillRect(640f - width / 2f, 84f, width, 34f, Color.Black * (0.78f * alpha));
            renderer.DrawTextCentered(renderer.UiFont, _banner, new Vector2(640f, 101f), _bannerColor * alpha, 0.62f);
        }
    }

    private void ShowBanner(string text, Color color)
    {
        _banner = text;
        _bannerColor = Bright(color);
        _bannerTimer = BannerSeconds;
    }

    /// <summary>Banners sit on a dark strip in every theme, so the light theme needs brighter colors.</summary>
    private static Color Bright(Color color) => Color.Lerp(color, Color.White, 0.3f);

    private void Resume()
    {
        _paused = false;
        Services.Audio.Play(SoundCue.MenuConfirm);
    }

    private void Restart() =>
        Services.Scenes.Switch(new ShiftScene(Services, _setup with { Seed = GameServices.NewSeed() }));
}
