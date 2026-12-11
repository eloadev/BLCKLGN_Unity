#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;

// =====================================================
// ConstructorSets — BLCKLGN (solo editor)
// Sprint 2, tarjetas "Sistema de sets 2.5D", "Personajes dentro del set",
// "Planos de cámara con Cinemachine" y "Movimientos de cámara".
//
// Menú BLCKLGN > Sets:
//   - Crear plantilla de set           -> Assets/Sets/Set_Plantilla.prefab
//   - Crear sets de prueba (TV y mansión) -> Set_TV.prefab y Set_Mansion.prefab
//   - Crear sets del Acto 1 (los que falten) -> Set_TV_Lente, Set_Backstage,
//       Set_Camerino y Set_TunelEscenario (placeholders de la Guía de nombres).
//       No reemplaza los que ya existen.
//   - Agregar planos de cámara a los sets
//       agrega a cada prefab de Assets/Sets lo que le falte de las tarjetas
//       de cámara: planos, Impulse Listener en cada cámara (para el temblor)
//       y el punto "entrada" del set de TV. No toca lo que ya tiene.
//   - Agregar sistemas 2.5D a la escena abierta
//       crea "Sistemas 2.5D" con el GestorSets, el PersonajesSet, el
//       PlanosCamara y el MovimientosCamara, le pone todos los prefabs de Assets/Sets, pone el
//       Cinemachine Brain en la Main Camera y lo conecta con el TagHandler.
//
// Si un prefab ya existe, pregunta antes de reemplazarlo.
// =====================================================
public static class ConstructorSets
{
    private const string CarpetaSets = "Assets/Sets";
    private const string Menu = "BLCKLGN/Sets/";
    private const float Piso = -1.05f; // la cámara en reposo queda ~1 m arriba del piso

    // ----------------------------------------------------
    // MENÚ
    // ----------------------------------------------------
    [MenuItem(Menu + "Crear plantilla de set", priority = 1)]
    public static void CrearPlantilla()
    {
        var capas = new List<SetCapas.Capa>
        {
            CapaLlena("Fondo (capa 01, la más lejana)", 15f, new Color(0.30f, 0.30f, 0.36f), SetCapas.EstiloPlaceholder.Completo),
            CapaLlena("Plano medio", 7f, new Color(0.50f, 0.50f, 0.56f), SetCapas.EstiloPlaceholder.FranjaInferior),
            CapaObjeto("Primer plano - objeto de ejemplo", 2.2f, new Color(0.20f, 0.20f, 0.22f), 1.2f, 0.5f, new Vector2(-1.05f, -0.5f)),
        };
        Guardar(Construir("Set_Plantilla", SetEscena.IdPlantilla, "Plantilla", capas, PuntosBase()));
    }

    [MenuItem(Menu + "Crear sets de prueba (TV y mansión)", priority = 2)]
    public static void CrearSetsPrueba()
    {
        // Set de TV: las capas del prototipo del Sprint 1. El primer plano va en piezas
        // de Tamaño real (recomendación del doc "Escena en 2.5D").
        var capasTV = new List<SetCapas.Capa>
        {
            CapaLlena("Fondo - pared y cortina", 15f, new Color(0.35f, 0.25f, 0.45f), SetCapas.EstiloPlaceholder.Completo),
            CapaLlena("Plano medio - escritorio y sillones", 7f, new Color(0.65f, 0.45f, 0.25f), SetCapas.EstiloPlaceholder.FranjaInferior),
            CapaObjeto("Primer plano - cámara de TV", 2.2f, new Color(0.18f, 0.18f, 0.20f), 1.4f, 0.45f, new Vector2(-1.05f, -0.55f)),
            CapaObjeto("Primer plano - reflector", 2.2f, new Color(0.25f, 0.25f, 0.22f), 1.6f, 0.30f, new Vector2(1.10f, -0.30f)),
        };
        var puntosTV = PuntosBase();
        puntosTV.Add(("fondo_izquierda", new Vector3(-1.8f, Piso, 5.5f)));
        puntosTV.Add(("fondo_derecha", new Vector3(1.8f, Piso, 5.5f)));
        puntosTV.Add(PuntoEntradaTV);
        Guardar(Construir("Set_TV", "tv", "TV", capasTV, puntosTV));

        // Mansión (1.2): placeholder con otros colores para que el cambio se note
        var capasMansion = new List<SetCapas.Capa>
        {
            CapaLlena("Fondo - vidriera", 14f, new Color(0.22f, 0.36f, 0.48f), SetCapas.EstiloPlaceholder.Completo),
            CapaLlena("Plano medio - sala y sillones", 6.5f, new Color(0.40f, 0.48f, 0.30f), SetCapas.EstiloPlaceholder.FranjaInferior),
            CapaObjeto("Primer plano - mesa con periódico y ceniceros", 2.4f, new Color(0.32f, 0.22f, 0.16f), 0.5f, 3.2f, new Vector2(0.3f, -0.72f)),
        };
        Guardar(Construir("Set_Mansion", "mansion", "Mansion", capasMansion, PuntosBase()));
    }

    [MenuItem(Menu + "Crear sets del Acto 1 (los que falten)", priority = 3)]
    public static void CrearSetsActo1()
    {
        int creados = 0;

        // 1.1 — lente de la cámara de TV en primer plano, para el zoom out inicial (set_tv_lente)
        if (!ExistePrefab("Set_TV_Lente"))
        {
            var capas = new List<SetCapas.Capa>
            {
                CapaLlena("Fondo - foro desenfocado", 12f, new Color(0.22f, 0.20f, 0.28f), SetCapas.EstiloPlaceholder.Completo),
                CapaObjeto("Primer plano - lente de la cámara", 3f, new Color(0.06f, 0.06f, 0.08f), 2.0f, 1.0f, new Vector2(0f, 0.05f)),
            };
            Guardar(Construir("Set_TV_Lente", "tv_lente", "TVLente", capas, PuntosBase()));
            creados++;
        }

        // 1.3 — rincón del backstage: cables, amplificadores y luces rojas (set_backstage)
        if (!ExistePrefab("Set_Backstage"))
        {
            var capas = new List<SetCapas.Capa>
            {
                CapaLlena("Fondo - muro y luces rojas", 12f, new Color(0.32f, 0.10f, 0.10f), SetCapas.EstiloPlaceholder.Completo),
                CapaLlena("Plano medio - amplificadores", 6f, new Color(0.20f, 0.18f, 0.18f), SetCapas.EstiloPlaceholder.FranjaInferior),
                CapaObjeto("Primer plano - rollo de cables", 2.2f, new Color(0.10f, 0.10f, 0.10f), 0.6f, 1.6f, new Vector2(-0.9f, -0.75f)),
            };
            Guardar(Construir("Set_Backstage", "backstage", "Backstage", capas, PuntosBase()));
            creados++;
        }

        // 1.3 — camerino con espejos y el sillón con abrigos al fondo (set_camerino)
        if (!ExistePrefab("Set_Camerino"))
        {
            var capas = new List<SetCapas.Capa>
            {
                CapaLlena("Fondo - pared con espejos", 10f, new Color(0.55f, 0.45f, 0.32f), SetCapas.EstiloPlaceholder.Completo),
                CapaLlena("Plano medio - sillón con abrigos", 6f, new Color(0.35f, 0.22f, 0.25f), SetCapas.EstiloPlaceholder.FranjaInferior),
                CapaObjeto("Primer plano - tocador", 2.2f, new Color(0.25f, 0.17f, 0.12f), 0.7f, 2.4f, new Vector2(1.0f, -0.70f)),
            };
            Guardar(Construir("Set_Camerino", "camerino", "Camerino", capas, PuntosBase()));
            creados++;
        }

        // 1.3 — POV de Oliver: el túnel hacia la luz del escenario (set_tunel_escenario)
        if (!ExistePrefab("Set_TunelEscenario"))
        {
            var capas = new List<SetCapas.Capa>
            {
                CapaLlena("Fondo - luz del escenario", 15f, new Color(0.95f, 0.93f, 0.85f), SetCapas.EstiloPlaceholder.Completo),
                CapaLlena("Paredes del túnel", 6f, new Color(0.10f, 0.10f, 0.12f), SetCapas.EstiloPlaceholder.MarcosLaterales),
            };
            Guardar(Construir("Set_TunelEscenario", "tunel_escenario", "TunelEscenario", capas, PuntosBase()));
            creados++;
        }

        Debug.Log(creados > 0
            ? $"[Sets] Se crearon {creados} set(s) del Acto 1. Corre 'Agregar sistemas 2.5D a la escena abierta' para que el GestorSets los conozca."
            : "[Sets] Ya existían todos los sets del Acto 1.");
    }

    private static bool ExistePrefab(string nombre) => File.Exists($"{CarpetaSets}/{nombre}.prefab");

    [MenuItem(Menu + "Agregar planos de cámara a los sets", priority = 10)]
    public static void AgregarPlanosATodos()
    {
        if (!AssetDatabase.IsValidFolder(CarpetaSets))
        {
            Debug.LogWarning("[Sets] No existe Assets/Sets. Usa 'Crear sets de prueba' primero.");
            return;
        }
        int sets = 0, total = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { CarpetaSets }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            GameObject raiz = PrefabUtility.LoadPrefabContents(ruta);
            try
            {
                SetEscena set = raiz.GetComponent<SetEscena>();
                if (set == null) continue;
                var nuevos = AgregarPlanos(raiz.transform, set.Id, NombreCorto(raiz.name));
                if (nuevos.Count == 0) continue;

                Transform generado = raiz.transform.Find(SetCapas.NombreContenedor);
                if (generado != null) Object.DestroyImmediate(generado.gameObject);
                PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
                Debug.Log($"[Sets] {raiz.name}: se agregaron {string.Join(", ", nuevos)}.");
                sets++;
                total += nuevos.Count;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(raiz);
            }
        }
        Debug.Log(total > 0
            ? $"[Sets] Planos de cámara listos: {total} cambio(s) en {sets} set(s)."
            : "[Sets] Todos los sets ya tenían sus planos de cámara.");
    }

    [MenuItem(Menu + "Agregar sistemas 2.5D a la escena abierta", priority = 20)]
    public static void AgregarSistemas()
    {
        GestorSets gestor = Object.FindFirstObjectByType<GestorSets>(FindObjectsInactive.Include);
        if (gestor == null)
        {
            GameObject go = new GameObject("Sistemas 2.5D");
            Undo.RegisterCreatedObjectUndo(go, "Agregar sistemas 2.5D");
            gestor = Undo.AddComponent<GestorSets>(go);
        }

        // Todos los prefabs de set de Assets/Sets (menos la plantilla)
        var lista = new List<SetEscena>();
        if (AssetDatabase.IsValidFolder(CarpetaSets))
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { CarpetaSets }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                SetEscena set = prefab != null ? prefab.GetComponent<SetEscena>() : null;
                if (set != null && !set.EsPlantilla) lista.Add(set);
            }
        }
        Undo.RecordObject(gestor, "Asignar sets");
        gestor.AsignarPrefabs(lista);
        EditorUtility.SetDirty(gestor);

        // Personajes dentro del set (mismo objeto que el GestorSets)
        PersonajesSet personajes = gestor.GetComponent<PersonajesSet>();
        if (personajes == null) personajes = Undo.AddComponent<PersonajesSet>(gestor.gameObject);

        // Planos de cámara (mismo objeto) y Cinemachine Brain en la Main Camera
        PlanosCamara planos = gestor.GetComponent<PlanosCamara>();
        if (planos == null) planos = Undo.AddComponent<PlanosCamara>(gestor.gameObject);
        var soPlanos = new SerializedObject(planos);
        soPlanos.FindProperty("gestorSets").objectReferenceValue = gestor;
        soPlanos.ApplyModifiedProperties();
        MovimientosCamara movimientos = gestor.GetComponent<MovimientosCamara>();
        if (movimientos == null) movimientos = Undo.AddComponent<MovimientosCamara>(gestor.gameObject);
        if (gestor.GetComponent<CinemachineImpulseSource>() == null)
            Undo.AddComponent<CinemachineImpulseSource>(gestor.gameObject);
        var soMov = new SerializedObject(movimientos);
        soMov.FindProperty("gestorSets").objectReferenceValue = gestor;
        soMov.FindProperty("planosCamara").objectReferenceValue = planos;
        soMov.ApplyModifiedProperties();
        bool conBrain = false;
        if (Camera.main != null)
        {
            if (Camera.main.GetComponent<CinemachineBrain>() == null)
                Undo.AddComponent<CinemachineBrain>(Camera.main.gameObject);
            conBrain = true;
        }

        // Conectar con el TagHandler (si hay)
        TagHandler tagHandler = Object.FindFirstObjectByType<TagHandler>(FindObjectsInactive.Include);
        BibliotecaAssets biblioteca = null;
        if (tagHandler != null)
        {
            var so = new SerializedObject(tagHandler);
            SerializedProperty campo = so.FindProperty("gestorSets");
            if (campo != null) campo.objectReferenceValue = gestor;
            campo = so.FindProperty("personajesSet");
            if (campo != null) campo.objectReferenceValue = personajes;
            campo = so.FindProperty("planosCamara");
            if (campo != null) campo.objectReferenceValue = planos;
            campo = so.FindProperty("movimientosCamara");
            if (campo != null) campo.objectReferenceValue = movimientos;
            campo = so.FindProperty("biblioteca");
            if (campo != null) biblioteca = campo.objectReferenceValue as BibliotecaAssets;
            so.ApplyModifiedProperties();
        }

        // La misma BibliotecaAssets del TagHandler; si no tiene, la primera del proyecto
        if (biblioteca == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:BibliotecaAssets");
            if (guids.Length > 0)
                biblioteca = AssetDatabase.LoadAssetAtPath<BibliotecaAssets>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
        Undo.RecordObject(personajes, "Configurar PersonajesSet");
        personajes.AsignarReferencias(biblioteca, gestor);
        EditorUtility.SetDirty(personajes);
        if (biblioteca == null)
            Debug.LogWarning("[Sets] No encontré una BibliotecaAssets: los personajes saldrán como silueta. " +
                             "Asígnala en el PersonajesSet de 'Sistemas 2.5D'.");

        if (Camera.main == null)
            Debug.LogWarning("[Sets] La escena no tiene Main Camera (una cámara con la etiqueta MainCamera).");

        EditorSceneManager.MarkSceneDirty(gestor.gameObject.scene);
        Selection.activeObject = gestor.gameObject;

        var nombres = new List<string>();
        foreach (SetEscena s in lista) nombres.Add(s.Id);
        Debug.Log($"[Sets] Sistemas 2.5D listos con {lista.Count} set(s): {string.Join(", ", nombres)}." +
                  " Con PersonajesSet, PlanosCamara y MovimientosCamara" + (conBrain ? " (Cinemachine Brain en la Main Camera)." : ".") +
                  (tagHandler != null ? " Conectado al TagHandler." : " No encontré TagHandler en la escena."));
        if (lista.Count == 0)
            Debug.LogWarning("[Sets] No hay prefabs de set en Assets/Sets. Usa 'Crear sets de prueba' primero.");
    }

    // ----------------------------------------------------
    // CONSTRUCCIÓN
    // ----------------------------------------------------
    // Justo afuera del cuadro, a la derecha: por ahí entra Roses en la 1.1 (#pan: entrada 3)
    private static readonly (string, Vector3) PuntoEntradaTV = ("entrada", new Vector3(2.6f, Piso, 3.5f));

    private static List<(string, Vector3)> PuntosBase()
    {
        return new List<(string, Vector3)>
        {
            ("izquierda", new Vector3(-1.3f, Piso, 3.5f)),
            ("centro",    new Vector3( 0f,   Piso, 3.5f)),
            ("derecha",   new Vector3( 1.3f, Piso, 3.5f)),
            ("fondo",     new Vector3( 0f,   Piso, 5.5f)),
        };
    }

    // ----------------------------------------------------
    // PLANOS DE CÁMARA
    // ----------------------------------------------------
    // Todas miran de frente (+Z), igual que las capas, y se quedan dentro de la zona
    // segura del SetCapas (paneo ±1.5 m h, ±0.5 m v, acercarse/alejarse 1 m), así
    // nunca se ve el borde de una capa. Para cerrar un plano se baja el campo de visión.
    private struct Plano
    {
        public string nombre; public Vector3 posicion; public float campoDeVision;
        public Plano(string n, Vector3 p, float f) { nombre = n; posicion = p; campoDeVision = f; }
    }

    private static List<Plano> PlanosPara(string idSet)
    {
        var planos = new List<Plano>
        {
            new Plano("General", Vector3.zero, 35f),                   // el set completo (punto de descanso)
            new Plano("Medio", new Vector3(0f, 0.1f, 0.3f), 30f),      // los personajes del frente
        };
        if (idSet == "tv")
        {
            // Closes pensados para donde se para cada quien en la 1.1
            planos.Add(new Plano("CloseAlex", new Vector3(0f, 0.5f, 1f), 16f));          // centro
            planos.Add(new Plano("CloseBenny", new Vector3(-1.3f, 0.5f, 1f), 16f));      // izquierda
            planos.Add(new Plano("ClosePresentador", new Vector3(1.3f, 0.5f, 1f), 16f)); // derecha
            planos.Add(new Plano("CloseNoah", new Vector3(-1.5f, 0.5f, 1f), 9f));        // fondo_izquierda
            planos.Add(new Plano("CloseRoses", new Vector3(1.5f, 0.5f, 1f), 9f));        // fondo_derecha
        }
        else
        {
            // Closes por punto, para cualquier set
            planos.Add(new Plano("CloseIzquierda", new Vector3(-1.3f, 0.5f, 1f), 16f));
            planos.Add(new Plano("CloseCentro", new Vector3(0f, 0.5f, 1f), 16f));
            planos.Add(new Plano("CloseDerecha", new Vector3(1.3f, 0.5f, 1f), 16f));
            planos.Add(new Plano("CloseFondo", new Vector3(0f, 0.5f, 1f), 9f));
        }
        planos.Add(new Plano("POV", new Vector3(-1.4f, -0.15f, -1f), 30f)); // Oliver mirando desde un lado
        return planos;
    }

    // Agrega las cámaras que falten dentro de "Camaras". Regresa los nombres agregados.
    private static List<string> AgregarPlanos(Transform raiz, string idSet, string nombreCorto)
    {
        Transform cont = raiz.Find("Camaras");
        if (cont == null)
        {
            cont = new GameObject("Camaras").transform;
            cont.SetParent(raiz, false);
        }
        SetCapas capas = raiz.GetComponent<SetCapas>();
        float fovMax = capas != null ? capas.campoDeVision : 35f;

        var agregados = new List<string>();
        foreach (Plano p in PlanosPara(idSet))
        {
            string nombre = $"CM_{nombreCorto}_{p.nombre}";
            if (cont.Find(nombre) != null) continue;
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(cont, false);
            go.transform.localPosition = p.posicion;
            CinemachineCamera cm = go.AddComponent<CinemachineCamera>();
            cm.Lens.FieldOfView = Mathf.Min(p.campoDeVision, fovMax); // nunca abrir más que el set
            cm.Priority = 0;
            agregados.Add(nombre);
        }

        // Temblor (#shake): cada cámara escucha el canal 1 de Cinemachine Impulse
        foreach (CinemachineCamera cm in cont.GetComponentsInChildren<CinemachineCamera>(true))
        {
            if (cm.GetComponent<CinemachineImpulseListener>() != null) continue;
            CinemachineImpulseListener l = cm.gameObject.AddComponent<CinemachineImpulseListener>();
            l.ChannelMask = 1;
            l.UseCameraSpace = true;
            agregados.Add($"Impulse Listener en {cm.name}");
        }

        // Punto "entrada" del set de TV
        if (idSet == "tv")
        {
            Transform puntos = raiz.Find("Puntos");
            if (puntos != null && puntos.Find(PuntoEntradaTV.Item1) == null)
            {
                Transform e = new GameObject(PuntoEntradaTV.Item1).transform;
                e.SetParent(puntos, false);
                e.localPosition = PuntoEntradaTV.Item2;
                agregados.Add("punto entrada");
            }
        }
        return agregados;
    }

    // "Set_TV" -> "TV"
    private static string NombreCorto(string nombrePrefab)
    {
        return nombrePrefab.StartsWith("Set_") ? nombrePrefab.Substring(4) : nombrePrefab;
    }

    private static SetCapas.Capa CapaLlena(string nombre, float distancia, Color color, SetCapas.EstiloPlaceholder estilo)
    {
        return new SetCapas.Capa
        {
            nombre = nombre, distancia = distancia, modo = SetCapas.Modo.LlenarPantalla,
            colorPlaceholder = color, estiloPlaceholder = estilo
        };
    }

    private static SetCapas.Capa CapaObjeto(string nombre, float distancia, Color color, float alto, float proporcion, Vector2 posicion)
    {
        return new SetCapas.Capa
        {
            nombre = nombre, distancia = distancia, modo = SetCapas.Modo.TamanoReal,
            alturaMetros = alto, proporcionPlaceholder = proporcion, posicion = posicion,
            colorPlaceholder = color
        };
    }

    // Arma el set en una escena temporal (no ensucia la escena abierta)
    private static (GameObject raiz, string nombre, Scene escenaTemporal) Construir(
        string nombrePrefab, string id, string nombreCorto, List<SetCapas.Capa> capas, List<(string, Vector3)> puntos)
    {
        Scene temporal = EditorSceneManager.NewPreviewScene();
        GameObject raiz = new GameObject(nombrePrefab);
        SceneManager.MoveGameObjectToScene(raiz, temporal);
        raiz.SetActive(false); // nada se genera mientras se configura

        SetEscena escena = raiz.AddComponent<SetEscena>();
        var soEscena = new SerializedObject(escena);
        soEscena.FindProperty("id").stringValue = id;
        soEscena.ApplyModifiedPropertiesWithoutUndo();

        SetCapas setCapas = raiz.AddComponent<SetCapas>();
        setCapas.camara = null;                 // vacío = Main Camera
        setCapas.alinearCamaraEnEditor = false; // el prefab no mueve la cámara de la escena
        setCapas.capas = capas;

        Transform contPuntos = new GameObject("Puntos").transform;
        contPuntos.SetParent(raiz.transform, false);
        foreach (var (nombre, posicion) in puntos)
        {
            Transform p = new GameObject(nombre).transform;
            p.SetParent(contPuntos, false);
            p.localPosition = posicion;
        }

        AgregarPlanos(raiz.transform, id, nombreCorto);

        return (raiz, nombrePrefab, temporal);
    }

    private static void Guardar((GameObject raiz, string nombre, Scene escenaTemporal) armado)
    {
        var (raiz, nombre, temporal) = armado;
        try
        {
            if (!AssetDatabase.IsValidFolder(CarpetaSets))
                AssetDatabase.CreateFolder("Assets", "Sets");

            string ruta = $"{CarpetaSets}/{nombre}.prefab";
            if (File.Exists(ruta) &&
                !EditorUtility.DisplayDialog("BLCKLGN — Sets",
                    $"{ruta} ya existe.\n\n¿Reemplazarlo? Se pierden los cambios hechos a mano en ese prefab.",
                    "Reemplazar", "Dejarlo como está"))
            {
                Debug.Log($"[Sets] {ruta} se dejó como estaba.");
                return;
            }

            // Prenderlo para guardarlo activo; quitar las capas generadas antes de guardar
            raiz.SetActive(true);
            Transform generado = raiz.transform.Find(SetCapas.NombreContenedor);
            if (generado != null) Object.DestroyImmediate(generado.gameObject);

            PrefabUtility.SaveAsPrefabAsset(raiz, ruta, out bool exito);
            if (exito) Debug.Log($"[Sets] Prefab creado: {ruta}");
            else Debug.LogError($"[Sets] No se pudo guardar {ruta}");
        }
        finally
        {
            Object.DestroyImmediate(raiz);
            EditorSceneManager.ClosePreviewScene(temporal);
        }
    }
}
#endif
