namespace TileMapDual;

using Godot;
using System;
using System.Collections.Generic;

[Tool]
[GlobalClass]
public partial class TerrainDual : Resource
{
    // ========================
    // ENUMS
    // ========================

    public enum Neighborhood
    {
        Square,
        Isometric,
        TriangleHorizontal,
        TriangleVertical,
    }

    // ========================
    // STATIC DATA
    // ========================

    public static readonly Dictionary<Display.GridShape, Neighborhood> GridNeighborhoods
        = new()
    {
        { Display.GridShape.Square, Neighborhood.Square },
        { Display.GridShape.Iso, Neighborhood.Isometric },
        { Display.GridShape.HalfOffHori, Neighborhood.TriangleHorizontal },
        { Display.GridShape.HalfOffVert, Neighborhood.TriangleVertical },
        { Display.GridShape.HexHori, Neighborhood.TriangleHorizontal },
        { Display.GridShape.HexVert, Neighborhood.TriangleVertical },
    };

    // Helper struct instead of raw Dictionary
    public class NeighborhoodLayerData
    {
        public List<TileSet.CellNeighbor> TerrainNeighborhood = new();
        public List<List<TileSet.CellNeighbor>> DisplayToWorldNeighborhood = new();
    }

    public static readonly Dictionary<Neighborhood, List<NeighborhoodLayerData>> NeighborhoodLayers
        = new()
    {
        {
            Neighborhood.Square,
            new List<NeighborhoodLayerData>
            {
                new()
                {
                    TerrainNeighborhood = new List<TileSet.CellNeighbor>()
                    {
                        TileSet.CellNeighbor.TopLeftCorner,
                        TileSet.CellNeighbor.TopRightCorner,
                        TileSet.CellNeighbor.BottomLeftCorner,
                        TileSet.CellNeighbor.BottomRightCorner,
                    },
                    DisplayToWorldNeighborhood = new()
                    {
                        new() { TileSet.CellNeighbor.TopLeftCorner },
                        new() { TileSet.CellNeighbor.TopSide },
                        new() { TileSet.CellNeighbor.LeftSide },
                        new() { },
                    }
                }
            }
        },

        {
            Neighborhood.Isometric,
            new List<NeighborhoodLayerData>
            {
                new()
                {
                    TerrainNeighborhood = new()
                    {
                        TileSet.CellNeighbor.TopCorner,
                        TileSet.CellNeighbor.RightCorner,
                        TileSet.CellNeighbor.LeftCorner,
                        TileSet.CellNeighbor.BottomCorner,
                    },
                    DisplayToWorldNeighborhood = new()
                    {
                        new() { TileSet.CellNeighbor.TopCorner },
                        new() { TileSet.CellNeighbor.TopRightSide },
                        new() { TileSet.CellNeighbor.TopLeftSide },
                        new() { },
                    }
                }
            }
        },

        {
            Neighborhood.TriangleHorizontal,
            new List<NeighborhoodLayerData>
            {
                new()
                {
                    TerrainNeighborhood = new()
                    {
                        TileSet.CellNeighbor.BottomCorner,
                        TileSet.CellNeighbor.TopLeftCorner,
                        TileSet.CellNeighbor.TopRightCorner,
                    },
                    DisplayToWorldNeighborhood = new()
                    {
                        new(),
                        new() { TileSet.CellNeighbor.TopLeftSide },
                        new() { TileSet.CellNeighbor.TopRightSide },
                    }
                },
                new()
                {
                    TerrainNeighborhood = new()
                    {
                        TileSet.CellNeighbor.TopCorner,
                        TileSet.CellNeighbor.BottomLeftCorner,
                        TileSet.CellNeighbor.BottomRightCorner,
                    },
                    DisplayToWorldNeighborhood = new()
                    {
                        new() { TileSet.CellNeighbor.TopLeftSide },
                        new() { TileSet.CellNeighbor.LeftSide },
                        new(),
                    }
                }
            }
        },

        {
            Neighborhood.TriangleVertical,
            new List<NeighborhoodLayerData>
            {
                new()
                {
                    TerrainNeighborhood = new()
                    {
                        TileSet.CellNeighbor.RightCorner,
                        TileSet.CellNeighbor.TopLeftCorner,
                        TileSet.CellNeighbor.BottomLeftCorner,
                    },
                    DisplayToWorldNeighborhood = new()
                    {
                        new(),
                        new() { TileSet.CellNeighbor.TopLeftSide },
                        new() { TileSet.CellNeighbor.BottomLeftSide },
                    }
                },
                new()
                {
                    TerrainNeighborhood = new()
                    {
                        TileSet.CellNeighbor.LeftCorner,
                        TileSet.CellNeighbor.TopRightCorner,
                        TileSet.CellNeighbor.BottomRightCorner,
                    },
                    DisplayToWorldNeighborhood = new()
                    {
                        new() { TileSet.CellNeighbor.TopLeftSide },
                        new() { TileSet.CellNeighbor.TopSide },
                        new(),
                    }
                }
            }
        }
    };

    // ========================
    // INSTANCE DATA
    // ========================

    public Neighborhood CurrentNeighborhood { get; private set; }

    // terrain_id -> mapping
    public Dictionary<int, Dictionary<string, Variant>> Terrains = new();

    public List<TerrainLayer> Layers = new();

    private TileSetWatcher _tilesetWatcher;

    // ========================
    // STATIC HELPERS
    // ========================

    public static Neighborhood TilesetNeighborhood(TileSet tileSet)
    {
        return GridNeighborhoods[Display.TilesetGridshape(tileSet)];
    }

    // ========================
    // CONSTRUCTOR
    // ========================

    public TerrainDual(TileSetWatcher watcher)
    {
        _tilesetWatcher = watcher;

        _tilesetWatcher.TerrainsChanged += OnChanged;

        OnChanged();
    }

    public TerrainDual()
    {
    }

    // ========================
    // PIPELINE
    // ========================

    public void ReadTileset(TileSet tileSet)
    {
        Terrains.Clear();
        Layers.Clear();

        CurrentNeighborhood = Neighborhood.Square;

        if (tileSet == null)
            return;

        CurrentNeighborhood = TilesetNeighborhood(tileSet);

        foreach (var layerData in NeighborhoodLayers[CurrentNeighborhood])
        {
            Layers.Add(new TerrainLayer(layerData));
        }

        for (int i = 0; i < tileSet.GetSourceCount(); i++)
        {
            int sid = tileSet.GetSourceId(i);
            var src = tileSet.GetSource(sid);

            if (src is not TileSetAtlasSource atlas)
                continue;

            ReadAtlas(atlas, sid);
        }
    }

    public void ReadAtlas(TileSetAtlasSource atlas, int sid)
    {
        var size = atlas.GetAtlasGridSize();

        for (int y = 0; y < size.Y; y++)
        {
            for (int x = 0; x < size.X; x++)
            {
                var tile = new Vector2I(x, y);

                if (!atlas.HasTile(tile))
                    continue;

                ReadTile(atlas, sid, tile);
            }
        }
    }

    public void ReadTile(TileSetAtlasSource atlas, int sid, Vector2I tile)
    {
        var data = atlas.GetTileData(tile, 0);

        var mapping = new Dictionary<string, Variant>
        {
            { "sid", sid },
            { "tile", tile }
        };

        int terrainSet = data.TerrainSet;

        if (terrainSet != 0)
        {
            GD.PushWarning(
                $"Tile {tile} has terrain set {terrainSet}. Only terrain set 0 is supported."
            );
            return;
        }

        int terrain = data.Terrain;

        if (terrain != -1 && !Terrains.ContainsKey(terrain))
        {
            Terrains[terrain] = mapping;
        }

        for (int i = 0; i < Layers.Count; i++)
        {
            Layers[i].RegisterTile(data, mapping);
        }
    }

    // ========================
    // SIGNAL HANDLING
    // ========================

    private void OnChanged()
    {
        // Guard against null watcher or null tileset
        if (_tilesetWatcher == null)
            return;

        if (_tilesetWatcher.TileSet == null)
            return;

        ReadTileset(_tilesetWatcher.TileSet);
        EmitChanged();
    }
}