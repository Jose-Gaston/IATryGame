using System.Collections.Generic;  // Dictionary
using UnityEngine;                 // Lo básico de Unity

// Los monstruos de colores del modo minijuegos (Ovni, Waka y Jumper).
// Es la misma regla que en Quest y en Bubbles: los colores son niveles.
//   0 Normal (su color de siempre), 1 Blanco, 2 Verde, 3 Azul, 4 Lila, 5 Dorado.
// Cuanto más color, más aguanta o más molesta, y más puntos da.
// El dorado es raro y suelta gold.
// "static class" = no se pone en ningún objeto; se usa desde cualquier sitio
// escribiendo MonstruosColor.Algo.

public static class MonstruosColor
{
    // Por cuánto se multiplican los puntos de cada color (igual que en Bubbles).
    public static readonly int[] Multiplicador = { 1, 2, 3, 4, 6, 10 };

    public const int Dorado = 5;

    // Los dibujos ya cargados, para no buscarlos en el disco cada vez.
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // El nombre del color ("Blanco", "Verde"...), el mismo que usan los dibujos.
    // Se comparten con Quest (Oleadas) para que todo diga lo mismo.
    public static string Nombre(int nivel)
    {
        return Oleadas.NombresColor[Mathf.Clamp(nivel, 0, Dorado)];
    }

    // El color de las chispas y trocitos de cada nivel.
    public static Color ColorDe(int nivel)
    {
        return Oleadas.ColoresNivel[Mathf.Clamp(nivel, 0, Dorado)];
    }

    // Puntos ya multiplicados por el color.
    public static int Puntos(int baseDePuntos, int nivel)
    {
        return baseDePuntos * Multiplicador[Mathf.Clamp(nivel, 0, Dorado)];
    }

    // El color de un monstruo nuevo. "ronda": 0 la primera, y sube.
    //   - Al principio casi todos son Normales (un 12 % de color); cada ronda
    //     sube un 8 %, hasta el 60 %.
    //   - Los colores altos salen más tarde: en la ronda 1 solo Blanco; luego
    //     Verde, Azul y Lila. Los más bajos siempre son los más comunes.
    //   - El Dorado sale desde la tercera ronda (ronda 2), raro: del 2 % al
    //     8 % (como mucho 1 de cada 12).
    // "conDorado": falso en Waka, donde el dorado sale aparte (huye de ti).
    public static int Elegir(int ronda, bool conDorado = true)
    {
        if (!Minijuegos.Activo)
        {
            return 0;   // En la historia todo sigue como siempre.
        }
        if (conDorado && ronda >= 2 && Random.value < Mathf.Min(1f / 12f, 0.02f + 0.01f * (ronda - 2)))
        {
            return Dorado;
        }
        float conColor = Mathf.Min(0.6f, 0.12f + 0.08f * ronda);
        if (Random.value >= conColor)
        {
            return 0;
        }
        int maximo = Mathf.Clamp(1 + (ronda + 1) / 2, 1, 4);
        int nivel = 1;
        while (nivel < maximo && Random.value < 0.45f)
        {
            nivel++;
        }
        return nivel;
    }

    // Los dibujos de un monstruo de color: "prefijo_Color_0", "prefijo_Color_1"...
    // (en Resources). Por ejemplo Dibujos("ReinoOleadas/E_Error", 3, 2) da
    // E_Error_Azul_0 y E_Error_Azul_1, los mismos que en Quest.
    public static Sprite[] Dibujos(string prefijo, int nivel, int cuantos)
    {
        Sprite[] lista = new Sprite[cuantos];
        for (int i = 0; i < cuantos; i++)
        {
            lista[i] = Cargar(prefijo + "_" + Nombre(nivel) + "_" + i);
        }
        return lista;
    }

    // Los dos dibujos (alas arriba y abajo) de un bicho de Ovni de color.
    // "bicho": Mosca, Polilla o Escarabajo.
    public static Sprite DibujoOvni(string bicho, int nivel, bool alaArriba)
    {
        return Cargar("MonstruosColor/Ovni_" + bicho + "_" + Nombre(nivel) + (alaArriba ? "_A" : "_B"));
    }

    private static Sprite Cargar(string ruta)
    {
        if (!cache.TryGetValue(ruta, out Sprite s))
        {
            s = Resources.Load<Sprite>(ruta);
            if (s == null)
            {
                Debug.LogWarning("Falta el dibujo " + ruta);
            }
            cache[ruta] = s;
        }
        return s;
    }
}
