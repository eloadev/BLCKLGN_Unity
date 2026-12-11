// =====================================================
// PRUEBA — Sprint 2, tarjeta "Personajes dentro del set"
// No está incluido en main.ink: es un guion aparte solo para probar.
// Para usarlo, arrástralo al campo "Archivo Ink" del InkManager
// de la escena de prueba (Prueba_Sprint2).
// Todavía no hay arte de personajes: salen como siluetas de color
// (presentador amarillo, alex rojo, benny azul, noah verde,
// roses rosa, oliver gris).
// =====================================================

-> prueba_personajes

=== prueba_personajes ===
#set: tv
Prueba 1. Van a entrar cinco personajes al set de TV, uno por uno y con fade.
@entra_presentador #sprite: presentador derecha #wait: 0.4
@entra_alex #sprite: alex centro #wait: 0.4
@entra_benny #sprite: benny izquierda #wait: 0.4
@entra_noah #sprite: noah fondo_izquierda #wait: 0.4
@entra_roses #sprite: roses fondo_derecha #wait: 0.4
Noah y Roses están en el fondo: deben verse más chicos y delante de la pared, pero detrás del reflector y la cámara de TV del primer plano.

—¡Bienvenidos! Qué emoción tenerlos aquí. #speaker: presentador
—Prueba 2. Habla el presentador: él se ve normal y los demás se oscurecen. #speaker: presentador
—¿No tienes un encendedor? #speaker: alex
—¡Qué tal, pendejitos! Ahora hablo yo, desde el fondo. #speaker: roses
—Bien, bien... Escribí bennedict en el speaker y aun así me resalto yo, el azul. #speaker: bennedict
Prueba 3. Esta línea no tiene speaker: es narración de Oliver y nadie se oscurece.
—Prueba 4. Habla Stiller, que no está en escena: nadie se oscurece. #speaker: stiller

@sale_presentador #sprite: presentador salir #wait: 0.5
Prueba 5. El presentador salió con fade.
@alex_camina #sprite: alex derecha #wait: 0.6
Prueba 6. Alex caminó del centro a la derecha.

@sale_benny #hide: benny #wait: 0.4
@entra_benny_libre #sprite: benny #wait: 0.4
Prueba 7. Benny salió y volvió a entrar sin decir punto: tomó el primer punto libre, que ahora es el centro.

@entra_bennedict_formato_anterior #sprite: bennedict_arrogante
Prueba 8. Escribí bennedict_arrogante, el formato de acto1.ink. Benny ya está en escena, así que se queda donde está. Como no hay arte, sigue la silueta.

#sprite: stiller escalera
Prueba 9. Pedí un punto que no existe. En la consola debe salir un aviso amarillo de Personajes con la lista de puntos del set, y Stiller no entra.

#hide: oliver
Prueba 10. Saqué a Oliver, que no estaba. Debe salir otro aviso amarillo y no pasa nada más.

#sprite: noah centro
Prueba 11. Mandé a Noah al centro, donde ya está Benny. Aviso amarillo de punto ocupado; Noah camina ahí de todos modos.

@salen_todos #hide: todos #wait: 0.5
Prueba 12. Salieron todos.

@entran_para_cambio #sprite: alex izquierda #sprite: roses derecha #wait: 0.4
#set: mansion
Prueba 13. Alex y Roses entraron y luego cambié a la mansión: el set nuevo empieza vacío, sin nadie del set anterior.
@entra_oliver #sprite: oliver #wait: 0.4
—Prueba 14. Entré a la mansión sin decir punto: me tocó el centro. Hablo yo y soy el único, así que no hay nadie que oscurecer. #speaker: oliver
#set: tv
Prueba 15. Regresé al set de TV: debe estar vacío. Fin de la prueba.
-> END
