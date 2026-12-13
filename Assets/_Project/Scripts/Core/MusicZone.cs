using System.Collections.Generic;
using UnityEngine;

public class MusicZone : MonoBehaviour
{
    static readonly List<MusicZone> all = new List<MusicZone>();

    [SerializeField] AudioClip clip;
    [SerializeField] float radius = 20f;
    [SerializeField] float exitMargin = 5f;

    bool inside;

    public AudioClip Clip => clip;

    void OnEnable() => all.Add(this);
    void OnDisable() { all.Remove(this); inside = false; }

    public static MusicZone Find(Vector3 position)
    {
        MusicZone found = null;
        foreach (var z in all)
        {
            float r = z.inside ? z.radius + z.exitMargin : z.radius;
            z.inside = (position - z.transform.position).sqrMagnitude <= r * r;
            if (z.inside && found == null) found = z;
        }
        return found;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.9f, 0.6f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, radius);
        Gizmos.DrawWireSphere(transform.position, radius + exitMargin);
    }
}
