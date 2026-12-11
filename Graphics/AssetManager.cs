using Raylib_cs;

namespace Donkey_Kong.Graphics;

public sealed class AssetManager : IDisposable
{
    public Texture2D Background { get; private set; }
    public Texture2D SpriteSheet { get; private set; }

    private bool _loaded;

    public void Load()
    {
        if (_loaded)
            return;

        string assetsPath = Path.Combine(AppContext.BaseDirectory, "assets");
        string bgFile = Path.Combine(assetsPath, "donkey-kong-bg.png");
        string sheetFile = Path.Combine(assetsPath, "donkey-kong.png");

        Background = Raylib.LoadTexture(bgFile);
        Raylib.SetTextureFilter(Background, TextureFilter.Point);

        Image sheetImage = Raylib.LoadImage(sheetFile);
        Raylib.ImageFormat(ref sheetImage, PixelFormat.UncompressedR8G8B8A8);
        Raylib.ImageColorReplace(ref sheetImage, Color.White, new Color(0, 0, 0, 0));

        SpriteSheet = Raylib.LoadTextureFromImage(sheetImage);
        Raylib.SetTextureFilter(SpriteSheet, TextureFilter.Point);
        Raylib.UnloadImage(sheetImage);

        _loaded = true;
    }

    public void Dispose()
    {
        if (!_loaded)
            return;

        Raylib.UnloadTexture(SpriteSheet);
        Raylib.UnloadTexture(Background);
        _loaded = false;
    }
}