using Godot;
using System;
using System.Collections.Generic;

namespace TileMapDual;

[Tool]
[GlobalClass]
public partial class TileCache : Resource
{
    // === STRONGLY TYPED DATA ===
    public struct TileInfo
    {
        public int Sid;
        public Vector2I Tile;
        public int Terrain;

        public TileInfo(int sid, Vector2I tile, int terrain)
        {
            Sid = sid;
            Tile = tile;
            Terrain = terrain;
        }
    }

    // === CACHE ===
    public Dictionary<Vector2I, TileInfo> Cells = new();

    // === UPDATE ===
    public void Update(TileMapLayer world, Godot.Collections.Array<Vector2I> edited = null)
    {
        var tileSet = world.TileSet;

        if (tileSet == null)
        {
            GD.PushError("Attempted to update TileCache while tile set was null");
            return;
        }

        // Default param equivalent
        if (edited == null)
        {
            edited = new Godot.Collections.Array<Vector2I>(Cells.Keys);
        }

        foreach (Vector2I cell in edited)
        {
            int sid = world.GetCellSourceId(cell);

            // Empty cell
            if (sid == -1)
            {
                Cells.Remove(cell);
                continue;
            }

            if (!tileSet.HasSource(sid))
                continue;

            var src = tileSet.GetSource(sid);
            Vector2I tile = world.GetCellAtlasCoords(cell);

            if (!src.HasTile(tile))
                continue;

            var data = world.GetCellTileData(cell);
            if (data == null)
                continue;

            // Invalid terrain → revert
            if (data.Terrain == -1 || data.TerrainSet != 0)
            {
                if (!Cells.ContainsKey(cell))
                {
                    world.EraseCell(cell);
                    continue;
                }

                var cached = Cells[cell];

                sid = cached.Sid;
                tile = cached.Tile;

                world.SetCell(cell, sid, tile);
                data = world.GetCellTileData(cell);
            }

            Cells[cell] = new TileInfo(sid, tile, data.Terrain);
        }
    }

    // === XOR ===
    public Godot.Collections.Array<Vector2I> Xor(TileCache other)
    {
        var output = new Godot.Collections.Array<Vector2I>();

        foreach (var kv in Cells)
        {
            var key = kv.Key;

            if (!other.Cells.ContainsKey(key) ||
                kv.Value.Terrain != other.Cells[key].Terrain)
            {
                output.Add(key);
            }
        }

        foreach (var key in other.Cells.Keys)
        {
            if (!Cells.ContainsKey(key))
            {
                output.Add(key);
            }
        }

        return output;
    }

    // === GET TERRAIN ===
    public int GetTerrainAt(Vector2I cell)
    {
        if (!Cells.ContainsKey(cell))
            return -1;

        return Cells[cell].Terrain;
    }
}