using System.Collections;              // IEnumerator
using System.Collections.Generic;      // List
using UnityEngine;                     // Lo básico de Unity
using UnityEngine.SceneManagement;     // SceneManager
using UnityEngine.UI;                  // Text

// El paso del Laberinto a Salto. Ocurre al final de la escena del Laberinto,
// cuando el reloj llega a 0:00:
//   1. Los Error se rompen en chispas verdes y los puntos se apagan.
//   2. La vista gira: el laberinto da un cuarto de vuelta alrededor del cubo.
//   3. Llega la gravedad: las paredes caen y se aplastan contra el suelo,
//      que se va formando como una raya verde.
//   4. Destello: la raya se convierte en la primera isla, aparece el cielo y
//      al cubo le salen las patas.
//   5. Se carga la escena "Salto", cuyo primer fotograma es idéntico a este.

public class PasoSalto : MonoBehaviour
{
    [SerializeField] private Sprite cuadrado;
    [SerializeField] private Sprite fondoIslas;
    [SerializeField] private Sprite cuboConPatas;     // Cubo_Quieto de Salto.
    [SerializeField] private Text reloj;
    [SerializeField] private string escenaSiguiente = "05_Salto";

    [Header("Tiempos")]
    [SerializeField] private float giro = 0.9f;
    [SerializeField] private float gravedad = 700f;

    private static readonly Color Verde = new Color32(72, 181, 111, 255);
    private static readonly Color Crema = new Color32(242, 239, 230, 255);
    private const float Suelo = DibujoSalto.SueloY;

    // Lo llama Laberinto cuando el reloj llega a cero.
    public void Empezar(List<SpriteRenderer> paredes, List<EnemigoError> errores, Cubo cubo)
    {
        StartCoroutine(Paso(paredes, errores, cubo));
    }

    private IEnumerator Paso(List<SpriteRenderer> paredes, List<EnemigoError> errores, Cubo cubo)
    {
        // El cubo deja de moverse solo: a partir de aquí lo movemos nosotros.
        cubo.enabled = false;
        SpriteRenderer dibujoCubo = cubo.GetComponent<SpriteRenderer>();
        Vector2 posCubo = cubo.Posicion;
        reloj.gameObject.SetActive(false);

        // --- 1. Los Error se rompen en chispas verdes.
        foreach (EnemigoError e in errores)
        {
            if (e != null)
            {
                Chispas(e.Posicion, Verde, 8);
                Destroy(e.gameObject);
            }
        }
        yield return new WaitForSeconds(0.6f);

        // --- 2. La vista gira. Metemos las paredes en un "eje" que está en
        // el cubo y lo giramos 90 grados. Al cubo no lo tocamos: él no gira.
        Transform eje = new GameObject("Eje").transform;
        eje.position = posCubo;
        foreach (SpriteRenderer r in paredes)
        {
            r.transform.SetParent(eje, true);
        }
        for (float t = 0f; t < giro; t += Time.deltaTime)
        {
            float k = Piezas.Suave(t / giro);
            eje.rotation = Quaternion.Euler(0f, 0f, 90f * k);
            yield return null;
        }
        eje.rotation = Quaternion.Euler(0f, 0f, 90f);

        // Después del giro, cada pared vuelve a ser un rectángulo recto: su
        // ancho y su alto se han intercambiado.
        List<(SpriteRenderer r, Vector2 centro, Vector2 tam, float vel, float espera)> caen =
            new List<(SpriteRenderer, Vector2, Vector2, float, float)>();
        foreach (SpriteRenderer r in paredes)
        {
            Vector2 centro = r.transform.position;
            Vector2 tam = new Vector2(r.transform.lossyScale.y, r.transform.lossyScale.x) * 4f;
            r.transform.SetParent(transform, true);
            Piezas.Rectangulo(r, centro, tam);
            r.transform.rotation = Quaternion.identity;
            // Las de abajo caen antes: así parece que se va apilando.
            float espera = Mathf.Max(0f, (centro.y - Suelo) / 900f) + Random.Range(0f, 0.08f);
            caen.Add((r, centro, tam, 0f, espera));
        }
        Destroy(eje.gameObject);

        // --- 3. La gravedad. Una raya verde va creciendo en el suelo.
        SpriteRenderer raya = Piezas.Crear(cuadrado, Verde, 1, transform, "Raya");
        float rayaIzq = posCubo.x, rayaDer = posCubo.x;
        Piezas.Rectangulo(raya, new Vector2(posCubo.x, Suelo - 2f), new Vector2(1f, 4f));

        float velCubo = 0f;
        bool cuboEnSuelo = false;
        float reloj2 = 0f;
        int quedan = caen.Count;
        while (quedan > 0 || !cuboEnSuelo)
        {
            float dt = Time.deltaTime;
            reloj2 += dt;
            quedan = 0;
            for (int i = 0; i < caen.Count; i++)
            {
                var c = caen[i];
                if (c.r == null)
                {
                    continue;
                }
                quedan++;
                if (reloj2 < c.espera)
                {
                    continue;
                }
                c.vel += gravedad * dt;
                c.centro.y -= c.vel * dt;
                float abajo = c.centro.y - c.tam.y / 2f;
                if (abajo <= Suelo)
                {
                    // Se aplasta: se queda en el suelo y se hace más baja
                    // hasta desaparecer dentro de la raya.
                    c.tam.y -= (Suelo - abajo);
                    c.centro.y = Suelo + c.tam.y / 2f;
                    float izq = c.centro.x - c.tam.x / 2f, der = c.centro.x + c.tam.x / 2f;
                    rayaIzq = Mathf.Min(rayaIzq, Mathf.Max(izq, DibujoSalto.PrimeraIslaIzquierda));
                    rayaDer = Mathf.Max(rayaDer, Mathf.Min(der, DibujoSalto.PrimeraIslaDerecha));
                    if (c.tam.y <= 0.5f)
                    {
                        if (Random.value < 0.15f)
                        {
                            Chispas(new Vector2(c.centro.x, Suelo), Verde, 2);
                        }
                        Destroy(c.r.gameObject);
                        c.r = null;
                        caen[i] = c;
                        continue;
                    }
                }
                Piezas.Rectangulo(c.r, c.centro, c.tam);
                caen[i] = c;
            }
            Piezas.Rectangulo(raya, new Vector2((rayaIzq + rayaDer) / 2f, Suelo - 2f), new Vector2(Mathf.Max(1f, rayaDer - rayaIzq), 4f));

            // El cubo también cae (aún es el del laberinto, de 12 x 12).
            if (!cuboEnSuelo && reloj2 > 0.15f)
            {
                velCubo += gravedad * dt;
                posCubo.y -= velCubo * dt;
                if (posCubo.y - 6f <= Suelo)
                {
                    posCubo.y = Suelo + 6f;
                    cuboEnSuelo = true;
                }
                cubo.transform.position = Piezas.Ajustar(posCubo, new Vector2(12f, 12f));
            }
            yield return null;
        }

        // La raya termina de crecer hasta los bordes de la primera isla.
        float desdeIzq = rayaIzq, desdeDer = rayaDer;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            float k = Piezas.Suave(t / 0.35f);
            rayaIzq = Mathf.Lerp(desdeIzq, DibujoSalto.PrimeraIslaIzquierda, k);
            rayaDer = Mathf.Lerp(desdeDer, DibujoSalto.PrimeraIslaDerecha, k);
            Piezas.Rectangulo(raya, new Vector2((rayaIzq + rayaDer) / 2f, Suelo - 2f), new Vector2(rayaDer - rayaIzq, 4f));
            yield return null;
        }

        // --- 4. Destello: aparece la isla, el cielo y las patas.
        SpriteRenderer destello = Piezas.Crear(cuadrado, Crema, 40, transform, "Destello");
        Piezas.Rectangulo(destello, Vector2.zero, new Vector2(484f, 274f));
        yield return new WaitForSeconds(0.08f);

        Destroy(raya.gameObject);
        DibujoSalto.Isla(cuadrado, transform, DibujoSalto.PrimeraIslaIzquierda, DibujoSalto.PrimeraIslaDerecha, Suelo, DibujoSalto.CapasSuelo);
        Camera camara = Camera.main;
        SpriteRenderer cielo = Piezas.Crear(fondoIslas, Color.white, -20, camara.transform, "Fondo");
        cielo.transform.localPosition = new Vector3(0f, 0f, 10f);

        // Le salen las patas: el cubo de 12 x 14 queda con el pie en el suelo.
        dibujoCubo.sprite = cuboConPatas;
        dibujoCubo.flipX = false;
        dibujoCubo.transform.rotation = Quaternion.identity;
        Vector2 final = new Vector2(posCubo.x, Suelo + 7f);
        cubo.transform.position = Piezas.Ajustar(final, new Vector2(12f, 14f));

        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            destello.color = new Color(Crema.r, Crema.g, Crema.b, 1f - t / 0.4f);
            yield return null;
        }
        Destroy(destello.gameObject);
        yield return new WaitForSeconds(0.3f);

        // --- 5. A Salto. Su primer fotograma es este mismo.
        SceneManager.LoadScene(escenaSiguiente);
    }

    private void Chispas(Vector2 centro, Color color, int cuantas)
    {
        for (int k = 0; k < cuantas; k++)
        {
            SpriteRenderer r = Piezas.Crear(cuadrado, color, 5, transform, "Chispa");
            float a = (k + 0.5f) * Mathf.PI * 2f / cuantas;
            Vector2 v = new Vector2(Mathf.Cos(a) * 80f, 50f + Mathf.Sin(a) * 60f);
            r.transform.localScale = new Vector3(0.5f, 0.5f, 1f);   // 2 x 2 píxeles.
            r.gameObject.AddComponent<Trozo>().Lanzar(centro, v, new Vector2(2f, 2f), 0.5f, -300f);
        }
    }
}
