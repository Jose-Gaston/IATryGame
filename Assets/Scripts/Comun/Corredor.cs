using UnityEngine;  // MonoBehaviour

// Un componente vacío que solo sirve para lanzar corrutinas en él.
// ¿Para qué? Para poder pararlas todas de golpe con StopAllCoroutines sin
// parar también las del script principal. Por ejemplo, el jefe lanza aquí
// sus ataques: al darle, los corta todos (incluidos los que van dentro de
// otros, como un pisotón a medias) y su propia corrutina sigue tan tranquila.

public class Corredor : MonoBehaviour
{
}
