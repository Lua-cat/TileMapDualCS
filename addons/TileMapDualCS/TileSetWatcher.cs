using Godot;
using System;
using System.Collections.Generic;

namespace TileMapDual;

[Tool]
[GlobalClass]
public partial class TileSetWatcher : Resource
{
    // === EVENTS (signals) ===
    public event Action TilesetDeleted;
    public event Action TilesetCreated;
    public event Action TilesetResized;
    public event Action TilesetReshaped;
    public event Action<int, TileSetAtlasSource> AtlasAdded;
    public event Action<int, TileSetAtlasSource> AtlasAutotiled;
    public event Action TerrainsChanged;

    // === STATE ===
    public TileSet TileSet;
    public Vector2I TileSize;
    public Display.GridShape GridShape;

    private bool _flagTilesetDeleted = false;
    private bool _flagTilesetCreated = false;
    private bool _flagTilesetResized = false;
    private bool _flagTilesetReshaped = false;
    private bool _flagAtlasAdded = false;
    private bool _flagTerrainsChanged = false;
    public void FlagTerrainsChanged()=> _flagTerrainsChanged = true;
    private bool _flagTilesetChanged = false;

    private int _cachedSourceCount = 0;
    private Dictionary<int, AtlasWatcher> _cachedSids = new();

    // === CONSTRUCTOR ===
    public TileSetWatcher(TileSet tileSet)
    {
        AtlasAdded += OnAtlasAdded;
        Update(tileSet);
    }

    // === UPDATE ===
    public void Update(TileSet tileSet)
    {
        CheckTileSet(tileSet);
        CheckFlags();
    }

    // === FLAG PROCESSING ===
    private void CheckFlags()
    {
        if (_flagTilesetChanged)
        {
            _flagTilesetChanged = false;
            UpdateTileset();
        }

        if (_flagTilesetDeleted)
        {
            _flagTilesetDeleted = false;
            _flagTilesetReshaped = true;
            TilesetDeleted?.Invoke();
        }

        if (_flagTilesetCreated)
        {
            _flagTilesetCreated = false;
            _flagTilesetReshaped = true;
            TilesetCreated?.Invoke();
        }

        if (_flagTilesetResized)
        {
            _flagTilesetResized = false;
            TilesetResized?.Invoke();
        }

        if (_flagTilesetReshaped)
        {
            _flagTilesetReshaped = false;
            _flagTerrainsChanged = true;
            TilesetReshaped?.Invoke();
        }

        if (_flagAtlasAdded)
        {
            _flagAtlasAdded = false;
            _flagTerrainsChanged = true;
        }

        if (_flagTerrainsChanged)
        {
            _flagTerrainsChanged = false;
            TerrainsChanged?.Invoke();
        }
    }

    // === TILESET CHANGE DETECTION ===
    private void CheckTileSet(TileSet tileSet)
    {
        if (tileSet == TileSet)
            return;

        if (TileSet != null)
        {
            TileSet.Changed -= OnTilesetChanged;
            _cachedSourceCount = 0;
            _cachedSids.Clear();
            _flagTilesetDeleted = true;
        }

        TileSet = tileSet;

        if (TileSet != null)
        {
            TileSet.Changed += OnTilesetChanged;
            TileSet.EmitChanged(); // force refresh
            _flagTilesetCreated = true;
        }

        EmitChanged();
    }

    private void OnAtlasAdded(int sourceId, TileSetAtlasSource atlas)
    {
        _flagAtlasAdded = true;
    }

    private void OnTilesetChanged()
    {
        _flagTilesetChanged = true;
    }

    // === TILESET UPDATE ===
    private void UpdateTileset()
    {
        var tileSize = TileSet.TileSize;

        if (TileSize != tileSize)
        {
            TileSize = tileSize;
            _flagTilesetResized = true;
        }

        var gridShape = Display.TilesetGridshape(TileSet);

        if (GridShape != gridShape)
        {
            GridShape = gridShape;
            _flagTilesetReshaped = true;
        }

        UpdateTilesetAtlases();
    }

    // === ATLAS TRACKING ===
    private void UpdateTilesetAtlases()
    {
        int sourceCount = TileSet.GetSourceCount();

        if (_cachedSourceCount == sourceCount)
            return;

        _cachedSourceCount = sourceCount;

        var sids = new Dictionary<int, AtlasWatcher>();

        for (int i = 0; i < sourceCount; i++)
        {
            int sid = TileSet.GetSourceId(i);

            if (_cachedSids.ContainsKey(sid))
            {
                sids[sid] = _cachedSids[sid];
                continue;
            }

            var source = TileSet.GetSource(sid);

            if (source is not TileSetAtlasSource atlas)
            {
                GD.PushWarning(
                    $"Non-Atlas TileSet found at index {i}, source id {sid}. " +
                    "Dual Grids only support Atlas TileSets."
                );

                sids[sid] = null;
                continue;
            }

            sids[sid] = new AtlasWatcher(this, sid, atlas);

            AtlasAdded?.Invoke(sid, atlas);
        }

        _flagTerrainsChanged = true;
        _cachedSids = sids;
    }

    public void InvokeAtlasAutotiled(int number, TileSetAtlasSource tileSetAtlasSource) => AtlasAutotiled?.Invoke(number, tileSetAtlasSource);
}