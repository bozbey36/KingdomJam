using UnityEngine;

public class SpiritLineTrigger : MonoBehaviour
{
    [TextArea] [SerializeField] string line;
    [SerializeField] float cooldown = 25f;
    [SerializeField] bool hero;
    [SerializeField] bool once;
    [SerializeField] int beforeGrowthStep = 99;
    [Tooltip("Only speak when a drop at least this deep is next to the player. 0 = off.")]
    [SerializeField] float requireDrop;

    float next;
    IntroCinematic intro;

    void Start() => intro = FindAnyObjectByType<IntroCinematic>();

    void OnTriggerStay(Collider other)
    {
        if (Time.time < next || !other.GetComponent<PlayerVitals>()) return;
        if ((intro && intro.Playing) || SpiritDialogue.Speaking) return;
        if (Growth.Instance && Growth.Instance.Step >= beforeGrowthStep) return;
        if (requireDrop > 0f && !NearDrop(other.transform)) return;
        next = once ? float.MaxValue : Time.time + cooldown;
        if (hero) SpiritDialogue.SayAs(intro ? intro.HeroName : "Alistair", line);
        else SpiritDialogue.Say(line);
    }

    bool NearDrop(Transform p)
    {
        float s = p.localScale.y;
        for (int i = 0; i < 8; i++)
        {
            Vector3 from = p.position + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * (1.5f * s) + Vector3.up * 0.5f;
            if (!Physics.Raycast(from, Vector3.down, requireDrop * s, ~0, QueryTriggerInteraction.Ignore)) return true;
        }
        return false;
    }
}
