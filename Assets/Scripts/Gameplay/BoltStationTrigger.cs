using UnityEngine;

/// Zone near the flange: shows an interact prompt while the player stands
/// inside it, and enters bolt-tightening mode on E.
public class BoltStationTrigger : MonoBehaviour
{
    public bool IsPlayerInside { get; private set; }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        IsPlayerInside = true;
        Debug.Log("[BoltStationTrigger] Player entered the bolt station.");
        GameFlowManager.Instance.ShowPrompt(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        IsPlayerInside = false;
        Debug.Log("[BoltStationTrigger] Player left the bolt station.");
        GameFlowManager.Instance.ShowPrompt(false);
    }

    void Update()
    {
        if (IsPlayerInside && !GameFlowManager.IsBoltModeActive && Input.GetKeyDown(KeyCode.E))
            GameFlowManager.Instance.RequestModeSelection();
    }
}
