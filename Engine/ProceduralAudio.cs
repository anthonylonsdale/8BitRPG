using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace CastleBuilder.Engine;

public class ProceduralAudio : IDisposable
{
    private const int SampleRate = 44100;
    private readonly Random _random = new(1337);

    public SoundEffect PlaceSound { get; }
    public SoundEffect ErrorSound { get; }
    public SoundEffect UIClickSound { get; }
    public SoundEffect[] DialogueBlipVariants { get; }
    public SoundEffect QuestAcceptSound { get; }
    public SoundEffect QuestProgressSound { get; }
    public SoundEffect QuestCompleteSound { get; }
    public SoundEffect AmbientLoop { get; }
    public SoundEffect CrowdMurmurLoop { get; }
    public SoundEffect SetupThemeLoop { get; }
    public SoundEffect TravelSound { get; }
    public SoundEffect BarterSound { get; }

    public ProceduralAudio()
    {
        PlaceSound = CreatePlaceSound();
        ErrorSound = CreateErrorSound();
        UIClickSound = CreateClickSound();
        DialogueBlipVariants = new[]
        {
            CreateDialogueBlip(820f, 1260f),
            CreateDialogueBlip(920f, 1410f),
            CreateDialogueBlip(1050f, 1600f),
            CreateDialogueBlip(1220f, 1850f)
        };
        QuestAcceptSound = CreateQuestAcceptSound();
        QuestProgressSound = CreateQuestProgressSound();
        QuestCompleteSound = CreateQuestCompleteSound();
        AmbientLoop = CreateAmbientLoop();
        CrowdMurmurLoop = CreateCrowdMurmurLoop();
        SetupThemeLoop = CreateSetupThemeLoop();
        TravelSound = CreateTravelSound();
        BarterSound = CreateBarterSound();
    }

    public void Dispose()
    {
        PlaceSound.Dispose();
        ErrorSound.Dispose();
        UIClickSound.Dispose();
        foreach (var blip in DialogueBlipVariants)
            blip.Dispose();
        QuestAcceptSound.Dispose();
        QuestProgressSound.Dispose();
        QuestCompleteSound.Dispose();
        AmbientLoop.Dispose();
        CrowdMurmurLoop.Dispose();
        SetupThemeLoop.Dispose();
        TravelSound.Dispose();
        BarterSound.Dispose();
    }

    private SoundEffect CreatePlaceSound()
    {
        int sampleCount = (int)(0.15f * SampleRate);
        var samples = new short[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-18f * t);
            float sample = MathF.Sin(MathF.Tau * 100f * t) * env * 0.7f;
            samples[i] = ToPcm16(sample);
        }
        return BuildSound(samples);
    }

    private SoundEffect CreateErrorSound()
    {
        int sampleCount = (int)(0.2f * SampleRate);
        var samples = new short[sampleCount];
        int split = sampleCount / 2;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float localT = (i < split) ? (i / (float)split) : ((i - split) / (float)(sampleCount - split));
            float freq = i < split ? 400f : 200f;
            float env = MathF.Exp(-8f * localT);
            float sample = MathF.Sin(MathF.Tau * freq * t) * env * 0.5f;
            samples[i] = ToPcm16(sample);
        }
        return BuildSound(samples);
    }

    private SoundEffect CreateClickSound()
    {
        int sampleCount = (int)(0.08f * SampleRate);
        var samples = new short[sampleCount];
        float state = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-40f * t);
            state = state * 0.2f + ((float)_random.NextDouble() * 2f - 1f) * 0.8f;
            samples[i] = ToPcm16(state * env * 0.6f);
        }
        return BuildSound(samples);
    }

    private SoundEffect CreateDialogueBlip(float baseFreq, float overtoneFreq)
    {
        int sampleCount = (int)(0.045f * SampleRate);
        var samples = new short[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-55f * t);
            float tone = MathF.Sin(MathF.Tau * baseFreq * t) * 0.48f;
            float overtone = MathF.Sin(MathF.Tau * overtoneFreq * t) * 0.2f;
            float grit = ((float)_random.NextDouble() * 2f - 1f) * 0.06f;
            samples[i] = ToPcm16((tone + overtone + grit) * env);
        }
        return BuildSound(samples);
    }

    private SoundEffect CreateCrowdMurmurLoop()
    {
        int sampleCount = 2 * SampleRate;
        var samples = new short[sampleCount];
        float pink = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float white = (float)_random.NextDouble() * 2f - 1f;
            pink = pink * 0.965f + white * 0.035f;
            float t = i / (float)SampleRate;
            float low = MathF.Sin(MathF.Tau * (120f + MathF.Sin(t * 0.6f) * 14f) * t) * 0.02f;
            samples[i] = ToPcm16(Math.Clamp(pink * 0.06f + low, -1f, 1f));
        }
        return BuildSound(samples);
    }

    private SoundEffect CreateAmbientLoop()
    {
        int sampleCount = 8 * SampleRate;
        var mix = new float[sampleCount];

        float wind = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float white = (float)_random.NextDouble() * 2f - 1f;
            wind = wind * 0.985f + white * 0.015f;
            mix[i] = wind * 0.22f;
        }

        int[] chirpStarts =
        {
            SampleRate / 2,
            (int)(2.3f * SampleRate),
            (int)(4.9f * SampleRate),
            (int)(6.8f * SampleRate)
        };

        foreach (int start in chirpStarts)
        {
            int len = (int)(0.12f * SampleRate);
            float startFreq = 1000f + (float)_random.NextDouble() * 800f;
            float endFreq = 2200f + (float)_random.NextDouble() * 900f;
            for (int i = 0; i < len && start + i < sampleCount; i++)
            {
                float p = i / (float)len;
                float freq = MathHelper.Lerp(startFreq, endFreq, p);
                float env = MathF.Sin(MathF.PI * p);
                float t = (start + i) / (float)SampleRate;
                mix[start + i] += MathF.Sin(MathF.Tau * freq * t) * env * 0.2f;
            }
        }

        var samples = new short[sampleCount];
        for (int i = 0; i < sampleCount; i++)
            samples[i] = ToPcm16(Math.Clamp(mix[i], -1f, 1f));

        return BuildSound(samples);
    }

    private SoundEffect CreateSetupThemeLoop()
    {
        int sampleCount = 24 * SampleRate;
        var mix = new float[sampleCount];

        // soft wind bed
        float wind = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float white = (float)_random.NextDouble() * 2f - 1f;
            wind = wind * 0.992f + white * 0.008f;
            mix[i] += wind * 0.08f;
        }

        // medieval modal phrases across two 12-second sections.
        float[] phraseA = { 220f, 246.94f, 261.63f, 293.66f, 329.63f, 293.66f, 261.63f, 246.94f, 220f, 246.94f, 261.63f, 220f };
        float[] phraseB = { 293.66f, 329.63f, 349.23f, 392f, 349.23f, 329.63f, 293.66f, 261.63f, 293.66f, 329.63f, 261.63f, 246.94f };
        int beatSamples = (int)(0.5f * SampleRate);
        AddMelody(phraseA, 0, 0.24f);
        AddMelody(phraseB, 12 * SampleRate, 0.22f);

        // Mid-register response line.
        float[] counter = { 440f, 392f, 369.99f, 392f, 440f, 392f };
        AddCounterLine(counter, 2 * SampleRate, 2.0f, 0.1f);
        AddCounterLine(counter, 14 * SampleRate, 2.0f, 0.09f);

        // low drone
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float wobble = 0.95f + 0.05f * MathF.Sin(MathF.Tau * 0.11f * t);
            mix[i] += MathF.Sin(MathF.Tau * 110f * t) * 0.05f * wobble;
            mix[i] += MathF.Sin(MathF.Tau * 146.83f * t) * 0.03f * wobble;
        }

        // gentle frame-drum pulse on beats
        for (int b = 0; b < 48; b++)
        {
            int start = b * beatSamples;
            if (start >= sampleCount) break;
            int len = (int)(0.16f * SampleRate);
            for (int i = 0; i < len && start + i < sampleCount; i++)
            {
                float p = i / (float)len;
                float env = MathF.Exp(-12f * p);
                float t = (start + i) / (float)SampleRate;
                float drum = MathF.Sin(MathF.Tau * 95f * t) * 0.11f;
                drum += MathF.Sin(MathF.Tau * 145f * t) * 0.04f;
                mix[start + i] += drum * env;
            }
        }

        var samples = new short[sampleCount];
        for (int i = 0; i < sampleCount; i++)
            samples[i] = ToPcm16(Math.Clamp(mix[i], -1f, 1f));
        return BuildSound(samples);

        void AddMelody(float[] notes, int startOffsetSamples, float volume)
        {
            for (int n = 0; n < notes.Length; n++)
            {
                int start = startOffsetSamples + n * beatSamples * 2;
                if (start >= sampleCount) break;
                int len = Math.Min(beatSamples * 2, sampleCount - start);
                for (int i = 0; i < len; i++)
                {
                    float p = i / (float)len;
                    float env = MathF.Sin(MathF.PI * Math.Clamp(p * 1.06f, 0f, 1f));
                    float t = (start + i) / (float)SampleRate;
                    float f = notes[n];

                    float body = MathF.Sin(MathF.Tau * f * t) * volume;
                    body += MathF.Sin(MathF.Tau * f * 2f * t) * (volume * 0.35f);
                    body += MathF.Sin(MathF.Tau * f * 3f * t) * (volume * 0.18f);
                    mix[start + i] += body * env;
                }
            }
        }

        void AddCounterLine(float[] notes, int startOffsetSamples, float stepSeconds, float volume)
        {
            int step = (int)(stepSeconds * SampleRate);
            for (int n = 0; n < notes.Length; n++)
            {
                int start = startOffsetSamples + n * step;
                if (start >= sampleCount) break;
                int len = Math.Min(step, sampleCount - start);
                for (int i = 0; i < len; i++)
                {
                    float p = i / (float)len;
                    float env = MathF.Sin(MathF.PI * Math.Clamp(p * 1.12f, 0f, 1f));
                    float t = (start + i) / (float)SampleRate;
                    float f = notes[n];
                    float body = MathF.Sin(MathF.Tau * f * t) * volume;
                    body += MathF.Sin(MathF.Tau * f * 2f * t) * (volume * 0.25f);
                    mix[start + i] += body * env;
                }
            }
        }
    }

    private SoundEffect CreateQuestAcceptSound()
    {
        float[] notes = { 440f, 554.37f, 659.25f };
        return CreateMelodicSound(0.32f, notes, 0.23f, 0.28f);
    }

    private SoundEffect CreateQuestProgressSound()
    {
        float[] notes = { 587.33f, 659.25f };
        return CreateMelodicSound(0.19f, notes, 0.2f, 0.2f);
    }

    private SoundEffect CreateQuestCompleteSound()
    {
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        return CreateMelodicSound(0.58f, notes, 0.35f, 0.38f);
    }

    private SoundEffect CreateTravelSound()
    {
        // Rising tone with whoosh - signals arrival at a new city
        int sampleCount = (int)(0.5f * SampleRate);
        var samples = new short[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float p = i / (float)sampleCount;
            float env = MathF.Sin(MathF.PI * Math.Clamp(p * 1.3f, 0f, 1f)) * MathF.Exp(-2f * p);
            float freq = MathHelper.Lerp(180f, 420f, p);
            float tone = MathF.Sin(MathF.Tau * freq * t) * 0.35f;
            tone += MathF.Sin(MathF.Tau * freq * 1.5f * t) * 0.12f;
            // wind layer
            float white = (float)_random.NextDouble() * 2f - 1f;
            float wind = white * 0.08f * (1f - p);
            samples[i] = ToPcm16((tone + wind) * env);
        }
        return BuildSound(samples);
    }

    private SoundEffect CreateBarterSound()
    {
        // Quick coin-jingle to signal successful trade
        float[] notes = { 880f, 1174.66f, 1318.51f };
        return CreateMelodicSound(0.22f, notes, 0.07f, 0.25f);
    }

    private SoundEffect CreateMelodicSound(float totalSeconds, float[] notes, float noteLenSeconds, float volume)
    {
        int totalSamples = (int)(totalSeconds * SampleRate);
        int noteSamples = Math.Max(1, (int)(noteLenSeconds * SampleRate));
        var pcm = new short[totalSamples];
        for (int i = 0; i < totalSamples; i++)
        {
            int noteIdx = Math.Min(notes.Length - 1, i / noteSamples);
            float freq = notes[noteIdx];
            float t = i / (float)SampleRate;
            float localT = (i % noteSamples) / (float)noteSamples;
            float env = MathF.Sin(MathF.PI * Math.Clamp(localT * 1.2f, 0f, 1f));
            float sample = MathF.Sin(MathF.Tau * freq * t) * env * volume;
            pcm[i] = ToPcm16(sample);
        }
        return BuildSound(pcm);
    }

    private static SoundEffect BuildSound(short[] pcm16)
    {
        byte[] bytes = new byte[pcm16.Length * sizeof(short)];
        Buffer.BlockCopy(pcm16, 0, bytes, 0, bytes.Length);
        return new SoundEffect(bytes, SampleRate, AudioChannels.Mono);
    }

    private static short ToPcm16(float value)
    {
        float clamped = Math.Clamp(value, -1f, 1f);
        return (short)(clamped * short.MaxValue);
    }
}
