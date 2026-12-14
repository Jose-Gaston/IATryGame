using UnityEngine;  // MonoBehaviour, Input, Camera, Mathf...

// Tu pala en el Muro. Es la misma idea que en Rebote, pero tumbada:
// ahora se mueve a izquierda y derecha, con el teclado (A/D o flechas), con
// las dos flechas del móvil (abajo a la derecha), o siguiendo el dedo o el ratón
// mientras lo mantienes pulsado.

public class PalaMuro : MonoBehaviour
{
    [Tooltip("Píxeles por segundo que se mueve con el teclado.")]
    [SerializeField] private float velocidad = 360f;

    [Tooltip("Píxeles por segundo como máximo al seguir el dedo. Más alto = más rápida.")]
    [SerializeField] private float velocidadDedo = 720f;

    [Tooltip("Hasta dónde puede ir el centro de la pala a cada lado.")]
    [SerializeField] private float limite = 214f;

    // Dónde está la pala de verdad, con decimales. En pantalla la redondeamos
    // a píxeles enteros, pero aquí guardamos el valor exacto.
    private float x;

    private void Start()
    {
        x = transform.position.x;
        // Si llevas una skin de pala (teclado, monopatín...), se pone ahora.
        Skins.PonerEnPala(GetComponent<SpriteRenderer>(), GrupoSkin.Muro);
    }

    private void Update()
    {
        // Si el juego está en pausa (o acabas de tocar el botón de pausa), no nos movemos.
        if (Time.timeScale == 0f || Pausa.Bloquea)
        {
            return;
        }

        // En el móvil, dos flechas juntas a la derecha: se juega con un pulgar.
        ControlesMovil.MostrarFlechas(ControlesMovil.Flechas.JuntasDerecha);

        // ¿Arrastras el dedo (o el ratón) por el campo, fuera de los botones?
        if (ControlesMovil.Eje.x == 0f && ControlesMovil.DedoLibre(out Vector2 dedo))
        {
            SeguirPuntero(dedo);
        }
        else
        {
            // "Horizontal" ya viene configurado en Unity: D y la flecha derecha
            // dan 1, A y la flecha izquierda dan -1, y sin pulsar nada da 0.
            // Los botones del móvil dan lo mismo. Clamp evita ir al doble con los dos.
            float direccion = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + ControlesMovil.Eje.x, -1f, 1f);
            x += direccion * velocidad * Time.deltaTime;
        }

        // Clamp la deja entre las dos paredes: no se sale del marco.
        x = Mathf.Clamp(x, -limite, limite);

        // Movemos el dibujo, redondeando para no quedar entre dos píxeles.
        transform.position = new Vector3(Mathf.Round(x), transform.position.y, 0f);
    }

    // Acerca la pala hacia donde está el dedo o el ratón, sin teletransportarse.
    private void SeguirPuntero(Vector2 dedo)
    {
        // ScreenToWorldPoint traduce de píxeles de pantalla a unidades del juego.
        Vector3 punto = Camera.main.ScreenToWorldPoint(dedo);
        x = Mathf.MoveTowards(x, punto.x, velocidadDedo * Time.deltaTime);
    }
}
