using UnityEngine;

// =====================================================
// MirarCamara — BLCKLGN
// Sprint 2, tarjeta "Personajes dentro del set".
//
// Billboard: el objeto gira para quedar de frente a la cámara.
// Lo usan los personajes del set, para que el sprite no se vea
// de lado cuando un plano de cámara gire (POV, closes).
//
// Solo gira en el eje vertical: el personaje sigue de pie aunque
// la cámara mire un poco hacia arriba o hacia abajo.
// =====================================================
public class MirarCamara : MonoBehaviour
{
    [Tooltip("Vacío = Main Camera")]
    public Camera camara;
    [Tooltip("Girar solo en el eje vertical (recomendado para personajes)")]
    public bool soloEjeVertical = true;

    private void LateUpdate()
    {
        Camera cam = camara != null ? camara : Camera.main;
        if (cam == null) return;

        Vector3 adelante = cam.transform.forward;
        if (soloEjeVertical) adelante = Vector3.ProjectOnPlane(adelante, Vector3.up);
        if (adelante.sqrMagnitude < 0.0001f) return;

        // Mismo plano que la cámara: así se ve igual que las capas del set
        transform.rotation = Quaternion.LookRotation(adelante, Vector3.up);
    }
}
