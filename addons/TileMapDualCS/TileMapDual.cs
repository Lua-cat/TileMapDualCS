using System;
using Godot;

namespace TileMapDual;

[Tool]
[GlobalClass]
[Icon("tile_map_dual.svg")]
public partial class TileMapDual : TileMapLayer
{
    public static Action<int, TileSetAtlasSource, TileSet> Autotile;
    public static Action<string, string> Popup;

    [Export(PropertyHint.Range, "0,0.1,0.05")]
    public double RefreshTime = 0.02;

    [Export(PropertyHint.ResourceType, "ShaderMaterial, CanvasItemMaterial")]
    private Material _displayMaterial;

    public Material DisplayMaterial
    {
        get => _displayMaterial;
        set
        {
            _displayMaterial = value;
            EmitSignal(TileMapLayer.SignalName.Changed);
        }
    }

    public Material GhostMaterial = GD.Load<Material>("res://addons/TileMapDual/ghost_material.tres");

    public TileSetWatcher TilesetWatcher;
    public Display Display;

    public bool? CachedUseParentMaterial = null;
    public double Timer = 0.0;

    public override async void _Ready()
    {
        TilesetWatcher = new TileSetWatcher(TileSet);
        Display = new Display(this, TilesetWatcher);
        AddChild(Display);

        MakeSelfInvisible(true);

        if (Engine.IsEditorHint())
        {
            TilesetWatcher.AtlasAutotiled += AtlasAutotiled;
            SetProcess(true);
        }
        else
        {
            Changed += ChangedHandler;
            SetProcess(false);
        }

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        ChangedHandler();
    }

    public override void _Process(double delta)
    {
        if (RefreshTime < 0.0)
            return;

        if (Timer > 0)
        {
            Timer -= delta;
            return;
        }

        Timer = RefreshTime;
        CallDeferred(nameof(ChangedHandler));
    }

    public void DrawCell(Vector2I cell, int terrain = 1)
    {
        var terrains = Display.Terrain.Terrains;

        if (!terrains.ContainsKey(terrain))
        {
            EraseCell(cell);
            EmitSignal(TileMapLayer.SignalName.Changed);
            return;
        }

        var tileToUse = terrains[terrain];
        int sid = (int)tileToUse["sid"];
        Vector2I tile = (Vector2I)tileToUse["tile"];

        SetCell(cell, sid, tile);
        EmitSignal(TileMapLayer.SignalName.Changed);
    }

    public int GetCell(Vector2I cell)
    {
        return GetCellTileData(cell).Terrain;
    }

    private void AtlasAutotiled(int sourceId, TileSetAtlasSource atlas)
    {
        Autotile?.Invoke(sourceId, atlas, TileSet);
    }

    private void MakeSelfInvisible(bool startup = false)
    {
        if (Material != GhostMaterial)
        {
            if (!startup && Engine.IsEditorHint())
            {
                Popup?.Invoke(
                    "Warning! Direct material edit detected.",
                    "Don't manually edit the real material in the editor!"
                );
            }
            else
            {
                DisplayMaterial = Material;
            }

            Material = GhostMaterial;
        }

        if (
            Engine.IsEditorHint() &&
            UseParentMaterial != CachedUseParentMaterial &&
            CachedUseParentMaterial == false
        )
        {
            Popup?.Invoke(
                "Warning: Using Parent Material.",
                "Parent material overrides TileMapDual materials."
            );
        }

        CachedUseParentMaterial = UseParentMaterial;
    }

    private static bool GodotIsBelow44()
    {
        var version = Engine.GetVersionInfo();
        var major = (int)version["major"];
        var minor = (int)version["minor"];

        return (major < 4) || (major == 4 && minor < 4);
    }

    private void ChangedHandler()
    {
        TilesetWatcher.Update(TileSet);

        var updatedCells = new Godot.Collections.Array<Vector2I>();

        if (GodotIsBelow44() && TileSet != null)
        {
            var currentCells = new TileCache();
            currentCells.Update(this, GetUsedCells());

            updatedCells = currentCells.Xor(Display.CachedCells);
        }

        Display.Update(updatedCells);
        MakeSelfInvisible();
    }

    public void UpdateCells(Godot.Collections.Array<Vector2I> coords, bool forcedCleanup)
    {
        if (IsInstanceValid(Display))
        {
            Display.Update(coords);
        }
    }
}