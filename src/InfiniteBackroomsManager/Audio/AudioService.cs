using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using InfiniteBackroomsManager.Settings;

namespace InfiniteBackroomsManager.Audio;

/// <summary>Every sound effect of the game.</summary>
public enum SoundCue
{
    /// <summary>An object is picked up.</summary>
    PickUp,

    /// <summary>An object lands on its shelf.</summary>
    Store,

    /// <summary>A label is written.</summary>
    Label,

    /// <summary>Tape is torn off the roll.</summary>
    Tape,

    /// <summary>An order is delivered.</summary>
    Deliver,

    /// <summary>The customer sends an object back.</summary>
    Returned,

    /// <summary>A new order: a short bell.</summary>
    OrderArrives,

    /// <summary>An order expired.</summary>
    Complaint,

    /// <summary>The use button could not do anything.</summary>
    Denied,

    /// <summary>An entity walked into the storeroom.</summary>
    Alarm,

    /// <summary>An entity stole, moved or damaged something.</summary>
    Trouble,

    /// <summary>The stamp hits nothing but the floor.</summary>
    Stamp,

    /// <summary>The stamp hits a forehead.</summary>
    StampHit,

    /// <summary>The lights go out.</summary>
    LightsOut,

    /// <summary>The lights come back.</summary>
    LightsOn,

    /// <summary>The corridors move: a low rumble.</summary>
    HallsShift,

    /// <summary>An impossible copy appears.</summary>
    Duplicate,

    /// <summary>A second of the countdown.</summary>
    Countdown,

    /// <summary>The shift starts.</summary>
    Go,

    /// <summary>The shift was passed.</summary>
    Passed,

    /// <summary>The shift was not passed.</summary>
    Failed,

    /// <summary>A star appears on the report.</summary>
    Star,

    /// <summary>Menu selection moved or value changed.</summary>
    MenuMove,

    /// <summary>Menu item activated.</summary>
    MenuConfirm,

    /// <summary>Going back, or a disabled item.</summary>
    MenuBack,
}

/// <summary>
/// Plays the synthesized sound effects. Master volume goes to MonoGame's global
/// <c>SoundEffect.MasterVolume</c> (shared with the music); the effects volume is applied per sound.
/// </summary>
public sealed class AudioService : IDisposable
{
    private readonly Dictionary<SoundCue, SoundEffect> _effects = new();
    private float _sfxVolume = 1f;

    /// <summary>Synthesizes every effect. On machines without audio, the service stays silent.</summary>
    public AudioService()
    {
        try
        {
            Add(SoundCue.PickUp, ToneGenerator.Generate(420f, 640f, 0.08f, Waveform.Triangle, 0.38f));
            Add(SoundCue.Store, ToneGenerator.Generate(300f, 220f, 0.09f, Waveform.Triangle, 0.45f));
            Add(SoundCue.Label, ToneGenerator.Generate(720f, 900f, 0.1f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Tape, ToneGenerator.Generate(190f, 330f, 0.13f, Waveform.Square, 0.13f));
            Add(SoundCue.Deliver, ToneGenerator.Generate(523f, 1046f, 0.3f, Waveform.Triangle, 0.42f));
            Add(SoundCue.Returned, ToneGenerator.Generate(500f, 250f, 0.3f, Waveform.Triangle, 0.4f));
            Add(SoundCue.OrderArrives, ToneGenerator.Generate(880f, 860f, 0.22f, Waveform.Triangle, 0.28f));
            Add(SoundCue.Complaint, ToneGenerator.Generate(260f, 150f, 0.45f, Waveform.Square, 0.17f));
            Add(SoundCue.Denied, ToneGenerator.Generate(220f, 200f, 0.09f, Waveform.Triangle, 0.35f));
            Add(SoundCue.Alarm, ToneGenerator.Generate(620f, 410f, 0.4f, Waveform.Square, 0.14f));
            Add(SoundCue.Trouble, ToneGenerator.Generate(340f, 180f, 0.28f, Waveform.Square, 0.16f));
            Add(SoundCue.Stamp, ToneGenerator.Generate(150f, 90f, 0.12f, Waveform.Triangle, 0.6f));
            Add(SoundCue.StampHit, ToneGenerator.Generate(210f, 70f, 0.22f, Waveform.Square, 0.24f));
            Add(SoundCue.LightsOut, ToneGenerator.Generate(300f, 60f, 0.6f, Waveform.Triangle, 0.45f));
            Add(SoundCue.LightsOn, ToneGenerator.Generate(120f, 480f, 0.35f, Waveform.Triangle, 0.35f));
            Add(SoundCue.HallsShift, ToneGenerator.Generate(70f, 48f, 0.9f, Waveform.Triangle, 0.75f));
            Add(SoundCue.Duplicate, ToneGenerator.Generate(600f, 1200f, 0.16f, Waveform.Square, 0.1f));
            Add(SoundCue.Countdown, ToneGenerator.Generate(440f, 440f, 0.12f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Go, ToneGenerator.Generate(880f, 880f, 0.3f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Passed, ToneGenerator.Generate(523f, 1568f, 0.7f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Failed, ToneGenerator.Generate(330f, 110f, 0.8f, Waveform.Triangle, 0.45f));
            Add(SoundCue.Star, ToneGenerator.Generate(988f, 1480f, 0.14f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuMove, ToneGenerator.Generate(520f, 520f, 0.03f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuConfirm, ToneGenerator.Generate(660f, 990f, 0.09f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuBack, ToneGenerator.Generate(440f, 300f, 0.08f, Waveform.Triangle, 0.35f));
        }
        catch (Exception)
        {
            // No audio device (e.g. OpenAL missing): run silently instead of crashing.
            Dispose();
        }
    }

    /// <summary>Applies the volumes chosen in the options.</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings)
    {
        if (_effects.Count == 0)
        {
            return;
        }

        SoundEffect.MasterVolume = settings.MasterVolume / (float)GameSettings.MaxVolume;
        _sfxVolume = settings.SfxVolume / (float)GameSettings.MaxVolume;
    }

    /// <summary>Plays an effect.</summary>
    /// <param name="cue">Which effect.</param>
    /// <param name="pitch">-1 (one octave down) to 1 (one octave up).</param>
    /// <param name="pan">-1 (left speaker) to 1 (right speaker).</param>
    public void Play(SoundCue cue, float pitch = 0f, float pan = 0f)
    {
        if (_sfxVolume <= 0f || !_effects.TryGetValue(cue, out var effect))
        {
            return;
        }

        effect.Play(_sfxVolume, Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Releases the sound buffers.</summary>
    public void Dispose()
    {
        foreach (var effect in _effects.Values)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    /// <summary>Wraps PCM bytes into a MonoGame sound.</summary>
    private void Add(SoundCue cue, byte[] pcm) =>
        _effects[cue] = new SoundEffect(pcm, ToneGenerator.SampleRate, AudioChannels.Mono);
}
