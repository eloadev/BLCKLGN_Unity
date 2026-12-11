// =====================================================
// PRUEBA — Sprint 2, tarjeta "Movimientos de cámara"
// No está incluido en main.ink: es un guion aparte solo para probar.
// Antes de probar, en Unity:
//   1. BLCKLGN > Sets > Agregar planos de cámara a los sets
//      (agrega el Impulse Listener a cada cámara y el punto "entrada" al set de TV)
//   2. BLCKLGN > Sets > Agregar sistemas 2.5D a la escena abierta
//      (agrega el MovimientosCamara)
// Luego arrastra este archivo al campo "Archivo Ink" del InkManager
// de la escena de prueba (Prueba_Sprint2).
// =====================================================

-> prueba_movimientos

=== prueba_movimientos ===
#set: tv
@entran #sprite: presentador derecha #sprite: alex centro #sprite: benny izquierda #wait: 0.6
Prueba 1. Paneo lento de 3 segundos hacia la entrada del set, a la derecha. No se debe ver el borde de las capas. #pan: entrada 3
@espera_paneo #wait: 3
@entra_roses #sprite: roses entrada #wait: 0.3
@roses_camina #sprite: roses fondo_derecha #wait: 0.5
—¡Qué tal, pendejitos! Prueba 2: temblor leve cuando entro. La caja de texto no se mueve. #speaker: roses #shake: 0.3 0.5

Prueba 3. Paneo de regreso al centro en 1.5 segundos. #pan: centro 1.5
@espera_centro #wait: 1.5
Prueba 4. Zoom in lento a 60 por ciento en 4 segundos. #zoom: 0.6 4
@espera_zoom #wait: 4
Prueba 5. Zoom out de regreso al campo de visión original en 2 segundos. #zoom: 1 2
@espera_zoom_out #wait: 2
Prueba 6. Paneo de 0.8 metros a la izquierda en 1.5 segundos. #pan: izquierda 1.5 0.8
@reflector_explota #shake: 1 0.6 #wait: 1
Prueba 7. Hubo un temblor fuerte y la caja de texto siguió fija.

#zoom: 1.5 1
Prueba 8. Pedí un zoom que abriría más de 35 grados. Aviso amarillo de Camara y la cámara se queda en el límite.
#pan: diagonal 2
Prueba 9. Pedí una dirección que no existe. Aviso amarillo y la cámara no se mueve.
#pan: derecha 1 5
Prueba 10. Pedí 5 metros a la derecha. Aviso amarillo de zona segura, y el paneo llega solo hasta el límite.

#cam: medio
Prueba 11. Cambié al plano medio con corte seco.
#cam: general
Prueba 12. Regresé al plano general: empieza en su lugar original, ya no está paneado.

#zoom: 0.5 0
Prueba 13. Zoom instantáneo a la mitad, como al inicio de la escena 1.1...
#zoom: 1 3
@zoom_out_escena #wait: 3
Prueba 14. ...y zoom out de 3 segundos desde el lente de la cámara. Fin de la prueba.
-> END
