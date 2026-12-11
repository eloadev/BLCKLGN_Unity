// =====================================================
// PRUEBA — Sprint 2, tarjeta "Expresiones y cambios de ánimo"
// No está incluido en main.ink: es un guion aparte solo para probar.
// Para usarlo, arrástralo al campo "Archivo Ink" del InkManager
// de la escena de prueba (Prueba_Sprint2).
// Sin arte, cada expresión mueve la cabeza de la silueta a otro
// lugar (neutral = centrada). Así se ve el cambio.
// =====================================================

-> prueba_expresiones

=== prueba_expresiones ===
#set: tv
@entra_noah #sprite: noah centro #wait: 0.4
—Prueba 1. Entré con mi silueta neutral: la cabeza centrada. Fíjate dónde están mis pies. #speaker: noah

#expr: noah irritacion
—Prueba 2. Irritación con expr dos puntos noah irritacion. La cabeza se movió, sin parpadear y sin que me mueva de lugar. #speaker: noah

#expr: noah_burla
—Prueba 3. Burla, escrito como noah_burla. #speaker: noah

#expr: chr_noah_dormido
—Prueba 4. Dormido, escrito con el nombre del archivo, chr_noah_dormido. #speaker: noah

#expr noah neutral
—Prueba 5. De regreso a neutral, con el formato de la Guía, sin dos puntos. #speaker: noah

#expr: noah sonriente
—Prueba 6. Pedí sonriente, que no está en la Guía de nombres. Aviso amarillo en la consola y me quedo igual. #speaker: noah

#expr: alex enojo
Prueba 7. Pedí una expresión de Alex, que no está en escena. Aviso amarillo y no pasa nada.

#expr: noah
Prueba 8. Expr sin expresión. Aviso amarillo de etiqueta incompleta.

@entra_roses #sprite: roses izquierda burla #wait: 0.4
—Prueba 9. Entré a la izquierda ya con burla, en una sola etiqueta. #speaker: roses

@entra_benny #sprite: benny derecha #wait: 0.4
#sprite: benny seriedad
—Prueba 10. Escribí sprite benny seriedad: seriedad no es un punto, así que se tomó como expresión. #speaker: benny

@entra_oliver #sprite: oliver fondo #wait: 0.4
—Prueba 11. Las posturas de Oliver. Empiezo neutral. #speaker: oliver
#expr: oliver frustracion
—Frustración. #speaker: oliver
#expr: oliver decaimiento
—Decaimiento. #speaker: oliver
#expr: oliver terror
—Terror. Fíjate que nunca me muevo del punto. #speaker: oliver

#sprite: presentador_sonrisa
—Prueba 12. Formato de acto1.ink: entré con presentador_sonrisa en el primer punto libre. #speaker: presentador
#sprite: presentador_nervios
—Prueba 13. Ya estaba en escena: presentador_nervios solo me cambió la cara. #speaker: presentador
#sprite: presentador_incomodo
—Prueba 14. Incómodo lo usa acto1.ink, pero no está en la Guía: aviso amarillo y me quedo con nervios. #speaker: presentador

@salen_todos #hide: todos #wait: 0.5
Prueba 15. Fin de la prueba.
-> END
