using UnityEngine;

// Glowing orbs that burst out of a kill and fly into the spirit; the XP counts when they arrive.
// Placeholder visual: a small unlit sphere (VFX later).
public class XpOrb : MonoBehaviour
{
    static Material material;

    float amount, age;
    Vector3 velocity;

    public static void Burst(Vector3 point, float xp, int maxOrbs = 5)
    {
        if (xp <= 0f || SpiritLevel.Instance == null) return;
        int count = Mathf.Clamp(Mathf.CeilToInt(xp / 5f), 1, maxOrbs);
        for (int i = 0; i < count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "XpOrb";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = point + Vector3.up;
            go.transform.localScale = Vector3.one * 0.2f;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var orb = go.AddComponent<XpOrb>();
            orb.amount = xp / count;
            Vector2 side = Random.insideUnitCircle.normalized * Random.Range(2f, 4f);
            orb.velocity = new Vector3(side.x, Random.Range(4f, 6f), side.y);
            orb.age = -i * 0.04f; // a short stream rather than a clump
        }
    }

    static Material Material
    {
        get
        {
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", new Color(0.5f, 1f, 0.95f));
            return material;
        }
    }

    void Update()
    {
        var level = SpiritLevel.Instance;
        if (level == null) { Destroy(gameObject); return; }
        float dt = Time.deltaTime;
        age += dt;
        Vector3 target = level.Spirit ? level.Spirit.transform.position : level.transform.position + Vector3.up * 2f;

        if (age < 0.35f)
        {
            // Burst: fly out and slow down.
            velocity *= Mathf.Exp(-4f * dt);
            velocity.y -= 6f * dt;
        }
        else
        {
            // Home in, faster and faster, so it reads as "sucked in".
            float speed = Mathf.Max(velocity.magnitude, 4f) + 30f * dt;
            Vector3 to = target - transform.position;
            velocity = Vector3.Lerp(velocity, to.normalized * speed, 1f - Mathf.Exp(-8f * dt));
            if (to.magnitude < 0.4f || age > 3f)
            {
                level.Add(amount);
                if (level.Spirit) level.Spirit.Flare(2f);
                Destroy(gameObject);
                return;
            }
        }
        transform.position += velocity * dt;
        transform.localScale = Vector3.one * (0.2f + 0.05f * Mathf.Sin(age * 25f));
    }
}
