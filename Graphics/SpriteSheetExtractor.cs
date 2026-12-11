using Raylib_cs;

namespace Donkey_Kong.Graphics;

public static class SpriteSheetExtractor
{
    public static List<Rectangle> ExtractSprites(string imagePath, int minArea = 36)
    {
        Image image = Raylib.LoadImage(imagePath);
        Raylib.ImageFormat(ref image, PixelFormat.UncompressedR8G8B8A8);
        Raylib.ImageColorReplace(ref image, Color.White, new Color(0, 0, 0, 0));

        int width = image.Width;
        int height = image.Height;
        bool[] visited = new bool[width * height];
        List<Rectangle> boundsList = new();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int startIdx = y * width + x;
                if (visited[startIdx] || Raylib.GetImageColor(image, x, y).A < 16)
                    continue;

                int minX = x, maxX = x, minY = y, maxY = y;
                int pixelCount = 0;

                Queue<(int px, int py)> queue = new();
                visited[startIdx] = true;
                queue.Enqueue((x, y));

                while (queue.Count > 0)
                {
                    var (cx, cy) = queue.Dequeue();
                    pixelCount++;

                    if (cx < minX) minX = cx;
                    if (cx > maxX) maxX = cx;
                    if (cy < minY) minY = cy;
                    if (cy > maxY) maxY = cy;

                    for (int dy = -2; dy <= 2; dy++)
                    {
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            if (dx == 0 && dy == 0)
                                continue;

                            int nx = cx + dx;
                            int ny = cy + dy;

                            if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                                continue;

                            int nIdx = ny * width + nx;
                            if (!visited[nIdx] && Raylib.GetImageColor(image, nx, ny).A >= 16)
                            {
                                visited[nIdx] = true;
                                queue.Enqueue((nx, ny));
                            }
                        }
                    }
                }

                int w = maxX - minX + 1;
                int h = maxY - minY + 1;
                if (pixelCount >= minArea && w >= 6 && h >= 6)
                {
                    boundsList.Add(new Rectangle(minX, minY, w, h));
                }
            }
        }

        Raylib.UnloadImage(image);

        return boundsList
            .OrderBy(r => (int)(r.Y / 14f))
            .ThenBy(r => r.X)
            .ToList();
    }
}