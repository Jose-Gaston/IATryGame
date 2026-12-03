using System.Collections;           // IEnumerator, para las corrutinas
using System.Collections.Generic;   // List
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.SceneManagement;  // SceneManager, para cambiar de escena
using UnityEngine.UI;               // Text

// El paso de Enjambre a Laberinto (va en la escena de Enjambre):
//   1. Caes en picado hacia abajo del todo: las estrellas suben cada vez más
//      rápido, en rayas, y la nave tiembla y se hace pequeña.
//   2. Los restos de los bichos y de la araña salen volando y dibujan las
//      paredes del laberinto. Cada tramo destella al encajar y se vuelve verde.
//   3. La nave pierde las alas, que vuelan a ser las paredes de la casa.
//   4. Lo que queda es un cubo con boca. Salen los puntos y el reloj.
// El último fotograma es igual que el primero de la escena del Laberinto.
// Todo va con un único reloj "t", como la rotura del rival en Rebote.

public class PasoLaberinto : MonoBehaviour
{
    [SerializeField] private Estrellas estrellas;
    [SerializeField] private Sprite cuadrado;
    [SerializeField] private Sprite nave;
    [SerializeField] private Sprite naveSinAlas;
    [Tooltip("La boca del cubo mirando a la derecha: cerrada, medio y abierta.")]
    [SerializeField] private Sprite[] cubo = new Sprite[3];
    [SerializeField] private Text reloj;
    [SerializeField] private string escenaSiguiente = "04_Laberinto";

    [Header("Ritmo (segundos desde que empieza)")]
    [SerializeField] private float empiezanRestos = 0.8f;
    [SerializeField] private float duracionRestos = 1.6f;
    [Tooltip("Lo que tarda cada resto en llegar a su sitio.")]
    [SerializeField] private float vueloResto = 0.55f;
    [SerializeField] private float sueltaAlas = 2.5f;
    [SerializeField] private float apareceCubo = 2.9f;
    [SerializeField] private float salenPuntos = 3.4f;
    [SerializeField] private float saleReloj = 4.0f;
    [SerializeField] private float final = 4.6f;

    private static readonly Color Crema = new Color32(240, 228, 200, 255);
    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color Naranja = new Color32(245, 166, 91, 255);

    // Lo que hace cada resto: su trocito volando y su tramo de pared.
    private class Resto
    {
        public Mapa.Tramo Tramo;
        public SpriteRenderer Trocito;
        public SpriteRenderer Pared;
        public float Sale;      // Segundo en que sale volando.
        public float Angulo;    // Hacia dónde sale.
    }

    // Lo llama Enjambre con "yield return paso.Hacer(desde)": desde es dónde
    // está la nave (en el centro de la pantalla).
    public IEnumerator Hacer(Vector2 desde)
    {
        Transform padre = transform;
        SpriteRenderer dibujoNave = Piezas.Crear(nave, Color.white, 4, padre, "NaveCayendo");
        SpriteRenderer dibujoCubo = Piezas.Crear(cubo[0], Color.white, 4, padre, "Cubo");
        dibujoCubo.enabled = false;
        SpriteRenderer rayita = Piezas.Crear(cuadrado, Verde, 5, padre, "Fallo");
        rayita.enabled = false;

        // Preparamos todos los restos (los de las alas aparte).
        List<Resto> restos = new List<Resto>();
        List<Resto> alas = new List<Resto>();
        int normales = 0;
        foreach (Mapa.Tramo tramo in Mapa.Tramos)
        {
            if (!tramo.DeAla) normales++;
        }
        int i = 0;
        foreach (Mapa.Tramo tramo in Mapa.Tramos)
        {
            Resto r = new Resto { Tramo = tramo, Angulo = Random.value * Mathf.PI * 2f };
            r.Pared = Mapa.DibujarTramo(tramo, cuadrado, padre);
            r.Pared.enabled = false;
            if (tramo.DeAla)
            {
                r.Sale = sueltaAlas;
                alas.Add(r);
            }
            else
            {
                r.Sale = empiezanRestos + duracionRestos * i / normales;
                r.Trocito = Piezas.Crear(cuadrado, tramo.Resto, 2, padre, "Resto");
                r.Trocito.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
                r.Trocito.enabled = false;
                i++;
            }
            restos.Add(r);
        }

        // Los puntos, todavía escondidos.
        List<SpriteRenderer> puntos = new List<SpriteRenderer>();
        foreach (Vector2Int c in Mapa.Puntos)
        {
            puntos.Add(Mapa.DibujarPunto(c, false, cuadrado, padre));
        }
        List<SpriteRenderer> grandes = new List<SpriteRenderer>();
        foreach (Vector2Int c in Mapa.PuntosGrandes)
        {
            grandes.Add(Mapa.DibujarPunto(c, true, cuadrado, padre));
        }
        foreach (SpriteRenderer p in puntos) p.enabled = false;
        foreach (SpriteRenderer p in grandes) p.enabled = false;

        bool estrellasApagandose = false;
        Vector2 casa = Mapa.Centro(Mapa.CasaX, Mapa.CasaY);
        Vector2 salida = Mapa.Centro(Mapa.Salida);   // Donde aterrizas.

        for (float t = 0f; t < final; t += Time.deltaTime)
        {
            // --- 1. La caída: las estrellas aceleran hacia arriba.
            float acel = Mathf.Clamp01(t / 1.2f);
            estrellas.Rapidez = -(1f + 14f * acel * acel);
            estrellas.Raya = 1f + 6f * acel;
            if (t > 2.6f && !estrellasApagandose)
            {
                estrellas.Desaparecer(0.6f);
                estrellasApagandose = true;
            }

            // La nave baja hasta la salida, tiembla, se encoge y a ratos falla en verde.
            float tiembla = t < 2.4f ? Mathf.Round(Mathf.Sin(t * 47f) * 2f * acel) : 0f;
            float escala = 1f - 0.35f * Piezas.Suave(t / 2.4f);
            bool fallo = t > 0.4f && (int)(t * 12f) % 5 == 0;
            Vector2 donde = Vector2.Lerp(desde, salida, Piezas.Suave(t / 2.4f));
            dibujoNave.enabled = t < apareceCubo;
            dibujoNave.sprite = t < sueltaAlas ? nave : naveSinAlas;
            dibujoNave.transform.localScale = new Vector3(escala, escala, 1f);
            dibujoNave.transform.position = new Vector3(Mathf.Round(donde.x + tiembla + (fallo ? 3f : 0f)), Mathf.Round(donde.y), 0f);
            rayita.enabled = fallo && t < apareceCubo;
            Piezas.Rectangulo(rayita, donde + new Vector2(tiembla, 0f), new Vector2(12f, 1f));

            // --- 2. Los restos vuelan a su sitio.
            foreach (Resto r in restos)
            {
                float k = (t - r.Sale) / (r.Tramo.DeAla ? 0.6f : vueloResto);
                if (k <= 0f)
                {
                    continue;
                }
                if (k < 1f)
                {
                    if (r.Tramo.DeAla)
                    {
                        continue;   // Las alas se dibujan abajo, todas juntas.
                    }
                    // Salen desde la nave en todas direcciones y van a su tramo
                    // haciendo una curva (empiezan algo por encima).
                    Vector2 origen = donde + new Vector2(Mathf.Cos(r.Angulo) * 8f, Mathf.Sin(r.Angulo) * 6f + 40f * (1f - k));
                    float s = Piezas.Suave(k);
                    Vector2 p = Vector2.Lerp(origen, r.Tramo.Centro, s);
                    p.x += Mathf.Sin(r.Angulo * 7f + t * 9f) * 6f * (1f - k);
                    r.Trocito.enabled = true;
                    r.Trocito.transform.position = Piezas.Ajustar(p, new Vector2(2f, 2f));
                }
                else
                {
                    if (r.Trocito != null)
                    {
                        Destroy(r.Trocito.gameObject);
                        r.Trocito = null;
                    }
                    // Al encajar destella en crema un momento y se queda verde.
                    float encajado = t - r.Sale - (r.Tramo.DeAla ? 0.6f : vueloResto);
                    r.Pared.enabled = true;
                    r.Pared.color = encajado < 0.06f ? Crema : r.Tramo.Color;
                }
            }

            // --- 3. Las alas: dos trocitos naranjas que saltan a las paredes de la casa.
            DibujarAlas(alas, t, salida, casa, padre);

            // --- 4. El cubo: crece un poco y empieza a abrir y cerrar la boca.
            if (t >= apareceCubo)
            {
                float c = Mathf.Clamp01((t - apareceCubo) / 0.25f);
                float tam = Mathf.Round(8f + 4f * c) / 12f;
                dibujoCubo.enabled = true;
                dibujoCubo.transform.localScale = new Vector3(tam, tam, 1f);
                dibujoCubo.transform.position = new Vector3(salida.x, salida.y, 0f);
                dibujoCubo.sprite = t < salenPuntos ? cubo[0] : cubo[Boca(t - salenPuntos)];
            }

            // --- 5. Los puntos salen desde el cubo hacia fuera, y luego el reloj.
            if (t > salenPuntos)
            {
                float radio = (t - salenPuntos) * 380f;
                for (int j = 0; j < puntos.Count; j++)
                {
                    puntos[j].enabled = Alcanza(Mapa.Puntos[j], salida, radio);
                }
                for (int j = 0; j < grandes.Count; j++)
                {
                    grandes[j].enabled = Alcanza(Mapa.PuntosGrandes[j], salida, radio) && PuntoGrandeVisible(t);
                }
            }
            if (reloj != null)
            {
                reloj.gameObject.SetActive(t > saleReloj);
                reloj.text = "3:00";
            }

            yield return null;
        }

        SceneManager.LoadScene(escenaSiguiente);
    }

    // Las dos alas son 4 cuadraditos naranjas que saltan desde la nave
    // haciendo un arco hasta las paredes de los lados de la casa; al llegar
    // aparecen esas paredes (ya en verde).
    private SpriteRenderer[] trozosAla;

    private void DibujarAlas(List<Resto> alas, float t, Vector2 salida, Vector2 casa, Transform padre)
    {
        if (trozosAla == null)
        {
            trozosAla = new SpriteRenderer[8];
            for (int i = 0; i < trozosAla.Length; i++)
            {
                trozosAla[i] = Piezas.Crear(cuadrado, Naranja, 3, padre, "Ala");
                trozosAla[i].transform.localScale = new Vector3(0.5f, 0.5f, 1f);
                trozosAla[i].enabled = false;
            }
        }
        float k = (t - sueltaAlas) / 0.6f;
        for (int lado = 0; lado < 2; lado++)
        {
            float signo = lado == 0 ? -1f : 1f;
            Vector2 desde = salida + new Vector2(signo * 8f, 0f);
            Vector2 hasta = casa + new Vector2(signo * 36f, 0f);   // Las paredes de la casa (3 casillas).
            Vector2 p = Vector2.Lerp(desde, hasta, Piezas.Suave(k));
            p.y += Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 30f;
            for (int b = 0; b < 4; b++)
            {
                SpriteRenderer r = trozosAla[lado * 4 + b];
                r.enabled = k > 0f && k < 1f;
                r.transform.position = Piezas.Ajustar(p + new Vector2(b % 2 * 2f, -(b / 2) * 2f), new Vector2(2f, 2f));
            }
        }
    }

    // La boca se abre y se cierra unas 2 veces por segundo: 0, 1, 2, 1, 0...
    public static int Boca(float t)
    {
        int paso = (int)(t * 12f) % 4;
        return paso == 3 ? 1 : paso;
    }

    // Los puntos grandes parpadean (2 de cada 3 tiempos encendidos).
    public static bool PuntoGrandeVisible(float t)
    {
        return (int)(t * 3f) % 3 != 0;
    }

    private static bool Alcanza(Vector2Int c, Vector2 desde, float radio)
    {
        Vector2 d = Mapa.Centro(c) - desde;
        return new Vector2(d.x, d.y * 1.6f).magnitude < radio;
    }
}
