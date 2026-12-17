// =====================================================
// PRUEBA — Sprint 2, tarjeta "Sistema de sets 2.5D"
// No está incluido en main.ink: es un guion aparte solo para probar.
// Para usarlo, arrástralo al campo "Archivo Ink" del InkManager
// de la escena de prueba (Prueba_Sprint2).
// =====================================================

-> prueba_sets

=== prueba_sets ===
#set: tv
Prueba 1. Este es el set de TV, cargado con set dos puntos tv. Detrás de este texto deben verse las capas del set, no el fondo plano.
Revisa la consola: no debe haber avisos de Sets todavía.

#set mansion
Prueba 2. Cambio a la mansión con el formato de la Guía (set mansion, sin dos puntos). Debe ser un corte limpio, sin cuadros vacíos ni tirones.

#set: set_tv
Prueba 3. Regreso al set de TV escribiendo set_tv. El prefijo set_ se ignora.

#set: TV
Prueba 4. Pedí TV en mayúsculas, que ya estaba cargado: no debe pasar nada.

#set: estudio_que_no_existe
Prueba 5. Pedí un set que no existe. En la consola debe salir un aviso amarillo de Sets con la lista de sets disponibles, y el set de TV se queda.

#set: mansion
Prueba 6. Último cambio, a la mansión otra vez. Fin de la prueba.
-> END
