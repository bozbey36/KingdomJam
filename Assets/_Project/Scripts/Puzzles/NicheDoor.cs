using UnityEngine;

public class NicheDoor : MonoBehaviour
{
    [SerializeField] Sanctuary sanctuary;
    [SerializeField] Transform door;
    [SerializeField] float openAngle = 110f;
    [SerializeField] float openTime = 0.9f;

    Quaternion closed;
    float t;

    void Awake()
    {
        if (door) closed = door.localRotation;
    }

    void Update()
    {
        if (!door || !sanctuary) return;
        float before = t;
        t = Mathf.MoveTowards(t, sanctuary.Solved ? 1f : 0f, Time.deltaTime / openTime);
        if (t == before) return;
        if (before == 0f && t > 0f) Sfx.Play("impact_1", 0.5f, 0.8f, 0.05f);
        float e = 1f - Mathf.Pow(1f - t, 3f);
        float overshoot = Mathf.Sin(t * Mathf.PI) * 0.08f;
        door.localRotation = closed * Quaternion.AngleAxis(openAngle * (e + overshoot), Vector3.up);
    }
}
