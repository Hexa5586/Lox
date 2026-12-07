using System.Collections.Generic;
using UnityEngine;

public static class ColorCatalog
{
    private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
    {
        { "R", "红" },
        { "G", "绿" },
        { "B", "蓝" },
        { "C", "青" },
        { "M", "洋红" },
        { "Y", "黄" },
        { "W", "白" },
        { "Y+B", "浅紫" },
        { "B+Y", "浅紫" },
        { "C+B", "蔚蓝" },
        { "B+C", "蔚蓝" },
        { "G+C", "草绿" }
    };

    private static readonly Dictionary<string, string[]> Recipes = new Dictionary<string, string[]>
    {
        { "R", new[] { "R" } },
        { "G", new[] { "G" } },
        { "B", new[] { "B" } },
        { "M", new[] { "R", "B" } },
        { "C", new[] { "G", "B" } },
        { "Y", new[] { "R", "G" } },
        { "W", new[] { "R", "G", "B" } },
        { "Y+B", new[] { "Y", "B" } },
        { "B+Y", new[] { "Y", "B" } },
        { "C+B", new[] { "C", "B" } },
        { "B+C", new[] { "C", "B" } },
        { "G+C", new[] { "G", "C" } }
    };

    public static string NameOf(string colorId)
    {
        if (string.IsNullOrEmpty(colorId))
        {
            return "未知";
        }

        return Names.TryGetValue(colorId, out string name) ? name : colorId;
    }

    public static string[] RecipeOf(string colorId)
    {
        if (!string.IsNullOrEmpty(colorId) && Recipes.TryGetValue(colorId, out string[] recipe))
        {
            return recipe;
        }

        return string.IsNullOrEmpty(colorId) ? new string[0] : new[] { colorId };
    }

    public static Color DisplayColorOf(string colorId)
    {
        string paletteId = colorId == "C+B"
            ? "B+C"
            : colorId == "Y+B"
                ? "B+Y"
                : colorId;

        LightColor color = Palette.Get(paletteId);
        float max = Mathf.Max(color.R, Mathf.Max(color.G, color.B));

        if (max <= 1e-6f)
        {
            return Color.white;
        }

        return new Color(color.R / max, color.G / max, color.B / max, 1f);
    }
}
