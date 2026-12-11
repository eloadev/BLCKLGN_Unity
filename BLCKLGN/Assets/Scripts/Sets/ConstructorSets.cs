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
// Sprint 2, tarjetas "Sistema de sets 2.5D" y "Personajes dentro del set".
//
// Menú BLCKLGN > Sets:
//   - Crear plantilla de set           -> Assets/Sets/Set_Plantilla.prefab
//   - Crear sets de prueba (TV y mansión) -> Set_TV.prefab y Set_Mansion.prefab
//   - Agregar sistemas 2.5D a la escena abierta
//       crea "Sistemas 2.5D" con el GestorSets y el PersonajesSet,
//       le pone todos los prefabs de Assets/Sets y lo conecta con el TagHandler.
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
                  " Con PersonajesSet." +
                  (tagHandler != null ? " Conectado al TagHandler." : " No encontré TagHandler en la escena."));
        if (lista.Count == 0)
            Debug.LogWarning("[Sets] No hay prefabs de set en Assets/Sets. Usa 'Crear sets de prueba' primero.");
    }

    // ----------------------------------------------------
    // CONSTRUCCIÓN
    // ----------------------------------------------------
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

        Transform contCamaras = new GameObject("Camaras").transform;
        contCamaras.SetParent(raiz.transform, false);
        GameObject camGo = new GameObject($"CM_{nombreCorto}_General");
        camGo.transform.SetParent(contCamaras, false);
        CinemachineCamera cm = camGo.AddComponent<CinemachineCamera>();
        cm.Lens.FieldOfView = setCapas.campoDeVision;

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
