using System.Collections.Generic;
using UnityEngine;

// Iconos de pixel art que la historia necesita y que no existen como arte: el teléfono de Adrian Voss, el Ojo de Ithara,
// la llave (el fragmento), los pedestales del relicario, el reloj de la bestia, el portal de salida de cada nivel,
// los íconos de los cinco fragmentos y una silueta genérica.
// Se dibujan por código (no hay que importar nada). Con Herramientas > Exportar iconos de la historia se guardan como PNG
// por si el equipo de arte quiere retocarlos o reemplazarlos.
public static class IconosHistoria
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // Nombres de todos los iconos (los usa el exportador)
    public static readonly string[] Todos =
    {
        "telefono", "ojo", "ojo_roto", "llave", "pedestal", "reloj", "portal", "silueta",
        "frag_centinela", "frag_alguacil", "frag_fugitivo", "frag_fe", "frag_devoto",
    };

    public static Sprite Obtener(string nombre)
    {
        if (cache.TryGetValue(nombre, out Sprite s) && s != null)
            return s;

        Texture2D tex = Dibujar(nombre);
        if (tex == null)
            return null;

        s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f);
        s.name = nombre;
        cache[nombre] = s;
        return s;
    }

    public static Texture2D Dibujar(string nombre)
    {
        switch (nombre)
        {
            case "telefono": return Mapa(Telefono, PaletaTelefono);
            case "ojo": return Mapa(Ojo, PaletaOjo);
            case "ojo_roto": return Mapa(OjoRoto, PaletaOjo);
            case "llave": return Mapa(Llave, PaletaLlave);
            case "pedestal": return Mapa(Pedestal, PaletaPedestal);
            case "reloj": return Mapa(Reloj, PaletaReloj);
            case "silueta": return Mapa(Silueta, new Dictionary<char, Color> { ['#'] = Color.white });
            case "portal": return Portal();
            case "frag_centinela": return Mapa(Escudo, PaletaFragmento("centinela"));
            case "frag_alguacil": return Mapa(Estrella, PaletaFragmento("alguacil"));
            case "frag_fugitivo": return Mapa(Flechas, PaletaFragmento("fugitivo"));
            case "frag_fe": return Mapa(Cruz, PaletaFragmento("fe"));
            case "frag_devoto": return Mapa(OjoDevoto, PaletaFragmento("devoto"));
        }
        return null;
    }

    // ------------------------------------------------------------ Dibujos (fila de arriba primero)

    private static readonly string[] Telefono =
    {
        "..############..",
        ".#dddddddddddd#.",
        ".#dssssssssssd#.",
        ".#dsbbbbbbbbsd#.",
        ".#dsbbbbbbbbsd#.",
        ".#dsbbbwbbbbsd#.",
        ".#dsbbwwbwbbsd#.",
        ".#dsbwwwwwwbsd#.",
        ".#dsbbwwbwbbsd#.",
        ".#dsbbbwbbbbsd#.",
        ".#dsbbbbbbbbsd#.",
        ".#dsbbrrrrbbsd#.",
        ".#dsbbbbbbbbsd#.",
        ".#dssssssssssd#.",
        ".#dddddddddddd#.",
        ".#dddddhhddddd#.",
        ".#dddddddddddd#.",
        "..############..",
    };

    private static readonly Dictionary<char, Color> PaletaTelefono = new Dictionary<char, Color>
    {
        ['#'] = C(0.05f, 0.05f, 0.07f),
        ['d'] = C(0.18f, 0.19f, 0.24f),
        ['s'] = C(0.1f, 0.1f, 0.14f),
        ['b'] = C(0.16f, 0.32f, 0.55f),
        ['w'] = C(0.62f, 0.85f, 1f),
        ['r'] = C(0.9f, 0.25f, 0.25f),
        ['h'] = C(0.45f, 0.47f, 0.55f),
    };

    private static readonly string[] Ojo =
    {
        "....########....",
        "..##oooooooo##..",
        ".#oorrrrrrrroo#.",
        "#oorrRRkkRRrroo#",
        "#orrRhkkkkRRrro#",
        "#orrRRkkkkRRrro#",
        "#oorrRRkkRRrroo#",
        ".#oorrrrrrrroo#.",
        "..##oooooooo##..",
        "....########....",
    };

    private static readonly string[] OjoRoto =
    {
        "....####.###....",
        "..##ooo.ooooo#..",
        ".#oorrr.rrrroo#.",
        "#oorrRRk.RRrroo#",
        "#orrRhk.kkRRrro#",
        "#orrRRkk.kRRrro#",
        "#oorrRRk.RRrroo#",
        ".#oorrr.rrrroo#.",
        "..##ooo.oooo##..",
        "....###.####....",
    };

    private static readonly Dictionary<char, Color> PaletaOjo = new Dictionary<char, Color>
    {
        ['#'] = C(0.12f, 0.07f, 0.03f),
        ['o'] = C(0.75f, 0.55f, 0.2f),
        ['r'] = C(0.55f, 0.04f, 0.06f),
        ['R'] = C(0.92f, 0.12f, 0.12f),
        ['k'] = C(0.06f, 0.01f, 0.02f),
        ['h'] = C(1f, 0.75f, 0.7f),
    };

    private static readonly string[] Llave =
    {
        "..kkk...........",
        ".kHHkk..........",
        "kk...kkkkkkkkkkk",
        "kH...kHHHHHHHHHk",
        ".kk.kk.....k.k.k",
        "..kkk......k.k.k",
    };

    private static readonly Dictionary<char, Color> PaletaLlave = new Dictionary<char, Color>
    {
        ['k'] = C(0.78f, 0.7f, 0.55f),
        ['H'] = C(0.95f, 0.3f, 0.25f),
    };

    private static readonly string[] Pedestal =
    {
        "pppppppppppp",
        ".PPPPPPPPPP.",
        "..pppppppp..",
        "...PPPPPP...",
        "...pppppp...",
        "...PPPPPP...",
        "...pppppp...",
        "..PPPPPPPP..",
        ".pppppppppp.",
        "PPPPPPPPPPPP",
    };

    private static readonly Dictionary<char, Color> PaletaPedestal = new Dictionary<char, Color>
    {
        ['p'] = C(0.42f, 0.36f, 0.3f),
        ['P'] = C(0.3f, 0.25f, 0.21f),
    };

    private static readonly string[] Reloj =
    {
        "..ssss..",
        ".s.ww.s.",
        "swwwwkws",
        "swwwkwws",
        "swwkwwws",
        "swwwwwws",
        ".swwwws.",
        "..ssss..",
    };

    private static readonly Dictionary<char, Color> PaletaReloj = new Dictionary<char, Color>
    {
        ['s'] = C(0.75f, 0.72f, 0.65f),
        ['w'] = C(0.92f, 0.9f, 0.8f),
        ['k'] = C(0.1f, 0.1f, 0.1f),
    };

    private static readonly string[] Silueta =
    {
        "....####....",
        "...######...",
        "...######...",
        "...######...",
        "....####....",
        "..########..",
        ".##########.",
        "############",
        "############",
        "############",
        "############",
        "############",
    };

    private static readonly string[] Escudo =
    {
        "#########",
        "#bbbbbbb#",
        "#bbwwwbb#",
        "#bbwbwbb#",
        "#bbwwwbb#",
        ".#bbbbb#.",
        "..#bbb#..",
        "...#b#...",
        "....#....",
    };

    private static readonly string[] Estrella =
    {
        "....#....",
        "...#w#...",
        "...#b#...",
        "####b####",
        ".#bbwbb#.",
        "..#bbb#..",
        "..#b#b#..",
        ".#b#.#b#.",
        "##.....##",
    };

    private static readonly string[] Flechas =
    {
        "#...#....",
        "##..##...",
        ".##..##..",
        "..##..##.",
        "...w#..##",
        "..##..##.",
        ".##..##..",
        "##..##...",
        "#...#....",
    };

    private static readonly string[] Cruz =
    {
        "...###...",
        "...#w#...",
        "####w####",
        "#wwwwwww#",
        "####w####",
        "...#w#...",
        "...#w#...",
        "...#b#...",
        "...###...",
    };

    private static readonly string[] OjoDevoto =
    {
        ".........",
        "..#####..",
        ".#bbbbb#.",
        "#bb###bb#",
        "#bb#k#bb#",
        "#bb###bb#",
        ".#bbbbb#.",
        "..#####..",
        ".........",
    };

    private static Dictionary<char, Color> PaletaFragmento(string id)
    {
        Color c = GuionHistoria.ColorFragmento(id);
        return new Dictionary<char, Color>
        {
            ['#'] = c,
            ['b'] = new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 1f),
            ['w'] = Color.Lerp(c, Color.white, 0.6f),
            ['k'] = new Color(0.05f, 0.02f, 0.02f, 1f),
        };
    }

    // ------------------------------------------------------------ Utilidades

    private static Texture2D Mapa(string[] filas, Dictionary<char, Color> paleta)
    {
        int alto = filas.Length;
        int ancho = 0;
        foreach (string f in filas)
        {
            ancho = Mathf.Max(ancho, f.Length);
        }

        Texture2D tex = NuevaTextura(ancho, alto);
        for (int y = 0; y < alto; y++)
        {
            string fila = filas[alto - 1 - y]; // La textura empieza abajo
            for (int x = 0; x < ancho; x++)
            {
                char c = x < fila.Length ? fila[x] : '.';
                tex.SetPixel(x, y, paleta.TryGetValue(c, out Color col) ? col : Color.clear);
            }
        }
        tex.Apply();
        return tex;
    }

    // Fisura roja vertical: anillos de color según la distancia al centro de una elipse
    private static Texture2D Portal()
    {
        const int ancho = 16, alto = 32;
        Texture2D tex = NuevaTextura(ancho, alto);
        for (int y = 0; y < alto; y++)
        {
            for (int x = 0; x < ancho; x++)
            {
                float dx = (x + 0.5f - ancho / 2f) / (ancho / 2f);
                float dy = (y + 0.5f - alto / 2f) / (alto / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                Color col = Color.clear;
                if (d < 0.35f) col = C(1f, 0.85f, 0.75f);
                else if (d < 0.55f) col = C(1f, 0.35f, 0.25f);
                else if (d < 0.75f) col = C(0.75f, 0.05f, 0.1f);
                else if (d < 0.95f) col = new Color(0.35f, 0f, 0.05f, 0.85f);
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D NuevaTextura(int ancho, int alto)
    {
        Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private static Color C(float r, float g, float b)
    {
        return new Color(r, g, b, 1f);
    }
}
