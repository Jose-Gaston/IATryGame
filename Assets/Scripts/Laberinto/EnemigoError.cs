using System.Collections.Generic;  // Dictionary, List
using UnityEngine;                 // Lo básico de Unity

// Un enemigo del Laberinto: un "Error", un bloque de color que se descoloca
// y se deshace por abajo. Tiene varios estados:
//   - Escribiendo: aparece en la casa, escrito de arriba abajo por un cursor verde.
//   - Esperando: quieto en la casa hasta que le toca salir.
//   - Normal: va por los pasillos según su forma de ser (Caracter):
//       Cazador: siempre va a por ti, por el camino más corto.
//       Esquinas: va de una esquina a otra; al llegar elige otra al azar.
//       Paseante: elige un sitio al azar, va hasta allí y elige otro.
//   - Miedo: después de un punto grande. Oscuro, más lento, huye de ti.
//   - Volviendo: te lo has comido. Solo queda el cursor, que vuelve a la casa
//     por el camino más corto y allí lo vuelve a escribir.
// Con el bug (desde 1:00) puede saltar a otra casilla: antes de saltar
// parpadea en verde y marca con un cuadrado verde dónde va a aparecer.

public class EnemigoError : MonoBehaviour
{
    public enum Caracter { Cazador, Esquinas, Paseante }

    private enum Estado { Escribiendo, Esperando, Normal, Miedo, Volviendo }

    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Vector2 TamCursor = new Vector2(8f, 2f);

    private Laberinto laberinto;
    private Sprite[] normal;      // 4 fotogramas del color de este Error.
    private Sprite[] miedo;       // 4 fotogramas oscuros.
    private Sprite[] miedoFin;    // 4 fotogramas en crema (el miedo se acaba).
    private SpriteRenderer dibujo;
    private SpriteRenderer cursor;

    private Estado estado = Estado.Escribiendo;
    private Vector2 posicion;
    private Vector2Int casilla;
    private Vector2Int direccion = Vector2Int.up;
    private float escrito;        // De 0 a 1: cuánto del dibujo está escrito.
    private float animacion;
    private Caracter caracter;
    private Vector2Int meta;          // Adónde quiere ir (Esquinas y Paseante).
    private int[,] distanciaMeta;     // Pasos que hay desde cada casilla hasta la meta.
    private bool soltarAlAcabar;  // Le han dicho que salga mientras se escribía.

    // El salto del bug: a qué casilla y cuánto falta. "?" = puede no haber salto.
    private Vector2Int? destino;
    private float aviso;
    private SpriteRenderer[] marca;   // Los 4 bordes del cuadrado verde.

    // Los dibujos a medio escribir (solo las filas de arriba). Se crean la
    // primera vez que hacen falta y se guardan para no repetirlos.
    private static readonly Dictionary<Sprite, Sprite[]> partes = new Dictionary<Sprite, Sprite[]>();

    // Su color en el modo minijuegos (MonstruosColor): 0 normal ... 5 dorado.
    //   - Cada color corre un 5 % más.
    //   - Lila: el susto le dura la mitad que a los demás.
    //   - Dorado: siempre huye de ti, nunca hace daño y al comerlo da gold.
    public int Nivel { get; private set; }
    public bool EsDorado => Nivel == MonstruosColor.Dorado;
    private float miedoPropio = -1f;   // Lila: segundos de susto que le quedan.

    private float Rapidez => EsDorado ? 1.25f : 1f + 0.05f * Nivel;

    // ¿Le queda poco susto? (Para parpadear en crema al final.)
    private float QuedaMiedo => Nivel == 4 && miedoPropio > 0f ? miedoPropio : laberinto.MiedoQueda;

    public Vector2 Posicion => posicion;
    public bool Peligroso => estado == Estado.Normal;
    public bool Comestible => estado == Estado.Miedo;
    public bool PuedeSaltar => (estado == Estado.Normal || estado == Estado.Miedo) && destino == null;

    public void Preparar(Laberinto l, Sprite[] dibujosNormal, Sprite[] dibujosMiedo, Sprite[] dibujosMiedoFin,
                         Sprite cuadrado, Vector2Int sitio, Caracter forma)
    {
        laberinto = l;
        normal = dibujosNormal;
        miedo = dibujosMiedo;
        miedoFin = dibujosMiedoFin;
        caracter = forma;
        NuevaMeta();
        dibujo = gameObject.AddComponent<SpriteRenderer>();
        dibujo.sortingOrder = 3;
        cursor = Piezas.Crear(cuadrado, Verde, 4, transform.parent, "Cursor");
        marca = new SpriteRenderer[4];
        for (int i = 0; i < 4; i++)
        {
            marca[i] = Piezas.Crear(cuadrado, Verde, 2, transform.parent, "Marca");
            marca[i].enabled = false;
        }
        casilla = sitio;
        posicion = Mapa.Centro(sitio);
        estado = Estado.Escribiendo;
        escrito = 0f;
    }

    // Le pone un color (y sus dibujos, los mismos que en Quest).
    public void PonerColor(int nivel, Sprite[] dibujos)
    {
        Nivel = nivel;
        if (dibujos != null)
        {
            normal = dibujos;
        }
    }

    // Se va sin que te lo comas (el dorado, si tardas): quita también su
    // cursor y su marca, que no son hijos suyos.
    public void Quitar()
    {
        Destroy(cursor.gameObject);
        foreach (SpriteRenderer m in marca)
        {
            Destroy(m.gameObject);
        }
        Destroy(gameObject);
    }

    // Ya puede salir de la casa.
    public void Soltar()
    {
        if (estado == Estado.Esperando)
        {
            // El dorado sale ya huyendo; los demás, asustados si hay miedo.
            estado = laberinto.HayMiedo || EsDorado ? Estado.Miedo : Estado.Normal;
        }
        else if (estado == Estado.Escribiendo)
        {
            soltarAlAcabar = true;   // Saldrá en cuanto termine de escribirse.
        }
    }

    // Has comido un punto grande: los que andan sueltos se asustan y se dan la vuelta.
    public void Asustar()
    {
        if (EsDorado)
        {
            return;   // Ya va huyendo siempre.
        }
        if (estado == Estado.Normal || estado == Estado.Miedo)
        {
            estado = Estado.Miedo;
            if (Nivel == 4)
            {
                miedoPropio = laberinto.DuracionMiedo * 0.5f;   // El lila se asusta menos.
            }
            if (posicion != Mapa.Centro(casilla))
            {
                casilla += Mapa.Paso(-direccion);
            }
            direccion = -direccion;
        }
    }

    public void SeAcabaElMiedo()
    {
        if (estado == Estado.Miedo && !EsDorado)
        {
            estado = Estado.Normal;
        }
    }

    // Te lo has comido: solo queda el cursor, que vuelve a casa.
    public void Comido()
    {
        estado = Estado.Volviendo;
        CancelarSalto();
    }

    // El bug: dentro de "segundos" saltará a la casilla "d". Mientras tanto
    // parpadea, y en "d" se ve un cuadrado verde.
    public void AvisarSalto(Vector2Int d, float segundos)
    {
        destino = d;
        aviso = segundos;
        // El cuadrado: 4 barras de 1 píxel alrededor de la casilla.
        Vector2 c = Mapa.Centro(d);
        Piezas.Rectangulo(marca[0], c + new Vector2(0f, 6.5f), new Vector2(14f, 1f));
        Piezas.Rectangulo(marca[1], c + new Vector2(0f, -6.5f), new Vector2(14f, 1f));
        Piezas.Rectangulo(marca[2], c + new Vector2(-6.5f, 0f), new Vector2(1f, 12f));
        Piezas.Rectangulo(marca[3], c + new Vector2(6.5f, 0f), new Vector2(1f, 12f));
    }

    private void CancelarSalto()
    {
        destino = null;
        foreach (SpriteRenderer m in marca)
        {
            m.enabled = false;
        }
        if (dibujo != null)
        {
            dibujo.color = Color.white;
        }
    }

    // Se acaba el aviso: salta, salvo que ahora estés demasiado cerca del destino.
    private void Saltar()
    {
        Vector2Int d = destino.Value;
        CancelarSalto();
        if (!laberinto.LejosDelJugador(d) || !(estado == Estado.Normal || estado == Estado.Miedo))
        {
            return;
        }
        laberinto.Chispas(posicion);
        casilla = d;
        posicion = Mapa.Centro(d);
        laberinto.Chispas(posicion);
    }

    private void Update()
    {
        animacion += Time.deltaTime;
        if (!laberinto.Jugando)
        {
            Dibujar();
            return;
        }

        if (destino != null)
        {
            aviso -= Time.deltaTime;
            bool encendido = (int)(aviso * 12f) % 2 == 0;
            foreach (SpriteRenderer m in marca)
            {
                m.enabled = encendido;
            }
            if (aviso <= 0f)
            {
                Saltar();
            }
        }

        switch (estado)
        {
            case Estado.Escribiendo:
                escrito += Time.deltaTime / 0.8f;
                if (escrito >= 1f)
                {
                    escrito = 1f;
                    estado = Estado.Esperando;
                    if (soltarAlAcabar)
                    {
                        soltarAlAcabar = false;
                        Soltar();
                    }
                }
                break;
            case Estado.Normal:
                Mover(laberinto.VelocidadError * Rapidez * Time.deltaTime);
                break;
            case Estado.Miedo:
                // El lila deja de tener miedo antes que los demás.
                if (Nivel == 4 && miedoPropio > 0f)
                {
                    miedoPropio -= Time.deltaTime;
                    if (miedoPropio <= 0f)
                    {
                        estado = Estado.Normal;
                        break;
                    }
                }
                Mover(laberinto.VelocidadMiedo * (EsDorado ? Rapidez : 1f) * Time.deltaTime);
                break;
            case Estado.Volviendo:
                Mover(laberinto.VelocidadVuelta * Time.deltaTime);
                break;
        }
        Dibujar();
    }

    private void Mover(float resto)
    {
        int vueltas = 0;
        while (resto > 0f && vueltas++ < 8)
        {
            if (posicion == Mapa.Centro(casilla))
            {
                if (estado == Estado.Volviendo && casilla == new Vector2Int(Mapa.CasaX, Mapa.CasaY))
                {
                    // Ha llegado a casa: se vuelve a escribir y sale otra vez.
                    escrito = 0f;
                    estado = Estado.Escribiendo;
                    laberinto.Volver(this);
                    return;
                }
                direccion = Elegir();
                casilla += Mapa.Paso(direccion);
            }
            Vector2 objetivo = Mapa.Centro(casilla);
            float falta = Vector2.Distance(posicion, objetivo);
            if (falta <= resto)
            {
                posicion = objetivo;
                resto -= falta;
            }
            else
            {
                posicion = Vector2.MoveTowards(posicion, objetivo, resto);
                resto = 0f;
            }
        }
    }

    // En cada casilla elige por dónde seguir. Nunca da la vuelta, salvo en
    // un callejón sin salida.
    private Vector2Int Elegir()
    {
        List<Vector2Int> opciones = new List<Vector2Int>();
        foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.left, Vector2Int.down, Vector2Int.right })
        {
            if (d != -direccion && !Mapa.EsMuro(casilla + Mapa.Paso(d)))
            {
                opciones.Add(d);
            }
        }
        if (opciones.Count == 0)
        {
            return -direccion;
        }

        // Volviendo: el paso que más le acerca a casa.
        if (estado == Estado.Volviendo)
        {
            Vector2Int mejor = opciones[0];
            foreach (Vector2Int d in opciones)
            {
                if (Mapa.DistanciaACasa(casilla + Mapa.Paso(d)) < Mapa.DistanciaACasa(casilla + Mapa.Paso(mejor)))
                {
                    mejor = d;
                }
            }
            return mejor;
        }

        // Con miedo: el paso que más le aleja de ti (en línea recta; así
        // huye un poco a lo loco, que es más fácil de pillar).
        if (estado == Estado.Miedo)
        {
            Vector2 tu = laberinto.Jugador;
            Vector2Int mejor = opciones[0];
            float mejorDistancia = -1f;
            foreach (Vector2Int d in opciones)
            {
                float dist = (Mapa.Centro(casilla + Mapa.Paso(d)) - tu).sqrMagnitude;
                if (dist > mejorDistancia)
                {
                    mejorDistancia = dist;
                    mejor = d;
                }
            }
            return mejor;
        }

        // Normal: cada uno va hacia su meta por el camino más corto.
        if (caracter == Caracter.Cazador)
        {
            // Su meta eres tú: se recalcula en cada cruce porque te mueves.
            distanciaMeta = Mapa.DistanciasDesde(Mapa.CasillaDe(laberinto.Jugador));
        }
        else if (casilla == meta || distanciaMeta == null)
        {
            NuevaMeta();   // Ha llegado (o aún no tenía): elige otro sitio.
        }

        // De las salidas posibles, la que deja menos pasos hasta la meta.
        Vector2Int elegida = opciones[0];
        int menos = int.MaxValue;
        foreach (Vector2Int d in opciones)
        {
            Vector2Int n = casilla + Mapa.Paso(d);
            if (distanciaMeta[n.x, n.y] < menos)
            {
                menos = distanciaMeta[n.x, n.y];
                elegida = d;
            }
        }
        return elegida;
    }

    // Elige un sitio nuevo al que ir y calcula el camino hasta él.
    private void NuevaMeta()
    {
        if (caracter == Caracter.Esquinas)
        {
            // Las esquinas son las de los puntos grandes. Nunca repite la misma.
            List<Vector2Int> esquinas = new List<Vector2Int>(Mapa.PuntosGrandes);
            esquinas.Remove(meta);
            meta = esquinas[Random.Range(0, esquinas.Count)];
        }
        else
        {
            // Cualquier casilla de pasillo fuera de la casa.
            do
            {
                meta = new Vector2Int(Random.Range(1, Mapa.Ancho - 1), Random.Range(1, Mapa.Alto - 1));
            }
            while (Mapa.EsMuro(meta) || Mapa.EnCasa(meta) || meta == casilla);
        }
        distanciaMeta = Mapa.DistanciasDesde(meta);
    }

    private void Dibujar()
    {
        int fotograma = (int)(animacion * 8f) % 4;
        Vector3 centro = Piezas.Ajustar(posicion, new Vector2(12f, 12f));

        if (estado == Estado.Volviendo)
        {
            // Solo el cursor, parpadeando.
            dibujo.enabled = false;
            cursor.enabled = (int)(animacion * 8f) % 2 == 0;
            Piezas.Rectangulo(cursor, posicion + new Vector2(0f, -4f), TamCursor);
            transform.position = centro;
            return;
        }

        Sprite[] lista = normal;
        if (estado == Estado.Miedo && !EsDorado)   // El dorado huye con su color.
        {
            // En los últimos 2 segundos de miedo parpadea en crema.
            bool fin = QuedaMiedo < 2f && (int)(QuedaMiedo * 6f) % 2 == 0;
            lista = fin ? miedoFin : miedo;
        }

        if (estado == Estado.Escribiendo)
        {
            // Solo las filas ya escritas, y el cursor justo debajo.
            int filas = Mathf.Clamp(Mathf.FloorToInt(escrito * 12f), 0, 12);
            dibujo.enabled = filas > 0;
            if (filas > 0)
            {
                dibujo.sprite = Parte(lista[fotograma], filas);
            }
            cursor.enabled = true;
            Piezas.Rectangulo(cursor, posicion + new Vector2(0f, 6f - filas - 1f), TamCursor);
            // El dibujo parcial tiene el punto de apoyo arriba: lo ponemos en el borde de arriba.
            transform.position = centro + new Vector3(0f, 6f, 0f);
            return;
        }

        dibujo.enabled = true;
        dibujo.sprite = lista[fotograma];
        // Avisando de un salto: se tiñe de verde a ratos.
        bool verde = destino != null && (int)(aviso * 12f) % 2 == 0;
        dibujo.color = verde ? new Color(0.5f, 1f, 0.6f, 1f) : Color.white;
        cursor.enabled = false;
        transform.position = centro;
    }

    // Las "filas" de arriba de un dibujo de 12 x 12. Sprite.Create recorta un
    // trozo de la misma imagen; el punto de apoyo (pivot) es el borde de arriba.
    private static Sprite Parte(Sprite entero, int filas)
    {
        if (filas >= 12)
        {
            filas = 12;
        }
        if (!partes.TryGetValue(entero, out Sprite[] lista))
        {
            lista = new Sprite[13];
            partes[entero] = lista;
        }
        if (lista[filas] == null)
        {
            Rect r = entero.rect;
            Rect trozo = new Rect(r.x, r.y + r.height - filas, r.width, filas);
            lista[filas] = Sprite.Create(entero.texture, trozo, new Vector2(0.5f, 1f), 1f);
            lista[filas].texture.filterMode = FilterMode.Point;
        }
        return lista[filas];
    }

    private void OnDestroy()
    {
        if (cursor != null)
        {
            Destroy(cursor.gameObject);
        }
        if (marca != null)
        {
            foreach (SpriteRenderer m in marca)
            {
                if (m != null) Destroy(m.gameObject);
            }
        }
    }
}
