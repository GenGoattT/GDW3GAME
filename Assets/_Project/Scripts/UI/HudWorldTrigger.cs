using UnityEngine;

// shows a tip on the HUD when the player walks into this trigger
public class HudWorldTrigger : MonoBehaviour
{
    [SerializeField] private HudController HudController;
    [SerializeField] private string tipTitle;
    [SerializeField] private string tipDetails;

    void Start()
    {
        if (HudController == null)
        {
            HudController = FindFirstObjectByType<HudController>();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            HudController.updateTip(tipTitle, tipDetails);
        }
    }
}
