using System.Collections.Generic;

namespace InfiniteBackroomsManager.Audio.Music;

/// <summary>
/// The menu music: an original 16-bar loop composed for this game. Elevator music, for an elevator
/// that never arrives.
/// </summary>
/// <remarks>
/// Choices that keep it pleasant for hours:
/// <list type="bullet">
/// <item>Slow tempo (92 BPM) and soft seventh chords in F major (Fmaj7 - Dm7 - Gm7 - C7), with a
/// darker Bb - Am contrast in the third section.</item>
/// <item>Melody only on the F major pentatonic scale (F G A C D): no clashing notes.</item>
/// <item>Nothing above G5 (784 Hz): no piercing highs.</item>
/// <item>A lazy bossa nova bass (root, then the fifth just before the third beat); the contrast
/// section drops the drum to give the ear a break.</item>
/// </list>
/// </remarks>
public static class MenuTheme
{
    /// <summary>Highest MIDI note any instrument may use (G5).</summary>
    public const int HighestNote = 79;

    /// <summary>Pitch classes of the F major pentatonic scale (C=0, D=2, F=5, G=7, A=9).</summary>
    public static readonly int[] MelodyScale = { 0, 2, 5, 7, 9 };

    private const int BeatsPerBar = 4;

    // Chords as (bass root, arpeggio notes); MIDI numbers.
    private static readonly (int Bass, int[] Arp) Fmaj7 = (41, new[] { 57, 60, 64, 65 });
    private static readonly (int Bass, int[] Arp) Dm7 = (38, new[] { 57, 60, 62, 65 });
    private static readonly (int Bass, int[] Arp) Gm7 = (43, new[] { 58, 62, 65, 67 });
    private static readonly (int Bass, int[] Arp) C7 = (36, new[] { 58, 60, 64, 67 });
    private static readonly (int Bass, int[] Arp) Bb = (46, new[] { 58, 62, 65, 69 });
    private static readonly (int Bass, int[] Arp) Am7 = (45, new[] { 57, 60, 64, 67 });

    /// <summary>Builds the song.</summary>
    public static Song Create()
    {
        var chords = new[]
        {
            Fmaj7, Dm7, Gm7, C7, // A
            Fmaj7, Dm7, Gm7, C7, // A'
            Bb, Am7, Gm7, C7, // B: contrast, no drum
            Fmaj7, Dm7, Gm7, Fmaj7, // A''
        };

        // Melody per bar: (MIDI note or 0 for a rest, length in beats). Each bar sums to 4 beats.
        var melody = new (int Midi, float Beats)[][]
        {
            new[] { (0, 0.5f), (69, 1f), (72, 0.5f), (69, 2f) },
            new[] { (0, 0.5f), (67, 1f), (65, 0.5f), (62, 2f) },
            new[] { (0, 1f), (62, 0.5f), (65, 0.5f), (67, 1f), (69, 1f) },
            new[] { (67, 3f), (0, 1f) },

            new[] { (0, 0.5f), (69, 1f), (72, 0.5f), (74, 2f) },
            new[] { (0, 0.5f), (72, 1f), (69, 0.5f), (65, 2f) },
            new[] { (0, 1f), (67, 0.5f), (69, 0.5f), (67, 0.5f), (65, 0.5f), (62, 1f) },
            new[] { (60, 3f), (0, 1f) },

            new[] { (74, 1.5f), (72, 0.5f), (69, 2f) },
            new[] { (72, 1.5f), (69, 0.5f), (67, 2f) },
            new[] { (69, 1f), (67, 1f), (65, 1f), (62, 1f) },
            new[] { (0, 1f), (60, 1f), (62, 1f), (67, 1f) },

            new[] { (0, 0.5f), (69, 1f), (72, 0.5f), (69, 2f) },
            new[] { (0, 0.5f), (67, 1f), (65, 0.5f), (62, 2f) },
            new[] { (0, 1f), (62, 1f), (67, 0.5f), (65, 1.5f) },
            new[] { (65, 2.5f), (0, 1.5f) },
        };

        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
        {
            var start = bar * BeatsPerBar;
            var chord = chords[bar];
            var isContrastSection = bar is >= 8 and < 12;

            // Bossa nova bass: root, then the fifth just before the third beat.
            notes.Add(new Note(Instrument.Bass, chord.Bass, start, 1.3f));
            notes.Add(new Note(Instrument.Bass, chord.Bass + 7, start + 1.5f, 0.45f));
            notes.Add(new Note(Instrument.Bass, chord.Bass + 7, start + 2f, 1.3f));
            notes.Add(new Note(Instrument.Bass, chord.Bass, start + 3.5f, 0.45f));
            AddChord(notes, chord.Arp, start);
            if (!isContrastSection)
            {
                notes.Add(new Note(Instrument.Kick, 0, start, 0.5f));
                notes.Add(new Note(Instrument.Kick, 0, start + 2f, 0.5f));
            }

            var beat = (float)start;
            foreach (var (midi, length) in melody[bar])
            {
                if (midi > 0)
                {
                    notes.Add(new Note(Instrument.Lead, midi, beat, length));
                }

                beat += length;
            }
        }

        return new Song(92f, chords.Length * BeatsPerBar, notes);
    }

    /// <summary>Short chords off the beat, like a guitar in a hotel lobby.</summary>
    private static void AddChord(List<Note> notes, int[] chord, int barStart)
    {
        foreach (var offset in new[] { 0f, 1f, 2.5f, 3.5f })
        {
            foreach (var midi in chord)
            {
                notes.Add(new Note(Instrument.Arpeggio, midi, barStart + offset, 0.4f));
            }
        }
    }
}
