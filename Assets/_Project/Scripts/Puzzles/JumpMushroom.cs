using UnityEngine;

public class JumpMushroom : MonoBehaviour
{
    [SerializeField] Transform cap;
    [SerializeField] float launchHeight = 7f;
    [SerializeField] Vector3 padSize = new Vector3(3f, 1.2f, 3f);
    [SerializeField] Vector3 padCenter = new Vector3(0f, 3.6f, 0f);
    [SerializeField] PuzzleSignal power;
    [SerializeField] Color wiltedTint = new Color(0.42f, 0.42f, 0.45f);

    Vector3 capScale;
    float squash, squashVel, cooldown, bloom;
    readonly Collider[] hits = new Collider[8];
    Renderer[] renderers;
    MaterialPropertyBlock block;

    void Awake()
    {
        if (!cap) cap = transform;
        capScale = cap.localScale;
        bloom = !power || power.IsActive ? 1f : 0f;
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        Tint();
    }

    void Update()
    {
        float target = !power || power.IsActive ? 1f : 0f;
        if (bloom != target)
        {
            bloom = Mathf.MoveTowards(bloom, target, Time.deltaTime * 0.8f);
            Tint();
            if (bloom >= 1f)
            {
                squashVel = 14f;
                Sfx.Play("bond", 0.5f, 1.5f, 0.05f);
                HitFX.Spawn(transform.TransformPoint(padCenter), Vector3.up, false);
            }
        }
        cooldown -= Time.deltaTime;
        if (cooldown <= 0f && bloom >= 1f)
        {
            int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(padCenter), Vector3.Scale(padSize, transform.lossyScale) * 0.5f, hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var motor = hits[i].GetComponentInParent<PlayerMotor>();
                if (!motor || motor.VerticalVelocity > 0.5f) continue;
                motor.LaunchUp(Mathf.Sqrt(2f * launchHeight * 25f * motor.transform.localScale.y));
                cooldown = 0.35f;
                squashVel = -9f;
                Sfx.Play("land", 0.9f, 1.6f, 0.05f);
                Sfx.Play("swing_1", 0.6f, 0.7f, 0.05f);
                CameraFeel.Kick(0.6f);
                break;
            }
        }
        float droop = (1f - bloom) * 0.12f;
        squashVel += -squash * 260f * Time.deltaTime;
        squashVel *= Mathf.Exp(-9f * Time.deltaTime);
        squash += squashVel * Time.deltaTime;
        cap.localScale = Vector3.Scale(capScale, new Vector3(1f - squash * 0.5f + droop * 0.4f, 1f + squash - droop, 1f - squash * 0.5f + droop * 0.4f));
    }

    void Tint()
    {
        Color c = Color.Lerp(wiltedTint, Color.white, bloom);
        foreach (var r in renderers)
        {
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            r.SetPropertyBlock(block);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(padCenter, padSize);
    }
}
