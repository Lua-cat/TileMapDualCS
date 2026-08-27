using Godot;
using System;

namespace TileMapDual;

[Tool]
[GlobalClass]
public partial class Display : Node2D
{
    // === SIGNAL → EVENT ===
    public event Action<Godot.Collections.Array<Vector2I>> WorldTilesChanged;

    // === ENUM ===
    public enum GridShape
    {
        Square,
        Iso,
        HalfOffHori,
        HalfOffVert,
        HexHori,
        HexVert
    }

    // === CONST DICTIONARY ===
    public static readonly Godot.Collections.Dictionary<GridShape, Godot.Collections.Array<Godot.Collections.Dictionary>> Grids
        = new()
    {
        {
            GridShape.Square,
            new Godot.Collections.Array<Godot.Collections.Dictionary>
            {
                new() { { "offset", new Vector2(-0.5f, -0.5f) } }
            }
        },
        {
            GridShape.Iso,
            new Godot.Collections.Array<Godot.Collections.Dictionary>
            {
                new() { { "offset", new Vector2(0, -0.5f) } }
            }
        },
        {
            GridShape.HalfOffHori,
            new Godot.Collections.Array<Godot.Collections.Dictionary>
            {
                new() { { "offset", new Vector2(0f, -0.5f) } },
                new() { { "offset", new Vector2(-0.5f, -0.5f) } }
            }
        },
        {
            GridShape.HalfOffVert,
            new Godot.Collections.Array<Godot.Collections.Dictionary>
            {
                new() { { "offset", new Vector2(-0.5f, 0f) } },
                new() { { "offset", new Vector2(-0.5f, -0.5f) } }
            }
        },
        {
            GridShape.HexHori,
            new Godot.Collections.Array<Godot.Collections.Dictionary>
            {
                new() { { "offset", new Vector2(0f, -3f / 8f) } },
                new() { { "offset", new Vector2(-0.5f, -3f / 8f) } }
            }
        },
        {
            GridShape.HexVert,
            new Godot.Collections.Array<Godot.Collections.Dictionary>
            {
                new() { { "offset", new Vector2(-3f / 8f, 0f) } },
                new() { { "offset", new Vector2(-3f / 8f, -0.5f) } }
            }
        }
    };

    // === EXPORT ===
    [Export]
    public TileMapDual World;

    public TerrainDual Terrain;
    public TileCache CachedCells = new();
    private TileSetWatcher _tilesetWatcher;

    // === STATIC FUNCTION ===
    public static GridShape TilesetGridshape(TileSet tileSet)
    {
        bool hori = tileSet.TileOffsetAxis == TileSet.TileOffsetAxisEnum.Horizontal;

        return tileSet.TileShape switch
        {
            TileSet.TileShapeEnum.Square => GridShape.Square,
            TileSet.TileShapeEnum.Isometric => GridShape.Iso,
            TileSet.TileShapeEnum.HalfOffsetSquare => hori ? GridShape.HalfOffHori : GridShape.HalfOffVert,
            TileSet.TileShapeEnum.Hexagon => hori ? GridShape.HexHori : GridShape.HexVert,
            _ => GridShape.Square
        };
    }

    // === CONSTRUCTOR (replaces _init) ===
    public Display(TileMapDual world, TileSetWatcher tilesetWatcher)
    {
        World = world;
        _tilesetWatcher = tilesetWatcher;

        Terrain = new TerrainDual(tilesetWatcher);

        // === SIGNAL CONNECTIONS → EVENTS ===
        Terrain.Changed += OnTerrainChanged;
        WorldTilesChanged += OnWorldTilesChanged;

        UseParentMaterial = true;
        YSortEnabled = true;
    }

    // === UPDATE ===
    public void Update(Godot.Collections.Array<Vector2I> updated)
    {
        if (_tilesetWatcher.TileSet == null)
            return;

        UpdateProperties();

        if (updated.Count > 0)
        {
            CachedCells.Update(World, updated);
            WorldTilesChanged?.Invoke(updated);
        }
    }

    // === TERRAIN CHANGED ===
    private void OnTerrainChanged()
    {
        CachedCells.Update(World);
        DeleteLayers();

        if (_tilesetWatcher.TileSet != null)
            CreateLayers();
    }

    // === WORLD TILES CHANGED ===
    private void OnWorldTilesChanged(Godot.Collections.Array<Vector2I> changed)
    {
        foreach (Node child in GetChildren())
        {
            if (child is DisplayLayer layer)
                layer.UpdateTiles(CachedCells, changed);
        }
    }

    // === CREATE LAYERS ===
    private void CreateLayers()
    {
        var grid = Grids[_tilesetWatcher.GridShape];

        for (int i = 0; i < grid.Count; i++)
        {
            var layerConfig = grid[i];

            var layer = new DisplayLayer(
                World,
                _tilesetWatcher,
                layerConfig,
                Terrain.Layers[i]
            );

            AddChild(layer);
            layer.UpdateTilesAll(CachedCells);
        }
    }

    // === DELETE LAYERS ===
    private void DeleteLayers()
    {
        foreach (Node child in GetChildren())
        {
            child.QueueFree();
        }
    }

    // === UPDATE PROPERTIES ===
    private void UpdateProperties()
    {
        foreach (Node child in GetChildren())
        {
            if (child is DisplayLayer layer)
                layer.UpdateProperties(World);
        }
    }
}