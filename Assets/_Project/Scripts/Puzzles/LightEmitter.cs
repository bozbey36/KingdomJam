using UnityEngine;

// Light puzzle emitter: shoots a beam that bounces off mirrors and lights up LightTargets.

public class LightEmitter : MonoBehaviour
{
    [SerializeField] LineRenderer line;
    [SerializeField] float range = 40f;
    [SerializeField] int maxBounces = 8;
    [SerializeField] LayerMask mask = ~0;

    readonly Vector3[] points = new Vector3[16];

    void Update()
    {
        Vector3 origin = transform.position;
        Vector3 dir = transform.forward;
        int count = 0;
        points[count++] = origin;

        for (int bounce = 0; bounce <= maxBounces && count < points.Length; bounce++)
        {
            if (!Physics.Raycast(origin, dir, out RaycastHit hit, range, mask, QueryTriggerInteraction.Ignore))
            {
                points[count++] = origin + dir * range;
                break;
            }
            points[count++] = hit.point;
            var target = hit.collider.GetComponentInParent<LightTarget>();
            if (target) { target.Lit(); break; }
            if (!hit.collider.GetComponentInParent<Mirror>()) break;
            dir = Vector3.Reflect(dir, hit.normal);
            origin = hit.point + dir * 0.01f;
        }

        if (!line) return;
        line.positionCount = count;
        for (int i = 0; i < count; i++) line.SetPosition(i, points[i]);
        // A slight shimmer so the beam reads as energy, not a stick.
        line.widthMultiplier = 0.08f + Mathf.Sin(Time.time * 20f) * 0.01f;
    }
}

