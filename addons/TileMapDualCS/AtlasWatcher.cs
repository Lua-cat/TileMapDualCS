using Godot;
using System;
using System.Collections.Generic;

namespace TileMapDual;

[Tool]
[GlobalClass]
public partial class AtlasWatcher : GodotObject
{
    // === CONST ===
    public const int UndoLimit = 1024;

    // === STATIC CACHE ===
    private static List<ulong> _registeredAtlases = new();

    // === FIELDS ===
    private TileSetWatcher _parent;
    private int _sid;
    private TileSetAtlasSource _atlas;

    // === CONSTRUCTOR ===
    public AtlasWatcher(TileSetWatcher parent, int sid, TileSetAtlasSource atlas)
    {
        _parent = parent;
        _sid = sid;
        _atlas = atlas;

        _atlas.Changed += OnAtlasChanged;

        ulong id = _atlas.GetInstanceId();

        // Prevent autogen on redo
        if (AtlasIsEmpty() && !_registeredAtlases.Contains(id))
        {
            _registeredAtlases.Add(id);

            if (_registeredAtlases.Count > UndoLimit)
                _registeredAtlases.RemoveAt(0);

            // CONNECT_ONE_SHOT equivalent
            void DetectOnce()
            {
                _atlas.Changed -= DetectOnce;
                DetectAutogen();
            }

            _atlas.Changed += DetectOnce;
        }
    }

    // === EMPTY CHECK ===
    private bool AtlasIsEmpty()
    {
        return _atlas.GetTilesCount() == 0;
    }

    // === OPACITY CHECK ===
    private bool IsOpaqueTile(Image image, Vector2I tile, float threshold = 0.1f)
    {
        var region = new Rect2I(
            tile * _atlas.TextureRegionSize,
            _atlas.TextureRegionSize
        );

        var sprite = image.GetRegion(region);

        if (sprite.IsInvisible())
            return false;

        for (int y = region.Position.Y; y < region.End.Y; y++)
        {
            for (int x = region.Position.X; x < region.End.X; x++)
            {
                if (image.GetPixel(x, y).A > threshold)
                    return true;
            }
        }

        return false;
    }

    // === AUTOGEN DETECTION ===
    private void DetectAutogen()
    {
        Vector2I size = (Vector2I)_atlas.Texture.GetSize() / _atlas.TextureRegionSize;
        Image image = _atlas.Texture.GetImage();

        for (int y = 0; y < size.Y; y++)
        {
            for (int x = 0; x < size.X; x++)
            {
                var tile = new Vector2I(x, y);

                if (_atlas.HasTile(tile) != IsOpaqueTile(image, tile))
                    return;
            }
        }

        _parent.InvokeAtlasAutotiled(_sid, _atlas);
    }

    // === CHANGE HOOK ===
    private void OnAtlasChanged()
    {
        // Direct flag access (same as GDScript)
        _parent.FlagTerrainsChanged();
    }
}