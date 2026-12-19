using System.Text;

namespace IconArt;

/// <summary>Constructor mÃ­nimo de SVG. Todas las cifras salen con cultura invariante (ver Program).</summary>
public sealed class Svg
{
    private readonly StringBuilder sb = new();

    public const string Line = "#5e4a6e";

    public Svg Raw(string s)
    {
        sb.Append(s).Append('\n');
        return this;
    }

    public void Path(string d, string fill, string? stroke = Line, double sw = 4, string extra = "")
        => Raw($"<path d=\"{d}\" fill=\"{fill}\"{StrokeAttr(stroke, sw)} stroke-linejoin=\"round\" stroke-linecap=\"round\" {extra}/>");

    public void Ellipse(double cx, double cy, double rx, double ry, string fill, string? stroke = Line, double sw = 4, string extra = "")
        => Raw($"<ellipse cx=\"{N(cx)}\" cy=\"{N(cy)}\" rx=\"{N(rx)}\" ry=\"{N(ry)}\" fill=\"{fill}\"{StrokeAttr(stroke, sw)} {extra}/>");

    public void Circle(double cx, double cy, double r, string fill, string? stroke = Line, double sw = 4, string extra = "")
        => Ellipse(cx, cy, r, r, fill, stroke, sw, extra);

    public void Stroke(string d, string color, double sw, string extra = "")
        => Raw($"<path d=\"{d}\" fill=\"none\" stroke=\"{color}\" stroke-width=\"{N(sw)}\" stroke-linecap=\"round\" stroke-linejoin=\"round\" {extra}/>");

    /// <summary>Extremidad redondeada con contorno: dos trazos superpuestos.</summary>
    public void Limb(double x1, double y1, double x2, double y2, double width, string fill, string outline = Line)
    {
        var d = $"M{N(x1)},{N(y1)} L{N(x2)},{N(y2)}";
        Stroke(d, outline, width + 8);
        Stroke(d, fill, width);
    }

    public void Text(double x, double y, string text, double size, string fill, string anchor = "middle", string weight = "bold", string family = "Georgia, 'Times New Roman', serif", string extra = "")
        => Raw($"<text x=\"{N(x)}\" y=\"{N(y)}\" font-family=\"{family}\" font-size=\"{N(size)}\" font-weight=\"{weight}\" text-anchor=\"{anchor}\" fill=\"{fill}\" {extra}>{text}</text>");

    public void Group(string transform, Action body, string extra = "")
    {
        Raw($"<g transform=\"{transform}\" {extra}>");
        body();
        Raw("</g>");
    }

    public override string ToString() => sb.ToString();

    public static string N(double v) => Math.Round(v, 2).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string StrokeAttr(string? stroke, double sw)
        => stroke == null ? string.Empty : $" stroke=\"{stroke}\" stroke-width=\"{N(sw)}\"";

    /// <summary>Elipse con borde de pelo esponjoso: una protuberancia por segmento.</summary>
    public static string Fluffy(double cx, double cy, double rx, double ry, int bumps, double bump = 0.12, double phase = 0)
    {
        var sb = new StringBuilder();
        for (var i = 0; i <= bumps; i++)
        {
            var a = phase + (i * 2 * Math.PI / bumps);
            var px = cx + (rx * Math.Cos(a));
            var py = cy + (ry * Math.Sin(a));
            if (i == 0)
            {
                sb.Append($"M{N(px)},{N(py)} ");
                continue;
            }

            var am = a - (Math.PI / bumps);
            var k = 1 + bump;
            var qx = cx + (rx * k * Math.Cos(am));
            var qy = cy + (ry * k * Math.Sin(am));
            sb.Append($"Q{N(qx)},{N(qy)} {N(px)},{N(py)} ");
        }

        return sb.Append('Z').ToString();
    }

    /// <summary>Punto a distancia len desde (x,y) en Ã¡ngulo deg medido desde "abajo"; side = -1 refleja.</summary>
    public static (double X, double Y) Polar(double x, double y, double deg, double len, int side = 1)
    {
        var a = deg * Math.PI / 180;
        return (x + (side * Math.Sin(a) * len), y + (Math.Cos(a) * len));
    }
}

