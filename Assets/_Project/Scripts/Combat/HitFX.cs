using UnityEngine;

// Spark burst at the contact point. One shared particle system, built in code so it is easy to tune here.
public class HitFX : MonoBehaviour
{
    [SerializeField] Material material;
    [SerializeField] Color color = new Color(0.31f, 0.89f, 0.82f);
    [SerializeField] int lightCount = 10;
    [SerializeField] int heavyCount = 22;

    static HitFX instance;
    ParticleSystem sparks;

    void Awake()
    {
        instance = this;
        var go = new GameObject("Sparks");
        go.transform.SetParent(transform, false);
        sparks = go.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 11f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
        main.gravityModifier = 1.5f;
        main.maxParticles = 300;

        var emission = sparks.emission;
        emission.rateOverTime = 0f;

        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 40f;
        shape.radius = 0.05f;

        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = material;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.04f;
        r.lengthScale = 1f;
    }

    public static void Spawn(Vector3 point, Vector3 direction, bool heavy)
    {
        if (instance == null) return;
        var t = instance.sparks.transform;
        t.position = point;
        if (direction.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(direction);
        instance.sparks.Emit(heavy ? instance.heavyCount : instance.lightCount);
    }
}
