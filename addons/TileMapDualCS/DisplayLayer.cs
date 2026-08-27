using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Godot.Collections;

namespace TileMapDual;



[Tool]
[GlobalClass]
public partial class DisplayLayer : TileMapLayer
{
    public Vector2 Offset;
    private TileSetWatcher _tilesetWatcher;
    private TerrainLayer _terrain;

    // === CONSTRUCTOR ===
    public DisplayLayer(
        TileMapDual world,
        TileSetWatcher tilesetWatcher,
        Godot.Collections.Dictionary fields,
        TerrainLayer layer
    )
    {
        UpdateProperties(world);

        Offset = (Vector2)fields["offset"];
        _tilesetWatcher = tilesetWatcher;
        _terrain = layer;

        TileSet = tilesetWatcher.TileSet;

        _tilesetWatcher.TilesetResized += Reposition;

        Reposition();
    }

    // === POSITIONING ===
    public void Reposition()
    {
        Position = Offset * _tilesetWatcher.TileSize;
    }

    // === COPY PROPERTIES ===
    public void UpdateProperties(TileMapDual parent)
    {
        YSortOrigin = parent.YSortOrigin;
        XDrawOrderReversed = parent.XDrawOrderReversed;
        RenderingQuadrantSize = parent.RenderingQuadrantSize;

        CollisionEnabled = parent.CollisionEnabled;
        UseKinematicBodies = parent.UseKinematicBodies;
        CollisionVisibilityMode = parent.CollisionVisibilityMode;

        NavigationEnabled = parent.NavigationEnabled;
        NavigationVisibilityMode = parent.NavigationVisibilityMode;

        ShowBehindParent = parent.ShowBehindParent;
        TopLevel = parent.TopLevel;
        LightMask = parent.LightMask;
        VisibilityLayer = parent.VisibilityLayer;
        YSortEnabled = parent.YSortEnabled;
        Modulate = parent.Modulate;
        SelfModulate = parent.SelfModulate;

        UseParentMaterial = parent.UseParentMaterial;

        Material = parent.DisplayMaterial;
    }

    // === UPDATE ALL ===
    public void UpdateTilesAll(TileCache cache)
    {
        UpdateTiles(cache, Util.ToGodotArray(cache.Cells.Keys));
    }

    // === UPDATE PARTIAL ===
    public void UpdateTiles(TileCache cache, Array<Vector2I> updatedWorldCells)
    {
        var alreadyUpdated = new HashSet<Vector2I>();

        foreach (List<TileSet.CellNeighbor> pathRaw in _terrain.DisplayToWorldNeighborhood)
        {
            // Reverse path (map)
            var path = new Godot.Collections.Array<TileSet.CellNeighbor>(
                pathRaw.Select(p => Util.ReverseNeighbor((TileSet.CellNeighbor)p))
            );

            foreach (Vector2I worldCell in updatedWorldCells)
            {
                Vector2I displayCell = FollowPath(worldCell, path);

                if (alreadyUpdated.Add(displayCell))
                {
                    UpdateTile(cache, displayCell);
                }
            }
        }
    }

    // === UPDATE SINGLE TILE ===
    public void UpdateTile(TileCache cache, Vector2I cell)
    {
        var terrainNeighbors = new Godot.Collections.Array<int>();

        foreach (List<TileSet.CellNeighbor> pathRaw in _terrain.DisplayToWorldNeighborhood)
        {
            Vector2I result = cell;

            foreach (TileSet.CellNeighbor p in pathRaw)
            {
                var neighbor = (TileSet.CellNeighbor)(int)p;
                result = GetNeighborCell(result, neighbor);
            }

            int terrain = cache.GetTerrainAt(result);
            terrainNeighbors.Add(terrain);
        }

        var mapping = _terrain.ApplyRule(terrainNeighbors, cell);

        int sid = (int)mapping["sid"];
        Vector2I tile = (Vector2I)mapping["tile"];

        SetCell(cell, sid, tile);
    }

    // === FOLLOW PATH ===
    public Vector2I FollowPath(Vector2I cell, Godot.Collections.Array<TileSet.CellNeighbor> path)
    {
        foreach (var neighbor in path)
        {
            cell = GetNeighborCell(cell, neighbor);
        }

        return cell;
    }
}