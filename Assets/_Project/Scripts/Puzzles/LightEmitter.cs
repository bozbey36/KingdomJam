using UnityEngine;

// Light puzzle emitter: shoots a beam that bounces off mirrors and lights up LightTargets.

public class LightEmitter : MonoBehaviour
{
    [SerializeField] LineRenderer line;
    [SerializeField] float range = 40f;
    [SerializeField] int maxBounces = 8;
    [SerializeField] LayerMask mask = ~0;
    [SerializeField] PuzzleSignal power;
    [SerializeField] Light lamp;
    [SerializeField] float lampIntensity = 4f;

    readonly Vector3[] points = new Vector3[16];

    void Update()
    {
        bool on = !power || power.IsActive;
        if (lamp) lamp.intensity = Mathf.MoveTowards(lamp.intensity, on ? lampIntensity : 0f, Time.deltaTime * lampIntensity * 2f);
        if (line) line.enabled = on;
        if (!on) return;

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

    void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position;
        Vector3 dir = transform.forward;
        Gizmos.color = Color.yellow;
        for (int bounce = 0; bounce <= maxBounces; bounce++)
        {
            if (!Physics.Raycast(origin, dir, out RaycastHit hit, range, mask, QueryTriggerInteraction.Ignore))
            {
                Gizmos.DrawLine(origin, origin + dir * range);
                return;
            }
            Gizmos.DrawLine(origin, hit.point);
            Gizmos.DrawWireSphere(hit.point, 0.15f);
            if (hit.collider.GetComponentInParent<LightTarget>()) { Gizmos.color = Color.green; Gizmos.DrawWireSphere(hit.point, 0.4f); return; }
            if (!hit.collider.GetComponentInParent<Mirror>()) return;
            dir = Vector3.Reflect(dir, hit.normal);
            origin = hit.point + dir * 0.01f;
        }
    }
}

