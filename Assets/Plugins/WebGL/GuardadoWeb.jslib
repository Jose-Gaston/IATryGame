// ---------------------------------------------------------------------------
// GuardadoWeb.jslib
// Un trocito de JavaScript para la versión web. C# no puede hablar directamente
// con el navegador, así que Guardado.cs llama a estas tres funciones.
//
// Usan localStorage: una libreta pequeña que el navegador guarda en el
// ordenador o el móvil del jugador. Cada apunte tiene un nombre y un texto.
//
// Todo va dentro de try/catch porque algunos navegadores (modo incógnito o muy
// estrictos) no dejan usarla. Si pasa, el juego sigue sin dar error.
// ---------------------------------------------------------------------------
mergeInto(LibraryManager.library, {

  // Apunta "valor" con el nombre "clave".
  // UTF8ToString convierte el texto de C# en texto de JavaScript.
  GuardadoWeb_Poner: function (clave, valor) {
    try {
      window.localStorage.setItem(UTF8ToString(clave), UTF8ToString(valor));
    } catch (e) { }
  },

  // Devuelve lo apuntado con ese nombre, o un texto vacío si no hay nada.
  GuardadoWeb_Leer: function (clave) {
    var texto = "";
    try {
      texto = window.localStorage.getItem(UTF8ToString(clave)) || "";
    } catch (e) { }
    // Para devolver un texto a C# hay que copiarlo en la memoria del juego.
    // Unity la libera solo cuando ya lo ha leído.
    var tamano = lengthBytesUTF8(texto) + 1;
    var memoria = _malloc(tamano);
    stringToUTF8(texto, memoria, tamano);
    return memoria;
  },

  // Borra el apunte con ese nombre.
  GuardadoWeb_Borrar: function (clave) {
    try {
      window.localStorage.removeItem(UTF8ToString(clave));
    } catch (e) { }
  }
});
