using UnityEngine;  // MonoBehaviour, Input, Camera, Mathf...

// Tu pala en el Muro. Es la misma idea que en Rebote, pero tumbada:
// ahora se mueve a izquierda y derecha, con el teclado (A/D o flechas)
// o siguiendo el dedo o el ratón mientras lo mantienes pulsado.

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

        // En el móvil, Unity convierte el dedo en "ratón", así que sirve igual.
        if (Input.GetMouseButton(0))
        {
            SeguirPuntero();
        }
        else
        {
            // "Horizontal" ya viene configurado en Unity: D y la flecha derecha
            // dan 1, A y la flecha izquierda dan -1, y sin pulsar nada da 0.
            float direccion = Input.GetAxisRaw("Horizontal");
            x += direccion * velocidad * Time.deltaTime;
        }

        // Clamp la deja entre las dos paredes: no se sale del marco.
        x = Mathf.Clamp(x, -limite, limite);

        // Movemos el dibujo, redondeando para no quedar entre dos píxeles.
        transform.position = new Vector3(Mathf.Round(x), transform.position.y, 0f);
    }

    // Acerca la pala hacia donde está el dedo o el ratón, sin teletransportarse.
    private void SeguirPuntero()
    {
        // ScreenToWorldPoint traduce de píxeles de pantalla a unidades del juego.
        Vector3 punto = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        x = Mathf.MoveTowards(x, punto.x, velocidadDedo * Time.deltaTime);
    }
}
