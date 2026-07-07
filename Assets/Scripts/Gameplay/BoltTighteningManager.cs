using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Enforces the correct bolt-tightening order and reports progress/win state.
public class BoltTighteningManager : MonoBehaviour
{
    public static BoltTighteningManager Instance { get; private set; }

    [Tooltip("Leave empty to auto-collect every NutSocket in the scene on Awake.")]
    public NutSocket[] sockets;

    public Text statusText;
    public Text winText;

    [Tooltip("Consecutive mistakes allowed in normal mode before the minigame restarts.")]
    public int maxMistakes = 3;

    int nextOrder = 1;
    bool practiceMode = true;
    int mistakeCount;

    void Awake()
    {
        Instance = this;
        if (sockets == null || sockets.Length == 0)
            sockets = FindObjectsOfType<NutSocket>();

        Debug.Log($"[BoltTighteningManager] Ready with {sockets.Length} sockets. Next required order: {nextOrder}.");
        if (statusText == null) Debug.LogWarning("[BoltTighteningManager] statusText is not assigned.");
        if (winText == null) Debug.LogWarning("[BoltTighteningManager] winText is not assigned.");

        SetTextActive(winText, false);
        UpdateStatus();
    }

    void Update()
    {
        // Lets the player replay the sequence without leaving Play mode (handy while recording).
        if (Input.GetKeyDown(KeyCode.R))
        {
            Debug.Log("[BoltTighteningManager] Reset requested (R).");
            RestartMinigame();
        }
    }

    /// Called by GameFlowManager once the player picks practice or normal mode.
    public void StartRun(bool practice)
    {
        practiceMode = practice;
        mistakeCount = 0;
        // Normal mode hides the "next nut" hint entirely, not just the nut number labels.
        SetTextActive(statusText, practice);
        UpdateStatus();
        Debug.Log($"[BoltTighteningManager] Run started (practice={practice}).");
    }

    public void TrySelect(NutSocket socket)
    {
        if (socket.IsTightened)
        {
            Debug.Log($"[BoltTighteningManager] {socket.name} already tightened, ignoring.");
            return;
        }

        if (socket.order == nextOrder)
        {
            Debug.Log($"[BoltTighteningManager] Correct: {socket.name} (order {socket.order}/{sockets.Length}).");
            socket.Tighten();
            nextOrder++;
            UpdateStatus();
            if (nextOrder > sockets.Length)
                OnComplete();
        }
        else
        {
            Debug.Log($"[BoltTighteningManager] Wrong: {socket.name} (order={socket.order}) but next required is {nextOrder}.");
            socket.FlashError();

            if (!practiceMode)
            {
                mistakeCount++;
                Debug.Log($"[BoltTighteningManager] Mistake {mistakeCount}/{maxMistakes} (normal mode).");
                if (mistakeCount >= maxMistakes)
                {
                    Debug.Log("[BoltTighteningManager] Too many mistakes in normal mode, restarting minigame.");
                    RestartMinigame();
                }
            }
        }
    }

    void RestartMinigame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    static void SetTextActive(Text text, bool active)
    {
        if (text == null) return;
        var target = text.transform.parent != null ? text.transform.parent.gameObject : text.gameObject;
        target.SetActive(active);
    }

    void UpdateStatus()
    {
        if (statusText == null || !practiceMode) return;
        statusText.text = nextOrder <= sockets.Length
            ? $"Siguiente tuerca: {nextOrder}"
            : string.Empty;
    }

    void OnComplete()
    {
        Debug.Log("[BoltTighteningManager] Sequence complete!");
        if (statusText != null && practiceMode) statusText.text = string.Empty;
        if (winText != null)
        {
            SetTextActive(winText, true);
            winText.text = "¡Completado! (R para reiniciar)";
        }
    }
}
