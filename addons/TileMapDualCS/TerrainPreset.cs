namespace TileMapDual;

using Godot;
using System;
using System.Collections.Generic;

[Tool]
[GlobalClass]
public partial class TerrainPreset : Resource
{
    public static TerrainPreset Singleton { get; } = new TerrainPreset();

    private TerrainPreset() { } // 🔒 prevent external creation
    
    // ========================
    // ENUMS
    // ========================

    public enum Topology
    {
        Square,
        Triangle
    }

    // ========================
    // DATA
    // ========================

    public static readonly Dictionary<TerrainDual.Neighborhood, Topology> NeighborhoodToTopologies
        = new()
    {
        { TerrainDual.Neighborhood.Square, Topology.Square },
        { TerrainDual.Neighborhood.Isometric, Topology.Square },
        { TerrainDual.Neighborhood.TriangleHorizontal, Topology.Triangle },
        { TerrainDual.Neighborhood.TriangleVertical, Topology.Triangle },
    };

    public partial class Preset : Resource
    {
        public Vector2I Size;
        public Vector2I Bg;
        public Vector2I Fg;
        public List<List<Vector2I>> Layers = new();
    }

    public static readonly Dictionary<Topology, Dictionary<string, Preset>> Presets
        = new()
    {
        {
            Topology.Square,
            new()
            {
                {
                    "Standard",
                    new Preset
                    {
                        Size = new Vector2I(4,4),
                        Bg = new Vector2I(0,3),
                        Fg = new Vector2I(2,1),
                        Layers = new()
                        {
                            new()
                            {
                                new(0,3), new(3,3), new(0,2), new(1,2),
                                new(0,0), new(3,2), new(2,3), new(3,1),
                                new(1,3), new(0,1), new(1,0), new(2,2),
                                new(3,0), new(2,0), new(1,1), new(2,1),
                            }
                        }
                    }
                }
            }
        },
        {
            Topology.Triangle,
            new()
            {
                {
                    "Standard",
                    new Preset
                    {
                        Size = new Vector2I(4,4),
                        Bg = new Vector2I(0,0),
                        Fg = new Vector2I(0,2),
                        Layers = new()
                        {
                            new()
                            {
                                new(0,1), new(2,3), new(3,1), new(1,3),
                                new(1,1), new(3,3), new(2,1), new(0,3),
                            },
                            new()
                            {
                                new(0,0), new(2,2), new(3,0), new(1,2),
                                new(1,0), new(3,2), new(2,0), new(0,2),
                            }
                        }
                    }
                }
            }
        }
    };

    // ========================
    // PRESET LOGIC
    // ========================

    public Preset NeighborhoodPreset(
        TerrainDual.Neighborhood neighborhood,
        string presetName = "Standard")
    {
        var topology = NeighborhoodToTopologies[neighborhood];

        if (!Presets[topology].TryGetValue(presetName, out var preset))
        {
            return new Preset
            {
                Size = Vector2I.One,
                Layers = new()
            };
        }

        var copy = DeepCopyPreset(preset);

        if (neighborhood == TerrainDual.Neighborhood.TriangleVertical)
        {
            copy.Size = Util.TransposeVec(copy.Size);
            copy.Fg = Util.TransposeVec(copy.Fg);
            copy.Bg = Util.TransposeVec(copy.Bg);

            foreach (var seq in copy.Layers)
                for (int i = 0; i < seq.Count; i++)
                    seq[i] = Util.TransposeVec(seq[i]);
        }

        return copy;
    }

    private Preset DeepCopyPreset(Preset p)
    {
        var copy = new Preset
        {
            Size = p.Size,
            Bg = p.Bg,
            Fg = p.Fg,
            Layers = new()
        };

        foreach (var layer in p.Layers)
            copy.Layers.Add(new List<Vector2I>(layer));

        return copy;
    }

    // ========================
    // MAIN ENTRY
    // ========================

    public void WriteDefaultPreset(
        EditorUndoRedoManager urm,
        TileSet tileSet,
        TileSetAtlasSource atlas)
    {
        var neighborhood = TerrainDual.TilesetNeighborhood(tileSet);

        int terrain = NewTerrain(urm, tileSet, atlas.Texture.ResourcePath.GetFile());

        WritePreset(urm, atlas, neighborhood, terrain);
    }

    // ========================
    // TERRAIN INIT
    // ========================

    public void InitTerrains(EditorUndoRedoManager urm, TileSet tileSet)
    {
        urm.AddDoMethod(this, nameof(DoInitTerrains), tileSet);
        urm.AddUndoMethod(this, nameof(UndoInitTerrains), tileSet);
    }

    private void DoInitTerrains(TileSet tileSet)
    {
        tileSet.AddTerrainSet();
        tileSet.SetTerrainSetMode(0, TileSet.TerrainMode.Corners);
        tileSet.AddTerrain(0);
        tileSet.SetTerrainName(0, 0, "<any>");
        tileSet.SetTerrainColor(0, 0, Colors.Violet);
    }

    private void UndoInitTerrains(TileSet tileSet)
    {
        tileSet.RemoveTerrainSet(0);
    }

    // ========================
    // NEW TERRAIN
    // ========================

    public int NewTerrain(EditorUndoRedoManager urm, TileSet tileSet, string terrainName)
    {
        int terrain;

        if (tileSet.GetTerrainSetsCount() == 0)
        {
            InitTerrains(urm, tileSet);
            terrain = 1;
        }
        else
        {
            terrain = tileSet.GetTerrainsCount(0);
        }

        urm.AddDoMethod(this, nameof(DoNewTerrain), tileSet, terrainName);
        urm.AddUndoMethod(this, nameof(UndoNewTerrain), tileSet);

        return terrain;
    }

    private void DoNewTerrain(TileSet tileSet, string terrainName)
    {
        tileSet.AddTerrain(0);
        int terrain = tileSet.GetTerrainsCount(0) - 1;
        tileSet.SetTerrainName(0, terrain, $"FG -{terrainName}");
    }

    private void UndoNewTerrain(TileSet tileSet)
    {
        int terrain = tileSet.GetTerrainsCount(0) - 1;
        tileSet.RemoveTerrain(0, terrain);
    }

    // ========================
    // WRITE PRESET
    // ========================

    public void WritePreset(
        EditorUndoRedoManager urm,
        TileSetAtlasSource atlas,
        TerrainDual.Neighborhood neighborhood,
        int fg,
        int bg = 0,
        Preset preset = null)
    {
        preset ??= NeighborhoodPreset(neighborhood);

        ClearAndDivideAtlas(urm, atlas, preset.Size);

        urm.AddDoMethod(this, nameof(DoWritePreset), atlas, (int)neighborhood, fg, bg, preset);
    }

    private void DoWritePreset(
        TileSetAtlasSource atlas,
        TerrainDual.Neighborhood neighborhood,
        int fg,
        int bg,
        Preset preset)
    {
        var layers = TerrainDual.NeighborhoodLayers[neighborhood];

        for (int j = 0; j < layers.Count; j++)
        {
            var terrainNeighborhood = layers[j].TerrainNeighborhood;
            var sequence = preset.Layers[j];

            for (int i = 0; i < sequence.Count; i++)
            {
                var tile = sequence[i];

                atlas.CreateTile(tile);
                var data = atlas.GetTileData(tile, 0);
                data.TerrainSet = 0;

                int mask = i;

                foreach (var neighbor in terrainNeighborhood)
                {
                    data.SetTerrainPeeringBit(
                        neighbor,
                        ((mask & 1) == 1) ? fg : bg
                    );
                    mask >>= 1;
                }
            }
        }

        atlas.GetTileData(preset.Bg, 0).Terrain = bg;
        atlas.GetTileData(preset.Fg, 0).Terrain = fg;
    }

    // ========================
    // ATLAS OPS
    // ========================

    public void ClearAndDivideAtlas(
        EditorUndoRedoManager urm,
        TileSetAtlasSource atlas,
        Vector2I divisions)
    {
        ClearAndResizeAtlas(urm, atlas, atlas.Texture.GetSize() / (Vector2)divisions);
    }

    public void ClearAndResizeAtlas(
        EditorUndoRedoManager urm,
        TileSetAtlasSource atlas,
        Vector2 size)
    {
        var data = SaveAtlasData(atlas);

        urm.AddDoMethod(this, nameof(DoClearAndResizeAtlas), atlas, size);
        urm.AddUndoMethod(this, nameof(LoadAtlasData), atlas, Variant.From(data));
    }

    private void DoClearAndResizeAtlas(TileSetAtlasSource atlas, Vector2 size)
    {
        atlas.TextureRegionSize = (Vector2I)(atlas.Texture.GetSize() + Vector2.One);
        atlas.ClearTilesOutsideTexture();
        atlas.TextureRegionSize = (Vector2I)size;
    }

    private Dictionary<string, Variant> SaveAtlasData(TileSetAtlasSource atlas)
    {
        return new()
        {
            { "size_sprite", atlas.TextureRegionSize }
        };
    }

    private void LoadAtlasData(TileSetAtlasSource atlas, Dictionary<string, Variant> data)
    {
        DoClearAndResizeAtlas(atlas, (Vector2)data["size_sprite"]);
    }
}