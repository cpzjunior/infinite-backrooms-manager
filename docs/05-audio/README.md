| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Audio: sounds and music without audio files

The game ships no `.wav` or `.mp3` files. Every sound is **synthesized in code** at startup and handed to
MonoGame as a `SoundEffect`.

## How a sound is made

Sound is a list of numbers (*samples*), tens of thousands per second, that describe how the speaker moves.
`ToneGenerator` writes them in four steps:

1. **Oscillator:** a repeating wave. *Square* sounds buzzy, *triangle* sounds soft.
2. **Pitch slide:** rising sounds like good news, falling sounds like bad news.
3. **Envelope:** a 4 ms rise avoids clicks, then the sound fades out.
4. **16-bit PCM:** each sample becomes a number from -32768 to 32767.

Worked example: `Generate(420f, 640f, 0.08f, Waveform.Triangle, 0.38f)`, picking up an object, lasts 80 ms, so
it has 44100 x 0.08 = 3528 samples.

## The sounds of a shift

| Cue | Recipe | Feel |
|---|---|---|
| `PickUp` | Short triangle, 420 to 640 Hz | Got it |
| `Deliver` | Triangle, 523 to 1046 Hz, 300 ms | An octave of relief: right phone, door found |
| `Denied` | Low triangle, 90 ms | Not that one |
| `Alarm` | Square, 620 to 410 Hz, 400 ms | They have the mug; the phones ring |
| `Trouble` | Square, 340 to 180 Hz | Too late |
| `Complaint` | Square, 260 to 150 Hz | The demon turned around |
| `Stamp`, `StampHit` | Very low, very short | Rubber on paper; rubber on a forehead |
| `Door` | Triangle, 90 to 160 Hz, 700 ms | The elevator is here |
| `WakeUp` | Triangle, 180 to 720 Hz, 450 ms | Something opens its eye |
| `HallsShift` | Triangle, 70 to 48 Hz, 900 ms | The building turns over in its sleep |
| `Countdown`, `Go` | 440 Hz and 880 Hz | Three, two, one, go |

The pitch changes when a sound is played (`AudioService.Play(cue, pitch)`): the same `HallsShift` serves the dark that
wakes up and, higher, the walls of the maze. The stamp varies a little with every blow, so it does not tire.

## The music

`Audio/Music/` holds a tiny synthesizer. `MenuTheme` is the score: **elevator music**, for an elevator that
never arrives. It is a lazy bossa nova of 16 bars at 92 BPM in F major, original to this game.

- **Chords:** Fmaj7 - Dm7 - Gm7 - C7. The sevenths make it soft; the third section starts darker, on Bb and
  Am7.
- **Bass:** the root, then the fifth just before the third beat. That early note is the bossa nova.
- **Chords off the beat**, like a guitar in a hotel lobby.
- `SongRenderer` turns the score into samples and softens them with a low-pass filter.

### Rules that keep it pleasant for hours

| Rule | Why | Checked by |
|---|---|---|
| Melody only on F G A C D (F major pentatonic) | Few clashes with the chords | `MusicTests` |
| Nothing above G5 (784 Hz) | High pitches tire the ear | `MusicTests` |
| A complete 16-bar loop | The loop never stumbles | `MusicTests` |
| Every note ends inside the loop | Nothing is cut when it restarts | `MusicTests` |
| Peak level 0.55 | Never louder than the game | `MusicTests` |
| Rests and a section without drums | The ear gets breaks | — |

`MusicService` plays it on menus and in the pause menu, fades it out during shifts and resumes where it
stopped.

Previous: [4. Shifts, stars and difficulty](../04-shifts-and-balance/README.md) · Back to the [README](../../README.md)
