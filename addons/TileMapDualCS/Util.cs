using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TileMapDual;

[Tool]
public static class Util
{
    // === ARRAYS → DICTIONARY ===
    public static Dictionary<TKey, TValue> ArraysToDict<TKey, TValue>(
        IList<TKey> keys,
        IList<TValue> values
    )
    {
        var dict = new Dictionary<TKey, TValue>();

        int count = Math.Min(keys.Count, values.Count);

        for (int i = 0; i < count; i++)
        {
            dict[keys[i]] = values[i];
        }

        return dict;
    }

    // === TRANSPOSE VECTOR ===
    public static Vector2I TransposeVec(Vector2I v)
    {
        return new Vector2I(v.Y, v.X);
    }

    // === REVERSE NEIGHBOR ===
    public static TileSet.CellNeighbor ReverseNeighbor(TileSet.CellNeighbor neighbor)
    {
        return (TileSet.CellNeighbor)(((int)neighbor + 8) % 16);
    }

    // === NEIGHBOR NAME ===
    public static string NeighborName(TileSet.CellNeighbor neighbor)
    {
        string[] directions = { "E", "SE", "S", "SW", "W", "NW", "N", "NE" };
        return directions[((int)neighbor) >> 1];
    }

    // === NEIGHBORHOOD STRING ===
    public static string NeighborhoodStr(Godot.Collections.Array<int> neighborhood)
    {
        var neighbors = ArrayOf(-1, 16);

        for (int i = 0; i < neighborhood.Count; i++)
        {
            neighbors[neighborhood[i]] = i;
        }

        string Get(TileSet.CellNeighbor neighbor)
        {
            int terrain = neighbors[(int)neighbor];
            return terrain == -1 ? "-" : terrain.ToString();
        }

        string nw = Get(TileSet.CellNeighbor.TopLeftCorner);
        string n  = Get(TileSet.CellNeighbor.TopCorner);
        string ne = Get(TileSet.CellNeighbor.TopRightCorner);
        string w  = Get(TileSet.CellNeighbor.LeftCorner);
        string e  = Get(TileSet.CellNeighbor.RightCorner);
        string sw = Get(TileSet.CellNeighbor.BottomLeftCorner);
        string s  = Get(TileSet.CellNeighbor.BottomCorner);
        string se = Get(TileSet.CellNeighbor.BottomRightCorner);

        return
            $"{nw,2} {n,2} {ne,2}\n" +
            $"{w,2}  C {e,2}\n" +
            $"{sw,2} {s,2} {se,2}\n";
    }

    // === ARRAY OF ===
    public static List<T> ArrayOf<T>(T value, int size)
    {
        var list = new List<T>(size);

        for (int i = 0; i < size; i++)
        {
            list.Add(value);
        }

        return list;
    }
    
    public static Godot.Collections.Array<T> ToGodotArray<[MustBeVariant] T>(IEnumerable<T> source)
    {
        var arr = new Godot.Collections.Array<T>();

        foreach (var item in source)
            arr.Add(item);

        return arr;
    }
    public static TileSet.CellNeighbor ToNeighbor(Variant v)
    {
        return (TileSet.CellNeighbor)(int)v;
    }
    public static TileSet.CellNeighbor ToNeighbor(int v)
    {
        return (TileSet.CellNeighbor)v;
    }
}