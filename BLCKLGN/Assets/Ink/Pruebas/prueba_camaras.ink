// =====================================================
// PRUEBA — Sprint 2, tarjeta "Planos de cámara con Cinemachine"
// No está incluido en main.ink: es un guion aparte solo para probar.
// Antes de probar, en Unity:
//   1. BLCKLGN > Sets > Agregar planos de cámara a los sets
//   2. BLCKLGN > Sets > Agregar sistemas 2.5D a la escena abierta
// Luego arrastra este archivo al campo "Archivo Ink" del InkManager
// de la escena de prueba (Prueba_Sprint2).
// =====================================================

-> prueba_camaras

=== prueba_camaras ===
#set: tv
@entran #sprite: presentador derecha #sprite: alex centro #sprite: benny izquierda #sprite: noah fondo_izquierda #sprite: roses fondo_derecha #wait: 0.6
Prueba 1. Plano general: al cargar un set siempre empieza en su plano general.

—Prueba 2. Transición suave de 1.5 segundos al plano medio. #speaker: presentador #cam: medio 1.5
—Prueba 3. Corte seco a mi close, sin transición. #speaker: alex #cam: close_alex
—Prueba 4. Transición de 0.8 segundos a mi close, en el fondo. #speaker: roses #cam: close_roses 0.8
—Prueba 5. Corte a mi close, escrito closenoah, sin guion bajo. #speaker: noah #cam: closenoah
—Prueba 6. Corte a mi close, escrito con el nombre completo de la cámara, CM_TV_ClosePresentador. #speaker: presentador #cam: CM_TV_ClosePresentador
—Prueba 7. Transición de 2 segundos al POV de Oliver, desde un lado del foro. Los sprites siguen de frente. #speaker: benny #cam: pov 2
Prueba 8. Regreso al general en 1 segundo. #cam: general 1

#cam: close_stiller
Prueba 9. Pedí un plano que no existe. Aviso amarillo de Camara con la lista de planos, y la cámara no se mueve.

#cam: medio dos
Prueba 10. Escribí los segundos mal, con letra. Aviso amarillo y corte seco al plano medio.

#set: mansion
#cam: medio 2
Prueba 11. Cambié a la mansión y en la misma línea pedí el plano medio con 2 segundos. Al cambiar de set siempre es corte seco, así que llegó directo, sin transición.
@entra_oliver #sprite: oliver centro #wait: 0.4
—Prueba 12. Transición de 1 segundo a mi close, close_centro: los sets que no son el de TV tienen closes por punto. #speaker: oliver #cam: close_centro 1

#set: tv
Prueba 13. Regresé al set de TV: corte seco a su plano general. Fin de la prueba.
-> END
