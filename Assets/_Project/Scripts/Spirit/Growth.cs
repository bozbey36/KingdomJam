using System.Collections;
using UnityEngine;

public class Growth : MonoBehaviour
{
    [SerializeField] int[] pointsNeeded = { 10, 24, 42 };
    [SerializeField] float[] sizes = { 1.125f, 1.3f, 4.5f };
    [SerializeField] string[] lines =
    {
        "Feel that? Our bond is fixing you!",
        "Bigger! Keep it up, I can feel it!",
        "Together, we're whole again!",
    };
    [SerializeField] string[] heroLines =
    {
        "My boots fit again! Well... almost.",
        "Ha! The dust bunnies should be scared of ME now.",
        "",
    };
    [SerializeField] float growTime = 1.2f;
    [SerializeField] float finalGrowTime = 2.5f;

    public static Growth Instance { get; private set; }
    public int Step { get; private set; }
    public int Points { get; private set; }
    public float FinalSize => sizes[sizes.Length - 1];

    bool forced;

    PlayerMotor motor;
    CharacterController body;
    IntroCinematic intro;

    void Awake()
    {
        Instance = this;
        motor = GetComponent<PlayerMotor>();
        body = GetComponent<CharacterController>();
        intro = FindAnyObjectByType<IntroCinematic>();
    }

    public void CountKill() => AddPoints(1);

    public void AddPoints(int amount)
    {
        if (Step >= pointsNeeded.Length) return;
        Points += amount;
        if (Points < pointsNeeded[Step]) return;
        int step = Step;
        Step++;
        StartCoroutine(Grow(step));
        if (Step < pointsNeeded.Length && Points >= pointsNeeded[Step]) AddPoints(0);
    }

    public void SkipToNextStep()
    {
        if (Step >= pointsNeeded.Length) return;
        forced = true;
        AddPoints(pointsNeeded[Step] - Points);
    }

    IEnumerator Grow(int step)
    {
        while (step > 0 && transform.localScale.y < sizes[step - 1] - 0.01f) yield return null;
        bool final = step == pointsNeeded.Length - 1;
        if ((step == 0 || final) && intro)
        {
            float calmBy = Time.unscaledTime + 10f;
            while (intro.Playing || HitStop.Paused || LevelUpUI.IsOpen || ShopUI.IsOpen
                   || (!forced && Time.unscaledTime < calmBy && (Ambush.Springing || EnemyBrain.Engaged > 0))) yield return null;
            if (final)
            {
                yield return intro.FinalScene(Scale(step));
                if (GameDirector.Instance) GameDirector.Instance.Win();
            }
            else yield return intro.GrowthScene(Scale(step));
            yield break;
        }
        SpiritDialogue.Say(lines[step]);
        yield return Scale(step);
        if (final && GameDirector.Instance) GameDirector.Instance.Win();
        if (final || step >= heroLines.Length || string.IsNullOrEmpty(heroLines[step])) yield break;
        yield return new WaitForSecondsRealtime(4f);
        SpiritDialogue.SayAs(intro ? intro.HeroName : "Alistair", heroLines[step]);
    }

    IEnumerator Scale(int step)
    {
        var spirit = SpiritLevel.Instance ? SpiritLevel.Instance.Spirit : null;
        if (step == sizes.Length - 1 && !body.enabled)
        {
            float start = transform.localScale.y;
            for (int k = 1; k <= 3; k++)
            {
                float a = transform.localScale.y, b = Mathf.Lerp(start, sizes[step], k / 3f);
                Sfx.Play("bond", 0.8f, 0.85f + 0.15f * k);
                if (spirit) spirit.Flare(10f + 2f * k);
                for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
                {
                    SetSize(Mathf.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t / 0.5f)));
                    yield return null;
                }
                SetSize(b);
                yield return new WaitForSecondsRealtime(k < 3 ? 0.8f : 0.3f);
            }
            yield break;
        }
        HitStop.Slow(growTime * 0.7f, 0.3f);
        CameraFeel.Kick(-3f);
        if (spirit) spirit.Flare(12f);
        Sfx.Play("bond", 0.9f);
        float from = transform.localScale.y;
        float time = step == sizes.Length - 1 ? finalGrowTime : growTime;
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            SetSize(Mathf.Lerp(from, sizes[step], Mathf.SmoothStep(0f, 1f, t / time)));
            yield return null;
        }
        SetSize(sizes[step]);
        if (spirit) spirit.Flare(8f);
    }

    void SetSize(float s)
    {
        float grow = s - transform.localScale.y;
        Vector3 lift = Vector3.up * (grow * body.height * 0.5f);
        if (grow > 0f) { if (body.enabled) motor.Nudge(lift); else transform.position += lift; }
        transform.localScale = Vector3.one * s;
    }
}
