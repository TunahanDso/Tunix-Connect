using System.Windows;
using System.Windows.Media;

namespace Tunix.Connect.Desktop;

internal static class ThemeManager
{
    public static void Apply(bool light)
    {
        var keys = new[] { "CanvasBrush","PanelBrush","TextBrush","MutedBrush","BorderBrush","ActionBrush","PrimaryBrush","ActionTextBrush","SuccessBrush","WarningBrush","BrandBrush","SignatureBrush" };
        var colors = light
            ? new[] {"#F3F6FA","#FFFFFF","#152238","#43546C","#CBD5E1","#334B70","#255FC4","#FFFFFF","#08684B","#875000","#2157AF","#A12C56"}
            : new[] {"#10151E","#182432","#E8EDF5","#AAB8CC","#344459","#294263","#255FC4","#FFFFFF","#51E5A8","#FFD18A","#91B8FF","#E7A5B9"};
        for (int i = 0; i < keys.Length; i++)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i]));
            brush.Freeze();
            Application.Current.Resources[keys[i]] = brush;
        }
    }
}
