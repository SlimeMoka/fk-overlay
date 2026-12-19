using System.Globalization;
using System.Text;
using IconArt;
using SkiaSharp;
using Svg.Skia;

// Uso: dotnet run -- <carpeta de salida>
// Escribe icon.svg, icon.png (512x512) y preview.png (el icono a varios tamaños).
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var outDir = Path.GetFullPath(args.Length > 0 ? args[0] : "out");
Directory.CreateDirectory(outDir);

var svgPath = Path.Combine(outDir, "icon.svg");
File.WriteAllText(svgPath, Icon.Build(), new UTF8Encoding(false));

using (var svg = new SKSvg())
{
    if (svg.Load(svgPath) == null)
        throw new InvalidOperationException("No se pudo cargar el icono");
    svg.Save(Path.Combine(outDir, "icon.png"), SKColors.Transparent, SKEncodedImageFormat.Png, 100, 1f, 1f);
}

// Vista previa: grande y a los tamaños a los que lo muestra Dalamud.
using (var icon = SKBitmap.Decode(Path.Combine(outDir, "icon.png")))
using (var sheet = new SKBitmap(512 + 128 + 64 + 40 + 60, 512 + 24))
using (var canvas = new SKCanvas(sheet))
{
    canvas.Clear(new SKColor(32, 32, 36));
    var x = 12f;
    foreach (var size in new[] { 512, 128, 64, 40 })
    {
        using var scaled = icon.Resize(new SKImageInfo(size, size), new SKSamplingOptions(SKCubicResampler.Mitchell));
        canvas.DrawBitmap(scaled, x, 12);
        x += size + 12;
    }

    using var data = sheet.Encode(SKEncodedImageFormat.Png, 100);
    File.WriteAllBytes(Path.Combine(outDir, "preview.png"), data.ToArray());
}

Console.WriteLine($"Icono en {outDir}");
