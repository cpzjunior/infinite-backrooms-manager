using System;
using System.Globalization;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Stock;
using InfiniteBackroomsManager.Localization;
using InfiniteBackroomsManager.Rendering;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Scenes;

/// <summary>
/// The bar above the room: clock, open orders, goals, hands, stamp, tape and the last sighting.
/// There is no map on purpose: keeping one's bearings is part of the job.
/// </summary>
public static class ShiftHud
{
    /// <summary>Text size of the small captions.</summary>
    internal const float CaptionScale = 0.42f;

    /// <summary>Text size of the category on an order card.</summary>
    internal const float OrderScale = 0.42f;

    /// <summary>Room for the category on an order card.</summary>
    internal const float OrderWidth = 96f;

    /// <summary>Widest caption that fits above its number.</summary>
    internal const float CaptionWidth = 112f;

    /// <summary>Draws the HUD.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Translations.</param>
    /// <param name="shift">The shift.</param>
    /// <param name="time">Seconds, for blinking.</param>
    public static void Draw(Renderer renderer, Localizer text, WorkShift shift, float time)
    {
        var theme = renderer.Theme;
        renderer.FillRect(0f, 0f, renderer.Width, RoomLayout.HudHeight, theme.Panel);
        renderer.FillRect(0f, RoomLayout.HudHeight - 3f, renderer.Width, 3f, theme.Line);

        var isClosing = shift.TimeLeft <= 20f && time * 2f % 1f < 0.5f;
        Caption(renderer, text.Get("hud.time"), 70f);
        renderer.DrawText(renderer.UiFont, ScreenDrawing.Clock(shift.TimeLeft), new Vector2(70f, 30f), isClosing ? theme.Bad : theme.Text, TextAlign.Center, 0.95f);

        DrawOrders(renderer, text, shift, time);

        Caption(renderer, text.Get("hud.delivered"), 660f);
        var isDone = shift.Orders.Filled >= shift.Rules.OrdersRequired;
        Number(renderer, $"{shift.Orders.Filled}/{shift.Rules.OrdersRequired}", 660f, isDone ? theme.Good : theme.Text);

        Caption(renderer, text.Get("hud.complaints"), 780f);
        for (var i = 0; i < shift.Rules.MaxComplaints; i++)
        {
            var center = new Vector2(780f + (i - (shift.Rules.MaxComplaints - 1) / 2f) * 26f, 50f);
            renderer.FillCircle(center, 9f, i < shift.Orders.Complaints ? theme.Bad : theme.Line);
        }

        Caption(renderer, text.Get("hud.hands"), 905f);
        for (var i = 0; i < WorkShift.Hands; i++)
        {
            var center = new Vector2(882f + i * 48f, 51f);
            renderer.DrawRectOutline(new Rectangle((int)center.X - 21, (int)center.Y - 21, 42, 42), theme.Line, 2);
            if (i < shift.Held.Count)
            {
                ObjectArt.Draw(renderer, shift.Held[i], center, time, 0.9f);
            }
        }

        Caption(renderer, text.Get("hud.stamp"), 1020f);
        DrawStamp(renderer, shift, new Vector2(1020f, 51f));
        Caption(renderer, text.Get("hud.tape"), 1115f);
        Number(renderer, shift.TapeLeft.ToString(CultureInfo.InvariantCulture), 1115f, shift.TapeLeft > 0 ? new Color(72, 206, 226) : theme.TextDim);

        Caption(renderer, text.Get("hud.sighting"), 1215f);
        DrawSighting(renderer, shift);
    }

    private static void Caption(Renderer renderer, string text, float centerX) =>
        renderer.DrawText(renderer.UiFont, text, new Vector2(centerX, 8f), renderer.Theme.TextDim, TextAlign.Center, CaptionScale);

    private static void Number(Renderer renderer, string text, float centerX, Color color) =>
        renderer.DrawText(renderer.UiFont, text, new Vector2(centerX, 34f), color, TextAlign.Center, 0.8f);

    /// <summary>One card per open order: what is needed and a bar with the time left.</summary>
    private static void DrawOrders(Renderer renderer, Localizer text, WorkShift shift, float time)
    {
        var theme = renderer.Theme;
        for (var i = 0; i < OrderBook.MaxOpen; i++)
        {
            var card = new Rectangle(140 + i * 152, 8, 144, 62);
            renderer.FillRect(card, theme.Background * 0.6f);
            if (i >= shift.Orders.Open.Count)
            {
                renderer.DrawRectOutline(card, theme.Line * 0.5f, 1);
                continue;
            }

            var order = shift.Orders.Open[i];
            var left = order.SecondsLeft / order.TotalSeconds;
            var isUrgent = order.SecondsLeft < 15f;
            renderer.DrawRectOutline(card, isUrgent && time * 3f % 1f < 0.5f ? theme.Bad : CategoryArt.ColorOf(order.Category), 2);
            CategoryArt.DrawTag(renderer, order.Category, new Vector2(card.X + 24f, card.Y + 24f), 1.15f);
            renderer.DrawText(renderer.UiFont, text.Get($"category.{order.Category}"), new Vector2(card.X + 44f, card.Y + 14f), theme.Text, TextAlign.Left, OrderScale);
            renderer.FillRect(card.X + 8f, card.Bottom - 14f, card.Width - 16f, 7f, theme.Line);
            renderer.FillRect(card.X + 8f, card.Bottom - 14f, (card.Width - 16f) * left, 7f, isUrgent ? theme.Bad : theme.Good);
        }
    }

    private static void DrawStamp(Renderer renderer, WorkShift shift, Vector2 center)
    {
        var ready = 1f - shift.StampCooldown / shift.Rules.StampCooldownSeconds;
        var color = ready >= 1f ? new Color(222, 60, 56) : renderer.Theme.Line;
        renderer.FillRect(center.X - 15f, center.Y + 5f, 30f, 9f, color);
        renderer.FillRect(center.X - 5f, center.Y - 8f, 10f, 14f, color);
        renderer.FillCircle(center + new Vector2(0f, -11f), 8f, color);
        renderer.FillRect(center.X - 22f, center.Y + 18f, 44f, 4f, renderer.Theme.Line);
        renderer.FillRect(center.X - 22f, center.Y + 18f, 44f * Math.Clamp(ready, 0f, 1f), 4f, renderer.Theme.Good);
    }

    /// <summary>The last report: a direction from the storeroom and how many rooms away.</summary>
    private static void DrawSighting(Renderer renderer, WorkShift shift)
    {
        if (shift.LastSighting is not { } room)
        {
            return;
        }

        ScreenDrawing.DrawArrow(renderer, new Vector2(1190f, 51f), room.DirectionFromHome, 15f, renderer.Theme.Accent);
        renderer.DrawText(renderer.UiFont, room.DistanceFromHome.ToString(CultureInfo.InvariantCulture), new Vector2(1222f, 34f), renderer.Theme.Accent, TextAlign.Left, 0.8f);
    }
}
