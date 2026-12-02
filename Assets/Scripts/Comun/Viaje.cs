// Lo que un mundo le pasa al siguiente al cambiar de escena.
// Al cargar una escena nueva, Unity borra todos los objetos de la anterior,
// pero las variables "static" no pertenecen a ningún objeto: siguen ahí.

public static class Viaje
{
    // Dónde se formó la nave al final del Muro, para que en Enjambre
    // aparezca justo en el mismo sitio. Si entras directo con el atajo
    // de prueba, vale 0: el centro.
    public static float NaveX = 0f;
}
