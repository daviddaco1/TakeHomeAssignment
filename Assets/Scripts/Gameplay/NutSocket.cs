using System.Collections;
using UnityEngine;

/// One bolt position on the flange. Holds its place in the correct
/// tightening sequence and animates its nut down onto the bolt when tightened.
[DisallowMultipleComponent]
public class NutSocket : MonoBehaviour
{
    [Tooltip("1-based position in the correct tightening sequence (from the reference image).")]
    public int order = 1;

    [Tooltip("The nut transform that gets spun down onto the bolt when this socket is tightened.")]
    public Transform nut;

    [Tooltip("The floating order-number label above this nut, hidden once it's tightened.")]
    public GameObject orderLabel;

    public bool IsTightened { get; private set; }

    Coroutine activeRoutine;
    Renderer nutRenderer;
    Color nutOriginalColor;
    Animator nutAnimator;

    void Awake()
    {
        if (nut != null)
        {
            nutRenderer = nut.GetComponentInChildren<Renderer>();
            if (nutRenderer != null)
            {
                nutOriginalColor = nutRenderer.material.color;
            }
            nutAnimator = nut.GetComponent<Animator>();
        }
    }

    void OnMouseDown()
    {
        if (!GameFlowManager.IsBoltModeActive) return;

        Debug.Log($"[NutSocket] Clicked {name} (order={order}, tightened={IsTightened})");
        if (BoltTighteningManager.Instance != null)
        {
            BoltTighteningManager.Instance.TrySelect(this);
        }
        else
        {
            Debug.LogWarning($"[NutSocket] {name} clicked but no BoltTighteningManager.Instance found in the scene.");
        }
    }

    public void Tighten()
    {
        if (IsTightened || nut == null) return;
        IsTightened = true;
        Debug.Log($"[NutSocket] Tightening {name} (order={order}).");
        if (nutAnimator != null) nutAnimator.Play("Turn_And_Down", 0, 0f);
        if (orderLabel != null) orderLabel.SetActive(false);
    }

    public void FlashError()
    {
        Debug.Log($"[NutSocket] Wrong order on {name} (order={order}).");
        if (nutRenderer == null) return;
        if (activeRoutine != null) StopCoroutine(activeRoutine);
        activeRoutine = StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine()
    {
        nutRenderer.material.color = Color.red;
        yield return new WaitForSeconds(0.25f);
        nutRenderer.material.color = nutOriginalColor;
    }
}
