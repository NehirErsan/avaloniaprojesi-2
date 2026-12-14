using System.Collections.Generic;
using Avalonia.Media;

namespace AvaloniaProjesi.Models;

// Her kategorinin sabit bir rengi var (iki modda da okunur, az doygun tonlar)
public static class CategoryColors
{
    private static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
    {
        { "Eğlence", "#D9706A" },
        { "Müzik", "#5BA98A" },
        { "Yazılım", "#7280CF" },
        { "Bulut Depolama", "#5A9CC9" },
        { "Spor", "#D9A04F" },
        { "Fatura", "#948676" },
        { "Eğitim", "#A287C9" },
        { "Diğer", "#808A9B" }
    };

    public static IBrush Get(string category)
    {
        if (Colors.TryGetValue(category, out string? hex))
            return new SolidColorBrush(Color.Parse(hex));

        return new SolidColorBrush(Color.Parse("#808A9B"));
    }
}
