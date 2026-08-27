using Godot;

namespace TileMapDual;

[Tool]
[Icon("cursor_dual.svg")]
[GlobalClass]
public partial class CursorDual : Sprite2D
{
    [Export]
    public TileMapDual TilemapDual;

    private Vector2I _cell;
    private Vector2 _tileSize;
    private Vector2 _spriteSize;

    private int _terrain = 1;

    public override void _Ready()
    {
        if (TilemapDual != null && TilemapDual.TileSet != null && Texture != null)
        {
            _tileSize = TilemapDual.TileSet.TileSize;
            _spriteSize = Texture.GetSize();

            var scale = new Vector2(_tileSize.Y, _tileSize.Y) / _spriteSize;
            Scale = scale;
        }
        InputMap.LoadFromProjectSettings();
    }

    public override void _Process(double delta)
    {
        if (TilemapDual == null)
            return;

        _cell = TilemapDual.LocalToMap(TilemapDual.GetLocalMousePosition());

        GlobalPosition = TilemapDual.ToGlobal(
            TilemapDual.MapToLocal(_cell)
        );

        // Terrain selection
        if (Input.IsActionPressed("quick_action_1",false))
            _terrain = 1;

        if (Input.IsActionPressed("quick_action_2",false))
            _terrain = 2;

        if (Input.IsActionPressed("quick_action_0",false))
            _terrain = 0;

        // Drawing
        if (Input.IsActionPressed("left_click",false))
        {
            TilemapDual.DrawCell(_cell, _terrain);
        }
        else if (Input.IsActionPressed("right_click",false))
        {
            TilemapDual.DrawCell(_cell, 0);
        }
    }
}