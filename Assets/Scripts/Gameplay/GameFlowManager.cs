using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// Switches the game between free-roam FPS exploration, the practice/normal
/// mode picker, and the fixed bolt-tightening view.
public class GameFlowManager : MonoBehaviour
{
    enum State { Exploring, SelectingMode, Playing }

    public static GameFlowManager Instance { get; private set; }
    public static bool IsBoltModeActive { get; private set; }

    public FirstPersonController fpsController;
    public Camera fpsCamera;
    public Camera boltCamera;
    public GameObject boltUI;
    public GameObject orderLabels;
    public Text hintText;
    public Text promptText;
    public Text modeSelectText;
    public Text tutorialText;
    public BoltStationTrigger station;

    const string PracticeTutorial =
        "Modo practica: sigue el numero sobre cada tuerca, empezando por el 1. (ESC para volver)";
    const string NormalTutorial =
        "Modo normal: sin ayudas. 3 errores reinician el minijuego. (ESC para volver)";

    State state = State.Exploring;
    CharacterController playerController;
    Coroutine hideTutorialRoutine;

    // Each GUI text sits inside its own background panel
    // toggling the panel hides the background along with the text.
    static void SetTextActive(Text text, bool active)
    {
        if (text == null) return;
        var target = text.transform.parent != null ? text.transform.parent.gameObject : text.gameObject;
        target.SetActive(active);
    }

    void Awake()
    {
        Instance = this;
        IsBoltModeActive = false;
        playerController = fpsController.GetComponent<CharacterController>();
        boltCamera.enabled = false;
        boltUI.SetActive(false);
        if (orderLabels != null) orderLabels.SetActive(false);
        SetTextActive(promptText, false);
        SetTextActive(hintText, true);
        SetTextActive(modeSelectText, false);
    }

    void Update()
    {
        switch (state)
        {
            case State.SelectingMode:
                if (Input.GetKeyDown(KeyCode.Escape)) CancelModeSelection();
                break;

            case State.Playing:
                if (Input.GetKeyDown(KeyCode.Escape)) ExitBoltMode();
                break;
        }
    }

    public void ShowPrompt(bool nearStation)
    {
        if (state != State.Exploring) return;
        SetTextActive(promptText, nearStation);
        SetTextActive(hintText, !nearStation);
    }

    public void RequestModeSelection()
    {
        if (state != State.Exploring) return;
        state = State.SelectingMode;

        SetTextActive(promptText, false);
        SetTextActive(hintText, false);
        fpsController.enabled = false;
        playerController.enabled = false;
        fpsCamera.enabled = false;
        boltCamera.enabled = true;

        SetTextActive(modeSelectText, true);

        Debug.Log("[GameFlowManager] Awaiting mode selection.");
    }

    void CancelModeSelection()
    {
        state = State.Exploring;
        boltCamera.enabled = false;
        fpsCamera.enabled = true;
        fpsController.enabled = true;
        playerController.enabled = true;
        SetTextActive(modeSelectText, false);
        ShowPrompt(station != null && station.IsPlayerInside);

        Debug.Log("[GameFlowManager] Mode selection cancelled.");
    }

    public void SelectPractice() => SelectMode(true);
    public void SelectNormal() => SelectMode(false);

    public void SelectMode(bool practice)
    {
        if (state != State.SelectingMode) return;
        state = State.Playing;
        IsBoltModeActive = true;

        SetTextActive(modeSelectText, false);
        boltUI.SetActive(true);
        if (orderLabels != null) orderLabels.SetActive(practice);
        if (tutorialText != null)
        {
            SetTextActive(tutorialText, true);
            tutorialText.text = practice ? PracticeTutorial : NormalTutorial;
            if (hideTutorialRoutine != null) StopCoroutine(hideTutorialRoutine);
            hideTutorialRoutine = StartCoroutine(HideTutorialAfterDelay());
        }

        BoltTighteningManager.Instance.StartRun(practice);
        Debug.Log($"[GameFlowManager] Started bolt-tightening mode (practice={practice}).");
    }

    IEnumerator HideTutorialAfterDelay()
    {
        yield return new WaitForSeconds(1f);
        SetTextActive(tutorialText, false);
    }

    public void ExitBoltMode()
    {
        if (state != State.Playing) return;
        state = State.Exploring;
        IsBoltModeActive = false;

        boltCamera.enabled = false;
        fpsCamera.enabled = true;
        fpsController.enabled = true;
        playerController.enabled = true;
        boltUI.SetActive(false);
        if (orderLabels != null) orderLabels.SetActive(false);
        ShowPrompt(station != null && station.IsPlayerInside);

        Debug.Log("[GameFlowManager] Exited bolt-tightening mode.");
    }
}
