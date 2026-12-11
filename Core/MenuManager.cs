using System.Numerics;
using Raylib_cs;

namespace Donkey_Kong.Core;

public sealed class MenuManager
{
    private readonly List<string> _items = new() { "Gioca", "Come giocare", "Impostazioni", "Esci" };
    private int _selectedIndex;
    private Rectangle[] _itemRects = Array.Empty<Rectangle>();

    public int SelectedIndex => _selectedIndex;
    public IReadOnlyList<string> Items => _items;

    public void Reset() => _selectedIndex = 0;

    public void SetItemRects(Rectangle[] rects) => _itemRects = rects;

    public MenuAction Update()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S))
        {
            _selectedIndex = (_selectedIndex + 1) % _items.Count;
        }
        else if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W))
        {
            _selectedIndex = (_selectedIndex - 1 + _items.Count) % _items.Count;
        }

        // Mouse hover/click
        Vector2 mouse = Raylib.GetMousePosition();
        for (int i = 0; i < _itemRects.Length && i < _items.Count; i++)
        {
            if (Raylib.CheckCollisionPointRec(mouse, _itemRects[i]))
            {
                _selectedIndex = i;
                if (Raylib.IsMouseButtonPressed(MouseButton.Left))
                    return ActionForIndex(i);
            }
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
        {
            return ActionForIndex(_selectedIndex);
        }

        return MenuAction.None;
    }

    private static MenuAction ActionForIndex(int index) => index switch
    {
        0 => MenuAction.Play,
        1 => MenuAction.HowToPlay,
        2 => MenuAction.Settings,
        3 => MenuAction.Exit,
        _ => MenuAction.None
    };

    public void SetSelected(int index)
    {
        if (index >= 0 && index < _items.Count)
            _selectedIndex = index;
    }
}

public enum MenuAction
{
    None,
    Play,
    HowToPlay,
    Settings,
    Exit
}
