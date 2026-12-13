using UnityEngine;

public class StoryNote : Interactable
{
    [SerializeField] string title = "Journal";
    [TextArea(3, 6)] [SerializeField] string text;
    [SerializeField] Transform page;
    [SerializeField] Light glow;

    bool read;
    Vector3 pageBase;
    float spin;

    public override string Prompt => read ? "E  Read again" : "E  Read";
    public override bool CanInteract => !SpiritDialogue.Speaking;

    void Awake()
    {
        if (page) pageBase = page.localPosition;
    }

    public override void Interact(bool pressed, bool held)
    {
        if (!pressed) return;
        SpiritDialogue.SayAs(title, text, true);
        if (read) return;
        read = true;
        Sfx.Play("bond", 0.35f, 1.6f);
    }

    void Update()
    {
        if (!page) return;
        spin += Time.deltaTime * (read ? 15f : 45f);
        page.localPosition = pageBase + Vector3.up * (0.08f * Mathf.Sin(Time.time * 2f));
        page.localRotation = Quaternion.Euler(0f, spin, 0f) * Quaternion.Euler(-60f, 0f, 0f);
        if (glow) glow.intensity = read ? 0.2f : 1.2f + 0.4f * Mathf.Sin(Time.time * 3f);
    }
}
