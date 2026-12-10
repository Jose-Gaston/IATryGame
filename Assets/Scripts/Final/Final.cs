using System.Collections;           // IEnumerator, para las corrutinas
using UnityEngine;                  // Lo básico de Unity
using UnityEngine.SceneManagement;  // Para volver al menú al acabar
using UnityEngine.UI;               // Text, para el letrero de FIN

// El final del juego, después de vencer al virus. Todo se ve en primera
// persona, como la intro, y va solo de principio a fin:
//   1. Despiertas tirado en el suelo de tu cuarto: te despiertan unos golpes
//      en la puerta y los párpados se abren poco a poco.
//   2. Abres la puerta: no hay nadie, solo una caja en el felpudo.
//   3. Abres la caja: dentro está el caballo de madera que compraste.
//   4. Esa noche: duermes en la cama, de espaldas, con unas Zzz que van
//      saliendo. El caballito está en la mesa del fondo. La cámara se le
//      acerca... y se le encienden los ojos. El virus vuelve a dar las gracias.
//   5. FIN. Al pulsar, vuelta al menú de inicio.
// Los textos están en el Inspector para poder afinarlos sin tocar el código.

public class Final : MonoBehaviour
{
    [Header("Dibujos (480 x 270, todos del mismo tamaño que la pantalla)")]
    [SerializeField] private Sprite suelo;
    [SerializeField] private Sprite sueloGolpes;     // El mismo, con las marcas de los golpes en la puerta.
    [SerializeField] private Sprite puerta;
    [SerializeField] private Sprite caja;
    [Tooltip("Tú durmiendo, de noche. Un dibujo por cada Zzz: 0, 1, 2 y 3 zetas.")]
    [SerializeField] private Sprite[] dormir;
    [Tooltip("Segundos que dura cada dibujo de las Zzz.")]
    [SerializeField] private float ritmoZetas = 0.7f;
    [SerializeField] private Sprite ojos;            // Los ojos rojos encendidos, aparte.

    [Header("Piezas de la escena")]
    [SerializeField] private Dialogo dialogo;
    [SerializeField] private Text letrero;           // Donde se escribe "FIN".

    [Header("Textos (por afinar)")]
    [TextArea] [SerializeField] private string fraseDespertar = "Vaya sueño más raro...";
    [TextArea] [SerializeField] private string fraseVoy = "¡Ya voy, ya voy!";
    [TextArea] [SerializeField] private string frasePuerta = "¿Hola? ... ¿No hay nadie?";
    [TextArea] [SerializeField] private string fraseCaja = "Anda... ¡si era de verdad!";
    [TextArea] [SerializeField] private string fraseNoche = "> Gracias...";
    [Tooltip("La palabra grande del final. Se dibuja al doble de tamaño.")]
    [SerializeField] private string fraseTitulo = "FIN";
    [Tooltip("Lo que va debajo, a tamaño normal.")]
    [TextArea] [SerializeField] private string fraseFin = "Gracias por jugar :D\n\nUn juego de Josep Maria Wänseth Rodriguez";

    [Tooltip("Escena a la que se vuelve al pulsar en el FIN: el menú de inicio.")]
    [SerializeField] private string escenaSiguiente = "00_Menu";

    // Dónde están los ojos del caballito y a qué punto se acerca la cámara,
    // en unidades del mundo (1 unidad = 1 píxel; el centro de la pantalla es 0, 0).
    private static readonly Vector2 SitioOjos = new Vector2(-42f, -11f);
    private static readonly Vector2 SitioZoom = new Vector2(-80f, 7.5f);

    private Camera camara;
    private SpriteRenderer fondo, dibujoOjos, fundido, parpadoArriba, parpadoAbajo;
    private float temblor;          // Segundos que le quedan a la cámara temblando.
    private Vector3 sitioCamara;    // Dónde está la cámara sin temblar.

    private void Start()
    {
        camara = Camera.main;
        sitioCamara = camara.transform.position;

        // Has terminado el juego: en el menú ya no sale "Continuar".
        Progreso.BorrarPartida();
        // Y ganas el set especial de esta dificultad (y los de las más fáciles).
        Skins.Superar(Vidas.Modo);

        // Un cuadrado blanco hecho por código: sirve para el fundido y los párpados.
        Sprite blanco = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 1f);

        fondo = Piezas.Crear(suelo, Color.white, 0, transform, "Fondo");
        dibujoOjos = Piezas.Crear(ojos, new Color(1f, 1f, 1f, 0f), 5, transform, "Ojos");
        dibujoOjos.transform.position = new Vector3(SitioOjos.x, SitioOjos.y, 0f);

        // Los párpados son dos barras negras que tapan media pantalla cada una.
        // Van pegadas a la cámara para que no se muevan con el zoom.
        parpadoArriba = Piezas.Crear(blanco, Color.black, 400, camara.transform, "ParpadoArriba");
        parpadoAbajo = Piezas.Crear(blanco, Color.black, 400, camara.transform, "ParpadoAbajo");
        parpadoArriba.transform.localScale = parpadoAbajo.transform.localScale = new Vector3(484f / 4f, 140f / 4f, 1f);
        Parpados(0f);

        fundido = Piezas.Crear(blanco, Color.black, 500, camara.transform, "Fundido");
        fundido.transform.localScale = new Vector3(484f / 4f, 274f / 4f, 1f);
        fundido.transform.localPosition = new Vector3(0f, 0f, 10f);
        SetFundido(1f);

        if (letrero != null)
        {
            letrero.gameObject.SetActive(false);
        }

        StartCoroutine(Secuencia());
    }

    // El temblor de la cámara (los golpes en la puerta), cada fotograma.
    private void LateUpdate()
    {
        Vector3 p = sitioCamara;
        if (temblor > 0f)
        {
            temblor -= Time.deltaTime;
            p += new Vector3(Random.Range(-2, 3), Random.Range(-1, 2), 0f);
        }
        camara.transform.position = p;
    }

    private IEnumerator Secuencia()
    {
        // --- 1. En el suelo, a oscuras. Toc, toc.
        SetFundido(0f);   // Ya no hace falta: los párpados están cerrados.
        yield return new WaitForSeconds(1.2f);
        yield return Golpes();
        yield return AbrirOjos(0.35f, 0.6f);     // Entreabre...
        yield return AbrirOjos(0.1f, 0.3f);      // ...le pesan...
        yield return AbrirOjos(1f, 1.2f);        // ...y los abre del todo.
        yield return new WaitForSeconds(0.6f);
        yield return dialogo.Protagonista(fraseDespertar);
        yield return Golpes();
        yield return dialogo.Protagonista(fraseVoy);
        yield return Fundir(0f, 1f, 0.8f);

        // --- 2. La puerta: no hay nadie, solo una caja.
        fondo.sprite = puerta;
        yield return Fundir(1f, 0f, 0.8f);
        yield return new WaitForSeconds(1.2f);
        yield return dialogo.Protagonista(frasePuerta);
        yield return Fundir(0f, 1f, 0.8f);

        // --- 3. La caja: dentro está el caballo de madera.
        fondo.sprite = caja;
        yield return Fundir(1f, 0f, 0.8f);
        yield return new WaitForSeconds(0.8f);
        yield return dialogo.Protagonista(fraseCaja);
        yield return Fundir(0f, 1f, 1f);

        // --- 4. Esa noche, en la cama. Las Zzz salen solas mientras tanto
        // y la cámara se acerca despacio al caballito de la mesa.
        fondo.sprite = dormir[0];
        StartCoroutine(Zetas());
        yield return new WaitForSeconds(0.6f);
        yield return Fundir(1f, 0f, 1.2f);
        yield return new WaitForSeconds(2.5f);
        yield return Acercar(2f, 5f);
        yield return new WaitForSeconds(1.5f);

        // Se encienden los ojos: un par de chispazos y se quedan encendidos.
        // La música se va y suena el zumbido de los ojos rojos.
        Sonido.Parar();
        Sonido.Efecto("OjosRojos");
        float[] chispazos = { 0.08f, 0.15f, 0.06f, 0.4f };
        for (int i = 0; i < chispazos.Length; i++)
        {
            dibujoOjos.color = (i % 2 == 0) ? Color.white : new Color(1f, 1f, 1f, 0f);
            yield return new WaitForSeconds(chispazos[i]);
        }
        dibujoOjos.color = Color.white;
        yield return new WaitForSeconds(0.8f);
        // El virus habla solo, como en todo el juego: su frase se va sola.
        yield return dialogo.Virus(fraseNoche);
        yield return new WaitForSeconds(0.8f);

        // --- 5. Fundido y FIN.
        yield return Fundir(0f, 1f, 1.5f);
        if (letrero != null)
        {
            // Lo ponemos en el centro de la pantalla, sea cual sea su sitio en la escena.
            RectTransform rt = letrero.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(400f, 90f);
            letrero.alignment = TextAnchor.MiddleCenter;
            letrero.horizontalOverflow = HorizontalWrapMode.Overflow;
            letrero.verticalOverflow = VerticalWrapMode.Overflow;
            letrero.text = Idioma.T(fraseFin);
            letrero.gameObject.SetActive(true);

            // El título va en una copia del letrero, al doble de tamaño y más arriba.
            // No usamos la etiqueta <size> porque la fuente píxel es un dibujo
            // fijo y no sabe cambiar de tamaño: con escala 2 cada píxel se ve doble.
            Text titulo = Instantiate(letrero, letrero.transform.parent);
            titulo.name = "TituloFin";
            titulo.text = Idioma.T(fraseTitulo);
            titulo.rectTransform.localScale = new Vector3(2f, 2f, 1f);
            titulo.rectTransform.anchoredPosition = new Vector2(0f, 45f);
            letrero.rectTransform.anchoredPosition = new Vector2(0f, -15f);
        }
        yield return new WaitForSeconds(1f);
        // (La nota de silencio y la M no cuentan como "pulsar".)
        while (!((Input.anyKeyDown || Input.GetMouseButtonDown(0)) && !Pausa.Bloquea && !Input.GetKeyDown(KeyCode.M)))
        {
            yield return null;
        }
        SceneManager.LoadScene(escenaSiguiente);
    }

    // Dos golpes en la puerta: las marcas aparecen y la cámara tiembla.
    // Las Zzz: los dibujos de dormir uno detrás de otro (0, 1, 2 y 3 zetas)
    // y vuelta a empezar. Sigue hasta que se acaba la escena.
    private IEnumerator Zetas()
    {
        int i = 0;
        while (true)
        {
            fondo.sprite = dormir[i];
            yield return new WaitForSeconds(ritmoZetas);
            i = (i + 1) % dormir.Length;   // "%": al pasar del último, vuelve al 0.
        }
    }

    private IEnumerator Golpes()
    {
        for (int i = 0; i < 2; i++)
        {
            fondo.sprite = sueloGolpes;
            temblor = 0.12f;
            yield return new WaitForSeconds(0.25f);
            fondo.sprite = suelo;
            yield return new WaitForSeconds(0.2f);
        }
        yield return new WaitForSeconds(0.5f);
    }

    // Abre (o cierra) los párpados hasta "hasta" (0 cerrados, 1 abiertos) en esos segundos.
    private IEnumerator AbrirOjos(float hasta, float segundos)
    {
        float desde = abiertos;
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            Parpados(Mathf.Lerp(desde, hasta, Piezas.Suave(t / segundos)));
            yield return null;
        }
        Parpados(hasta);
    }

    private float abiertos;   // Cuánto están abiertos los ojos ahora (0 a 1).

    // Coloca las dos barras negras. Con 0 se juntan en el centro; con 1 salen de la pantalla.
    private void Parpados(float abierto)
    {
        abiertos = abierto;
        float hueco = abierto * 140f;   // Lo que se separa cada barra del centro.
        parpadoArriba.transform.localPosition = new Vector3(0f, 70f + hueco, 10f);
        parpadoAbajo.transform.localPosition = new Vector3(0f, -70f - hueco, 10f);
    }

    // La cámara se acerca poco a poco a SitioZoom hasta ver "veces" más grande,
    // como un zoom lento de película.
    // El tamaño de una cámara ortográfica es la mitad del alto que ve: si lo
    // dividimos entre 2, ve la mitad y todo se ve el doble de grande.
    private IEnumerator Acercar(float veces, float segundos)
    {
        float tamano = camara.orthographicSize;
        Vector3 desde = sitioCamara;
        Vector3 hasta = new Vector3(SitioZoom.x, SitioZoom.y, desde.z);
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            // Una curva aún más suave que Piezas.Suave: arranca y frena muy despacio,
            // sin tirones al empezar ni al acabar.
            float x = t / segundos;
            float k = x * x * x * (x * (x * 6f - 15f) + 10f);

            // El aumento crece "multiplicando" (1, 1,1, 1,2...) y no sumando:
            // así el ojo lo nota igual de rápido al principio que al final.
            float aumento = Mathf.Pow(veces, k);
            camara.orthographicSize = tamano / aumento;

            // El centro se mueve al mismo ritmo que el aumento, para que el
            // caballito vaya creciendo hacia el centro sin dar bandazos.
            float avance = (aumento - 1f) / (veces - 1f);
            sitioCamara = Vector3.Lerp(desde, hasta, avance);
            yield return null;
        }
        camara.orthographicSize = tamano / veces;
        sitioCamara = hasta;
    }

    private IEnumerator Fundir(float desde, float hasta, float segundos)
    {
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            SetFundido(Mathf.Lerp(desde, hasta, t / segundos));
            yield return null;
        }
        SetFundido(hasta);
    }

    private void SetFundido(float a)
    {
        fundido.color = new Color(0f, 0f, 0f, a);
    }
}
