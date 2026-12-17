// =====================================================
// ACTO 1 — BLCKLGN
// 1.1 La entrevista  /  1.2 La reunión en casa  /  1.3 Tras bambalinas
// Sin QTE. Decisiones ilusorias en 1.2 y 1.3.
//
// RECORDATORIOS:
// - Un tag en una línea sola se pega a la SIGUIENTE línea de texto.
// - Las líneas que empiezan con @ son "líneas de acción": Unity NO
//   muestra caja de texto, solo ejecuta sus tags y avanza solo
//   (si tienen #wait, espera ese tiempo antes de avanzar).
// - Toda línea de diálogo lleva su #speaker (aunque repita).
//
// SPRINT 2 — sets, personajes y cámara:
// - Cada escena carga su set 2.5D con #set (ids de la Guía de nombres).
//   En la línea, el #set va antes que #cam, #pan o #zoom.
// - Personajes: #sprite: id punto expresión  ·  #expr: id expresión.
//   Puntos: izquierda, centro, derecha, fondo (TV: fondo_izquierda,
//   fondo_derecha y entrada). Expresiones: las de la Guía de nombres.
// - Cámara: #cam: plano [segundos]  ·  #pan  ·  #zoom  ·  #shake.
//   En el set de TV los closes están pensados para: presentador a la
//   derecha, Alex al centro, Bennedict a la izquierda, Noah al fondo
//   izquierda y Roses al fondo derecha.
// =====================================================


// -----------------------------------------------------
// 1.1 — INT. SET DE GRABACIÓN — DÍA
// -----------------------------------------------------
=== a1_1_entrevista ===
// Plano detalle del lente de la cámara de TV que hace zoom out lento (set_tv_lente)
#set: tv_lente
#zoom: 0.5 0
#amb: foro_zumbido
#title: 1.1: La entrevista
—Al aire en 5… 4… 3… 2… #speaker: camarografo_vo #zoom: 1 4
-> presentacion

= presentacion
// Corte directo al escenario del programa
#transition: corte_directo
#set: tv
#amb: stop
@entrada_presentador #sfx: aplausos_publico #sprite: presentador centro sonrisa #wait: 3.0 
@adios_aplausos #sfx: stop
—¡Señoras y señores, lo prometido es deuda! Por primera vez en la ciudad, arrancando su gira mundial con el álbum VoidStars… ¡Con ustedes, BLACK LAGOON! #speaker: presentador


// Paneo hacia la entrada del set: entran Alex, Bennedict y Noah con arrogancia
@entrada_banda #sfx: ovacion #pan: entrada 2 #sprite: presentador derecha #wait: 2
@entra_alex #sprite: alex entrada burla #wait: 0.3
@alex_avanza #sprite: alex centro #sprite: bennedict entrada burla #wait: 0.4
@bennedict_avanza #sprite: bennedict izquierda #sprite: noah entrada burla #wait: 0.4
@noah_avanza #sprite: noah fondo_izquierda #pan: centro 1.5 #wait: 1.5

—¡Bienvenidos! Qué emoción tenerlos aquí. ¿Cómo los trata la ciudad? #speaker: presentador
// Bennedict se deja caer en el sillón (pose pendiente de Arte)
—Bien, bien... Oye, una pregunta, ¿quién de tu staff me puede conseguir un trago? Un Jack Daniel's, en las rocas. #speaker: bennedict
#expr: presentador nervios
—Ah... bueno, no estoy seguro, pero podemos revisarlo... #speaker: presentador
#expr: alex fumando
—¿No tienes un encendedor? #speaker: alex
—¡Oh, no, no! Es un espacio libre de humo, apto para toda la familia. #speaker: presentador
#expr: alex enojo
—Qué puta mierda. ¿Benny puede pedir alcohol pero yo no puedo fumar? #speaker: alex
#sfx: murmullo_incomodo
#expr: noah burla
—¡Te lo dije! Te dije que no te dejarían. Perdiste la apuesta, imbécil, me debes dinero. #speaker: noah
-> inspiracion

= inspiracion
#sfx: carraspeo
#expr: presentador sonrisa
—Bueno... cambiando de tema. Tengo que preguntar lo evidente. Viendo su ropa y escuchando los tonos espaciales y, digamos, "psicodélicos" de su nuevo disco... ¿De dónde es que nacen todos estos conceptos? #speaker: presentador
#expr: bennedict seriedad
—De que tengo mucho calor. #speaker: bennedict
#sfx: risa_nerviosa_publico
—¿Calor? ¿A 12 grados con lluvia? #speaker: presentador
—Seh... Nuestra primera vez aquí y no es de oquis. Pero si quieres la verdad del disco: un día me levanté completamente drogado. Todo daba vueltas y veía figuras extrañas en el aire. #speaker: bennedict
—Llegué pedísimo a casa de un amigo y vi cómo este vergas, osea, Noah, intentaba ligarse a una mujer casada. El marido le metió un golpe tan fuerte que cayó de hocico al pavimento. #speaker: bennedict
#expr: noah irritacion
—Oye, con todo respeto, esa es la historia más pendeja que he escuchado. ¡Ni siquiera pasó así! Ella se me acercó y... #speaker: noah
—Cierra el hocico, todos vimos lo que pasó. #speaker: alex
—¡A ti nadie te está hablando, metiche de mierda! #speaker: noah
#expr: bennedict reto
—El punto es que vi a Noah caer en cámara lenta. Mientras su sangre salpicaba el suelo, el riff de Fallen Star empezó a sonar en mi cabeza. #speaker: bennedict
—Cuando eres así de bueno, la genialidad simplemente ocurre. No espero que lo entiendan. #speaker: bennedict
// Primer plano rápido al rostro perplejo del presentador
#cam: close_presentador
#expr: presentador sorpresa
—Claro... una inspiración muy peculiar. Por cierto, notamos que falta alguien. ¿No son cuatro en la banda? #speaker: presentador
-> roses_irrumpe

= roses_irrumpe
// Estruendo detrás de cámaras: entra Roses con shake leve
#sfx: estruendo_backstage
@roses_entra #cam: general #shake: 0.3 0.5 #sprite: roses entrada burla #wait: 0.4
#sprite: roses fondo_derecha
—¡Qué tal, pendejitos! ¿Qué dijeron? ¿Que no iba a llegar? #speaker: roses
#expr: presentador incredulidad
—¡Oye, no puedes entrar así, estamos al aire! #speaker: presentador
#cg: roses_humo_presentador
#expr: roses cinismo
—Ay, ¿de verdad? Qué mal... #speaker: roses
#cg: ocultar
#sfx: trago_botella
#expr: noah irritacion
—Loco hijo de perra, ya siéntate de una vez. #speaker: noah
-> caos

= caos
// Roses lanza la botella. PENDIENTE (Timeline): cámara lenta 0.5x
@botella_lanzada #expr: bennedict burla #wait: 1.5
@reflector_explota #sfx: estallido_electrico #vfx: chispas #vfx: apagon_fondo #shake: 1 0.6 #wait: 1
@caos_staff #amb: gritos_staff #sfx: risa_roses #sfx: encendedor #wait: 1.5
// Cierre: la cámara cierra el encuadre dejando solo a los cuatro.
// Bennedict saca un espejo de mano (pose pendiente de Arte).
@cierre_escena #hide: presentador #cam: medio 2 #expr: roses risa #expr: alex fumando #expr: bennedict neutral #wait: 5.5
-> a1_2_reunion


// -----------------------------------------------------
// 1.2 — INT. SALA DE LA MANSIÓN — DÍA
// -----------------------------------------------------
=== a1_2_reunion ===
// Punto estático de la sala: la mesa con el periódico en primera plana (primer plano del set)
#cut: all
#transition: fade, 1.5
#set: mansion
#cam: medio
#pan: abajo 0
#zoom: 0.7 0
#amb: tv_bajo
#title: 1.2: La reunión en casa
#sfx: periodico_arrugado
—Mierda… #speaker: oliver
—Y en primera plana... ¡¿Cuál es su puto problema?! #speaker: oliver
-> sala

= sala
// Plano general de sala: Noah dormido en el sillón, Bennedict viendo la tele
#cam: general 1.5
#sprite: noah izquierda dormido
#sprite: bennedict derecha neutral
—¡¿Sigo sin entender qué puta mierda les pasa por la cabeza?! #speaker: oliver
@periodico_a_noah #sfx: periodico_golpe #wait: 1
-> alex_ventana

= alex_ventana
// Desplazamiento: Oliver camina hacia Alex, que fuma mirando la vidriera
@hacia_alex #sprite: alex fondo vacio #cam: close_fondo 2 #wait: 2
—En serio... ¿qué mierdas les pasa por la cabeza? #speaker: oliver
—Alguna vez... ¿has pensado sobre qué sería de ti si no fueras tú? #speaker: alex

// DECISIÓN ILUSORIA: cualquier opción lleva a la misma respuesta de Oliver
* [Pedirle que deje de filosofar.]
* [Preguntarle qué le pasa.]
* [Ignorar la pregunta.]
- —Güey, ¿de qué mierda estás hablando? Te pregunté una cosa, me lleva la chingada... #speaker: oliver
-> roses_bano

= roses_bano
// Se abre la puerta del baño y sale Roses
#sfx: puerta_abre
#cam: general 1
#sprite: roses centro risa
—¡El señorón mánager! ¡El hombre, el mito, la leyenda! #speaker: roses
#sfx: palmadas_pecho
—Dime que por favor te lavaste las putas manos antes de tocarme. #speaker: oliver
#expr: roses cinismo
—Ah... sí, obvio que sí. #speaker: roses
// Plano medio de Oliver dirigiendo la mirada a toda la sala
#cam: medio 1
—Escúchenme, mañana tienen su primera presentación. Lleguen lo más sobrios posibles, ¿quieren? #speaker: oliver
-> a1_3_backstage


// -----------------------------------------------------
// 1.3 — INT. BACKSTAGE DEL ESTADIO — NOCHE
// -----------------------------------------------------
=== a1_3_backstage ===
// Rincón estático del backstage: cables, amplificadores y luces rojas
#transition: disolver_humo
#set: backstage
#amb: estadio_rugido
#vfx: luces_estroboscopicas
#title: 1.3: Tras bambalinas
Desde un inicio con ellos, todo… fue caótico… #speaker: oliver_vo
—¡En cinco minutos entran, prepárense! #speaker: tecnico_os
—¿Aún no están aquí? Dios santo... #speaker: oliver
-> vestidor

= vestidor
// Camerino: Roses y Noah se maquillan, Alex con una chica, Bennedict dormido bajo los abrigos
#sfx: puerta_golpe
#set: camerino
#sprite: roses izquierda neutral
#sprite: alex centro neutral
#sprite: noah derecha neutral
#sprite: bennedict fondo dormido
—¿Listos, chicos? #speaker: oliver
—¡Nope! Aún no... ¿Dónde está el idiota del bajo? #speaker: roses
—¿A quién le putas importa? En el baño, drogándose, supongo. #speaker: noah
—Alex, ve a buscar a Benny por lo que más quieras... Y tú, ponte algo de ropa, está tirada en la entrada. #speaker: oliver
#expr: alex enojo
—¿Tenías que echarla así? ¿Sabes lo difícil que fue convencerla de que volviéramos a hablar? Imbécil. #speaker: alex
-> benny_dormido

= benny_dormido
// Roses voltea al sillón del fondo: es Bennedict roncando
#cam: close_fondo 1.5
#expr: roses burla
—Oigan, vean esto... #speaker: roses
@palmada #sfx: palmada_seca #shake: 0.2 0.3 #expr: bennedict enojo #wait: 0.4
—¡Ay! Mierda, ¿quién chingados me pegó? #speaker: bennedict
#sfx: risa_roses
#cam: general 1
—Hey, no es mi problema, el señor don mánager nos mandó a buscarte. #speaker: roses
—¿Tenías que pegarme así de fuerte? #speaker: bennedict
-> discurso

= discurso
// DECISIÓN ILUSORIA: Oliver siempre termina gritando
* [Gritarles.]
* [Intentar calmarlos.]
* [Golpear la mesa.]
- —¡Basta, escúchenme todos de una vez! En menos de cinco minutos tienen que salir. Concéntrense por favor. Son espectaculares y la gente allá afuera lo sabe. #speaker: oliver
—Escuchen, terminando el show me iré directo a cerrar la renovación de los contratos con los ejecutivos de la discográfica. #speaker: oliver
—Ustedes tomarán la van con el chófer para viajar esta noche. Los veré mañana a mediodía en el hotel de la siguiente ciudad. ¿Entendido? #speaker: oliver
#expr: roses seguridad
—Sí, sí, señor mánager. No te pongas taaaaaaan sentimental que me haces llorar. Lárgate, que tenemos un show que dar. #speaker: roses
—Háganme ganar un chingo de dinero entonces, bastardos imprudentes. #speaker: oliver
-> salida

= salida
// POV de Oliver: los cuatro salen del camerino hacia el túnel del escenario
@banda_sale #hide: todos #sfx: pasos_pasillo #wait: 1
@tunel #set: tunel_escenario #sprite: roses izquierda #sprite: alex centro #sprite: bennedict derecha #sprite: noah fondo #wait: 0.6
@caminan_a_la_luz #zoom: 0.8 2 #wait: 2
@entran_a_la_luz #vfx: destello_blanco #hide: todos #sfx: estadio_gritos #wait: 2.5
-> fin_acto1


// -----------------------------------------------------
// TRANSICIÓN ACTO 1 → ACTO 2
// -----------------------------------------------------
=== fin_acto1 ===
@corte_negro #transition: corte_negro #sfx: golpe_tajante #wait: 3.5
@titulo_acto #act: ACTO 2 #sfx: golpe_tajante #wait: 2
-> a2_1_interrogantes
