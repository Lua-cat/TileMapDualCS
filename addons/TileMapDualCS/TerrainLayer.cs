using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TileMapDual;

[Tool]
[GlobalClass]
public partial class TerrainLayer : Resource
{
    // === CONSTANT ===
    public static readonly Dictionary<string, Variant> TileEmpty = new()
    {
        { "sid", -1 },
        { "tile", new Vector2I(-1, -1) }
    };

    // === FIELDS ===
    public List<TileSet.CellNeighbor> TerrainNeighborhood = new();
    public List<List<TileSet.CellNeighbor>> DisplayToWorldNeighborhood;
    public RandomNumberGenerator Rand = new();
    public int GlobalSeed = 707;

    // === TRIE STRUCTURE ===
    private class TrieNode
    {
        public Dictionary<int, TrieNode> Children = new();
        public List<Dictionary<string, Variant>> Mappings = null;
    }

    private TrieNode _rules = new();

    // === STATIC ===
    public static int NormalizeTerrain(int terrain)
    {
        return terrain != -1 ? terrain : 0;
    }

    // === CONSTRUCTOR ===
    public TerrainLayer(TerrainDual.NeighborhoodLayerData fields)
    {
        TerrainNeighborhood = fields.TerrainNeighborhood;
        DisplayToWorldNeighborhood = fields.DisplayToWorldNeighborhood;
        Rand = new RandomNumberGenerator();
    }

    // === APPLY RULE ===
    public Dictionary<string, Variant> ApplyRule(Godot.Collections.Array<int> terrainNeighbors, Vector2I cell)
    {
        bool isEmpty = terrainNeighbors.All(t => t == -1);
        if (isEmpty)
            return TileEmpty;

        var normalized = terrainNeighbors.Select(NormalizeTerrain).ToList();

        TrieNode node = _rules;

        foreach (int terrain in normalized)
        {
            int key = terrain;

            if (!node.Children.ContainsKey(key))
                key = 0;

            if (!node.Children.ContainsKey(key))
                return TileEmpty;

            node = node.Children[key];
        }

        if (node.Mappings == null || node.Mappings.Count == 0)
            return TileEmpty;

        // === WEIGHTED RANDOM ===
        var weights = node.Mappings
            .Select(m => (float)m["prob"])
            .ToArray();

        Rand.Seed = (ulong)(cell.ToString() + GlobalSeed.ToString()).GetHashCode();
        long index = Rand.RandWeighted(weights);

        return node.Mappings[(Index)index];
    }

    // === REGISTER TILE ===
    public void RegisterTile(TileData data, Dictionary<string, Variant> mapping)
    {
        if (data.TerrainSet != 0)
            return;

        var terrainNeighbors = TerrainNeighborhood
            .Select(n => (int)data.GetTerrainPeeringBit((TileSet.CellNeighbor)(int)n))
            .ToList();

        // Skip invalid
        if (terrainNeighbors.Any(n => n == -1))
        {
            if (terrainNeighbors.Any(n => n != -1))
            {
                GD.PushWarning(
                    $"Invalid Tile Neighborhood at {mapping}\n" +
                    $"Expected neighborhood: {string.Join(",", TerrainNeighborhood)}"
                );
            }
            return;
        }

        mapping["prob"] = data.Probability;

        RegisterRule(terrainNeighbors, mapping);
    }

    // === REGISTER RULE ===
    private void RegisterRule(List<int> terrainNeighbors, Dictionary<string, Variant> mapping)
    {
        TrieNode node = _rules;

        foreach (int terrain in terrainNeighbors)
        {
            if (!node.Children.ContainsKey(terrain))
                node.Children[terrain] = new TrieNode();

            node = node.Children[terrain];
        }

        if (node.Mappings == null)
            node.Mappings = new List<Dictionary<string, Variant>>();

        node.Mappings.Add(mapping);
    }

    // === DEBUG HELPER ===
    public Dictionary<string, Variant> NeighborsToDict(List<int> terrainNeighbors)
    {
        var keys = new List<string>();

        foreach (TileSet.CellNeighbor n in TerrainNeighborhood)
        {
            keys.Add(Util.NeighborName(n));
        }

        var values = new List<Variant>();
        foreach (var v in terrainNeighbors)
        {
            values.Add(v); // implicit int → Variant
        }

        return Util.ArraysToDict<string, Variant>(keys, values);
    }
}