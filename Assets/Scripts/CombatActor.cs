using UnityEngine;

public class CombatActor : MonoBehaviour
{
    public string actorName = "Combat Actor";
    public int maxHealth = 100;
    public int currentHealth = 100;
    [Tooltip("Opcional: Ponto de ancoragem para a câmera durante o combate")]
    public Transform cameraAnchor;

    public bool IsAlive => currentHealth > 0;
    public Transform GetCameraAnchor() => cameraAnchor != null ? cameraAnchor : transform;
}
