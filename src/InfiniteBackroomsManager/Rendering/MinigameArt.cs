using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using InfiniteBackroomsManager.Core;
using InfiniteBackroomsManager.Core.Entities;
using InfiniteBackroomsManager.Core.Halls;
using InfiniteBackroomsManager.Core.Shifts;
using InfiniteBackroomsManager.Core.Stock;
using Microsoft.Xna.Framework;
using NVector2 = System.Numerics.Vector2;

namespace InfiniteBackroomsManager.Rendering;

/// <summary>
/// Draws the minigames. It only reads them: nothing here changes a rule. <see cref="Draw"/> paints the
/// room and everybody in it; <see cref="DrawOver"/> paints what covers them, such as the dark.
/// </summary>
public sealed class MinigameArt
{
    /// <summary>Text size of a flying word.</summary>
    internal const float WordScale = 0.44f;

    private static readonly Color Ink = new(38, 32, 26);
    private static readonly Color Red = new(206, 34, 40);
    private static readonly Color Yellow = new(255, 226, 60);
    private static readonly Color Night = new(12, 9, 18);
    private static readonly StockItem Mug = new(1, ObjectKind.Mug);
    private static readonly StockItem Phone = new(2, ObjectKind.Phone);
    private static readonly StockItem PlainPhone = new(3, ObjectKind.Phone) { IsAsleep = true };

    private readonly List<LightSpot> _lights = new();

    /// <summary>Seconds, for the animations.</summary>
    public float Time { get; private set; }

    /// <summary>How far the hallway has scrolled, in pixels.</summary>
    public float CameraX { get; private set; }

    /// <summary>Forgets the previous minigame.</summary>
    public void Reset() => CameraX = 0f;

    /// <summary>Advances the animations and the camera.</summary>
    /// <param name="dt">Seconds since the last frame.</param>
    /// <param name="game">What is being played.</param>
    public void Update(float dt, Minigame game)
    {
        Time += dt;
        if (game is not HallwayGame hallway)
        {
            CameraX = 0f;
            return;
        }

        // Looks ahead: to the right on the way in, to the left on the way out.
        var ahead = hallway.IsDarkAwake ? 820f : 420f;
        var target = Math.Clamp(hallway.Position.X - ahead, 0f, HallwayGame.Length - RoomMap.Width);
        CameraX = MathHelper.Lerp(CameraX, target, 1f - MathF.Exp(-5f * dt));
    }

    /// <summary>Converts a position of the minigame to the screen.</summary>
    /// <param name="position">Position in the minigame.</param>
    /// <returns>Position on the screen.</returns>
    public Vector2 ToScreen(NVector2 position) => RoomLayout.ToScreen(position) - new Vector2(CameraX, 0f);

    /// <summary>Draws the room and everybody in it.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="game">What is being played.</param>
    /// <param name="shake">Offset of the shaking screen.</param>
    public void Draw(Renderer renderer, Minigame game, Vector2 shake)
    {
        switch (game)
        {
            case InvasionGame invasion:
                DrawInvasion(renderer, invasion, shake);
                break;
            case HallwayGame hallway:
                DrawHallway(renderer, hallway, shake);
                break;
            case ImpostorGame impostor:
                DrawImpostor(renderer, impostor, shake);
                break;
            case BlackoutGame blackout:
                DrawBlackout(renderer, blackout, shake);
                break;
            case PhoneGame phone:
                DrawPhones(renderer, phone, shake);
                break;
            case ChairsGame chairs:
                DrawChairs(renderer, chairs, shake);
                break;
            case ElevatorGame elevator:
                DrawElevators(renderer, elevator, shake);
                break;
            case FireGame fire:
                DrawFire(renderer, fire, shake);
                break;
            case MazeGame maze:
                DrawMaze(renderer, maze, shake);
                break;
            case MeetingGame meeting:
                DrawMeeting(renderer, meeting, shake);
                break;
            case DemonGame demon:
                DrawDemonRoom(renderer, demon, shake);
                break;
            case CopierGame copier:
                DrawCopiers(renderer, copier, shake);
                break;
        }
    }

    /// <summary>Draws what covers everybody, after the particles.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="game">What is being played.</param>
    /// <param name="shake">Offset of the shaking screen.</param>
    public void DrawOver(Renderer renderer, Minigame game, Vector2 shake)
    {
        switch (game)
        {
            case HallwayGame hallway:
                DrawTheDark(renderer, hallway, shake);
                DrawSign(renderer, hallway);
                break;
            case BlackoutGame blackout:
                DrawNight(renderer, blackout, shake);
                break;
            case FireGame fire:
                // The redder the edges, the closer the end.
                renderer.DrawRectOutline(RoomLayout.Bounds, new Color(255, 90, 30) * (fire.Danger * (0.7f + MathF.Sin(Time * 12f) * 0.2f)), 16);
                break;
            case DemonGame { Gaze: DemonGaze.Watching }:
                // Everybody holds their breath.
                renderer.DrawRectOutline(RoomLayout.Bounds, Red * (0.55f + MathF.Sin(Time * 18f) * 0.25f), 14);
                break;
        }
    }

    /// <summary>An arrow at the edge: where to run now.</summary>
    private void DrawSign(Renderer renderer, HallwayGame game)
    {
        var side = game.IsDarkAwake ? -1f : 1f;
        var tip = new Vector2(game.IsDarkAwake ? 34f : 1246f, 400f) + new Vector2(side * MathF.Sin(Time * 8f) * 8f, 0f);
        renderer.DrawLine(tip - new Vector2(side * 52f, 0f), tip, 9f, Yellow);
        renderer.DrawLine(tip, tip + new Vector2(-side * 24f, -22f), 9f, Yellow);
        renderer.DrawLine(tip, tip + new Vector2(-side * 24f, 22f), 9f, Yellow);
    }


    private void DrawInvasion(Renderer renderer, InvasionGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: true);
        var thief = game.Invaders.FirstOrDefault(invader => invader.HasMug);
        if (thief is not null)
        {
            // Everything points at the emergency.
            var pulse = 0.5f + MathF.Sin(Time * 16f) * 0.5f;
            renderer.DrawRing(ToScreen(thief.Position) + shake, 52f + pulse * 10f, 6f, Red * (0.5f + pulse * 0.5f));
            renderer.DrawRectOutline(RoomLayout.Bounds, Red * (0.3f + pulse * 0.5f), 10);
        }

        // Whoever stands lower on the screen is closer, so it is drawn later.
        var people = new List<(float Y, Action Draw)> { (game.Position.Y, () => DrawManager(renderer, game, shake, Array.Empty<StockItem>())) };
        if (thief is null)
        {
            people.Add((game.Mug.Y, () => DrawMug(renderer, ToScreen(game.Mug) + shake, 1.5f)));
        }

        foreach (var invader in game.Invaders)
        {
            people.Add((invader.Position.Y, () => DrawInvader(renderer, invader, shake)));
        }

        foreach (var (_, draw) in people.OrderBy(person => person.Y))
        {
            draw();
        }

    }

    private void DrawMug(Renderer renderer, Vector2 at, float scale)
    {
        renderer.DrawGlow(at, 90f, new Color(255, 250, 200) * 0.5f);
        var hop = MathF.Abs(MathF.Sin(Time * 9f)) * 7f;
        renderer.FillCircle(at + new Vector2(0f, 20f), 15f, Color.Black * 0.25f);
        ObjectArt.Draw(renderer, Mug, at - new Vector2(0f, hop), Time * 1.6f, scale);
    }

    private void DrawInvader(Renderer renderer, Invader invader, Vector2 shake)
    {
        var at = ToScreen(invader.Position) + shake;
        if (invader.IsFlying)
        {
            DrawFlying(renderer, invader.Kind, at, invader.Age);
            return;
        }

        EntityArt.Draw(renderer, invader.Kind, at, Time + invader.Age, invader.Dizzy > 0f, 1.3f);
        if (invader.HasMug)
        {
            ObjectArt.Draw(renderer, Mug, at - new Vector2(0f, 58f), Time * 2f, 1.3f);
        }
    }

    private void DrawHallway(Renderer renderer, HallwayGame game, Vector2 shake)
    {
        var top = RoomLayout.HudHeight;
        renderer.FillRect(0f, top, 1280f, HallwayGame.Height, new Color(158, 138, 82));
        for (var x = -(CameraX % 160f); x < 1280f; x += 160f)
        {
            renderer.FillRect(x + shake.X, top, 80f, HallwayGame.Height, Color.White * 0.04f);
        }

        // Lamps over the hallway: the ones behind the dark are gone.
        for (var x = 200f; x < HallwayGame.Length; x += 320f)
        {
            if (x < game.DarkX)
            {
                renderer.DrawGlow(new Vector2(x - CameraX, 400f) + shake, 300f, new Color(255, 248, 190) * 0.22f);
            }
        }

        var wallColor = new Color(214, 196, 118);
        var wallTop = Color.Lerp(wallColor, Ink, 0.55f);
        renderer.FillRect(0f, top, 1280f, 26f, wallTop);
        renderer.FillRect(0f, top + 26f, 1280f, 14f, wallColor);
        renderer.FillRect(0f, top + HallwayGame.Height - 26f, 1280f, 26f, wallTop);
        DrawExit(renderer, shake, game.IsDarkAwake);
        foreach (var wall in game.Walls)
        {
            var x = wall.X - CameraX + shake.X;
            if (x is < -60f or > 1340f)
            {
                continue;
            }

            var gapTop = top + wall.Gap - HallwayGame.GapHeight / 2f + shake.Y;
            var gapBottom = gapTop + HallwayGame.GapHeight;
            renderer.FillRect(x, top, HallwayGame.WallWidth, gapTop - top, wallTop);
            renderer.FillRect(x, gapTop - 18f, HallwayGame.WallWidth, 18f, wallColor);
            renderer.FillRect(x, gapBottom, HallwayGame.WallWidth, top + HallwayGame.Height - gapBottom, wallTop);
            renderer.DrawRectOutline(new Rectangle((int)x, (int)gapBottom, (int)HallwayGame.WallWidth, (int)(top + HallwayGame.Height - gapBottom)), wallColor, 2);
        }

        foreach (var prize in game.Objects)
        {
            DrawPrize(renderer, PrizeAt(prize), ToScreen(prize) + shake);
        }

        foreach (var moth in game.Moths)
        {
            EntityArt.Draw(renderer, EntityKind.Gnawer, ToScreen(moth.Position) + shake, Time, moth.IsStamped, 1.2f, moth.IsStamped ? 0.45f : 1f);
        }

        // In the hand goes whatever is no longer on the floor.
        var held = new[] { Mug, Phone }.Take(game.TotalObjects).Where(item => game.Objects.All(prize => PrizeAt(prize) != item)).ToArray();
        DrawManager(renderer, game, shake, held);
    }

    /// <summary>The phone lies in the lower corner; everywhere else it is the mug.</summary>
    private static StockItem PrizeAt(NVector2 position) => position.Y > HallwayGame.Height * 0.6f ? Phone : Mug;

    private void DrawPrize(Renderer renderer, StockItem item, Vector2 at)
    {
        renderer.DrawGlow(at, 120f, new Color(255, 240, 150) * (0.6f + MathF.Sin(Time * 5f) * 0.2f));
        ObjectArt.Draw(renderer, item, at, Time, 1.7f);
    }

    private void DrawExit(Renderer renderer, Vector2 shake, bool isUrgent)
    {
        var x = shake.X - CameraX;
        var glow = isUrgent ? 0.7f + MathF.Sin(Time * 10f) * 0.3f : 0.6f;
        renderer.FillRect(x, RoomLayout.HudHeight + 40f, HallwayGame.ExitX, HallwayGame.Height - 66f, new Color(90, 220, 130) * (0.45f * glow));
        renderer.DrawGlow(new Vector2(x + 40f, 400f), 260f, new Color(120, 255, 160) * (0.4f * glow));
    }

    /// <summary>The dark is a wall with too many eyes, and hands.</summary>
    private void DrawTheDark(Renderer renderer, HallwayGame game, Vector2 shake)
    {
        var edge = game.DarkX - CameraX + shake.X;
        if (edge > 1400f)
        {
            return;
        }

        for (var i = 0; i < 17; i++)
        {
            var y = RoomLayout.HudHeight + i * 40f;
            var wave = MathF.Sin(Time * 5f + i * 1.7f) * 22f;
            renderer.FillCircle(new Vector2(edge + 52f + wave, y), 58f, Night);
            if (i % 4 == 2)
            {
                // Hands that almost reach.
                var hand = new Vector2(edge - 44f + MathF.Sin(Time * 8f + i) * 26f, y + 16f);
                renderer.DrawLine(new Vector2(edge + 40f, y), hand, 13f, Night);
                foreach (var finger in new[] { -0.6f, 0f, 0.6f })
                {
                    renderer.DrawLine(hand, hand + new Vector2(-MathF.Cos(finger), MathF.Sin(finger)) * 24f, 6f, Night);
                }
            }
        }

        renderer.FillRect(edge + 50f, RoomLayout.HudHeight, MathF.Max(0f, 1300f - edge), HallwayGame.Height, Night);
        for (var i = 0; i < 26; i++)
        {
            var hash = Noise.Hash(77, i, 3);
            var eye = new Vector2(edge + 60f + hash % 420, RoomLayout.HudHeight + 40f + (hash >> 10) % 560);
            if ((Time * 0.9f + i * 0.37f) % 2.6f > 0.18f)
            {
                var size = 5f + hash % 9;
                renderer.FillCircle(eye, size, new Color(255, 236, 120));
                renderer.FillCircle(eye - new Vector2(size * 0.35f, 0f), size * 0.42f, Night);
            }
        }
    }

    private void DrawImpostor(Renderer renderer, ImpostorGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: false);
        var target = game.Target;
        foreach (var suspect in game.Suspects)
        {
            var at = ToScreen(suspect.Position) + shake;
            var isImpostor = suspect == game.Impostor;
            if (suspect == target)
            {
                renderer.DrawRing(at, 36f, 4f, Color.White * 0.85f);
            }

            if (isImpostor && game.RevealLeft > 0f)
            {
                DrawUnmasked(renderer, suspect, at, 1f - game.RevealLeft / 1.1f);
                continue;
            }

            var isPeeking = isImpostor && game.CurrentTell == Tell.Peek;
            var hop = isImpostor && game.CurrentTell == Tell.Hop ? MathF.Abs(MathF.Sin(Time * 14f)) * 15f : 0f;
            renderer.FillCircle(at + new Vector2(0f, 22f), 17f, Color.Black * 0.22f);
            suspect.Item.IsAsleep = !isPeeking;
            ObjectArt.Draw(renderer, suspect.Item, at - new Vector2(0f, hop), Time, 1.5f);
            if (suspect.IsCleared)
            {
                renderer.DrawLine(at + new Vector2(-20f, -20f), at + new Vector2(20f, 20f), 6f, Red * 0.8f);
                renderer.DrawLine(at + new Vector2(20f, -20f), at + new Vector2(-20f, 20f), 6f, Red * 0.8f);
            }
        }

        DrawManager(renderer, game, shake, Array.Empty<StockItem>());
    }

    /// <summary>Legs come out, and it runs for the ceiling.</summary>
    private void DrawUnmasked(Renderer renderer, Suspect suspect, Vector2 at, float progress)
    {
        var up = new Vector2(MathF.Sin(progress * 22f) * 14f, -progress * progress * 520f);
        var scale = 1.5f + progress * 1.8f;
        var swing = MathF.Sin(Time * 40f) * 12f;
        renderer.DrawLine(at + up + new Vector2(-10f, 14f) * scale, at + up + new Vector2(-14f + swing, 34f) * scale, 6f, Ink);
        renderer.DrawLine(at + up + new Vector2(10f, 14f) * scale, at + up + new Vector2(14f - swing, 34f) * scale, 6f, Ink);
        suspect.Item.IsAsleep = false;
        ObjectArt.Draw(renderer, suspect.Item, at + up, Time * 5f, scale);
    }

    private void DrawBlackout(Renderer renderer, BlackoutGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: false);
        foreach (var lurker in game.Lurkers)
        {
            var at = ToScreen(lurker.Position) + shake;
            if (lurker.IsFlying)
            {
                DrawFlying(renderer, EntityKind.Borrower, at, lurker.Age);
                continue;
            }

            // Caught in the light it freezes in the middle of a step, trembling a little.
            var tremble = lurker.IsLit ? MathF.Sin(Time * 60f) * 1.5f : 0f;
            EntityArt.Draw(renderer, EntityKind.Borrower, at + new Vector2(tremble, 0f), lurker.IsLit ? 0.4f : Time, isStunned: false, 1.5f);
        }

        DrawManager(renderer, game, shake, Array.Empty<StockItem>());
    }

    /// <summary>The night, the hole that the flashlight makes in it, and the eyes that wait outside.</summary>
    private void DrawNight(Renderer renderer, BlackoutGame game, Vector2 shake)
    {
        var at = ToScreen(game.Position) + shake;
        var facing = new Vector2(game.Facing.X, game.Facing.Y);
        _lights.Clear();
        _lights.Add(new LightSpot(at, 95f));

        // A cone made of soft circles, each one wider than the previous one.
        for (var distance = 50f; distance < BlackoutGame.LightRange * 0.9f; distance += 34f)
        {
            _lights.Add(new LightSpot(at + facing * distance, 40f + distance * MathF.Tan(BlackoutGame.LightHalfAngle) * 1.15f));
        }

        renderer.DrawDarkness(RoomLayout.Bounds, 0.97f, _lights);
        foreach (var lurker in game.Lurkers.Where(lurker => !lurker.IsFlying && !lurker.IsLit))
        {
            var eyes = ToScreen(lurker.Position) + shake + new Vector2(0f, -28f);
            var close = Math.Clamp(1.4f - Vector2.Distance(eyes, at) / 420f, 0.6f, 1f);
            foreach (var side in new[] { -7f, 7f })
            {
                renderer.FillCircle(eyes + new Vector2(side, 0f), 3f + close * 3f, new Color(255, 236, 120) * close);
                renderer.FillCircle(eyes + new Vector2(side, 0f), 1.8f, Night);
            }
        }
    }

    private void DrawPhones(Renderer renderer, PhoneGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: false);
        foreach (var phone in game.Phones)
        {
            var at = ToScreen(phone.Position) + shake;
            renderer.FillRect(at.X - 34f, at.Y + 8f, 68f, 34f, Ink);
            renderer.FillRect(at.X - 31f, at.Y + 11f, 62f, 12f, new Color(150, 104, 62));
            var jump = Vector2.Zero;
            if (phone.IsRinging)
            {
                jump = new Vector2(MathF.Sin(Time * 55f) * 4f, -MathF.Abs(MathF.Sin(Time * 26f)) * 9f);
                var wave = Time * 1.8f % 1f;
                renderer.DrawRing(at, 40f + wave * 46f, 5f, Yellow * (1f - wave));
            }

            if (phone == game.Target)
            {
                renderer.DrawRing(at, 44f, 4f, Color.White * 0.9f);
            }

            ObjectArt.Draw(renderer, PlainPhone, at + jump, Time, 1.9f);
            if (phone.ShowsTeeth)
            {
                DrawJaws(renderer, at + jump + new Vector2(0f, 6f), 1f);
            }
        }

        DrawManager(renderer, game, shake, Array.Empty<StockItem>());
    }

    /// <summary>A mouth with more teeth than necessary.</summary>
    private void DrawJaws(Renderer renderer, Vector2 at, float scale)
    {
        var open = (10f + MathF.Abs(MathF.Sin(Time * 9f)) * 8f) * scale;
        renderer.FillRect(at.X - 26f * scale, at.Y - open, 52f * scale, open * 2f, Night);
        for (var i = 0; i < 5; i++)
        {
            var x = at.X + (i * 10f - 20f) * scale;
            renderer.DrawLine(new Vector2(x, at.Y - open), new Vector2(x, at.Y - open + 9f * scale), 6f * scale, Color.White);
            renderer.DrawLine(new Vector2(x, at.Y + open), new Vector2(x, at.Y + open - 9f * scale), 6f * scale, Color.White);
        }
    }

    private void DrawChairs(Renderer renderer, ChairsGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: false);
        foreach (var chair in game.Chairs)
        {
            var at = ToScreen(chair.Position) + shake;
            var direction = new Vector2(chair.Direction.X, chair.Direction.Y);
            switch (chair.Mood)
            {
                case ChairMood.Aiming:
                    // The dashes show the whole charge, and get solid when it is too late to change it.
                    var ready = 1f - Math.Clamp(chair.MoodLeft / ChairsGame.AimSeconds, 0f, 1f);
                    for (var step = 50f; step < 60f + ready * 900f; step += 38f)
                    {
                        renderer.DrawLine(at + direction * step, at + direction * (step + 20f), 5f, Red * (0.25f + ready * 0.6f));
                    }

                    DrawChair(renderer, at + new Vector2(MathF.Sin(Time * 50f) * ready * 5f, 0f), 0f, 1f);
                    break;
                case ChairMood.Charging:
                    for (var ghost = 3; ghost > 0; ghost--)
                    {
                        DrawChair(renderer, at - direction * ghost * 26f, 0f, 0.28f - ghost * 0.06f);
                    }

                    DrawChair(renderer, at, direction.X * 0.25f, 1f);
                    break;
                case ChairMood.Dizzy:
                    DrawChair(renderer, at, MathF.Sin(Time * 9f) * 0.15f, 1f);
                    for (var star = 0; star < 3; star++)
                    {
                        var angle = Time * 5f + star * MathF.Tau / 3f;
                        renderer.FillCircle(at + new Vector2(MathF.Cos(angle) * 30f, MathF.Sin(angle) * 9f - 46f), 5f, Yellow);
                    }

                    break;
                case ChairMood.Broken:
                    // Six pieces and no warranty.
                    var gone = 1f - chair.MoodLeft / 0.8f;
                    for (var piece = 0; piece < 6; piece++)
                    {
                        var angle = piece * 1.05f + chair.Position.X;
                        var flight = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * gone * 130f - new Vector2(0f, MathF.Sin(gone * MathF.PI) * 50f);
                        renderer.FillRotatedRect(at + flight, new Vector2(24f, 9f), angle + gone * 12f, (piece % 2 == 0 ? new Color(64, 104, 160) : Ink) * (1f - gone));
                    }

                    break;
            }
        }

        if (game.SafeLeft <= 0f || Time * 12f % 1f < 0.6f)
        {
            DrawManager(renderer, game, shake, Array.Empty<StockItem>());
        }
    }

    /// <summary>An office chair with eyebrows.</summary>
    private static void DrawChair(Renderer renderer, Vector2 at, float tilt, float opacity)
    {
        var blue = new Color(64, 104, 160) * opacity;
        var ink = Ink * opacity;
        renderer.FillCircle(at + new Vector2(0f, 30f), 26f, Color.Black * (0.2f * opacity));
        renderer.DrawLine(at + new Vector2(0f, 8f), at + new Vector2(0f, 26f), 7f, ink);
        foreach (var x in new[] { -22f, 0f, 22f })
        {
            renderer.DrawLine(at + new Vector2(0f, 22f), at + new Vector2(x, 32f), 5f, ink);
            renderer.FillCircle(at + new Vector2(x, 34f), 5f, ink);
        }

        renderer.FillRotatedRect(at + new Vector2(0f, 8f), new Vector2(54f, 16f), tilt, ink);
        renderer.FillRotatedRect(at + new Vector2(0f, 8f), new Vector2(48f, 10f), tilt, blue);
        renderer.FillRotatedRect(at + new Vector2(0f, -20f), new Vector2(48f, 42f), tilt, ink);
        renderer.FillRotatedRect(at + new Vector2(0f, -20f), new Vector2(42f, 36f), tilt, blue);
        foreach (var side in new[] { -1f, 1f })
        {
            renderer.FillCircle(at + new Vector2(side * 9f, -20f), 6.5f, Color.White * opacity);
            renderer.FillCircle(at + new Vector2(side * 8f, -19f), 3f, ink);
            renderer.DrawLine(at + new Vector2(side * 17f, -33f), at + new Vector2(side * 4f, -26f), 4f, ink);
        }
    }

    private void DrawElevators(Renderer renderer, ElevatorGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: false);
        var top = RoomLayout.HudHeight;
        for (var i = 0; i < ElevatorGame.Elevators; i++)
        {
            var x = ElevatorGame.DoorX(i) + shake.X;
            var open = game.DoorOpening(i) * 52f;
            renderer.FillRect(x - 66f, top, 132f, 84f, Ink);
            renderer.FillRect(x - 58f, top, 116f, 80f, new Color(255, 236, 170));
            renderer.FillRect(x - 58f, top, 58f - open, 80f, new Color(150, 156, 166));
            renderer.FillRect(x + open, top, 58f - open, 80f, new Color(150, 156, 166));
            renderer.FillRect(x - 1f - open, top, 2f, 80f, Ink);
            renderer.FillRect(x - 1f + open, top, 2f, 80f, Ink);
        }

        // The way out is a green carpet: whatever reaches it is gone.
        renderer.FillRect(30f, top + 576f + shake.Y, 1220f, 40f, new Color(90, 220, 130) * (0.35f + MathF.Sin(Time * 4f) * 0.08f));
        var people = new List<(float Y, Action Draw)> { (game.Position.Y, () => DrawManager(renderer, game, shake, Array.Empty<StockItem>())) };
        foreach (var passenger in game.Passengers)
        {
            people.Add((passenger.Position.Y, () => DrawPassenger(renderer, passenger, ToScreen(passenger.Position) + shake, passenger == game.Target)));
        }

        foreach (var (_, draw) in people.OrderBy(person => person.Y))
        {
            draw();
        }
    }

    /// <summary>An employee with a tie. What is wrong with some of them has to be seen from the other side of the room.</summary>
    private void DrawPassenger(Renderer renderer, Passenger passenger, Vector2 at, bool isTarget)
    {
        var fade = 1f;
        if (passenger.IsStamped)
        {
            fade = 1f - passenger.Age / 0.9f;
            at -= new Vector2(0f, passenger.IsHuman ? 0f : passenger.Age * 260f);
        }
        else if (isTarget)
        {
            renderer.DrawRing(at, 46f, 4f, Color.White * 0.85f);
        }

        var pen = new Pen(renderer, at, 1.6f, fade);
        var suits = new[] { new Color(84, 104, 140), new Color(120, 82, 92), new Color(84, 120, 92), new Color(112, 100, 84) };
        var skins = new[] { new Color(240, 200, 164), new Color(198, 146, 104), new Color(132, 90, 62) };
        var hairs = new[] { new Color(60, 42, 32), new Color(190, 140, 70), new Color(150, 146, 142), new Color(28, 24, 28) };
        var suit = suits[passenger.Look % suits.Length];
        var skin = skins[passenger.Look / 7 % skins.Length];
        var hair = hairs[passenger.Look / 31 % hairs.Length];
        var step = passenger.IsStamped ? 0f : MathF.Sin(Time * 10f + passenger.Look) * 3f;
        pen.Circle(0f, 18f, 13f, Color.Black * 0.22f);
        if (passenger.Oddity == Oddity.Tentacles)
        {
            var slime = new Color(120, 70, 150);
            for (var i = -2; i <= 2; i++)
            {
                var wave = MathF.Sin(Time * 9f + i) * 5f;
                pen.Line(i * 4f, 8f, i * 6f + wave, 17f, 5f, slime);
                pen.Line(i * 6f + wave, 17f, i * 8f - wave, 23f, 3.5f, slime);
            }
        }
        else
        {
            pen.Rect(-7f, 8f + MathF.Min(0f, step), 6f, 12f, Ink);
            pen.Rect(1f, 8f - MathF.Max(0f, step), 6f, 12f, Ink);
        }

        pen.Rect(-12f, -8f, 24f, 20f, Ink);
        pen.Rect(-10.5f, -6.5f, 21f, 17f, suit);
        pen.Rect(-3.5f, -6.5f, 7f, 8f, Color.White);
        pen.Rect(-1.4f, -6f, 2.8f, 12f, Red);
        if (passenger.Oddity == Oddity.LooseHead)
        {
            // The neck stays; the head has other plans.
            pen.Rect(-3f, -11f, 6f, 4f, new Color(150, 30, 40));
            pen.Shift(MathF.Sin(Time * 4f) * 6f, -13f + MathF.Sin(Time * 6f) * 3f);
        }

        pen.Circle(0f, -16f, 10.5f, Ink);
        pen.Circle(0f, -16f, 9f, skin);
        pen.Rect(-9f, -26f, 18f, 6f, hair);
        if (passenger.Oddity == Oddity.OneEye)
        {
            pen.Circle(0f, -15f, 7f, Ink);
            pen.Circle(0f, -15f, 6f, Color.White);
            pen.Circle(MathF.Sin(Time * 3f) * 2f, -15f, 3f, new Color(60, 150, 70));
        }
        else
        {
            pen.Circle(-3.5f, -16f, 1.6f, Ink);
            pen.Circle(3.5f, -16f, 1.6f, Ink);
        }

        if (passenger.Oddity == Oddity.Teeth)
        {
            pen.Rect(-9f, -13f, 18f, 8f, Night);
            for (var i = -2; i <= 2; i++)
            {
                pen.Rect(i * 3.4f - 1.2f, -13f, 2.4f, 3.4f, Color.White);
                pen.Rect(i * 3.4f - 1.2f, -8.4f, 2.4f, 3.4f, Color.White);
            }
        }
        else if (passenger.Oddity != Oddity.OneEye)
        {
            pen.Rect(-2.5f, -11.5f, 5f, 1.4f, Ink);
        }

        if (passenger.IsStamped)
        {
            pen.RotatedRect(0f, -22f, 30f, 11f, -0.2f, Red);
            pen.RotatedRect(0f, -22f, 26f, 7f, -0.2f, new Color(250, 240, 226));
        }
    }

    private void DrawFire(Renderer renderer, FireGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: false);
        foreach (var flame in game.Flames)
        {
            renderer.DrawGlow(ToScreen(flame.Position) + shake, 95f, new Color(255, 120, 30) * 0.45f);
        }

        var people = new List<(float Y, Action Draw)> { (game.Position.Y, () => DrawManager(renderer, game, shake, Array.Empty<StockItem>())) };
        foreach (var flame in game.Flames)
        {
            var size = MathF.Min(1f, 0.35f + flame.Age * 1.2f);
            people.Add((flame.Position.Y, () => DrawFlame(renderer, ToScreen(flame.Position) + shake, size, flame.Column + flame.Row * 3)));
        }

        foreach (var (_, draw) in people.OrderBy(person => person.Y))
        {
            draw();
        }
    }

    /// <summary>A flame: three tongues, two eyes and a straight face.</summary>
    private void DrawFlame(Renderer renderer, Vector2 at, float size, int number)
    {
        var pen = new Pen(renderer, at, size * 1.5f, 1f);
        var sway = MathF.Sin(Time * 11f + number) * 3f;
        pen.Circle(0f, 17f, 13f, Color.Black * 0.3f);
        foreach (var (reach, color) in new[] { (1f, new Color(214, 60, 24)), (0.72f, new Color(255, 146, 36)), (0.42f, new Color(255, 226, 96)) })
        {
            pen.Circle(0f, 7f, 13f * reach, color);
            pen.Line(-6f * reach, 4f, -9f * reach + sway, -10f * reach, 9f * reach, color);
            pen.Line(6f * reach, 4f, 9f * reach + sway, -8f * reach, 9f * reach, color);
            pen.Line(0f, 2f, sway * 1.4f, -20f * reach, 10f * reach, color);
        }

        pen.Circle(-4.5f, 5f, 2.6f, Night);
        pen.Circle(4.5f, 5f, 2.6f, Night);
        pen.Rect(-4.5f, 10.5f, 9f, 2.4f, Night);
    }

    private void DrawMaze(Renderer renderer, MazeGame game, Vector2 shake)
    {
        renderer.FillRect(0f, RoomLayout.HudHeight, 1280f, RoomMap.Height, new Color(70, 60, 38));
        var origin = ToScreen(MazeGame.Origin) + shake;
        const float cell = MazeGame.CellSize;
        renderer.FillRect(origin.X, origin.Y, MazeGame.Columns * cell, MazeGame.Rows * cell, new Color(170, 150, 92));
        for (var column = 0; column < MazeGame.Columns; column++)
        {
            for (var row = column % 2; row < MazeGame.Rows; row += 2)
            {
                renderer.FillRect(origin.X + column * cell, origin.Y + row * cell, cell, cell, Color.White * 0.04f);
            }
        }

        // The exit: the only green thing in the building.
        var exit = ToScreen(MazeGame.CellCenter(game.ExitColumn, game.ExitRow)) + shake;
        var pulse = 0.7f + MathF.Sin(Time * 7f) * 0.3f;
        renderer.DrawGlow(exit, 130f, new Color(120, 255, 160) * (0.6f * pulse));
        renderer.FillRect(exit.X - 24f, exit.Y - 30f, 48f, 60f, Ink);
        renderer.FillRect(exit.X - 19f, exit.Y - 25f, 38f, 55f, new Color(90, 220, 130));
        renderer.FillCircle(exit + new Vector2(11f, 4f), 4f, Yellow);

        // Walls tremble before they move, all at once.
        var isNervous = game.ChangeLeft < MazeGame.WarnSeconds;
        var tremble = isNervous ? new Vector2(MathF.Sin(Time * 70f), MathF.Cos(Time * 63f)) * 3f : Vector2.Zero;
        var wall = isNervous ? new Color(255, 190, 90) : new Color(232, 214, 134);
        for (var pass = 0; pass < 2; pass++)
        {
            var thickness = pass == 0 ? 16f : 9f;
            var color = pass == 0 ? Ink : wall;
            for (var column = 0; column < MazeGame.Columns; column++)
            {
                for (var row = 0; row < MazeGame.Rows; row++)
                {
                    var corner = origin + tremble + new Vector2(column, row) * cell;
                    if (!game.IsOpen(column, row, Side.North))
                    {
                        DrawWall(renderer, corner, corner + new Vector2(cell, 0f), thickness, color);
                    }

                    if (!game.IsOpen(column, row, Side.West))
                    {
                        DrawWall(renderer, corner, corner + new Vector2(0f, cell), thickness, color);
                    }
                }
            }

            var end = origin + tremble + new Vector2(MazeGame.Columns, MazeGame.Rows) * cell;
            DrawWall(renderer, new Vector2(origin.X, end.Y), end, thickness, color);
            DrawWall(renderer, new Vector2(end.X, origin.Y), end, thickness, color);
        }

        DrawManager(renderer, game, shake, Array.Empty<StockItem>());
    }

    /// <summary>A straight wall whose ends cover the corner.</summary>
    private static void DrawWall(Renderer renderer, Vector2 from, Vector2 to, float thickness, Color color) =>
        renderer.FillRect(from.X - thickness / 2f, from.Y - thickness / 2f, to.X - from.X + thickness, to.Y - from.Y + thickness, color);

    private void DrawMeeting(Renderer renderer, MeetingGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: false);

        // The slide behind the speaker. The chart only goes one way.
        var top = RoomLayout.HudHeight;
        renderer.FillRect(400f + shake.X, top + 6f, 480f, 96f, Ink);
        renderer.FillRect(406f + shake.X, top + 12f, 468f, 84f, new Color(236, 240, 246));
        for (var i = 0; i < 8; i++)
        {
            var height = 66f - i * 7f + MathF.Sin(Time * 3f + i) * 4f;
            renderer.FillRect(430f + i * 54f + shake.X, top + 90f - height, 34f, height, i % 2 == 0 ? Red : new Color(64, 104, 160));
        }

        DrawSpeaker(renderer, ToScreen(game.Speaker) + shake);
        renderer.FillRect(30f, top + 150f + shake.Y, 1220f, 6f, Ink * 0.5f);
        if (game.SafeLeft <= 0f || Time * 12f % 1f < 0.6f)
        {
            DrawManager(renderer, game, shake, Array.Empty<StockItem>());
        }
    }

    /// <summary>All suit and mouth: whoever talks this much needs nothing else.</summary>
    private void DrawSpeaker(Renderer renderer, Vector2 at)
    {
        var pen = new Pen(renderer, at, 2.1f, 1f);
        var talk = MathF.Abs(MathF.Sin(Time * 13f)) * 7f;
        var wave = MathF.Sin(Time * 6f) * 6f;
        pen.Line(-12f, -2f, -22f, -10f - wave, 4f, Ink);
        pen.Line(12f, -2f, 22f, -10f + wave, 4f, Ink);
        pen.Rect(-13f, -6f, 26f, 22f, Ink);
        pen.Rect(-11.5f, -4.5f, 23f, 19f, new Color(74, 88, 118));
        pen.Rect(-1.5f, -4f, 3f, 14f, Red);
        pen.Circle(0f, -18f, 13f, Ink);
        pen.Circle(0f, -18f, 11.6f, new Color(226, 190, 160));
        pen.Rect(-9f, -20f, 18f, 5f + talk, Night);
        for (var i = -2; i <= 2; i++)
        {
            pen.Rect(i * 3.4f - 1.2f, -20f, 2.4f, 3f, Color.White);
        }

        pen.Circle(-4f, -25f, 2f, Ink);
        pen.Circle(4f, -25f, 2f, Ink);
    }

    /// <summary>Draws a flying word on a paper bubble. The text comes from the scene, which knows the language.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center on the screen.</param>
    /// <param name="text">The word.</param>
    public static void DrawWord(Renderer renderer, Vector2 center, string text)
    {
        const float width = MeetingGame.WordHalfWidth * 2f;
        const float height = MeetingGame.WordHalfHeight * 2f;
        renderer.FillRect(center.X - width / 2f - 3f, center.Y - height / 2f - 3f, width + 6f, height + 6f, Ink);
        renderer.FillRect(center.X - width / 2f, center.Y - height / 2f, width, height, new Color(250, 246, 232));
        renderer.DrawTextCentered(renderer.UiFont, text, center, Red, WordScale);
    }

    private void DrawDemonRoom(Renderer renderer, DemonGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: false);

        // His side of the room is hotter, and gets worse once he misses the mug.
        var demon = ToScreen(DemonGame.Demon) + shake;
        renderer.DrawGlow(demon, 420f, new Color(255, 70, 20) * (game.HasMug ? 0.5f + MathF.Sin(Time * 9f) * 0.12f : 0.3f));
        renderer.FillRect(30f + shake.X, RoomLayout.HudHeight + 38f, DemonGame.HomeX - 30f, 572f, new Color(90, 220, 130) * (game.HasMug ? 0.5f + MathF.Sin(Time * 8f) * 0.15f : 0.18f));
        if (game.Gaze == DemonGaze.Watching)
        {
            // Two beams that sweep the whole room.
            foreach (var eye in new[] { -88f, -74f })
            {
                for (var i = -5; i <= 5; i++)
                {
                    renderer.DrawLine(demon + new Vector2(-24f, eye), new Vector2(0f, 400f + i * 62f + MathF.Sin(Time * 14f + i) * 10f), 24f, new Color(255, 90, 30) * 0.08f);
                }
            }
        }

        var altar = ToScreen(DemonGame.Mug) + shake;
        renderer.FillRect(altar.X - 34f, altar.Y - 60f, 68f, 130f, Ink);
        renderer.FillRect(altar.X - 30f, altar.Y - 56f, 60f, 110f, new Color(92, 78, 84));
        if (!game.HasMug)
        {
            DrawMug(renderer, altar, 1.5f);
        }

        for (var i = 0; i < 5; i++)
        {
            DrawFlame(renderer, demon + new Vector2(-70f + i * 32f, 78f + i % 2 * 10f), 0.8f, i * 5);
        }

        DrawDemon(renderer, demon, game.Gaze, game.HasMug);
        DrawManager(renderer, game, shake, game.HasMug ? new[] { Mug } : Array.Empty<StockItem>());
    }

    /// <summary>The demon. From behind: wings and a tail. From the front: a reason not to move.</summary>
    private void DrawDemon(Renderer renderer, Vector2 at, DemonGaze gaze, bool isFurious)
    {
        var shiver = gaze == DemonGaze.Turning ? MathF.Sin(Time * 45f) * 4f : 0f;
        var breath = MathF.Sin(Time * (isFurious ? 9f : 3f)) * 1.2f;
        var skin = isFurious ? new Color(226, 44, 30) : new Color(176, 36, 40);
        var bone = new Color(240, 226, 190);
        var pen = new Pen(renderer, at + new Vector2(shiver, 0f), 3.3f, 1f);
        pen.Circle(0f, 22f, 19f, Color.Black * 0.3f);
        foreach (var side in new[] { -1f, 1f })
        {
            // Wings, hooves and horns. The skin of the wing is a fan of thick lines.
            for (var i = 0; i < 5; i++)
            {
                pen.Line(side * 13f, -5f + i * 2f, side * (27f - i * 0.8f), -20f - breath * 2f + i * 5.5f, 5.5f, new Color(104, 22, 32));
            }

            pen.Line(side * 12f, -6f, side * 27f, -22f - breath * 2f, 5f, Ink);
            pen.Line(side * 27f, -22f - breath * 2f, side * 24f, 4f, 5f, Ink);
            pen.Line(side * 13f, 2f, side * 24f, 2f, 5f, Ink);
            pen.Rect(side * 7f - 3.5f, 12f, 7f, 12f, Ink);
            pen.Line(side * 7f, -27f, side * 13f, -35f, 5f, Ink);
            pen.Line(side * 7f, -27f, side * 12.5f, -34f, 3f, bone);
        }

        pen.Rect(-15f, -9f - breath, 30f, 24f + breath, Ink);
        pen.Rect(-13.5f, -7.5f - breath, 27f, 21f + breath, skin);
        pen.Circle(0f, -20f, 13f, Ink);
        pen.Circle(0f, -20f, 11.5f, skin);
        if (gaze == DemonGaze.Watching)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                pen.Circle(side * 5f, -22f, 4.6f, new Color(255, 236, 120));
                pen.Rect(side * 5f - 1f, -26f, 2f, 8f, Night);
                pen.Line(side * 11f, -30f, side * 1.5f, -26f, 2.6f, Ink);
            }

            pen.Rect(-8f, -15f, 16f, 5f, Night);
            for (var i = -2; i <= 2; i++)
            {
                pen.Rect(i * 3f - 1f, -15f, 2f, 3f, Color.White);
            }
        }
        else
        {
            // Only the tail is awake.
            var wag = MathF.Sin(Time * 5f) * 6f;
            pen.Line(0f, 10f, wag, 18f, 3f, Ink);
            pen.Line(wag, 18f, wag * 2f, 13f, 3f, Ink);
            pen.RotatedRect(wag * 2f, 11f, 6f, 6f, MathF.PI / 4f, skin);
        }

        if (gaze == DemonGaze.Turning)
        {
            // The only warning there is.
            renderer.FillRect(at.X - 7f, at.Y - 186f, 14f, 38f, Red);
            renderer.FillRect(at.X - 7f, at.Y - 140f, 14f, 13f, Red);
        }
    }

    private void DrawCopiers(Renderer renderer, CopierGame game, Vector2 shake)
    {
        DrawRoom(renderer, shake, hasDoors: false);
        var isJammed = game.Phase == CopierPhase.Jammed;
        var jam = 1f - game.PhaseLeft / CopierGame.JamSeconds;
        var people = new List<(float Y, Action Draw)> { (game.Position.Y, () => DrawManager(renderer, game, shake, Array.Empty<StockItem>())) };
        foreach (var copier in game.Copiers)
        {
            var at = ToScreen(copier.Position) + shake;
            people.Add((copier.Position.Y, () =>
            {
                if (isJammed && !copier.IsReal)
                {
                    DrawPaper(renderer, at, jam, 10);
                    return;
                }

                if (copier == game.Target)
                {
                    renderer.DrawRing(at, 66f, 4f, Color.White * 0.9f);
                }

                var isShown = isJammed || (copier.IsReal && game.Phase == CopierPhase.Showing);
                if (isShown && !isJammed)
                {
                    renderer.DrawGlow(at, 150f, Yellow * 0.7f);
                }

                var rattle = isJammed ? new Vector2(MathF.Sin(Time * 70f) * 9f, MathF.Cos(Time * 61f) * 5f) : Vector2.Zero;
                DrawCopier(renderer, at + rattle, isShown, game.Phase == CopierPhase.Hunting);
                if (isJammed)
                {
                    DrawPaper(renderer, at, jam, 26);
                }
            }));
        }

        foreach (var (_, draw) in people.OrderBy(person => person.Y))
        {
            draw();
        }
    }

    /// <summary>A copier: a box, a lid, and an eye when it wants to be recognized.</summary>
    private void DrawCopier(Renderer renderer, Vector2 at, bool showsEye, bool isAngry)
    {
        var hop = isAngry ? MathF.Abs(MathF.Sin(Time * 9f + at.X * 0.02f)) * 12f : 0f;
        renderer.FillCircle(at + new Vector2(0f, 42f), 44f, Color.Black * 0.2f);
        at.Y -= hop;
        renderer.FillRect(at.X - 48f, at.Y - 32f, 96f, 78f, Ink);
        renderer.FillRect(at.X - 44f, at.Y - 28f, 88f, 70f, new Color(196, 200, 206));
        renderer.FillRect(at.X - 44f, at.Y + 14f, 88f, 5f, new Color(140, 146, 156));
        renderer.FillRect(at.X + 20f, at.Y - 18f, 16f, 8f, new Color(100, 210, 120));

        // The lid is the upper jaw.
        var open = isAngry ? 10f + MathF.Abs(MathF.Sin(Time * 9f)) * 14f : 4f;
        renderer.FillRect(at.X - 50f, at.Y - 48f - open, 100f, 18f, Ink);
        renderer.FillRect(at.X - 46f, at.Y - 44f - open, 92f, 10f, new Color(110, 118, 132));
        renderer.FillRect(at.X - 42f, at.Y - 30f - open, 84f, open, new Color(150, 255, 190));
        if (isAngry)
        {
            for (var i = 0; i < 7; i++)
            {
                renderer.DrawLine(new Vector2(at.X - 36f + i * 12f, at.Y - 30f - open), new Vector2(at.X - 36f + i * 12f, at.Y - 22f - open), 7f, Color.White);
            }
        }

        if (showsEye)
        {
            renderer.FillCircle(at + new Vector2(-10f, 0f), 19f, Ink);
            renderer.FillCircle(at + new Vector2(-10f, 0f), 16f, Color.White);
            renderer.FillCircle(at + new Vector2(-10f + MathF.Sin(Time * 6f) * 4f, 1f), 7f, Red);
        }
    }

    private static void DrawPaper(Renderer renderer, Vector2 at, float progress, int sheets)
    {
        for (var i = 0; i < sheets; i++)
        {
            var angle = i * 2.4f;
            var flight = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * progress * (120f + i * 13f) + new Vector2(0f, progress * progress * 180f - progress * 120f);
            renderer.FillRotatedRect(at + flight, new Vector2(26f, 34f), angle + progress * 9f, Color.White * (1f - progress * progress));
        }
    }

    /// <summary>Up and away, with the verdict on its forehead.</summary>
    private void DrawFlying(Renderer renderer, EntityKind kind, Vector2 at, float age)
    {
        var height = MathF.Sin(MathF.Min(1f, age / 0.8f) * MathF.PI) * 90f;
        EntityArt.Draw(renderer, kind, at - new Vector2(0f, height), Time, isStunned: true, 1.3f + height * 0.006f, MathF.Max(0f, 1f - age));
    }

    private void DrawManager(Renderer renderer, Minigame game, Vector2 shake, IReadOnlyList<StockItem> held)
    {
        var at = ToScreen(game.Position) + shake;
        var facing = MathF.Abs(game.Facing.X) >= MathF.Abs(game.Facing.Y)
            ? (game.Facing.X > 0f ? Side.East : Side.West)
            : (game.Facing.Y > 0f ? Side.South : Side.North);

        // The reach of the stamp, faint while the arm comes back up.
        renderer.DrawRing(at, Minigame.StampRadius, 2f, Red * (0.12f + 0.3f * (game.StampReadiness >= 1f ? 1f : 0f)));
        if (game is HallwayGame { IsStumbling: true })
        {
            at.X += MathF.Sin(Time * 50f) * 5f;
        }

        ManagerArt.Draw(renderer, at, facing, game.IsWalking, held, Time, 1.3f);
    }

    /// <summary>The yellow room of the invasion and of the impostors.</summary>
    private static void DrawRoom(Renderer renderer, Vector2 shake, bool hasDoors)
    {
        var top = RoomLayout.HudHeight;
        var wall = new Color(214, 196, 118);
        var dark = Color.Lerp(wall, Ink, 0.55f);
        renderer.FillRect(-12f, top - 12f, 1304f, 664f, new Color(158, 138, 82));
        for (var row = 0; row < RoomMap.Rows; row++)
        {
            for (var column = 0; column < RoomMap.Columns; column++)
            {
                if ((row + column) % 2 == 0)
                {
                    renderer.FillRect(column * 40f + shake.X, top + row * 40f + shake.Y, 40f, 40f, Color.White * 0.035f);
                }
            }
        }

        renderer.DrawGlow(new Vector2(640f, 400f) + shake, 620f, new Color(255, 248, 190) * 0.25f);
        renderer.FillRect(0f, top, 1280f, 24f + shake.Y, dark);
        renderer.FillRect(0f, top + 24f + shake.Y, 1280f, 14f, wall);
        renderer.FillRect(0f, 690f + shake.Y, 1280f, 40f, dark);
        renderer.FillRect(0f, top, 30f + shake.X, 640f, dark);
        renderer.FillRect(1250f + shake.X, top, 40f, 640f, dark);
        if (hasDoors)
        {
            var hole = new Color(24, 20, 14);
            renderer.FillRect(560f + shake.X, top, 160f, 38f + shake.Y, hole);
            renderer.FillRect(560f + shake.X, 690f + shake.Y, 160f, 40f, hole);
            renderer.FillRect(0f, 320f + shake.Y, 30f + shake.X, 160f, hole);
            renderer.FillRect(1250f + shake.X, 320f + shake.Y, 40f, 160f, hole);
        }
    }
}
