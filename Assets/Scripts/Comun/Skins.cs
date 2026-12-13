using System.Collections.Generic;   // List
using UnityEngine;                  // Lo básico de Unity

// Las skins: otros dibujos para tu personaje de cada minijuego. Hay cinco
// grupos (la pala de Rebote, la de Muro, la nave, el cubo y el monitor) y en
// cada uno hay 11 skins:
//   - La original, que tienes siempre.
//   - 6 que salen en la gacha o se compran: 3 comunes, 2 raras y 1 legendaria.
//   - 4 especiales que se ganan al terminar el juego en cada dificultad:
//     pijama (fácil), troyano (medio), oro (difícil) y Halloween (infierno).
//
// Las monedas se llaman "g". La gacha cuesta 25 g. Las probabilidades:
//   común 60 % (20 % cada una), rara 30 % (15 % cada una), legendaria 10 %.
// Si te sale una que ya tienes, te devuelven la mitad (12 g).
// También se pueden comprar directamente: común 50 g, rara 150 g y
// legendaria 300 g.
//
// Todo se guarda con PlayerPrefs (en el ordenador del jugador), igual que
// las monedas: no se pierde nunca, ni empezando partida nueva.
//
// Los dibujos están en Assets/Resources/Skins y se cargan por su nombre:
// "Cubo_pinguino_Anda1" es el cubo pingüino andando (fotograma 1).

public enum GrupoSkin { Rebote, Muro, Nave, Cubo, Monitor }

public enum Rareza { Original, Comun, Rara, Legendaria, Especial }

// Una skin. "class" en vez de "struct" para poder pasarla de un lado a otro
// sin copiarla.
public class Skin
{
    public GrupoSkin grupo;
    public string id;              // El nombre de sus dibujos ("pinguino").
    public string nombre;          // El que se ve en la tienda ("Pingüino").
    public Rareza rareza;
    public Dificultad requisito;   // Solo para las especiales.
}

public static class Skins
{
    public const int PrecioTirada = 25;

    // Lo que cuesta comprar cada rareza sin pasar por la gacha.
    public static int Precio(Rareza r)
    {
        switch (r)
        {
            case Rareza.Comun: return 50;
            case Rareza.Rara: return 150;
            case Rareza.Legendaria: return 300;
            default: return 0;   // La original y las especiales no se compran.
        }
    }

    // Lo que sale cada rareza en la gacha, en tanto por ciento (de 100
    // tiradas, cuántas). Se reparte entre las skins de esa rareza.
    public static int Porcentaje(Rareza r)
    {
        switch (r)
        {
            case Rareza.Comun: return 60;
            case Rareza.Rara: return 30;
            case Rareza.Legendaria: return 10;
            default: return 0;
        }
    }

    // Lo que sale una skin concreta: 60 / 3 = 20 % cada común, etc.
    public static int Porcentaje(Skin s)
    {
        int cuantas = DeGacha(s.grupo).FindAll(k => k.rareza == s.rareza).Count;
        return cuantas > 0 ? Porcentaje(s.rareza) / cuantas : 0;
    }

    // Cómo se llama cada grupo en la tienda y en sus archivos.
    private static readonly string[] NombreGrupo = { "Ping Pong", "Brickbreak", "Ovni", "Cubo", "Monitor" };
    private static readonly string[] Archivo = { "Rebote", "Muro", "Nave", "Cubo", "Monitor" };

    // El mundo donde sale cada grupo por primera vez. Hasta llegar ahí, en la
    // tienda sale "???" (sin spoilers). El cubo aparece en Laberinto (3) y el
    // monitor en el jefe (6).
    private static readonly int[] MundoDelGrupo = { 0, 1, 2, 3, 6 };

    public static string Nombre(GrupoSkin g)
    {
        return NombreGrupo[(int)g];
    }

    public static bool GrupoVisto(GrupoSkin g)
    {
        // Rebote se ve siempre: es lo primero del juego.
        return g == GrupoSkin.Rebote || Progreso.Visto(MundoDelGrupo[(int)g]);
    }

    public static string NombreRareza(Rareza r)
    {
        switch (r)
        {
            case Rareza.Comun: return "Común";
            case Rareza.Rara: return "Rara";
            case Rareza.Legendaria: return "Legendaria";
            case Rareza.Especial: return "Especial";
            default: return "Original";
        }
    }

    // ------------------------------------------------------------------
    // El catálogo
    // ------------------------------------------------------------------

    // Un diccionario: para cada grupo, su lista de skins en orden.
    private static Dictionary<GrupoSkin, List<Skin>> catalogo;

    public static List<Skin> Lista(GrupoSkin g)
    {
        if (catalogo == null)
        {
            Montar();
        }
        return catalogo[g];
    }

    // Las 6 que salen en la gacha (ni la original ni las especiales).
    public static List<Skin> DeGacha(GrupoSkin g)
    {
        // FindAll devuelve las que cumplen lo de dentro de los paréntesis.
        return Lista(g).FindAll(s => s.rareza == Rareza.Comun || s.rareza == Rareza.Rara || s.rareza == Rareza.Legendaria);
    }

    private static void Montar()
    {
        catalogo = new Dictionary<GrupoSkin, List<Skin>>();
        // Para cada grupo: la original, 6 de gacha y las 4 especiales.
        Grupo(GrupoSkin.Rebote, "Pala clásica",
              "borrador", "Borrador", "ketchup", "Bote de ketchup", "lapiz", "Lápiz",
              "baguette", "Baguette", "mando", "Mando de la tele", "neon", "Tubo de neón",
              "Cepillo de dientes", "Tablón", "Pala de oro", "Hueso");
        Grupo(GrupoSkin.Muro, "Pala clásica",
              "teclado", "Teclado", "monopatin", "Monopatín", "platano", "Plátano",
              "surf", "Tabla de surf", "perrito", "Perrito caliente", "alfombra", "Alfombra voladora",
              "Almohada", "Tablón", "Pala de oro", "Escoba de bruja");
        Grupo(GrupoSkin.Nave, "Nave clásica",
              "roja", "Nave roja", "amarilla", "Nave amarilla", "azul", "Nave azul",
              "platillo", "Platillo volante", "pato", "Pato cohete", "dragon", "Dragón",
              "Zapatilla", "Nave de madera", "Nave de oro", "Murciélago");
        Grupo(GrupoSkin.Cubo, "Cubo",
              "pato", "Pato", "gato", "Gato", "pizza", "Caja de pizza",
              "mapache", "Mapache", "frank", "Frankenstein", "pinguino", "Pingüino",
              "Pijama", "Caja de madera", "Cubo de oro", "Vampiro");
        Grupo(GrupoSkin.Monitor, "Monitor",
              "crt", "Monitor antiguo", "micro", "Microondas", "tostadora", "Tostadora",
              "portatil", "Consola portátil", "calculadora", "Calculadora", "caballo", "Disfraz de caballo",
              "Gorro de dormir", "Monitor de madera", "Monitor de oro", "Calabaza");
    }

    // "params" deja pasar todos los textos seguidos sin meterlos en una lista.
    // Primero van 6 parejas (id, nombre) de la gacha y luego los 4 nombres
    // de las especiales (sus ids son siempre pijama, troyano, dorado y halloween).
    private static void Grupo(GrupoSkin g, string original, params string[] t)
    {
        List<Skin> lista = new List<Skin>();
        lista.Add(new Skin { grupo = g, id = "original", nombre = original, rareza = Rareza.Original });
        Rareza[] rarezas = { Rareza.Comun, Rareza.Comun, Rareza.Comun, Rareza.Rara, Rareza.Rara, Rareza.Legendaria };
        for (int i = 0; i < 6; i++)
        {
            lista.Add(new Skin { grupo = g, id = t[i * 2], nombre = t[i * 2 + 1], rareza = rarezas[i] });
        }
        string[] especiales = { "pijama", "troyano", "dorado", "halloween" };
        for (int i = 0; i < 4; i++)
        {
            lista.Add(new Skin { grupo = g, id = especiales[i], nombre = t[12 + i], rareza = Rareza.Especial, requisito = (Dificultad)i });
        }
        catalogo[g] = lista;
    }

    // ------------------------------------------------------------------
    // Lo que tienes y lo que llevas puesto
    // ------------------------------------------------------------------

    private static string Clave(Skin s)
    {
        return "Skin_" + Archivo[(int)s.grupo] + "_" + s.id;
    }

    public static bool Tiene(Skin s)
    {
        if (s.rareza == Rareza.Original)
        {
            return true;
        }
        if (s.rareza == Rareza.Especial)
        {
            return Superada(s.requisito);
        }
        return PlayerPrefs.GetInt(Clave(s), 0) == 1;
    }

    private static void Dar(Skin s)
    {
        PlayerPrefs.SetInt(Clave(s), 1);
        PlayerPrefs.Save();
    }

    // La que llevas puesta en ese grupo (la original si no has elegido otra).
    public static Skin Puesta(GrupoSkin g)
    {
        string id = PlayerPrefs.GetString("SkinPuesta_" + Archivo[(int)g], "original");
        Skin s = Lista(g).Find(k => k.id == id);
        return s != null && Tiene(s) ? s : Lista(g)[0];
    }

    public static void Poner(Skin s)
    {
        if (!Tiene(s))
        {
            return;
        }
        PlayerPrefs.SetString("SkinPuesta_" + Archivo[(int)s.grupo], s.id);
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------
    // Comprar y tirar
    // ------------------------------------------------------------------

    // Compra directa. Devuelve false si ya la tienes, no se vende o no llegas.
    public static bool Comprar(Skin s)
    {
        int precio = Precio(s.rareza);
        if (Tiene(s) || precio <= 0 || Progreso.Monedas < precio)
        {
            return false;
        }
        Progreso.SumarMonedas(-precio);
        Dar(s);
        return true;
    }

    // Una tirada de la gacha. Devuelve la skin que sale (null si no tienes
    // monedas). "out" quiere decir que la función también rellena esas dos
    // variables: si es nueva y cuántas monedas te han devuelto.
    public static Skin Tirar(GrupoSkin g, out bool nueva, out int devueltas)
    {
        nueva = false;
        devueltas = 0;
        if (Progreso.Monedas < PrecioTirada)
        {
            return null;
        }
        Progreso.SumarMonedas(-PrecioTirada);
        Sonido.Efecto("Gacha");

        Skin skin;
        // "Pity" (lástima): cada repetida suma un 5 % de que la siguiente
        // sea una que no tienes. Primero miramos si salta ese empujón.
        List<Skin> faltan = DeGacha(g).FindAll(x => !Tiene(x));
        if (faltan.Count > 0 && Random.Range(0, 100) < Pity(g))
        {
            skin = faltan[Random.Range(0, faltan.Count)];
        }
        else
        {
            // Si no, tirada normal: primero la rareza y luego una al azar de esa rareza.
            int r = Random.Range(0, 100);   // Un número del 0 al 99.
            Rareza sale = r < Porcentaje(Rareza.Comun) ? Rareza.Comun
                        : (r < Porcentaje(Rareza.Comun) + Porcentaje(Rareza.Rara) ? Rareza.Rara : Rareza.Legendaria);
            List<Skin> posibles = DeGacha(g).FindAll(x => x.rareza == sale);
            skin = posibles[Random.Range(0, posibles.Count)];
        }

        if (Tiene(skin))
        {
            devueltas = PrecioTirada / 2;   // 25 / 2 = 12 (entre enteros se quitan los decimales).
            Progreso.SumarMonedas(devueltas);
            PonerPity(g, Pity(g) + PityPorFallo);   // Mala suerte: la próxima, más fácil.
        }
        else
        {
            nueva = true;
            Dar(skin);
            PonerPity(g, 0);   // Ha salido una nueva: vuelve a 0.
        }
        return skin;
    }

    // Cuánto sube la "pity" por cada repetida (en %).
    public const int PityPorFallo = 5;

    // El % extra de que la próxima tirada de este grupo sea nueva. Se guarda
    // por grupo, para que no se pierda al cerrar el juego.
    public static int Pity(GrupoSkin g)
    {
        return PlayerPrefs.GetInt("Pity_" + Archivo[(int)g], 0);
    }

    private static void PonerPity(GrupoSkin g, int valor)
    {
        PlayerPrefs.SetInt("Pity_" + Archivo[(int)g], Mathf.Min(valor, 100));
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------
    // Las especiales: terminar el juego en cada dificultad
    // ------------------------------------------------------------------

    // Lo llama el final del juego. Terminar en una dificultad también cuenta
    // para las más fáciles (si te pasas el difícil, tienes la de medio y fácil).
    public static void Superar(Dificultad d)
    {
        PlayerPrefs.SetInt("Superado_" + (int)d, 1);
        PlayerPrefs.Save();
    }

    public static bool Superada(Dificultad d)
    {
        for (int k = (int)d; k <= (int)Dificultad.Infierno; k++)
        {
            if (PlayerPrefs.GetInt("Superado_" + k, 0) == 1)
            {
                return true;
            }
        }
        return false;
    }

    // El texto del armario para las especiales que aún no tienes.
    public static string ComoSeGana(Skin s)
    {
        string[] modos = { "fácil", "medio", "difícil", "infierno" };
        return Idioma.T("superar el modo") + " " + Idioma.T(modos[(int)s.requisito]);
    }

    // ------------------------------------------------------------------
    // Los dibujos
    // ------------------------------------------------------------------

    // Un dibujo de la skin. "fotograma" es la parte final del nombre
    // ("Anda1", "Derecha_0"...) o null si la skin solo tiene uno.
    public static Sprite Dibujo(Skin s, string fotograma = null)
    {
        string ruta = "Skins/" + Archivo[(int)s.grupo] + "_" + s.id;
        if (fotograma != null)
        {
            ruta += "_" + fotograma;
        }
        return Resources.Load<Sprite>(ruta);
    }

    // El dibujo grande para la tienda y el armario.
    public static Sprite Icono(Skin s)
    {
        bool conFotogramas = s.grupo == GrupoSkin.Cubo || s.grupo == GrupoSkin.Monitor;
        return Dibujo(s, conFotogramas ? "Quieto" : null);
    }

    // Lo que usan los mundos: el dibujo de la skin puesta, o null si llevas
    // la original (entonces el mundo deja sus dibujos de siempre).
    public static Sprite DibujoPuesto(GrupoSkin g, string fotograma = null)
    {
        Skin s = Puesta(g);
        if (s.rareza == Rareza.Original)
        {
            return null;
        }
        return Dibujo(s, fotograma);
    }

    // Pone la skin de una pala (Rebote o Muro). Las palas de siempre son un
    // cuadradito de 4 x 4 estirado y pintado de naranja; las skins ya tienen
    // su tamaño (8 x 40 o 40 x 8) y sus colores, así que van sin estirar.
    public static void PonerEnPala(SpriteRenderer pala, GrupoSkin g)
    {
        Sprite s = DibujoPuesto(g);
        if (s == null || pala == null)
        {
            return;
        }
        pala.sprite = s;
        pala.color = Color.white;
        pala.transform.localScale = Vector3.one;
    }

    // Para la tecla de pruebas: lo da todo (o lo quita todo).
    public static void TodoParaPruebas(bool dar)
    {
        foreach (GrupoSkin g in System.Enum.GetValues(typeof(GrupoSkin)))
        {
            foreach (Skin s in DeGacha(g))
            {
                PlayerPrefs.SetInt(Clave(s), dar ? 1 : 0);
            }
            PlayerPrefs.DeleteKey("SkinPuesta_" + Archivo[(int)g]);
        }
        for (int k = 0; k < 4; k++)
        {
            PlayerPrefs.SetInt("Superado_" + k, dar ? 1 : 0);
        }
        PlayerPrefs.Save();
    }
}
