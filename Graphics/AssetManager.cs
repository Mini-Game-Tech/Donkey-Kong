using System.Numerics;
using Raylib_cs;

namespace Donkey_Kong.Graphics;

/// <summary>
/// Generates all textures and sounds procedurally at runtime.
/// This makes the game fully self-contained (no external assets required).
/// </summary>
public sealed class AssetManager : IDisposable
{
    public Texture2D PixelTexture { get; private set; } // 1x1 white
    public Texture2D MarioSmall { get; private set; }
    public Texture2D MarioClimb { get; private set; }
    public Texture2D BarrelTex { get; private set; }
    public Texture2D DonkeyKongTex { get; private set; }
    public Texture2D PaulineTex { get; private set; }
    public Texture2D HeartTex { get; private set; }

    public Sound SfxJump { get; private set; }
    public Sound SfxScore { get; private set; }
    public Sound SfxHit { get; private set; }
    public Sound SfxMenu { get; private set; }
    public Sound SfxStart { get; private set; }
    public Sound SfxWin { get; private set; }

    public bool AudioReady { get; private set; }
    private bool _loaded;

    public void Load()
    {
        if (_loaded) return;

        PixelTexture = MakeTextureFromImage(GenColorImage(1, 1, Color.White));
        MarioSmall = MakeTextureFromImage(GenMarioImage());
        MarioClimb = MakeTextureFromImage(GenMarioClimbImage());
        BarrelTex = MakeTextureFromImage(GenBarrelImage());
        DonkeyKongTex = MakeTextureFromImage(GenDonkeyKongImage());
        PaulineTex = MakeTextureFromImage(GenPaulineImage());
        HeartTex = MakeTextureFromImage(GenHeartImage());

        try
        {
            Raylib.InitAudioDevice();
            AudioReady = Raylib.IsAudioDeviceReady();
            if (AudioReady)
            {
                SfxJump = LoadSoundFromWave(GenerateBeepWave(880f, 0.07f, 0.35f, WaveType.Square));
                SfxScore = LoadSoundFromWave(GenerateBeepWave(1320f, 0.08f, 0.30f, WaveType.Square));
                SfxHit = LoadSoundFromWave(GenerateNoiseWave(0.25f, 0.35f));
                SfxMenu = LoadSoundFromWave(GenerateBeepWave(520f, 0.04f, 0.20f, WaveType.Square));
                SfxStart = LoadSoundFromWave(GenerateSlideWave(440f, 990f, 0.18f, 0.30f));
                SfxWin = LoadSoundFromWave(GenerateMelodyWave());
            }
        }
        catch
        {
            // Audio is optional; game must still run.
            AudioReady = false;
        }

        _loaded = true;
    }

    public void Play(Sound sound, float volume = 1.0f)
    {
        if (!_loaded || !AudioReady) return;
        // Raylib sounds have a default volume; set per-play.
        Raylib.SetSoundVolume(sound, Math.Clamp(volume, 0f, 1f));
        Raylib.PlaySound(sound);
    }

    public void Dispose()
    {
        if (!_loaded) return;

        UnloadTex(PixelTexture);
        UnloadTex(MarioSmall);
        UnloadTex(MarioClimb);
        UnloadTex(BarrelTex);
        UnloadTex(DonkeyKongTex);
        UnloadTex(PaulineTex);
        UnloadTex(HeartTex);

        if (AudioReady)
        {
            UnloadSnd(SfxJump);
            UnloadSnd(SfxScore);
            UnloadSnd(SfxHit);
            UnloadSnd(SfxMenu);
            UnloadSnd(SfxStart);
            UnloadSnd(SfxWin);
            if (Raylib.IsAudioDeviceReady())
                Raylib.CloseAudioDevice();
        }

        _loaded = false;
        AudioReady = false;
    }

    private static void UnloadTex(Texture2D t) { if (t.Id != 0) Raylib.UnloadTexture(t); }
    private static void UnloadSnd(Sound s) { if (s.FrameCount != 0) Raylib.UnloadSound(s); }

    private static Texture2D MakeTextureFromImage(Image img)
    {
        Texture2D tex = Raylib.LoadTextureFromImage(img);
        Raylib.SetTextureFilter(tex, TextureFilter.Point);
        Raylib.UnloadImage(img);
        return tex;
    }

    private static Sound LoadSoundFromWave(Wave wave)
    {
        Sound s = Raylib.LoadSoundFromWave(wave);
        Raylib.UnloadWave(wave);
        return s;
    }

    // --------------------- Image helpers ---------------------
    private static Image GenColorImage(int w, int h, Color c)
    {
        Image img = Raylib.GenImageColor(w, h, c);
        return img;
    }

    private static void Put(Image img, int x, int y, Color c)
    {
        if (x < 0 || y < 0 || x >= img.Width || y >= img.Height) return;
        Raylib.ImageDrawPixel(ref img, x, y, c);
    }

    private static void Rect(Image img, int x, int y, int w, int h, Color c)
    {
        Raylib.ImageDrawRectangle(ref img, x, y, w, h, c);
    }

    private static Image GenMarioImage()
    {
        // 12x16 simple Mario-like sprite (facing right)
        Image img = Raylib.GenImageColor(12, 16, new Color(0, 0, 0, 0));
        Color R = new(220, 40, 40, 255);
        Color S = new(255, 210, 160, 255);
        Color B = new(60, 60, 200, 255);
        Color H = new(120, 70, 30, 255);
        // hat
        Rect(img, 3, 0, 6, 2, R);
        Rect(img, 2, 2, 8, 2, R);
        // face
        Rect(img, 3, 4, 5, 4, S);
        Put(img, 7, 5, Color.Black);
        Rect(img, 2, 5, 1, 2, H); // hair/side
        // body
        Rect(img, 3, 8, 6, 3, B);
        Rect(img, 2, 9, 2, 2, R); // arms
        Rect(img, 8, 9, 2, 2, R);
        // legs
        Rect(img, 3, 11, 2, 3, H);
        Rect(img, 7, 11, 2, 3, H);
        // shoes
        Rect(img, 2, 14, 3, 2, H);
        Rect(img, 7, 14, 3, 2, H);
        return img;
    }

    private static Image GenMarioClimbImage()
    {
        Image img = Raylib.GenImageColor(12, 16, new Color(0, 0, 0, 0));
        Color R = new(220, 40, 40, 255);
        Color S = new(255, 210, 160, 255);
        Color B = new(60, 60, 200, 255);
        Color H = new(120, 70, 30, 255);
        // hat
        Rect(img, 3, 0, 6, 2, R);
        Rect(img, 2, 2, 8, 2, R);
        // face
        Rect(img, 3, 4, 5, 4, S);
        // body (arms up)
        Rect(img, 3, 8, 6, 3, B);
        Rect(img, 1, 7, 2, 2, R);
        Rect(img, 9, 7, 2, 2, R);
        // legs
        Rect(img, 3, 11, 2, 3, H);
        Rect(img, 7, 11, 2, 3, H);
        Rect(img, 2, 14, 3, 2, H);
        Rect(img, 7, 14, 3, 2, H);
        return img;
    }

    private static Image GenBarrelImage()
    {
        int s = 14;
        Image img = Raylib.GenImageColor(s, s, new Color(0, 0, 0, 0));
        Color o = new(200, 120, 40, 255);
        Color d = new(140, 70, 20, 255);
        Color h = new(240, 180, 90, 255);
        // circle-ish barrel
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float dx = x - (s - 1) / 2f;
            float dy = y - (s - 1) / 2f;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist <= s / 2f - 0.5f)
            {
                Color c = (x % 4 == 0) ? d : o;
                if (dist > s / 2f - 1.6f) c = d;
                Put(img, x, y, c);
            }
        }
        // highlight
        Put(img, 4, 4, h); Put(img, 5, 4, h); Put(img, 4, 5, h);
        // bands
        for (int x = 2; x < s - 2; x++) { Put(img, x, 4, d); Put(img, x, 9, d); }
        return img;
    }

    private static Image GenDonkeyKongImage()
    {
        // 32x28 chunky DK
        Image img = Raylib.GenImageColor(32, 28, new Color(0, 0, 0, 0));
        Color fur = new(150, 75, 30, 255);
        Color dark = new(90, 45, 15, 255);
        Color face = new(230, 180, 130, 255);
        Color eye = Color.White;
        // body
        Rect(img, 6, 8, 20, 16, fur);
        Rect(img, 4, 10, 4, 12, fur); // left arm
        Rect(img, 24, 10, 4, 12, fur); // right arm
        Rect(img, 8, 22, 6, 6, dark); // legs
        Rect(img, 18, 22, 6, 6, dark);
        // head
        Rect(img, 8, 2, 16, 10, fur);
        Rect(img, 10, 5, 12, 7, face);
        // eyes / mouth
        Rect(img, 12, 6, 2, 2, eye);
        Rect(img, 18, 6, 2, 2, eye);
        Put(img, 13, 7, Color.Black);
        Put(img, 19, 7, Color.Black);
        Rect(img, 13, 10, 6, 1, dark);
        // chest
        Rect(img, 12, 12, 8, 8, new Color(180, 100, 50, 255));
        return img;
    }

    private static Image GenPaulineImage()
    {
        // 12x18 simple Pauline
        Image img = Raylib.GenImageColor(12, 18, new Color(0, 0, 0, 0));
        Color skin = new(255, 210, 170, 255);
        Color hair = new(170, 80, 30, 255);
        Color dress = new(230, 70, 150, 255);
        // hair
        Rect(img, 3, 0, 6, 3, hair);
        Rect(img, 2, 2, 2, 5, hair);
        Rect(img, 8, 2, 2, 5, hair);
        // face
        Rect(img, 4, 3, 4, 4, skin);
        Put(img, 5, 4, Color.Black);
        Put(img, 7, 4, Color.Black);
        // dress
        Rect(img, 3, 7, 6, 6, dress);
        Rect(img, 2, 10, 8, 4, dress);
        // legs
        Rect(img, 4, 14, 2, 3, skin);
        Rect(img, 6, 14, 2, 3, skin);
        return img;
    }

    private static Image GenHeartImage()
    {
        Image img = Raylib.GenImageColor(9, 9, new Color(0, 0, 0, 0));
        Color r = new(230, 50, 70, 255);
        int[,] m = new int[,] {
            {0,1,1,0,0,0,1,1,0},
            {1,1,1,1,0,1,1,1,1},
            {1,1,1,1,1,1,1,1,1},
            {1,1,1,1,1,1,1,1,1},
            {0,1,1,1,1,1,1,1,0},
            {0,0,1,1,1,1,1,0,0},
            {0,0,0,1,1,1,0,0,0},
            {0,0,0,0,1,0,0,0,0},
            {0,0,0,0,0,0,0,0,0},
        };
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
                if (m[y, x] == 1) Put(img, x, y, r);
        return img;
    }

    // --------------------- Sound helpers ---------------------
    private enum WaveType { Sine, Square }

    private static Wave GenerateBeepWave(float freq, float durationSeconds, float volume, WaveType type)
    {
        int sampleRate = 22050;
        int sampleCount = (int)(sampleRate * durationSeconds);
        short[] data = new short[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float v = type == WaveType.Sine
                ? MathF.Sin(2f * MathF.PI * freq * t)
                : (MathF.Sin(2f * MathF.PI * freq * t) >= 0 ? 1f : -1f);
            // simple envelope
            float env = 1f;
            float attack = 0.01f;
            float release = 0.05f;
            if (t < attack) env = t / attack;
            else if (t > durationSeconds - release) env = MathF.Max(0f, (durationSeconds - t) / release);
            data[i] = (short)(Math.Clamp(v * env * volume, -1f, 1f) * short.MaxValue);
        }
        return WaveFromShorts(data, sampleRate);
    }

    private static Wave GenerateSlideWave(float fromFreq, float toFreq, float durationSeconds, float volume)
    {
        int sampleRate = 22050;
        int sampleCount = (int)(sampleRate * durationSeconds);
        short[] data = new short[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float p = t / durationSeconds;
            float freq = fromFreq + (toFreq - fromFreq) * p;
            float v = MathF.Sin(2f * MathF.PI * freq * t) >= 0 ? 1f : -1f;
            float env = 1f - p * 0.5f;
            data[i] = (short)(Math.Clamp(v * env * volume, -1f, 1f) * short.MaxValue);
        }
        return WaveFromShorts(data, sampleRate);
    }

    private static Wave GenerateNoiseWave(float durationSeconds, float volume)
    {
        int sampleRate = 22050;
        int sampleCount = (int)(sampleRate * durationSeconds);
        short[] data = new short[sampleCount];
        var rng = new Random(12345);
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float env = MathF.Max(0f, 1f - t / durationSeconds);
            float v = ((float)rng.NextDouble() * 2f - 1f) * env * volume;
            data[i] = (short)(Math.Clamp(v, -1f, 1f) * short.MaxValue);
        }
        return WaveFromShorts(data, sampleRate);
    }

    private static Wave GenerateMelodyWave()
    {
        int sampleRate = 22050;
        float[] notes = { 660f, 880f, 990f, 1320f };
        float noteDur = 0.09f;
        int samplesPerNote = (int)(sampleRate * noteDur);
        short[] data = new short[samplesPerNote * notes.Length];
        int idx = 0;
        foreach (float freq in notes)
        {
            for (int i = 0; i < samplesPerNote; i++)
            {
                float t = (float)i / sampleRate;
                float v = MathF.Sin(2f * MathF.PI * freq * t) >= 0 ? 1f : -1f;
                float env = 1f;
                float release = 0.02f;
                if (t > noteDur - release) env = MathF.Max(0f, (noteDur - t) / release);
                data[idx++] = (short)(Math.Clamp(v * env * 0.28f, -1f, 1f) * short.MaxValue);
            }
        }
        return WaveFromShorts(data, sampleRate);
    }

    private static Wave WaveFromShorts(short[] samples, int sampleRate)
    {
        // Build a WAV file in memory and load it via Raylib.
        byte[] wav = BuildWav(samples, sampleRate);
        Wave wave = Raylib.LoadWaveFromMemory(".wav", wav);
        return wave;
    }

    private static byte[] BuildWav(short[] samples, int sampleRate)
    {
        int channels = 1;
        short bitsPerSample = 16;
        int byteRate = sampleRate * channels * (bitsPerSample / 8);
        short blockAlign = (short)(channels * (bitsPerSample / 8));
        int dataSize = samples.Length * sizeof(short);

        using var ms = new MemoryStream(44 + dataSize);
        using var bw = new BinaryWriter(ms);
        // RIFF header
        bw.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
        bw.Write(36 + dataSize);
        bw.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
        // fmt chunk
        bw.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
        bw.Write(16); // PCM chunk size
        bw.Write((short)1); // PCM format
        bw.Write((short)channels);
        bw.Write(sampleRate);
        bw.Write(byteRate);
        bw.Write(blockAlign);
        bw.Write(bitsPerSample);
        // data chunk
        bw.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
        bw.Write(dataSize);
        foreach (short s in samples) bw.Write(s);
        bw.Flush();
        return ms.ToArray();
    }
}
