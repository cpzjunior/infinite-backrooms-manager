using System;
using System.Globalization;
using System.Linq;
using InfiniteBackroomsManager.Audio;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Events;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Input;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using NVector2 = System.Numerics.Vector2;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>What to play and what to do afterwards.</summary>
/// <param name="Plan">The minigames.</param>
/// <param name="Back">Scene to go back to.</param>
/// <param name="Deck">For a quick shift: where the next one comes from.</param>
/// <param name="Shift">For the career: which shift this is.</param>
public sealed record MinigameSetup(ShiftPlan Plan, IScene Back, MinigameDeck? Deck = null, ShiftId? Shift = null);

/// <summary>
/// Shows a <see cref="MinigameShift"/>: one sentence, a countdown, the minigame, the verdict, and so on
/// until the audit. The rules live in Core; this class reads the controls, draws, and makes noise.
/// </summary>
public sealed class MinigameScene : Scene
{
    /// <summary>Text size of the instruction.</summary>
    internal const float HelpScale = 0.95f;

    /// <summary>Widest instruction.</summary>
    internal const float HelpWidth = 1200f;

    private const float FreezeSeconds = 0.05f;
    private const float DeadZone = 0.3f;

    /// <summary>A slow frame slows the game down instead of skipping things.</summary>
    private const float MaxStepSeconds = 1f / 30f;

    private static readonly Color Ink = new(38, 32, 26);
    private static readonly Color Paper = new(242, 236, 218);
    private static readonly Color Red = new(206, 34, 40);
    private static readonly Color Green = new(44, 140, 70);
    private static readonly Color BossColor = new(255, 90, 80);

    private readonly MinigameSetup _setup;
    private readonly EventBus _events = new();
    private readonly MinigameShift _shift;
    private readonly ShiftEffects _effects = new();
    private readonly Menu _pauseMenu;
    private Menu? _endMenu;
    private readonly MinigameArt _art = new();
    private readonly TouchManager _fingers = new();
    private IDisposable? _subscription;
    private MinigamePhase _lastPhase = MinigamePhase.Finished;
    private int _lastCount;
    private int _lastSecond;
    private bool _paused;
    private float _freeze;
    private float _penaltyTimer;
    private float _runTimer;

    /// <summary>Starts a shift of minigames.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What to play.</param>
    public MinigameScene(GameServices services, MinigameSetup setup)
        : base(services)
    {
        _setup = setup;
        _shift = new MinigameShift(_events, GameServices.NewSeed(), setup.Plan);
        _pauseMenu = new Menu { Top = 320f, OnBack = Resume }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), Resume))
            .Add(new ButtonItem(() => Text.Get("pause.restart"), Again))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), Leave));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => _paused || _shift.Phase == MinigamePhase.Finished;

    /// <inheritdoc />
    public override void Enter()
    {
        _effects.MotionEnabled = Services.Settings.VisualEffects;
        _subscription = _events.Subscribe<MinigameHappened>(React);
    }

    /// <inheritdoc />
    public override void Exit()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        var dt = MathF.Min(deltaSeconds, MaxStepSeconds);
        if (_paused)
        {
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        if (_shift.Phase == MinigamePhase.Finished)
        {
            NoticePhase();
            _endMenu?.Update(Input, Services.Audio);
            return;
        }

        var isPausePressed = Input.Touches.Any(touch => touch.Started && TouchLayout.IsOnPause(touch.Position));
        if (Input.Pause || isPausePressed)
        {
            Pause();
            return;
        }

        // Before the blink of stillness below, or a thumb that lands during it would not walk.
        var fingers = _fingers.Read(Input.Touches);

        _effects.Update(dt);
        _freeze -= dt;
        if (_freeze > 0f)
        {
            // A blink of stillness on every good hit makes it feel heavy.
            return;
        }

        _penaltyTimer -= dt;
        _runTimer -= dt;
#if DEBUG
        if (Input.DebugForceWin || Input.DebugForceLoss)
        {
            _shift.Skip(Input.DebugForceWin);
        }

#endif
        _shift.Update(dt, ReadCommand(fingers));
        NoticePhase();
        _art.Update(dt, _shift.Current);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        if (_shift.Phase == MinigamePhase.Finished)
        {
            DrawAudit(renderer);
            return;
        }

        var shake = _effects.ShakeOffset;
        _art.Draw(renderer, _shift.Current, shake);
        _effects.Draw(renderer);
        _art.DrawOver(renderer, _shift.Current, shake);
        DrawWords(renderer, shake);
        DrawHud(renderer);
        if (_shift.Phase == MinigamePhase.Ready)
        {
            DrawReady(renderer);
        }
        else if (_shift.Phase == MinigamePhase.Verdict)
        {
            DrawVerdict(renderer);
        }

        if (Input.UsingTouch && !_paused && _shift.Phase != MinigamePhase.Verdict)
        {
            DrawTouchControls(renderer);
        }

        if (_paused)
        {
            ScreenDrawing.Dim(renderer);
            renderer.DrawText(renderer.TitleFont, Text.Get("pause.title"), new Vector2(640f, 180f), Color.White, TextAlign.Center, 0.8f);
            _pauseMenu.Draw(renderer);
            renderer.DrawText(renderer.UiFont, Services.Hint("mini.controls"), new Vector2(640f, 600f), Color.White, TextAlign.Center, 0.65f);
#if DEBUG
            renderer.DrawText(renderer.UiFont, Text.Get("debug.hint"), new Vector2(640f, 640f), Color.White * 0.6f, TextAlign.Center, 0.55f);
#endif
        }
    }

    /// <summary>Opens the pause menu, unless it is already open or the shift is over.</summary>
    public void Pause()
    {
        if (_paused || _shift.Phase == MinigamePhase.Finished)
        {
            return;
        }

        _paused = true;
        _pauseMenu.Select(0);
        Services.Audio.Play(SoundCue.MenuBack);
    }

    /// <summary>Keyboard, gamepad and fingers at once: there are only two things to press.</summary>
    /// <param name="fingers">What the thumbs want.</param>
    private MinigameCommand ReadCommand(MinigameCommand fingers)
    {
        var right = Input.IsDown(Keys.Right) || Input.IsDown(Keys.D) || Input.IsDown(Buttons.DPadRight);
        var left = Input.IsDown(Keys.Left) || Input.IsDown(Keys.A) || Input.IsDown(Buttons.DPadLeft);
        var down = Input.IsDown(Keys.Down) || Input.IsDown(Keys.S) || Input.IsDown(Buttons.DPadDown);
        var up = Input.IsDown(Keys.Up) || Input.IsDown(Keys.W) || Input.IsDown(Buttons.DPadUp);
        var direction = new NVector2((right ? 1f : 0f) - (left ? 1f : 0f), (down ? 1f : 0f) - (up ? 1f : 0f));

        // Stick Y is positive when pushed up; screen Y grows downward.
        var thumb = new NVector2(Input.Pad.ThumbSticks.Left.X, -Input.Pad.ThumbSticks.Left.Y);
        if (thumb.Length() > DeadZone)
        {
            direction = thumb;
        }

        if (fingers.Direction != NVector2.Zero)
        {
            direction = fingers.Direction;
        }

        var stamp = Input.Pressed(Keys.E) || Input.Pressed(Keys.Space) || Input.Pressed(Buttons.A) || Input.Pressed(Buttons.X) || fingers.Stamp;
        return new MinigameCommand(direction, stamp);
    }

    /// <summary>Sounds for the countdown, the verdicts and the last seconds.</summary>
    private void NoticePhase()
    {
        if (_shift.Phase != _lastPhase)
        {
            _lastPhase = _shift.Phase;
            _lastCount = 4;
            _lastSecond = 6;
            switch (_shift.Phase)
            {
                case MinigamePhase.Ready:
                    _effects.Clear();
                    _art.Reset();
                    Services.Audio.Play(_shift.Current is BlackoutGame ? SoundCue.LightsOut : SoundCue.OrderArrives);
                    break;
                case MinigamePhase.Playing:
                    Services.Audio.Play(SoundCue.Go);
                    break;
                case MinigamePhase.Verdict:
                    var isWon = _shift.LastWon;
                    Services.Audio.Play(isWon ? SoundCue.Passed : SoundCue.Failed);
                    _effects.Shake(isWon ? 6f : 16f);
                    break;
                case MinigamePhase.Finished:
                    CloseShift();
                    Services.Audio.Play(_shift.IsPassed ? SoundCue.Star : SoundCue.Complaint);
                    break;
            }
        }

        var count = (int)MathF.Ceiling(_shift.PhaseLeft);
        if (_shift.Phase == MinigamePhase.Ready && count < _lastCount && count is >= 1 and <= 3)
        {
            _lastCount = count;
            Services.Audio.Play(SoundCue.Countdown);
        }

        var second = (int)MathF.Ceiling(_shift.Current.TimeLeft);
        if (_shift.Phase == MinigamePhase.Playing && second < _lastSecond && second >= 1)
        {
            _lastSecond = second;
            Services.Audio.Play(SoundCue.Countdown, pitch: 0.4f);
        }
    }

    private void React(MinigameHappened happened)
    {
        var at = _art.ToScreen(happened.Position);
        switch (happened.Moment)
        {
            case MinigameMoment.StampMissed:
                Services.Audio.Play(SoundCue.Stamp);
                _effects.Stamp(at, Minigame.StampRadius);
                _effects.Shake(2f);
                break;
            case MinigameMoment.StampHit:
                Services.Audio.Play(SoundCue.StampHit, pitch: (float)Random.Shared.NextDouble() * 0.3f - 0.15f);
                _effects.Stamp(_art.ToScreen(_shift.Current.Position), Minigame.StampRadius);
                _effects.Burst(at, Red, 16, 240f);
                _effects.Shake(8f);
                _freeze = FreezeSeconds;
                break;
            case MinigameMoment.MugTaken:
                Services.Audio.Play(SoundCue.Alarm);
                _effects.Shake(6f);
                break;
            case MinigameMoment.MugFreed:
                Services.Audio.Play(SoundCue.PickUp, pitch: 0.4f);
                break;
            case MinigameMoment.PickedUp:
                Services.Audio.Play(SoundCue.PickUp);
                _effects.Burst(at, new Color(255, 236, 150), 18, 200f);
                break;
            case MinigameMoment.DarkAwakes:
                Services.Audio.Play(SoundCue.HallsShift);
                _effects.Shake(16f);
                _runTimer = _shift.Current is HallwayGame ? 1.6f : 0f;
                break;
            case MinigameMoment.Bumped:
                Services.Audio.Play(SoundCue.Trouble);
                _effects.Burst(at, new Color(176, 152, 118), 14, 180f);
                _effects.Shake(9f);
                break;
            case MinigameMoment.Unmasked:
                Services.Audio.Play(SoundCue.StampHit);
                Services.Audio.Play(SoundCue.WakeUp, pitch: 0.5f);
                _effects.Stamp(_art.ToScreen(_shift.Current.Position), Minigame.StampRadius);
                _effects.Burst(at, new Color(118, 202, 108), 30, 260f);
                _effects.Shake(12f);
                _freeze = FreezeSeconds * 2f;
                break;
            case MinigameMoment.RoundStarts:
                Services.Audio.Play(_shift.Current switch
                {
                    PhoneGame => SoundCue.Alarm,
                    ElevatorGame => SoundCue.Door,
                    CopierGame => SoundCue.WakeUp,
                    MeetingGame => SoundCue.Denied,
                    _ => SoundCue.Countdown,
                });
                break;
            case MinigameMoment.Answered:
                Services.Audio.Play(SoundCue.Deliver);
                _effects.Stamp(_art.ToScreen(_shift.Current.Position), Minigame.StampRadius);
                _effects.Burst(at, new Color(118, 202, 108), 18, 220f);
                _effects.Shake(5f);
                break;
            case MinigameMoment.Crashed:
                Services.Audio.Play(SoundCue.StampHit, pitch: -0.4f);
                Services.Audio.Play(SoundCue.Trouble);
                _effects.Burst(at, new Color(255, 236, 150), 34, 360f);
                _effects.Shake(16f);
                _freeze = FreezeSeconds * 2f;
                break;
            case MinigameMoment.WallsWarn:
                Services.Audio.Play(SoundCue.Trouble, pitch: -0.5f);
                break;
            case MinigameMoment.WallsMoved:
                Services.Audio.Play(SoundCue.HallsShift, pitch: 0.4f);
                _effects.Shake(9f);
                break;
            case MinigameMoment.BossTurns:
                Services.Audio.Play(SoundCue.Complaint);
                _effects.Shake(5f);
                break;
            case MinigameMoment.Spotted:
                Services.Audio.Play(SoundCue.StampHit, pitch: -0.6f);
                Services.Audio.Play(SoundCue.Trouble);
                _effects.Burst(at, new Color(255, 150, 40), 40, 260f);
                _effects.Shake(16f);
                break;
            case MinigameMoment.Escaped:
                Services.Audio.Play(SoundCue.Trouble);
                _effects.Burst(at, Red, 20, 240f);
                _effects.Shake(12f);
                break;
            case MinigameMoment.WrongObject:
                Services.Audio.Play(SoundCue.Denied);
                _effects.Stamp(_art.ToScreen(_shift.Current.Position), Minigame.StampRadius);
                _effects.Shake(5f);
                _penaltyTimer = 1.2f;
                break;
        }
    }

    /// <summary>The few words that show up in the middle of the action.</summary>
    private void DrawWords(Renderer renderer, Vector2 shake)
    {
        if (_runTimer > 0f)
        {
            renderer.DrawTextCentered(renderer.TitleFont, Text.Get("mini.run"), new Vector2(640f, 250f) + shake, Color.White * MathF.Min(1f, _runTimer * 2f), 1.3f);
        }

        if (_shift.Current is MeetingGame meeting)
        {
            foreach (var word in meeting.Words)
            {
                MinigameArt.DrawWord(renderer, _art.ToScreen(word.Position) + shake, Text.Get($"mini.word.{word.Index}"));
            }
        }

        if (_penaltyTimer > 0f && _shift.Current is (ImpostorGame or PhoneGame))
        {
            var text = Text.Format("mini.penalty", (int)ImpostorGame.Penalty);
            var at = _art.ToScreen(_shift.Current.Position) - new Vector2(0f, 100f - _penaltyTimer * 20f);
            renderer.FillRect(at.X - 170f, at.Y - 20f, 340f, 40f, Color.Black * (0.6f * MathF.Min(1f, _penaltyTimer * 2f)));
            renderer.DrawTextCentered(renderer.UiFont, text, at, new Color(255, 150, 130) * MathF.Min(1f, _penaltyTimer * 2f), 0.9f);
        }
    }

    /// <summary>
    /// The stick and the stamp, faint: they only remind which thumb does what, and the room below
    /// them matters more. They almost vanish when the manager walks under them.
    /// </summary>
    private void DrawTouchControls(Renderer renderer)
    {
        var manager = _art.ToScreen(_shift.Current.Position);
        float Opacity(Vector2 center) => Vector2.Distance(center, manager) < TouchStick.Radius + 70f ? 0.12f : 0.5f;

        var stick = _fingers.Stick;
        var center = stick.IsHeld ? stick.Center : TouchLayout.StickHome;
        var opacity = Opacity(center);
        renderer.DrawRing(center, TouchStick.Radius, 4f, Paper * opacity);
        renderer.FillCircle(center, TouchStick.Radius, Ink * (opacity * 0.5f));
        renderer.FillCircle(stick.IsHeld ? stick.Finger : center, 26f, Paper * opacity);

        // The ring closes as the arm comes back up: full means ready.
        center = TouchLayout.Stamp;
        opacity = Opacity(center);
        var ready = _shift.Current.StampReadiness;
        renderer.FillCircle(center, TouchLayout.StampRadius, Ink * (opacity * 0.5f));
        renderer.FillCircle(center, TouchLayout.StampRadius * ready, Red * (opacity * (ready >= 1f ? 0.7f : 0.3f)));
        renderer.DrawRing(center, TouchLayout.StampRadius, 4f, Paper * opacity);
        renderer.FillCircle(center + new Vector2(0f, -24f), 13f, Paper * opacity);
        renderer.FillRect(center.X - 6f, center.Y - 14f, 12f, 26f, Paper * opacity);
        renderer.FillRect(center.X - 28f, center.Y + 12f, 56f, 16f, Paper * opacity);
    }

    private void DrawHud(Renderer renderer)
    {
        var theme = renderer.Theme;
        var game = _shift.Current;
        renderer.FillRect(0f, 0f, 1280f, RoomLayout.HudHeight, theme.Panel);
        renderer.DrawText(renderer.UiFont, Text.Get($"mini.{game.Id}"), new Vector2(24f, 12f), theme.Accent, TextAlign.Left, 0.75f);
        for (var i = 0; i < _shift.Total; i++)
        {
            var color = i < _shift.Number - 1 ? theme.TextDim : i == _shift.Number - 1 ? theme.Accent : theme.Line;

            // The wide marks at the end are the bosses.
            var firstBoss = _shift.Total - _shift.BossCount;
            renderer.FillRect(24f + i * 26f + Math.Max(0, i - firstBoss) * 24f, 48f, i >= firstBoss ? 44f : 20f, 8f, color);
        }

        // What still matters in this minigame: pictures or one number, never a sentence.
        var (done, goal) = game switch
        {
            ImpostorGame impostor => (impostor.Found, ImpostorGame.Goal),
            PhoneGame phone => (phone.Answered, phone.Goal),
            ChairsGame chairs => (Math.Min(chairs.Broken, chairs.Goal), chairs.Goal),
            CopierGame copier => (copier.Hits, CopierGame.Goal),
            MazeGame maze => (maze.Found, MazeGame.Goal),
            InvasionGame invasion => (invasion.Stamped, 0),
            BlackoutGame blackout => (blackout.Stamped, 0),
            _ => (-1, 0),
        };
        for (var i = 0; i < goal; i++)
        {
            var spot = new Vector2(640f + (i - (goal - 1) / 2f) * 30f, 36f);
            renderer.FillCircle(spot, 11f, i < done ? new Color(118, 202, 108) : theme.Line);
        }

        if (goal == 0 && done >= 0)
        {
            renderer.DrawTextCentered(renderer.ScoreFont, done.ToString(CultureInfo.InvariantCulture), new Vector2(640f, 38f), theme.Text, 0.42f);
        }

        if (game is FireGame fire)
        {
            // The room burns down when this bar is full.
            renderer.FillRect(480f, 24f, 320f, 24f, theme.Line);
            renderer.FillRect(480f, 24f, 320f * fire.Danger, 24f, Color.Lerp(new Color(255, 190, 60), Red, fire.Danger));
        }

        // Mistakes float over the manager only where they count.
        if (game.Mistakes > 0)
        {
            for (var i = 0; i < Minigame.MaxMistakes; i++)
            {
                var spot = _art.ToScreen(game.Position) + new Vector2((i - 1) * 22f, -66f);
                renderer.FillCircle(spot, 9f, Ink);
                renderer.FillCircle(spot, 6.5f, i < game.Mistakes ? Red : Color.White);
            }
        }

        // With a finger, the pause button takes the corner.
        var right = 1256f;
        if (Input.UsingTouch)
        {
            right = 1190f;
            renderer.FillCircle(TouchLayout.Pause, TouchLayout.PauseRadius, theme.Line);
            renderer.FillRect(TouchLayout.Pause.X - 10f, TouchLayout.Pause.Y - 10f, 7f, 20f, theme.Text);
            renderer.FillRect(TouchLayout.Pause.X + 3f, TouchLayout.Pause.Y - 10f, 7f, 20f, theme.Text);
        }

        renderer.DrawText(renderer.UiFont, Text.Get("mini.warnings"), new Vector2(right, 8f), theme.TextDim, TextAlign.Right, 0.5f);
        for (var i = 0; i < MinigameShift.MaxWarnings; i++)
        {
            var center = new Vector2(right - 76f + i * 32f, 46f);
            renderer.FillCircle(center, 12f, theme.Line);
            if (i < _shift.Warnings)
            {
                renderer.DrawLine(center + new Vector2(-8f, -8f), center + new Vector2(8f, 8f), 5f, theme.Bad);
                renderer.DrawLine(center + new Vector2(8f, -8f), center + new Vector2(-8f, 8f), 5f, theme.Bad);
            }
        }

        var left = game.TimeLeft / game.TotalSeconds;
        var isShort = game.TimeLeft < 6f && _art.Time * 4f % 1f < 0.5f;
        renderer.FillRect(0f, RoomLayout.HudHeight - 12f, 1280f, 12f, theme.Line);
        renderer.FillRect(0f, RoomLayout.HudHeight - 12f, 1280f * left, 12f, isShort ? theme.Bad : theme.Accent);
    }

    private void DrawReady(Renderer renderer)
    {
        var id = _shift.Current.Id;
        renderer.FillRect(0f, 190f, 1280f, 340f, Color.Black * 0.86f);
        renderer.FillRect(0f, 190f, 1280f, 5f, renderer.Theme.Accent);
        renderer.FillRect(0f, 525f, 1280f, 5f, renderer.Theme.Accent);
        renderer.DrawTextCentered(renderer.TitleFont, Text.Get($"mini.{id}"), new Vector2(640f, 250f), Minigames.IsBoss(id) ? BossColor : new Color(255, 214, 84), 0.9f);
        renderer.DrawTextCentered(renderer.UiFont, Text.Get($"mini.{id}.help"), new Vector2(640f, 325f), Color.White, HelpScale);
        renderer.DrawTextCentered(renderer.UiFont, Services.Hint("mini.controls"), new Vector2(640f, 372f), new Color(190, 180, 150), 0.6f);

        // Each number lands with a bounce.
        var number = (int)MathF.Ceiling(_shift.PhaseLeft);
        var bounce = 1f + MathF.Pow(_shift.PhaseLeft - MathF.Floor(_shift.PhaseLeft), 6f) * 0.6f;
        if (number is >= 1 and <= 3)
        {
            renderer.DrawTextCentered(renderer.ScoreFont, number.ToString(CultureInfo.InvariantCulture), new Vector2(640f, 460f), Color.White, 0.8f * bounce);
        }
    }

    private void DrawVerdict(Renderer renderer)
    {
        var isWon = _shift.LastWon;
        var color = isWon ? Green : Red;
        var age = MinigameShift.VerdictSeconds - _shift.PhaseLeft;
        ScreenDrawing.Dim(renderer, 0.45f);

        // A rubber stamp the size of the screen comes down.
        var scale = 1f + MathF.Max(0f, 0.16f - age) * 5f;
        var text = Text.Get(isWon ? "mini.won" : "mini.lost");
        var width = MathF.Max(560f, renderer.MeasureWidth(renderer.TitleFont, text) + 90f) * scale;
        var height = 150f * scale;
        renderer.FillRect(640f - width / 2f, 340f - height / 2f, width, height, Paper);
        renderer.DrawRectOutline(new Rectangle((int)(640f - width / 2f) + 10, (int)(340f - height / 2f) + 10, (int)width - 20, (int)height - 20), color, 8);
        renderer.DrawTextCentered(renderer.TitleFont, text, new Vector2(640f, 340f), color, scale);
        if (age > 0.25f)
        {
            var reason = Text.Get($"mini.{_shift.Current.Id}.{(isWon ? "won" : "lost")}");
            renderer.DrawTextCentered(renderer.UiFont, reason, new Vector2(640f, 460f), Color.White, 0.95f);
        }
    }

    private void DrawAudit(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        renderer.FillRect(250f, 70f, 780f, 440f, Color.Black * 0.4f);
        renderer.FillRect(240f, 60f, 780f, 440f, Paper);
        renderer.DrawRectOutline(new Rectangle(250, 70, 760, 420), Ink, 2);
        renderer.DrawText(renderer.UiFont, Text.Get("result.title"), new Vector2(630f, 90f), Ink, TextAlign.Center, 0.9f);
        var color = _shift.IsPassed ? Green : Red;
        var verdict = Text.Get(_shift.IsFired ? "end.fired" : _shift.IsPassed ? "result.approved" : "result.rejected");
        var scale = MathF.Min(1f, 620f / renderer.MeasureWidth(renderer.TitleFont, verdict));
        renderer.DrawRectOutline(new Rectangle(290, 160, 680, 120), color, 8);
        renderer.DrawTextCentered(renderer.TitleFont, verdict, new Vector2(630f, 220f), color, scale);
        renderer.DrawTextCentered(renderer.UiFont, Text.Format("mini.result", _shift.Wins, _shift.Total), new Vector2(630f, 312f), Ink, 0.8f);
        if (_setup.Shift is not null)
        {
            for (var i = 0; i < ShiftCatalog.StarsPerShift; i++)
            {
                ScreenDrawing.DrawStar(renderer, new Vector2(560f + i * 70f, 368f), 26f, i < _shift.Stars ? new Color(236, 170, 30) : Ink * 0.18f);
            }
        }

        var remark = _shift.IsFired ? "mini.end.fired" : !_shift.IsPassed ? "mini.end.rejected" : _shift.Warnings == 0 ? "mini.end.perfect" : "mini.end.passed";
        renderer.DrawWrapped(renderer.UiFont, Text.Get(remark), 630f, 412f, 700f, Ink, 0.65f);
        _endMenu?.Draw(renderer);
    }

    private void Resume()
    {
        _paused = false;
        Services.Audio.Play(SoundCue.MenuConfirm);
    }

    /// <summary>Saves the career and offers what makes sense now: go on, or try again.</summary>
    private void CloseShift()
    {
        if (_setup.Shift is { } shift)
        {
            Services.Career.Record(shift, _shift.Stars);
            Services.SaveCareer();
        }

        _endMenu = new Menu { Top = 534f, RowHeight = 46f, TextScale = 0.85f, OnBack = Leave };
        if (_shift.IsPassed && NextSetup() is { } next)
        {
            _endMenu.Add(new ButtonItem(() => Text.Get("mini.next"), () => Services.Scenes.Switch(new MinigameScene(Services, next))));
        }

        _endMenu.Add(new ButtonItem(() => Text.Get("mini.again"), Again))
            .Add(new ButtonItem(() => Text.Get("result.back"), Leave));
    }

    private MinigameSetup? NextSetup()
    {
        if (_setup.Shift is { } shift)
        {
            return ShiftCatalog.Next(shift) is { } next ? _setup with { Plan = ShiftCatalog.Get(next).Plan, Shift = next } : null;
        }

        return _setup.Deck is { } deck ? _setup with { Plan = Services.Settings.QuickShift.ToPlan(deck) } : null;
    }

    private void Again() => Services.Scenes.Switch(new MinigameScene(Services, _setup));

    // The career screen is built again, so that it highlights the newest open shift.
    private void Leave() => Services.Scenes.Switch(_setup.Shift is null ? _setup.Back : new CareerScene(Services, new MainMenuScene(Services)));
}
