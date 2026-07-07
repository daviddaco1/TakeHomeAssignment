using UnityEngine;

/// Gentle vertical bob for a world-space visual guide (e.g. the path arrow),
/// so it catches the eye without obscuring the direction it points.
public class Bobber : MonoBehaviour
{
    public float bobHeight = 0.05f;
    public float bobSpeed = 2f;

    Vector3 basePos;

    void Start()
    {
        basePos = transform.localPosition;
    }

    void Update()
    {
        transform.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }
}
