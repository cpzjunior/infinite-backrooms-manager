using System;
using System.Linq;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Stock;
using Microsoft.Xna.Framework;

namespace InfiniteBackroomsManager.Rendering;

/// <summary>
/// Draws the room the manager is in: carpet, wallpaper, lamps, furniture, objects and tape. Walls
/// are seen from above, with a strip of wallpaper where they face the player.
/// </summary>
public static class RoomArt
{
    private const float Cell = RoomMap.CellSize;

    /// <summary>Height of the wallpaper visible below a wall.</summary>
    private const float FaceHeight = 16f;

    private static readonly Color Ink = new(38, 32, 26);

    /// <summary>Four tired variations of yellow. Neighbors rarely share one, which helps to tell rooms apart.</summary>
    private static readonly (Color Floor, Color Wall)[] Papers =
    {
        (new Color(158, 138, 82), new Color(214, 196, 118)),
        (new Color(142, 138, 92), new Color(196, 198, 130)),
        (new Color(166, 132, 88), new Color(222, 186, 124)),
        (new Color(136, 126, 92), new Color(200, 188, 142)),
    };

    /// <summary>Draws everything that belongs to the room, below the people.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="shift">The shift.</param>
    /// <param name="time">Seconds, for the animation.</param>
    /// <param name="shake">Offset of the screen shake.</param>
    public static void Draw(Renderer renderer, WorkShift shift, float time, Vector2 shake)
    {
        var room = shift.Map;
        var paper = room.Coord.IsHome
            ? (Floor: new Color(128, 126, 118), Wall: new Color(214, 196, 118))
            : Papers[Noise.Hash(11, room.Coord.X, room.Coord.Y) % (uint)Papers.Length];
        DrawFloor(renderer, room, paper.Floor, time, shake);
        if (room.Coord.IsHome)
        {
            DrawDoormats(renderer, shake);
        }
        else
        {
            DrawLandmark(renderer, room.Landmark, shake);
            DrawSign(renderer, room, shake);
        }

        foreach (var mark in shift.Tape.Where(mark => mark.Room == room.Coord))
        {
            DrawTape(renderer, RoomLayout.ToScreen(mark.Position) + shake, mark.Direction);
        }

        foreach (var crumb in shift.Crew.Crumbs.Where(crumb => crumb.Room == room.Coord))
        {
            var at = RoomLayout.ToScreen(crumb.Position) + shake;
            renderer.FillCircle(at + new Vector2(1f, 8f), 5f, Color.Black * 0.25f);
            renderer.FillCircle(at + new Vector2(0f, 6f), 5f, new Color(250, 246, 236));
            renderer.FillCircle(at + new Vector2(4f, 9f), 4f, new Color(236, 230, 216));
        }

        DrawWalls(renderer, room, paper.Wall, shake);
        if (room.Coord.IsHome)
        {
            DrawFurniture(renderer, shift, time, shake);
        }

        foreach (var loose in shift.Inventory.Loose.Where(loose => loose.Room == room.Coord))
        {
            var at = RoomLayout.ToScreen(loose.Position) + shake;
            renderer.DrawGlow(at, 44f, new Color(255, 250, 200) * (0.4f + MathF.Sin(time * 3f) * 0.12f));
            renderer.FillCircle(at + new Vector2(0f, 14f), 12f, Color.Black * 0.22f);
            ObjectArt.Draw(renderer, loose.Item, at, time);
        }
    }

    private static void DrawFloor(Renderer renderer, RoomMap room, Color color, float time, Vector2 shake)
    {
        // A little larger than the room, so the shake never shows the background.
        renderer.FillRect(-12f, RoomLayout.HudHeight - 12f, RoomMap.Width + 24f, RoomMap.Height + 24f, color);
        for (var row = 0; row < RoomMap.Rows; row++)
        {
            for (var column = 0; column < RoomMap.Columns; column++)
            {
                var corner = RoomLayout.Origin + new Vector2(column, row) * Cell + shake;
                if (room.Coord.IsHome)
                {
                    // Linoleum tiles: this is the only room that somebody cleans.
                    if ((row + column) % 2 == 0)
                    {
                        renderer.FillRect(corner.X, corner.Y, Cell, Cell, Color.White * 0.06f);
                    }

                    continue;
                }

                // Carpet: a dash per cell, turned by a hash, so it looks worn and never flickers.
                var hash = Noise.Hash(room.Coord.X, room.Coord.Y, column, row);
                renderer.FillRect(corner.X + 6f + hash % 24, corner.Y + 8f + (hash >> 6) % 24, 7f, 2f, Color.Black * 0.1f);
                renderer.FillRect(corner.X + (hash >> 12) % 32, corner.Y + (hash >> 18) % 32, 5f, 2f, Color.White * 0.09f);
            }
        }

        // Fluorescent lamps. One of them is always about to fail.
        for (var i = 0; i < 8; i++)
        {
            var center = RoomLayout.Origin + new Vector2(200f + i % 4 * 293f, i < 4 ? 170f : 470f) + shake;
            var isFaulty = Noise.Hash(5, room.Coord.X, room.Coord.Y) % 8 == i;
            var light = isFaulty && MathF.Sin(time * 23f) + MathF.Sin(time * 7.3f) > 0.9f ? 0.05f : 0.16f;
            renderer.DrawGlow(center, 290f, new Color(255, 248, 190) * light);
        }
    }

    private static void DrawWalls(Renderer renderer, RoomMap room, Color color, Vector2 shake)
    {
        var top = Color.Lerp(color, Ink, 0.55f);
        for (var row = 0; row < RoomMap.Rows; row++)
        {
            for (var column = 0; column < RoomMap.Columns; column++)
            {
                if (!IsWall(room, column, row))
                {
                    continue;
                }

                var corner = RoomLayout.Origin + new Vector2(column, row) * Cell + shake;
                renderer.FillRect(corner.X, corner.Y, Cell, Cell, top);
                if (row < RoomMap.Rows - 1 && !IsWall(room, column, row + 1))
                {
                    renderer.FillRect(corner.X, corner.Y + Cell - FaceHeight, Cell, FaceHeight, color);
                    for (var stripe = 4; stripe < Cell; stripe += 10)
                    {
                        renderer.FillRect(corner.X + stripe, corner.Y + Cell - FaceHeight, 2f, FaceHeight - 3f, Color.Black * 0.12f);
                    }

                    renderer.FillRect(corner.X, corner.Y + Cell - 3f, Cell, 3f, new Color(110, 88, 56));
                    renderer.FillRect(corner.X, corner.Y + Cell, Cell, 8f, Color.Black * 0.16f);
                }

                // A light edge wherever the top of a wall ends.
                if (row > 0 && !IsWall(room, column, row - 1))
                {
                    renderer.FillRect(corner.X, corner.Y, Cell, 2f, color);
                }

                if (column > 0 && !IsWall(room, column - 1, row))
                {
                    renderer.FillRect(corner.X, corner.Y, 2f, Cell, color);
                }

                if (column < RoomMap.Columns - 1 && !IsWall(room, column + 1, row))
                {
                    renderer.FillRect(corner.X + Cell - 2f, corner.Y, 2f, Cell, color);
                }
            }
        }
    }

    /// <summary>Solid cells of the storeroom interior are furniture, not wall.</summary>
    private static bool IsWall(RoomMap room, int column, int row)
    {
        var isBorder = column is 0 or RoomMap.Columns - 1 || row is 0 or RoomMap.Rows - 1;
        return room.IsSolid(new Cell(column, row)) && (isBorder || !room.Coord.IsHome);
    }

    private static void DrawDoormats(Renderer renderer, Vector2 shake)
    {
        foreach (var side in Sides.All)
        {
            var center = RoomLayout.ToScreen(RoomMap.CenterOf(RoomMap.DoorCell(side))) + shake;
            var isVertical = side is Side.North or Side.South;
            center += isVertical ? new Vector2(20f, 0f) : new Vector2(0f, 20f);
            var size = isVertical ? new Vector2(150f, 34f) : new Vector2(34f, 150f);
            renderer.FillRect(center.X - size.X / 2f, center.Y - size.Y / 2f, size.X, size.Y, new Color(196, 160, 40) * 0.5f);
        }
    }

    private static void DrawFurniture(Renderer renderer, WorkShift shift, float time, Vector2 shake)
    {
        foreach (var station in StoreroomPlan.Stations)
        {
            var min = RoomLayout.ToScreen(station.Min) + shake;
            var size = new Vector2(station.Max.X - station.Min.X, station.Max.Y - station.Min.Y);
            renderer.FillRect(min.X + 4f, min.Y + 8f, size.X, size.Y, Color.Black * 0.25f);
            switch (station.Kind)
            {
                case StationKind.Desk:
                    DrawDesk(renderer, min, size);
                    break;
                case StationKind.Counter:
                    DrawCounter(renderer, min, size, time);
                    break;
                default:
                    DrawShelf(renderer, station.Category!.Value, shift.Inventory.ShelfOf(station.Category.Value), min, size, time);
                    break;
            }
        }
    }

    private static void DrawShelf(Renderer renderer, Category category, Shelf? shelf, Vector2 min, Vector2 size, float time)
    {
        var isOpen = shelf is not null;
        var color = isOpen ? CategoryArt.ColorOf(category) : new Color(104, 100, 92);
        renderer.FillRect(min.X, min.Y, size.X, size.Y, Ink);
        renderer.FillRect(min.X + 3f, min.Y + 3f, size.X - 6f, size.Y - 6f, Color.Lerp(color, Ink, 0.62f));
        renderer.FillRect(min.X + 3f, min.Y + 3f, size.X - 6f, 6f, color);
        renderer.FillRect(min.X + 3f, min.Y + size.Y - 9f, size.X - 6f, 6f, color);
        for (var i = 1; i < Shelf.Capacity; i++)
        {
            renderer.FillRect(min.X + i * size.X / Shelf.Capacity - 1f, min.Y + 9f, 2f, size.Y - 18f, Ink * 0.6f);
        }

        if (shelf is null)
        {
            // Not in use in this shift: boarded up.
            renderer.DrawLine(min + new Vector2(8f, 14f), min + size - new Vector2(8f, 14f), 9f, new Color(150, 116, 72));
            renderer.DrawLine(min + new Vector2(8f, size.Y - 14f), min + new Vector2(size.X - 8f, 14f), 9f, new Color(168, 130, 82));
            return;
        }

        for (var i = 0; i < shelf.Items.Count; i++)
        {
            var center = min + new Vector2((i + 0.5f) * size.X / Shelf.Capacity, size.Y / 2f + 2f);
            ObjectArt.Draw(renderer, shelf.Items[i], center, time, 0.92f);
        }

        CategoryArt.DrawTag(renderer, category, min + new Vector2(size.X / 2f, 2f), 1f);
    }

    private static void DrawDesk(Renderer renderer, Vector2 min, Vector2 size)
    {
        renderer.FillRect(min.X, min.Y, size.X, size.Y, Ink);
        renderer.FillRect(min.X + 3f, min.Y + 3f, size.X - 6f, size.Y - 14f, new Color(156, 108, 68));
        renderer.FillRect(min.X + 3f, min.Y + size.Y - 11f, size.X - 6f, 8f, new Color(112, 74, 46));
        renderer.FillRotatedRect(min + new Vector2(34f, 32f), new Vector2(30f, 38f), -0.12f, new Color(244, 240, 226));
        renderer.FillRotatedRect(min + new Vector2(33f, 24f), new Vector2(20f, 2f), -0.12f, new Color(120, 120, 130));
        renderer.FillRotatedRect(min + new Vector2(34f, 31f), new Vector2(20f, 2f), -0.12f, new Color(120, 120, 130));
        renderer.FillRotatedRect(min + new Vector2(35f, 38f), new Vector2(20f, 2f), -0.12f, new Color(120, 120, 130));
        renderer.FillRect(min.X + 64f, min.Y + 12f, 40f, 32f, Ink);
        renderer.FillRect(min.X + 67f, min.Y + 15f, 34f, 24f, new Color(94, 176, 128));
        renderer.FillRect(min.X + 71f, min.Y + 20f, 18f, 2f, new Color(190, 250, 200));
        renderer.FillRect(min.X + 71f, min.Y + 26f, 24f, 2f, new Color(190, 250, 200));
        renderer.FillRect(min.X + 71f, min.Y + 32f, 12f, 2f, new Color(190, 250, 200));
        renderer.FillRect(min.X + 62f, min.Y + 49f, 44f, 10f, new Color(206, 200, 184));
    }

    private static void DrawCounter(Renderer renderer, Vector2 min, Vector2 size, float time)
    {
        renderer.FillRect(min.X, min.Y, size.X, size.Y, Ink);
        renderer.FillRect(min.X + 3f, min.Y + 3f, size.X - 6f, size.Y - 6f, new Color(62, 116, 122));

        // A conveyor belt that leaves through a hatch. Nobody knows where it goes.
        renderer.FillRect(min.X + 12f, min.Y + 10f, size.X - 24f, size.Y - 20f, new Color(48, 48, 54));
        for (var x = 0f; x < size.X - 32f; x += 16f)
        {
            var at = (x + time * 22f) % (size.X - 32f);
            renderer.FillRect(min.X + 14f + at, min.Y + 12f, 3f, size.Y - 24f, new Color(92, 92, 102));
        }

        renderer.FillRect(min.X + size.X - 30f, min.Y + 6f, 24f, size.Y - 12f, Ink);
        for (var i = 0; i < 4; i++)
        {
            renderer.FillRect(min.X + size.X - 28f + i * 5f, min.Y + 8f, 4f, size.Y - 16f, i % 2 == 0 ? new Color(238, 190, 52) : new Color(60, 54, 44));
        }
    }

    private static void DrawSign(Renderer renderer, RoomMap room, Vector2 shake)
    {
        if (room.Sign is not { } side)
        {
            return;
        }

        // Painted on the floor in the middle of the room: an arrow and the pictogram of a shelf.
        var center = RoomLayout.ToScreen(new System.Numerics.Vector2(RoomMap.Width / 2f, RoomMap.Height / 2f)) + shake;
        var paint = new Color(44, 104, 84) * 0.75f;
        renderer.FillRect(center.X - 36f, center.Y - 36f, 72f, 72f, paint);
        var direction = side.ToVector();
        var forward = new Vector2(direction.X, direction.Y);
        var across = new Vector2(-forward.Y, forward.X);
        var white = new Color(240, 244, 226) * 0.9f;
        renderer.DrawLine(center - forward * 24f, center + forward * 24f, 7f, white);
        renderer.DrawLine(center + forward * 26f, center + forward * 8f + across * 17f, 7f, white);
        renderer.DrawLine(center + forward * 26f, center + forward * 8f - across * 17f, 7f, white);
        var box = center - forward * 20f;
        renderer.FillRect(box.X - 10f, box.Y - 9f, 20f, 18f, white);
        renderer.FillRect(box.X - 7f, box.Y - 6f, 14f, 5f, paint);
        renderer.FillRect(box.X - 7f, box.Y + 1f, 14f, 5f, paint);
    }

    /// <summary>An arrow of masking tape.</summary>
    private static void DrawTape(Renderer renderer, Vector2 center, Side side)
    {
        var direction = side.ToVector();
        var forward = new Vector2(direction.X, direction.Y);
        var across = new Vector2(-forward.Y, forward.X);
        foreach (var (offset, color) in new[] { (new Vector2(1.5f, 2.5f), Color.Black * 0.3f), (Vector2.Zero, new Color(72, 206, 226)) })
        {
            var at = center + offset;
            renderer.DrawLine(at - forward * 20f, at + forward * 18f, 8f, color);
            renderer.DrawLine(at + forward * 20f, at + forward * 4f + across * 14f, 8f, color);
            renderer.DrawLine(at + forward * 20f, at + forward * 4f - across * 14f, 8f, color);
        }
    }

    private static void DrawLandmark(Renderer renderer, Landmark landmark, Vector2 shake)
    {
        // Always in the same corner of the central aisle, which no wall ever covers.
        var pen = new Pen(renderer, RoomLayout.Origin + new Vector2(446f, 280f) + shake, 1.5f, 1f);
        switch (landmark)
        {
            case Landmark.Plant:
                pen.Circle(0f, 12f, 13f, Color.Black * 0.2f);
                for (var i = 0; i < 6; i++)
                {
                    var angle = -MathF.PI + i * MathF.PI / 5f;
                    pen.Line(0f, 4f, MathF.Cos(angle) * 17f, 2f + MathF.Sin(angle) * 20f, 4f, i % 2 == 0 ? new Color(60, 128, 70) : new Color(84, 156, 84));
                }

                pen.Rect(-8f, 2f, 16f, 13f, new Color(86, 80, 76));
                break;
            case Landmark.WaterCooler:
                pen.Rect(-9f, -4f, 18f, 24f, new Color(226, 226, 220));
                pen.Circle(0f, -11f, 9f, new Color(110, 180, 226));
                pen.Rect(-9f, -14f, 18f, 11f, new Color(110, 180, 226));
                pen.Rect(-5f, 3f, 3f, 4f, new Color(60, 110, 220));
                pen.Rect(2f, 3f, 3f, 4f, new Color(214, 60, 56));
                break;
            case Landmark.Chair:
                pen.Rect(-9f, -14f, 18f, 13f, new Color(70, 70, 84));
                pen.Rect(-11f, 0f, 22f, 6f, new Color(92, 92, 108));
                pen.Line(0f, 6f, -9f, 15f, 2.6f, Ink);
                pen.Line(0f, 6f, 9f, 15f, 2.6f, Ink);
                break;
            case Landmark.Stain:
                pen.Circle(0f, 0f, 20f, new Color(70, 50, 34) * 0.4f);
                pen.Circle(14f, 8f, 11f, new Color(70, 50, 34) * 0.4f);
                pen.Circle(-15f, 9f, 8f, new Color(70, 50, 34) * 0.4f);
                break;
            case Landmark.Poster:
                pen.RotatedRect(0f, 0f, 26f, 34f, 0.3f, new Color(240, 236, 224));
                pen.RotatedRect(1f, -4f, 21f, 19f, 0.3f, new Color(80, 146, 190));
                pen.RotatedRect(-3f, 11f, 18f, 3f, 0.3f, Ink);
                break;
        }
    }
}
