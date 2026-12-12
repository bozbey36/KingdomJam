using System.Collections;
using UnityEngine;

public class Growth : MonoBehaviour
{
    [SerializeField] int[] killsNeeded = { 6, 14, 24 };
    [SerializeField] float[] sizes = { 1.2f, 1.4f, 2.2f };
    [SerializeField] string[] lines =
    {
        "Feel that? Our bond is fixing you!",
        "Bigger! Keep it up, I can feel it!",
        "Together, we're whole again!",
    };
    [SerializeField] float growTime = 1.2f;

    public static Growth Instance { get; private set; }
    public int Step { get; private set; }
    public int Kills { get; private set; }

    PlayerMotor motor;
    CharacterController body;

    void Awake()
    {
        Instance = this;
        motor = GetComponent<PlayerMotor>();
        body = GetComponent<CharacterController>();
    }

    public void CountKill()
    {
        if (Step >= killsNeeded.Length) return;
        Kills++;
        if (Kills < killsNeeded[Step]) return;
        StartCoroutine(Grow(sizes[Step], lines[Step], Step == killsNeeded.Length - 1));
        Step++;
    }

    public void SkipToNextStep()
    {
        if (Step >= killsNeeded.Length) return;
        Kills = killsNeeded[Step] - 1;
        CountKill();
    }

    IEnumerator Grow(float size, string line, bool final)
    {
        var spirit = SpiritLevel.Instance ? SpiritLevel.Instance.Spirit : null;
        HitStop.Slow(growTime * 0.7f, 0.3f);
        CameraFeel.Kick(-3f);
        if (spirit) spirit.Flare(12f);
        Sfx.Play("bond", 0.9f);
        SpiritDialogue.Say(line);
        float from = transform.localScale.y;
        for (float t = 0f; t < growTime; t += Time.unscaledDeltaTime)
        {
            SetSize(Mathf.Lerp(from, size, Mathf.SmoothStep(0f, 1f, t / growTime)));
            yield return null;
        }
        SetSize(size);
        if (spirit) spirit.Flare(8f);
        if (final && GameDirector.Instance) GameDirector.Instance.Win();
    }

    void SetSize(float s)
    {
        float grow = s - transform.localScale.y;
        if (grow > 0f) motor.Nudge(Vector3.up * (grow * body.height * 0.5f));
        transform.localScale = Vector3.one * s;
    }
}
