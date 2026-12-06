using System.Drawing;

namespace TaskTracker.Controls;

// Маленькие помощники для работы с цветом.
public static class ColorUtil
{
    // "#3B82F6" -> Color. Если строка неправильная — серый цвет, приложение не падает.
    public static Color FromHex(string hex)
    {
        try
        {
            return ColorTranslator.FromHtml(hex);
        }
        catch
        {
            return Color.Gray;
        }
    }

    // Color -> "#RRGGBB"
    public static string ToHex(Color color)
    {
        return "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
    }
}
