namespace IconArt;

/// <summary>
/// Icono del plugin: busto del lalafell del autor (el mismo que el rey de Moogle
/// Blackjack) con mirada malvada de reojo y sonrisa de medio lado, sobre un fondo carmesí.
/// La cabeza se dibuja en las mismas coordenadas que en CardArt/Lalafell.cs.
/// </summary>
public static class Icon
{
    public const int Size = 512;

    private const string Skin = "#f8dcc8";
    private const string SkinShade = "#eab9a0";
    private const string Hair = "#d8733a";
    private const string HairShade = "#b0542a";
    private const string Coat = "#f6f3eb";
    private const string CoatShade = "#ddd6c8";
    private const string Trim = "#c9a85a";
    private const string Sash = "#3d5d9a";
    private const string Iris = "#3d78cf";

    /// <summary>Forma del ojo entornado (izquierdo; el derecho es su reflejo): párpado bajado hacia dentro.</summary>
    private const string EyeShape = "M-38,-196 Q-24,-205 -7,-191 Q-17,-180 -31,-185 Q-38,-189 -38,-196 Z";

    /// <summary>Desplazamiento de las pupilas hacia la derecha del espectador: mira de reojo.</summary>
    private const double Gaze = 3.5;

    public static string Build()
    {
        var s = new Svg();
        s.Raw($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{Size}\" height=\"{Size}\" viewBox=\"0 0 {Size} {Size}\">");
        Defs(s);

        s.Raw("<g clip-path=\"url(#frame)\">");
        s.Raw($"<rect width=\"{Size}\" height=\"{Size}\" fill=\"url(#bg)\"/>");
        s.Circle(256, 250, 230, "url(#glow)", null);

        s.Group("translate(256,282) scale(1.62) translate(0,222)", () =>
        {
            Bust(s);
            // Cabeza algo ladeada, como mirando por encima del hombro.
            s.Group("rotate(-7,0,-150)", () => Head(s));
        });

        s.Raw("</g>");

        // Marco dorado.
        s.Raw("<rect x=\"7\" y=\"7\" width=\"498\" height=\"498\" rx=\"92\" fill=\"none\" stroke=\"url(#rim)\" stroke-width=\"14\"/>");
        s.Raw("<rect x=\"16\" y=\"16\" width=\"480\" height=\"480\" rx=\"84\" fill=\"none\" stroke=\"#3a0c14\" stroke-width=\"3\" opacity=\"0.8\"/>");
        s.Raw("</svg>");
        return s.ToString();
    }

    private static void Defs(Svg s)
    {
        s.Raw("<defs>");
        s.Raw("<clipPath id=\"frame\"><rect x=\"7\" y=\"7\" width=\"498\" height=\"498\" rx=\"92\"/></clipPath>");
        s.Raw($"<clipPath id=\"eye\"><path d=\"{EyeShape}\"/></clipPath>");
        s.Raw("<clipPath id=\"face\"><ellipse cx=\"0\" cy=\"-206\" rx=\"60\" ry=\"52\"/></clipPath>");
        s.Raw("<radialGradient id=\"bg\" cx=\"50%\" cy=\"42%\" r=\"72%\"><stop offset=\"0\" stop-color=\"#6e1624\"/><stop offset=\"0.55\" stop-color=\"#350a14\"/><stop offset=\"1\" stop-color=\"#12040a\"/></radialGradient>");
        s.Raw("<radialGradient id=\"glow\"><stop offset=\"0\" stop-color=\"#ff4a4a\" stop-opacity=\"0.55\"/><stop offset=\"0.6\" stop-color=\"#c01c2c\" stop-opacity=\"0.18\"/><stop offset=\"1\" stop-color=\"#c01c2c\" stop-opacity=\"0\"/></radialGradient>");
        s.Raw("<linearGradient id=\"plate\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\"><stop offset=\"0\" stop-color=\"#f3dc93\"/><stop offset=\"1\" stop-color=\"#c79f4a\"/></linearGradient>");
        s.Raw("<linearGradient id=\"rim\" x1=\"0\" y1=\"0\" x2=\"1\" y2=\"1\"><stop offset=\"0\" stop-color=\"#f6dd8c\"/><stop offset=\"0.5\" stop-color=\"#b8893a\"/><stop offset=\"1\" stop-color=\"#f0cf74\"/></linearGradient>");
        s.Raw("<linearGradient id=\"shade\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\"><stop offset=\"0\" stop-color=\"#3b1035\" stop-opacity=\"0.72\"/><stop offset=\"1\" stop-color=\"#3b1035\" stop-opacity=\"0\"/></linearGradient>");
        s.Raw("</defs>");
    }

    private static void Bust(Svg s)
    {
        // Hombros y abrigo blanco.
        s.Path("M-46,-154 Q-92,-152 -106,-112 L-116,-30 L116,-30 L106,-112 Q92,-152 46,-154 Z", Coat);
        foreach (var side in new[] { -1, 1 })
        {
            s.Group($"scale({side},1)", () =>
            {
                s.Path("M-40,-154 Q-86,-150 -100,-118 Q-74,-108 -48,-124 Z", Coat);
                s.Stroke("M-96,-120 Q-72,-112 -50,-126", Trim, 3.5);
                s.Path("M-80,-144 L-66,-146 L-68,-132 L-78,-130 Z", Trim, null);
            });
        }

        // Peto dorado.
        s.Path("M-30,-148 L30,-148 Q37,-118 31,-94 Q0,-86 -31,-94 Q-37,-118 -30,-148 Z", "url(#plate)");
        s.Stroke("M0,-146 L0,-92", "#a88a48", 2.5);
        s.Stroke("M-22,-128 Q0,-120 22,-128", "#a88a48", 2.5);

        // Banda azul en diagonal y bufanda.
        s.Path("M-47,-143 L-36,-151 L62,-92 L55,-80 Z", Sash);
        s.Stroke("M-38,-142 Q8,-120 54,-90", "#a9c0e8", 2);
        s.Path("M18,-152 L44,-152 L48,-30 L22,-30 Z", "#fbf9f3");
        s.Stroke("M28,-80 Q35,-70 42,-80 M35,-90 L35,-54", "#c9b88a", 2.5);

        // Cuello de pelo.
        s.Path(Svg.Fluffy(0, -150, 56, 14, 16, 0.2), "#fdfcf8");
    }

    private static void Head(Svg s)
    {
        // Orejas puntiagudas con pendientes de calabaza.
        foreach (var side in new[] { -1, 1 })
        {
            s.Group($"scale({side},1)", () =>
            {
                s.Path("M52,-226 Q78,-236 100,-246 Q88,-214 54,-200 Z", Skin);
                s.Path("M60,-222 Q78,-230 90,-236 Q82,-218 62,-208 Z", SkinShade, null);
                s.Stroke("M66,-206 L66,-196", "#7a6a4a", 2);
                s.Circle(66, -188, 8, "#c63c22", "#3a1a14", 2.5);
                s.Path("M62,-191 L64,-187 L60,-187 Z M70,-191 L72,-187 L68,-187 Z", "#1c0d0a", null);
                s.Stroke("M61,-183 Q66,-180 71,-183", "#1c0d0a", 1.8);
                s.Stroke("M66,-196 L66,-199", "#3f7a3a", 3);
            });
        }

        // Cara.
        s.Ellipse(0, -206, 60, 52, Skin);

        // Sombra "de villano" sobre la frente.
        s.Raw("<rect x=\"-62\" y=\"-260\" width=\"124\" height=\"74\" fill=\"url(#shade)\" clip-path=\"url(#face)\"/>");

        // Mechones laterales.
        s.Path("M-58,-238 Q-68,-198 -56,-172 Q-50,-196 -42,-216 Z", Hair);
        s.Path("M58,-238 Q68,-198 56,-172 Q50,-196 42,-216 Z", Hair);

        foreach (var side in new[] { -1, 1 })
            s.Group($"scale({side},1)", () => EvilEye(s, side));

        // Mejillas, nariz y sonrisa de medio lado, con la punta de un colmillo.
        s.Ellipse(-36, -174, 12, 6, "#f48c8c", null, 0, "opacity=\"0.4\"");
        s.Ellipse(36, -174, 12, 6, "#f48c8c", null, 0, "opacity=\"0.4\"");
        s.Circle(0, -181, 1.8, "#c98a72", null);
        s.Path("M15,-171 L17.5,-164 L21,-173 Z", "#ffffff", Svg.Line, 1.4);
        s.Stroke("M-13,-168 Q1,-165 13,-169 Q21,-171 25,-177", "#6a2a2e", 3.6);
        s.Stroke("M25,-177 L27.5,-179", "#6a2a2e", 2.4);
        s.Stroke("M27,-173 Q29,-171 27,-168", "#c98a72", 1.8);

        // Flequillo en picos.
        s.Path("M-62,-244 L62,-244 L58,-224 Q52,-214 44,-226 Q38,-206 28,-222 Q20,-204 10,-222 Q0,-208 -10,-224 Q-20,-206 -30,-222 Q-40,-208 -46,-226 Q-54,-212 -60,-224 Z", Hair);
        s.Stroke("M-30,-238 Q-24,-226 -24,-218 M10,-238 Q14,-228 12,-220", HairShade, 2.5);

        // Cejas fruncidas en V, por encima del flequillo para que se lean bien.
        foreach (var side in new[] { -1, 1 })
            s.Group($"scale({side},1)", () => s.Stroke("M-45,-211 Q-28,-213 -9,-199", "#7a3418", 6.5));

        Hat(s);
    }

    /// <summary>
    /// Ojo entornado con mirada malvada: párpado caído hacia dentro, pupila pequeña y mirando de reojo.
    /// Se dibuja en coordenadas del ojo izquierdo; side = -1 en el reflejo, para que los dos miren al mismo lado.
    /// </summary>
    private static void EvilEye(Svg s, int side)
    {
        var ix = -22 + (side * Gaze);
        s.Path(EyeShape, "#ffffff", Svg.Line, 2.5);
        s.Raw("<g clip-path=\"url(#eye)\">");
        s.Circle(ix, -189, 9.5, Iris, null);
        s.Ellipse(ix, -195, 11, 6, "#24508f", null, 0, "opacity=\"0.85\"");
        s.Circle(ix, -189, 3.2, "#0c1424", null);
        s.Circle(ix - 3, -192, 1.8, "#ffffff", null);
        s.Raw("</g>");
        // Párpado superior grueso.
        s.Stroke("M-40,-195 Q-24,-207 -6,-190", "#3a2622", 5.5);
        s.Stroke("M-40,-195 L-45,-198", "#3a2622", 3.5);
        s.Stroke("M-30,-183 Q-21,-180 -13,-184", "#c98a72", 1.6);
    }

    private static void Hat(Svg s)
    {
        // Gorro blanco caído hacia la derecha, terminado en pompón.
        s.Path("M-68,-230 C-76,-284 -38,-320 12,-316 C60,-312 90,-284 92,-244 C93,-222 88,-206 80,-196 C74,-214 66,-226 60,-232 Q0,-246 -68,-230 Z", "#fbf8f1");
        s.Stroke("M-44,-288 Q0,-282 40,-300", "#ddd5c6", 3);
        s.Stroke("M-56,-262 Q10,-250 74,-272", "#ddd5c6", 3);
        s.Stroke("M62,-252 Q76,-236 80,-210", "#ddd5c6", 3);
        s.Path("M-70,-228 Q0,-248 64,-232 L62,-250 Q0,-266 -68,-246 Z", "#f1ebdf");

        // Estrellitas plateadas.
        Star(s, -42, -248, 10);
        Star(s, -20, -240, 6);
        s.Circle(-58, -238, 3.5, "#d8d6e6", "#8c8aa6", 1.5);

        // Pompón.
        s.Path(Svg.Fluffy(80, -188, 20, 20, 13, 0.2), "#fdfcf8");
        s.Ellipse(74, -194, 7, 5, "#ffffff", null);
        s.Stroke("M70,-178 Q80,-172 90,-180", "#ddd5c6", 2.5);
    }

    private static void Star(Svg s, double x, double y, double r)
        => s.Path($"M{Svg.N(x)},{Svg.N(y - r)} L{Svg.N(x + (r * 0.3))},{Svg.N(y - (r * 0.3))} L{Svg.N(x + r)},{Svg.N(y)} L{Svg.N(x + (r * 0.3))},{Svg.N(y + (r * 0.3))} L{Svg.N(x)},{Svg.N(y + r)} L{Svg.N(x - (r * 0.3))},{Svg.N(y + (r * 0.3))} L{Svg.N(x - r)},{Svg.N(y)} L{Svg.N(x - (r * 0.3))},{Svg.N(y - (r * 0.3))} Z", "#eeeef6", "#8c8aa6", 1.8);
}
