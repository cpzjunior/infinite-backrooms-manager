using System;
using System.Collections.Generic;
using System.Linq;
using InfiniteBackroomsManager.Audio;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Rendering;
using InfiniteBackroomsManager.UI;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>
/// The audit report: every number of the shift, the stars (revealed one by one) and a verdict. The
/// progress is recorded and saved when the screen opens.
/// </summary>
public sealed class ResultScene : Scene
{
    /// <summary>Widest line of the remark at the bottom of the report.</summary>
    internal const float RemarkWidth = 780f;

    /// <summary>Text size of the remark.</summary>
    internal const float RemarkScale = 0.58f;

    private const float StarInterval = 0.45f;

    private static readonly Color Paper = new(242, 236, 218);
    private static readonly Color Ink = new(48, 42, 38);
    private static readonly Color Red = new(190, 40, 40);
    private static readonly Color Green = new(44, 126, 66);

    private readonly ShiftSetup _setup;
    private readonly ShiftResult _result;
    private readonly CareerUpdate? _update;
    private readonly Menu _menu;
    private float _time;
    private int _starsShown;

    /// <summary>Records the result and prints the report.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">What was played.</param>
    /// <param name="result">How it went.</param>
    public ResultScene(GameServices services, ShiftSetup setup, ShiftResult result)
        : base(services)
    {
        _setup = setup;
        _result = result;
        if (setup.Shift is { } shift)
        {
            _update = Services.Career.Record(shift, result);
            Services.SaveCareer();
        }

        _menu = new Menu { Top = 544f, RowHeight = 38f, TextScale = 0.8f, Width = 640f, OnBack = GoBack };
        if (NextShift() is { } next)
        {
            _menu.Add(new ButtonItem(() => Text.Format("result.next", Text.Get($"shift.{next}")), () => Services.Scenes.Switch(new ShiftIntroScene(Services, next, setup.ReturnTo))));
        }

        _menu.Add(new ButtonItem(() => Text.Get("result.retry"), Retry))
            .Add(new ButtonItem(() => Text.Get("result.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _time += deltaSeconds;
        Services.Backdrop.Update(deltaSeconds);
        var due = Math.Min(_result.Stars, (int)((_time - 0.4f) / StarInterval) + 1);
        if (_time > 0.4f && due > _starsShown)
        {
            _starsShown = due;
            Services.Audio.Play(SoundCue.Star, pitch: 0.15f * _starsShown);
        }

        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        var font = renderer.UiFont;
        renderer.FillRect(210f, 30f, 880f, 480f, Color.Black * 0.4f);
        renderer.FillRect(200f, 20f, 880f, 480f, Paper);
        renderer.DrawRectOutline(new Rectangle(210, 30, 860, 460), Ink, 2);

        var name = _setup.Shift is { } shift ? Text.Get($"shift.{shift}") : Text.Get("quick.title");
        renderer.DrawText(font, Text.Get("result.title"), new Vector2(640f, 40f), Ink, TextAlign.Center, 0.75f);
        renderer.DrawText(font, name, new Vector2(640f, 70f), new Color(116, 104, 90), TextAlign.Center, 0.6f);

        DrawNumbers(renderer);
        DrawStars(renderer);
        DrawVerdict(renderer);

        var remark = _result.Passed
            ? (_setup.Shift is { } passed ? $"outro.{passed}" : "outro.quick")
            : (_result.Cause == EndCause.Fired ? "outro.fired" : "outro.failed");
        renderer.DrawWrapped(font, Text.Get(remark), 640f, 418f, RemarkWidth, Ink, RemarkScale);
        DrawNews(renderer);
        _menu.Draw(renderer);
    }

    private void DrawNumbers(Renderer renderer)
    {
        var audit = _result.Audit;
        var rows = new (string Key, string Value, bool IsBad)[]
        {
            ("result.delivered", $"{_result.Delivered}/{_result.OrdersRequired}", _result.Delivered < _result.OrdersRequired),
            ("result.complaints", _result.Complaints.ToString(Text.Culture), _result.Complaints > 0),
            ("result.correct", $"{audit.Correct}/{_result.StockTarget}", audit.Correct < _result.StockTarget),
            ("result.misfiled", audit.Misfiled.ToString(Text.Culture), audit.Misfiled > 0),
            ("result.unregistered", audit.Unregistered.ToString(Text.Culture), audit.Unregistered > 0),
            ("result.damaged", audit.Damaged.ToString(Text.Culture), audit.Damaged > 0),
            ("result.missing", audit.Missing.ToString(Text.Culture), audit.Missing > 0),
        };
        var y = 108f;
        foreach (var (key, value, isBad) in rows)
        {
            renderer.DrawText(renderer.UiFont, Text.Get(key), new Vector2(250f, y), Ink, TextAlign.Left, 0.6f);
            renderer.DrawText(renderer.UiFont, value, new Vector2(680f, y), isBad ? Red : Green, TextAlign.Right, 0.6f);
            renderer.FillRect(250f, y + 25f, 430f, 1f, Ink * 0.25f);
            y += 31f;
        }

        renderer.DrawText(renderer.UiFont, Text.Get("result.points"), new Vector2(250f, y + 6f), Ink, TextAlign.Left, 0.75f);
        renderer.DrawText(renderer.UiFont, _result.Points.ToString("N0", Text.Culture), new Vector2(680f, y + 6f), Ink, TextAlign.Right, 0.75f);
    }

    /// <summary>Each star next to what it asks for, so a missing one explains itself.</summary>
    private void DrawStars(Renderer renderer)
    {
        var goals = new[] { ("result.star.orders", _result.Passed), ("result.star.stock", _result.StockedStar), ("result.star.clean", _result.CleanStar) };
        var lit = 0;
        for (var i = 0; i < goals.Length; i++)
        {
            var (key, isEarned) = goals[i];
            var isLit = isEarned && lit++ < _starsShown;
            var y = 130f + i * 46f;
            ScreenDrawing.DrawStar(renderer, new Vector2(760f, y), 19f, isLit ? new Color(236, 170, 30) : Ink * 0.18f);
            renderer.DrawText(renderer.UiFont, Text.Get(key), new Vector2(792f, y - 13f), isEarned ? Ink : Ink * 0.5f, TextAlign.Left, 0.55f);
        }
    }

    /// <summary>The big rubber stamp. It lands a moment after the last star.</summary>
    private void DrawVerdict(Renderer renderer)
    {
        if (_time < 0.6f + _result.Stars * StarInterval)
        {
            return;
        }

        var color = _result.Passed ? Green : Red;
        var text = Text.Get(_result.Passed ? "result.approved" : "result.rejected");
        var scale = MathF.Min(0.6f, 280f / renderer.MeasureWidth(renderer.TitleFont, text));
        renderer.DrawRectOutline(new Rectangle(730, 278, 320, 74), color, 5);
        renderer.DrawRectOutline(new Rectangle(739, 287, 302, 56), color, 2);
        renderer.DrawTextCentered(renderer.TitleFont, text, new Vector2(890f, 315f), color, scale);
    }

    /// <summary>New record and newly opened shifts, if any.</summary>
    private void DrawNews(Renderer renderer)
    {
        var news = new List<string>();
        if (_update is null)
        {
            news.Add(Text.Get("result.quickNote"));
        }
        else
        {
            if (_update.NewBest)
            {
                news.Add(Text.Get("result.newBest"));
            }

            // One name is enough: several shifts may open at once, and the list is on the career screen.
            news.AddRange(_update.Unlocked.Take(1).Select(shift => Text.Format("result.unlocked", Text.Get($"shift.{shift}"))));
        }

        renderer.DrawText(renderer.UiFont, string.Join("  ·  ", news), new Vector2(640f, 510f), renderer.Theme.Accent, TextAlign.Center, 0.6f);
    }

    private ShiftId? NextShift() =>
        _result.Passed && _setup.Shift is { } shift && ShiftCatalog.Next(shift) is { } next && Services.Career.IsUnlocked(next) ? next : null;

    private void Retry() => Services.Scenes.Switch(new ShiftScene(Services, _setup with { Seed = GameServices.NewSeed() }));

    private void GoBack() => Services.Scenes.Switch(_setup.ReturnTo);
}
