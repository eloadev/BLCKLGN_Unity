using UnityEngine;
using UnityEngine.InputSystem;

// =====================================================
// AudioTest — BLCKLGN
// Script TEMPORAL para probar el AudioManager sin pasar por el guion.
// Se borra cuando ya no haga falta.
//
// Teclas:
//   X        -> efecto de sonido (SFX). Espacio no: lo usa el InkManager para avanzar
//   B / N    -> iniciar / detener la música
//   A / S    -> iniciar / detener el ambiente
//   1, 2, 3  -> elegir canal para el volumen (1 música, 2 SFX, 3 ambiente)
//   Flechas  -> arriba sube y abajo baja el volumen del canal elegido
//
// Arrastra un clip a cada campo del Inspector (los sonidos para esta
// prueba se arrastran aquí, no en el AudioManager).
// =====================================================
public class AudioTest : MonoBehaviour
{
    [Header("Clips de prueba")]
    [SerializeField] private AudioClip clipSFX;
    [SerializeField] private AudioClip clipMusica;
    [SerializeField] private AudioClip clipAmbiente;

    [Header("Volumen")]
    [Tooltip("Cuánto sube o baja el volumen en cada pulsación")]
    [SerializeField] private float pasoVolumen = 0.2f;

    // Volumen que lleva cada canal (empiezan en 0.8, igual que el AudioManager;
    // si había otro volumen guardado, el primer cambio lo corrige)
    private float volumenMusica = 0.8f;
    private float volumenSFX = 0.8f;
    private float volumenAmbiente = 0.8f;

    // Canal elegido para subir y bajar volumen: 1 = música, 2 = SFX, 3 = ambiente
    private int canal = 2;

    private void Start()
    {
        if (AudioManager.Instance == null)
            Debug.LogError("[Test] No hay un AudioManager en la escena.");
    }

    private void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null || AudioManager.Instance == null) return;

        // --- Sonidos ---
        if (teclado.xKey.wasPressedThisFrame) AudioManager.Instance.ReproducirSFX(clipSFX);
        if (teclado.bKey.wasPressedThisFrame) AudioManager.Instance.ReproducirMusica(clipMusica);
        if (teclado.nKey.wasPressedThisFrame) AudioManager.Instance.DetenerMusica();
        if (teclado.aKey.wasPressedThisFrame) AudioManager.Instance.ReproducirAmbiente(clipAmbiente);
        if (teclado.sKey.wasPressedThisFrame) AudioManager.Instance.DetenerAmbiente();

        // --- Elegir canal ---
        if (teclado.digit1Key.wasPressedThisFrame) ElegirCanal(1, "Música");
        if (teclado.digit2Key.wasPressedThisFrame) ElegirCanal(2, "SFX");
        if (teclado.digit3Key.wasPressedThisFrame) ElegirCanal(3, "Ambiente");

        // --- Volumen del canal elegido ---
        if (teclado.upArrowKey.wasPressedThisFrame) CambiarVolumen(pasoVolumen);
        if (teclado.downArrowKey.wasPressedThisFrame) CambiarVolumen(-pasoVolumen);
    }

    private void ElegirCanal(int numero, string nombre)
    {
        canal = numero;
        Debug.Log($"[Test] Canal elegido: {nombre}");
    }

    // Sube o baja el volumen del canal elegido (Clamp01 lo mantiene entre 0 y 1)
    private void CambiarVolumen(float cambio)
    {
        switch (canal)
        {
            case 1:
                volumenMusica = Mathf.Clamp01(volumenMusica + cambio);
                AudioManager.Instance.PonerVolumenMusica(volumenMusica);
                Debug.Log($"[Test] Volumen música: {volumenMusica:0.0}");
                break;
            case 2:
                volumenSFX = Mathf.Clamp01(volumenSFX + cambio);
                AudioManager.Instance.PonerVolumenSFX(volumenSFX);
                Debug.Log($"[Test] Volumen SFX: {volumenSFX:0.0}");
                break;
            case 3:
                volumenAmbiente = Mathf.Clamp01(volumenAmbiente + cambio);
                AudioManager.Instance.PonerVolumenAmbiente(volumenAmbiente);
                Debug.Log($"[Test] Volumen ambiente: {volumenAmbiente:0.0}");
                break;
        }
    }
}