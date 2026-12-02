using System.Collections.Generic;  // List, Queue
using UnityEngine;                 // Lo básico de Unity

// El mapa del Laberinto. Es "static": no va en ningún objeto, lo usan a la vez
// el paso desde Enjambre (que dibuja las paredes con los restos) y la escena
// del Laberinto. Como se genera siempre con la misma semilla, los dos ven
// exactamente el mismo laberinto, y el cambio de escena no se nota.
//
// El mapa es una rejilla de 39 x 19 casillas de 12 píxeles. Cada casilla es
// muro o pasillo. Los muros se dibujan finos (4 píxeles): un bloque en el
// centro de cada casilla de muro y una barra que lo une con sus vecinos.
// Todos los pasillos miden una casilla de ancho, menos la casa del centro.

public static class Mapa
{
    public const int Ancho = 39;
    public const int Alto = 19;
    public const float Casilla = 12f;

    // La casa de los Error, en el centro: aquí nacen los enemigos y aquí
    // vuelven cuando te los comes.
    public const int CasaX = 19;
    public const int CasaY = 9;
    // Donde empieza el cubo: en el pasillo de abajo del todo, lo más al
    // centro posible y lejos de la casa. Se elige al generar el mapa.
    public static Vector2Int Salida { get; private set; }
    private const int SalaIzquierda = 16, SalaDerecha = 22, SalaArriba = 7, SalaAbajo = 11;

    // Cuántos puntos pequeños hay. Cada uno quita 1 segundo al reloj.
    public const int PuntosPequenos = 90;

    // Todas las paredes son de este verde: el laberinto ya es cosa del virus.
    public static readonly Color Pared = new Color32(72, 181, 111, 255);

    // Los colores de los restos que vuelan a formar las paredes: las cuatro
    // filas de bichos y la araña. Al encajar se vuelven verdes.
    public static readonly Color[] Colores =
    {
        new Color32(196, 90, 74, 255),
        new Color32(201, 138, 63, 255),
        new Color32(111, 154, 90, 255),
        new Color32(90, 134, 160, 255),
        new Color32(138, 69, 135, 255),
    };
    public static readonly Color Naranja = new Color32(245, 166, 91, 255);

    // Un tramo de pared: dónde va, cuánto mide, de qué color es y de qué
    // color era el resto que lo forma (en el paso desde Enjambre).
    // "DeAla" = lo ponen las alas de tu nave (las dos paredes de la casa).
    public struct Tramo
    {
        public Vector2 Centro;
        public Vector2 Tam;
        public Color Color;
        public Color Resto;
        public bool DeAla;
    }

    private static readonly bool[,] muro = new bool[Ancho, Alto];
    private static readonly int[,] distanciaCasa = new int[Ancho, Alto];

    public static List<Tramo> Tramos { get; } = new List<Tramo>();
    public static List<Vector2Int> Puntos { get; } = new List<Vector2Int>();
    public static List<Vector2Int> PuntosGrandes { get; } = new List<Vector2Int>();

    // Un constructor "static" se ejecuta solo, la primera vez que alguien usa Mapa.
    static Mapa()
    {
        // System.Random con semilla: siempre da los mismos números.
        System.Random azar = new System.Random(7);
        Generar(azar);
        ElegirSalida();
        CrearTramos(azar);
        ElegirPuntos(azar);
        CalcularDistancias();
    }

    // ---------------------------------------------------------------- consultas

    // El centro de una casilla en el mundo. La casa (19, 9) queda en (0, 0).
    public static Vector2 Centro(int x, int y)
    {
        return new Vector2(Casilla * x - 228f, 108f - Casilla * y);
    }

    public static Vector2 Centro(Vector2Int c)
    {
        return Centro(c.x, c.y);
    }

    // La casilla más cercana a un punto del mundo.
    public static Vector2Int CasillaDe(Vector2 punto)
    {
        return new Vector2Int(Mathf.RoundToInt((punto.x + 228f) / Casilla),
                              Mathf.RoundToInt((108f - punto.y) / Casilla));
    }

    // Fuera del mapa cuenta como muro: así nadie se sale.
    public static bool EsMuro(int x, int y)
    {
        return x < 0 || y < 0 || x >= Ancho || y >= Alto || muro[x, y];
    }

    public static bool EsMuro(Vector2Int c)
    {
        return EsMuro(c.x, c.y);
    }

    public static bool EnCasa(Vector2Int c)
    {
        return c.x >= SalaIzquierda && c.x <= SalaDerecha && c.y >= SalaArriba && c.y <= SalaAbajo;
    }

    // Pasos que hay desde la casilla hasta la casa (para volver por el camino corto).
    public static int DistanciaACasa(Vector2Int c)
    {
        return EsMuro(c) ? int.MaxValue : distanciaCasa[c.x, c.y];
    }

    // Ojo: en las casillas "y" crece hacia abajo, pero en el mundo crece hacia
    // arriba. Esto pasa una dirección del mundo a un paso de casilla.
    public static Vector2Int Paso(Vector2Int direccion)
    {
        return new Vector2Int(direccion.x, -direccion.y);
    }

    // ---------------------------------------------------------------- generar

    private static void Generar(System.Random azar)
    {
        const int celdasX = 19, celdasY = 9;
        for (int x = 0; x < Ancho; x++)
        {
            for (int y = 0; y < Alto; y++)
            {
                muro[x, y] = true;
            }
        }

        // 1. Un laberinto perfecto: desde el centro vamos abriendo camino hacia
        //    celdas sin visitar, y cuando no hay ninguna volvemos atrás (una pila).
        bool[,] visitada = new bool[celdasX, celdasY];
        Stack<Vector2Int> pila = new Stack<Vector2Int>();
        Vector2Int inicio = new Vector2Int(celdasX / 2, celdasY / 2);
        pila.Push(inicio);
        visitada[inicio.x, inicio.y] = true;
        muro[2 * inicio.x + 1, 2 * inicio.y + 1] = false;
        Vector2Int[] lados = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        List<Vector2Int> libres = new List<Vector2Int>();

        while (pila.Count > 0)
        {
            Vector2Int c = pila.Peek();
            libres.Clear();
            foreach (Vector2Int l in lados)
            {
                Vector2Int n = c + l;
                if (n.x >= 0 && n.y >= 0 && n.x < celdasX && n.y < celdasY && !visitada[n.x, n.y])
                {
                    libres.Add(n);
                }
            }
            if (libres.Count == 0)
            {
                pila.Pop();
                continue;
            }
            Vector2Int sig = libres[azar.Next(libres.Count)];
            muro[c.x + sig.x + 1, c.y + sig.y + 1] = false;   // El muro entre las dos.
            muro[2 * sig.x + 1, 2 * sig.y + 1] = false;
            visitada[sig.x, sig.y] = true;
            pila.Push(sig);
        }

        // 2. La casa: una sala libre en el centro con una pared a cada lado
        //    (las que pondrán las alas de la nave). Es el único sitio ancho.
        for (int x = SalaIzquierda; x <= SalaDerecha; x++)
        {
            for (int y = SalaArriba; y <= SalaAbajo; y++)
            {
                muro[x, y] = false;
            }
        }
        for (int y = CasaY - 1; y <= CasaY + 1; y++)
        {
            muro[SalaIzquierda, y] = true;   // En el borde de la sala, no fuera:
            muro[SalaDerecha, y] = true;     // así no tapan ningún pasillo.
        }

        // 3. En una persecución hacen falta vueltas: abrimos muchos muros sueltos.
        //    Solo los que van entre dos "pilares" (las casillas con x e y pares),
        //    y nunca si un pilar se quedaría solo. Mientras los pilares sigan en
        //    pie, todos los pasillos miden una casilla de ancho.
        for (int y = 1; y < Alto - 1; y++)
        {
            for (int x = 1; x < Ancho - 1; x++)
            {
                if (muro[x, y] && (x + y) % 2 == 1 && !EsAla(x, y) && azar.NextDouble() < 0.42
                    && SeQuedaApoyado(x, y))
                {
                    muro[x, y] = false;
                }
            }
        }

        // 3b. Callejones sin salida: en una persecución son trampas. A cada
        //     celda con una sola salida le abrimos otra, si se puede.
        QuitarCallejones(azar);

        // 4. Al vaciar la casa algún pilar de su borde puede haberse quedado
        //    solo, y un pilar solo parece un punto gordo. Le devolvemos una pared.
        ApoyarPilaresSueltos();

        // 5. Si algún pasillo quedó encerrado, lo tapamos: así se puede llegar a todo.
        CalcularDistancias();
        for (int x = 0; x < Ancho; x++)
        {
            for (int y = 0; y < Alto; y++)
            {
                if (!muro[x, y] && distanciaCasa[x, y] == int.MaxValue)
                {
                    muro[x, y] = true;
                }
            }
        }
    }

    private static void QuitarCallejones(System.Random azar)
    {
        Vector2Int[] lados = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        List<Vector2Int> muros = new List<Vector2Int>();
        for (int y = 1; y < Alto - 1; y += 2)
        {
            for (int x = 1; x < Ancho - 1; x += 2)
            {
                Vector2Int c = new Vector2Int(x, y);
                if (muro[x, y] || EnCasa(c))
                {
                    continue;
                }
                // Contamos salidas y apuntamos los muros que se podrían abrir.
                int salidas = 0;
                muros.Clear();
                foreach (Vector2Int l in lados)
                {
                    Vector2Int n = c + l;
                    if (!EsMuro(n))
                    {
                        salidas++;
                    }
                    else if (n.x > 0 && n.y > 0 && n.x < Ancho - 1 && n.y < Alto - 1
                             && !EsAla(n.x, n.y) && SeQuedaApoyado(n.x, n.y))
                    {
                        muros.Add(n);
                    }
                }
                if (salidas == 1 && muros.Count > 0)
                {
                    Vector2Int abrir = muros[azar.Next(muros.Count)];
                    muro[abrir.x, abrir.y] = false;
                }
            }
        }
    }

    // ¿Se puede abrir este muro sin dejar solo a ningún pilar? Un muro con x
    // impar une los pilares de su izquierda y su derecha; con x par, los de
    // arriba y abajo. Cada pilar tiene que seguir tocando otro muro.
    private static bool SeQuedaApoyado(int x, int y)
    {
        Vector2Int a = x % 2 == 1 ? new Vector2Int(x - 1, y) : new Vector2Int(x, y - 1);
        Vector2Int b = x % 2 == 1 ? new Vector2Int(x + 1, y) : new Vector2Int(x, y + 1);
        return TieneOtroMuro(a, x, y) && TieneOtroMuro(b, x, y);
    }

    // ¿El pilar p toca algún muro además del (sinX, sinY)? Si p no es muro
    // (está dentro de la casa), no hay nada que proteger.
    private static bool TieneOtroMuro(Vector2Int p, int sinX, int sinY)
    {
        if (!EsMuro(p))
        {
            return true;
        }
        Vector2Int[] lados = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        foreach (Vector2Int l in lados)
        {
            Vector2Int n = p + l;
            if ((n.x != sinX || n.y != sinY) && EsMuro(n))
            {
                return true;
            }
        }
        return false;
    }

    // Busca pilares sin ningún muro alrededor y les pone uno, pero solo si
    // con ese muro se sigue pudiendo llegar a todos los pasillos.
    private static void ApoyarPilaresSueltos()
    {
        Vector2Int[] lados = { Vector2Int.down, Vector2Int.up, Vector2Int.right, Vector2Int.left };
        for (int y = 2; y < Alto - 2; y += 2)
        {
            for (int x = 2; x < Ancho - 2; x += 2)
            {
                if (!muro[x, y] || TieneOtroMuro(new Vector2Int(x, y), -1, -1))
                {
                    continue;
                }
                foreach (Vector2Int l in lados)
                {
                    Vector2Int n = new Vector2Int(x, y) + l;
                    if (EnCasa(n))
                    {
                        continue;
                    }
                    muro[n.x, n.y] = true;
                    if (TodoConectado())
                    {
                        break;
                    }
                    muro[n.x, n.y] = false;   // Así se cortaba el camino: probamos otro.
                }
            }
        }
    }

    // ¿Se llega desde la casa a todas las casillas de pasillo?
    private static bool TodoConectado()
    {
        CalcularDistancias();
        for (int x = 0; x < Ancho; x++)
        {
            for (int y = 0; y < Alto; y++)
            {
                if (!muro[x, y] && distanciaCasa[x, y] == int.MaxValue)
                {
                    return false;
                }
            }
        }
        return true;
    }

    // La casilla de la fila de abajo más cercana al centro que no sea un
    // callejón (que tenga al menos dos salidas): así puedes huir hacia los dos lados.
    private static void ElegirSalida()
    {
        int y = Alto - 2;
        for (int d = 0; d < Ancho; d++)
        {
            foreach (int x in new[] { CasaX - d, CasaX + d })
            {
                if (EsMuro(x, y))
                {
                    continue;
                }
                int salidas = (EsMuro(x - 1, y) ? 0 : 1) + (EsMuro(x + 1, y) ? 0 : 1) + (EsMuro(x, y - 1) ? 0 : 1);
                if (salidas >= 2)
                {
                    Salida = new Vector2Int(x, y);
                    return;
                }
            }
        }
        Salida = new Vector2Int(CasaX, y);
    }

    // Pasos que hay desde cada casilla hasta "origen" (muros y sitios a los que
    // no se llega: int.MaxValue). Lo usan los Error para ir a su meta por el
    // camino más corto: en cada cruce eligen la salida con menos pasos.
    public static int[,] DistanciasDesde(Vector2Int origen)
    {
        int[,] d = new int[Ancho, Alto];
        for (int x = 0; x < Ancho; x++)
        {
            for (int y = 0; y < Alto; y++)
            {
                d[x, y] = int.MaxValue;
            }
        }
        if (EsMuro(origen))
        {
            return d;
        }
        Queue<Vector2Int> cola = new Queue<Vector2Int>();
        d[origen.x, origen.y] = 0;
        cola.Enqueue(origen);
        Vector2Int[] lados = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        while (cola.Count > 0)
        {
            Vector2Int c = cola.Dequeue();
            foreach (Vector2Int l in lados)
            {
                Vector2Int n = c + l;
                if (!EsMuro(n) && d[n.x, n.y] == int.MaxValue)
                {
                    d[n.x, n.y] = d[c.x, c.y] + 1;
                    cola.Enqueue(n);
                }
            }
        }
        return d;
    }

    // Recorre el mapa desde la casa por anchura (una cola): cada casilla guarda
    // cuántos pasos hay hasta la casa.
    private static void CalcularDistancias()
    {
        for (int x = 0; x < Ancho; x++)
        {
            for (int y = 0; y < Alto; y++)
            {
                distanciaCasa[x, y] = int.MaxValue;
            }
        }
        Queue<Vector2Int> cola = new Queue<Vector2Int>();
        distanciaCasa[CasaX, CasaY] = 0;
        cola.Enqueue(new Vector2Int(CasaX, CasaY));
        Vector2Int[] lados = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        while (cola.Count > 0)
        {
            Vector2Int c = cola.Dequeue();
            foreach (Vector2Int l in lados)
            {
                Vector2Int n = c + l;
                if (!EsMuro(n) && distanciaCasa[n.x, n.y] == int.MaxValue)
                {
                    distanciaCasa[n.x, n.y] = distanciaCasa[c.x, c.y] + 1;
                    cola.Enqueue(n);
                }
            }
        }
    }

    private static bool EsAla(int x, int y)
    {
        return (x == SalaIzquierda || x == SalaDerecha) && Mathf.Abs(y - CasaY) <= 1;
    }

    private static void CrearTramos(System.Random azar)
    {
        float corto = Casilla - 4f;   // Lo que mide la barra entre dos bloques.
        for (int y = 0; y < Alto; y++)
        {
            for (int x = 0; x < Ancho; x++)
            {
                if (!muro[x, y])
                {
                    continue;
                }
                Vector2 c = Centro(x, y);
                Anadir(c, new Vector2(4f, 4f), EsAla(x, y), azar);
                if (x + 1 < Ancho && muro[x + 1, y])
                {
                    Anadir(c + new Vector2(Casilla / 2f, 0f), new Vector2(corto, 4f), EsAla(x, y) && EsAla(x + 1, y), azar);
                }
                if (y + 1 < Alto && muro[x, y + 1])
                {
                    Anadir(c + new Vector2(0f, -Casilla / 2f), new Vector2(4f, corto), EsAla(x, y) && EsAla(x, y + 1), azar);
                }
            }
        }

        // Los mezclamos: es el orden en que los restos llegan a su sitio.
        for (int i = Tramos.Count - 1; i > 0; i--)
        {
            int j = azar.Next(i + 1);
            Tramo t = Tramos[i];
            Tramos[i] = Tramos[j];
            Tramos[j] = t;
        }
    }

    private static void Anadir(Vector2 centro, Vector2 tam, bool deAla, System.Random azar)
    {
        Tramos.Add(new Tramo
        {
            Centro = centro,
            Tam = tam,
            DeAla = deAla,
            Color = Pared,
            Resto = deAla ? Naranja : Colores[azar.Next(Colores.Length)],
        });
    }

    // Los puntos van en las celdas (casillas impares), primero en cruces y
    // esquinas, hasta llegar a PuntosPequenos. Los grandes, en las esquinas.
    private static void ElegirPuntos(System.Random azar)
    {
        PuntosGrandes.Add(new Vector2Int(1, 1));
        PuntosGrandes.Add(new Vector2Int(Ancho - 2, 1));
        PuntosGrandes.Add(new Vector2Int(1, Alto - 2));
        PuntosGrandes.Add(new Vector2Int(Ancho - 2, Alto - 2));

        List<Vector2Int> cruces = new List<Vector2Int>();
        List<Vector2Int> rectos = new List<Vector2Int>();
        for (int y = 1; y < Alto; y += 2)
        {
            for (int x = 1; x < Ancho; x += 2)
            {
                Vector2Int c = new Vector2Int(x, y);
                if (muro[x, y] || EnCasa(c) || EsAla(x - 1, y) || EsAla(x + 1, y) || PuntosGrandes.Contains(c) || c == Salida)
                {
                    continue;
                }
                bool horizontal = !EsMuro(x - 1, y) && !EsMuro(x + 1, y) && EsMuro(x, y - 1) && EsMuro(x, y + 1);
                bool vertical = !EsMuro(x, y - 1) && !EsMuro(x, y + 1) && EsMuro(x - 1, y) && EsMuro(x + 1, y);
                (horizontal || vertical ? rectos : cruces).Add(c);
            }
        }

        Mezclar(cruces, azar);
        Mezclar(rectos, azar);
        foreach (Vector2Int c in cruces)
        {
            if (Puntos.Count < PuntosPequenos) Puntos.Add(c);
        }
        foreach (Vector2Int c in rectos)
        {
            if (Puntos.Count < PuntosPequenos) Puntos.Add(c);
        }
    }

    private static void Mezclar(List<Vector2Int> lista, System.Random azar)
    {
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = azar.Next(i + 1);
            Vector2Int t = lista[i];
            lista[i] = lista[j];
            lista[j] = t;
        }
    }

    // ---------------------------------------------------------------- dibujar

    // Crea el dibujo de un tramo de pared (un rectángulo del color del tramo).
    public static SpriteRenderer DibujarTramo(Tramo t, Sprite cuadrado, Transform padre)
    {
        SpriteRenderer r = Piezas.Crear(cuadrado, t.Color, 1, padre, "Pared");
        Piezas.Rectangulo(r, t.Centro, t.Tam);
        return r;
    }

    // Un punto: pequeño de 2 x 2, grande de 6 x 6.
    public static SpriteRenderer DibujarPunto(Vector2Int c, bool grande, Sprite cuadrado, Transform padre)
    {
        SpriteRenderer r = Piezas.Crear(cuadrado, new Color32(240, 228, 200, 255), 1, padre, grande ? "PuntoGrande" : "Punto");
        float tam = grande ? 6f : 2f;
        Piezas.Rectangulo(r, Centro(c), new Vector2(tam, tam));
        return r;
    }
}
