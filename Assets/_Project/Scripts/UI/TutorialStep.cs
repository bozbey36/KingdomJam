using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TutorialStep : MonoBehaviour
{
    static readonly Color Teal = new Color(0.31f, 0.89f, 0.82f);
    static readonly Color Brass = new Color(0.91f, 0.77f, 0.42f);

    [SerializeField] float radius = 4f;
    [TextArea] [SerializeField] string line;
    [TextArea] [SerializeField] string hint;
    [SerializeField] string[] doneActions;
    [SerializeField] PuzzleSignal waitFor;
    [SerializeField] MirrorSocket filled;
    [SerializeField] PuzzleSignal doneWhen;
    [SerializeField] float showFor = 12f;

    static TutorialStep current;
    static RectTransform panel;
    static Text text;
    static Image border, bg;

    PlayerVitals player;
    IntroCinematic intro;
    InputAction[] actions;
    bool fired, done;
    float shownAt, doneAt, pop;

    void Start()
    {
        player = FindAnyObjectByType<PlayerVitals>();
        intro = FindAnyObjectByType<IntroCinematic>();
        actions = new InputAction[doneActions == null ? 0 : doneActions.Length];
        for (int i = 0; i < actions.Length; i++) actions[i] = InputSystem.actions.FindAction(doneActions[i], false);
    }

    void Update()
    {
        if (!fired)
        {
            if (!player || intro && intro.Playing) return;
            if (waitFor && !waitFor.IsActive) return;
            if (filled && !filled.Occupant) return;
            if ((player.transform.position - transform.position).sqrMagnitude > radius * radius) return;
            fired = true;
            if (!string.IsNullOrEmpty(line)) SpiritDialogue.Say(line, true);
            if (string.IsNullOrEmpty(hint)) return;
            current = this;
            shownAt = Time.time;
            pop = 1f;
            Build();
            text.text = hint;
            panel.sizeDelta = new Vector2(text.preferredWidth + 44f, 40f);
            return;
        }
        if (current != this) return;

        if (!done)
        {
            bool hit = doneWhen && doneWhen.IsActive;
            foreach (var a in actions)
                if (a != null && a.WasPerformedThisFrame()) hit = true;
            if (hit)
            {
                done = true;
                doneAt = Time.time;
                pop = 1f;
                Sfx.Play("blip", 0.5f, 1.6f, 0f);
            }
        }

        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 4f);
        float age = Time.time - shownAt;
        float alpha = done ? Mathf.Clamp01(1f - (Time.time - doneAt - 0.9f) / 0.4f) : Mathf.Clamp01(age / 0.2f) * Mathf.Clamp01((showFor - age) / 0.5f);
        border.color = new Color(done ? Brass.r : Teal.r, done ? Brass.g : Teal.g, done ? Brass.b : Teal.b, alpha);
        text.color = new Color(1f, 0.95f, 0.85f, alpha);
        bg.color = new Color(0.04f, 0.06f, 0.08f, 0.55f * alpha);
        panel.localScale = Vector3.one * (1f + 0.06f * pop * pop);
        panel.gameObject.SetActive(alpha > 0f);
        if (alpha <= 0f && age > 0.3f) current = null;
    }

    static void Build()
    {
        if (panel) return;
        var go = new GameObject("TutorialHints");
        UiKit.MakeCanvas(go, 4);
        panel = UiKit.MakeRect("Hint", go.transform);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 96f);
        panel.sizeDelta = new Vector2(400f, 40f);
        border = UiKit.MakeImage("Border", panel, Teal);
        border.rectTransform.anchorMin = Vector2.zero;
        border.rectTransform.anchorMax = new Vector2(0f, 1f);
        border.rectTransform.pivot = new Vector2(0f, 0.5f);
        border.rectTransform.offsetMin = Vector2.zero;
        border.rectTransform.offsetMax = new Vector2(4f, 0f);
        var inner = bg = UiKit.MakeImage("Inner", panel, new Color(0.04f, 0.06f, 0.08f, 0.55f));
        UiKit.Stretch(inner.rectTransform);
        inner.transform.SetAsFirstSibling();
        text = UiKit.MakeText("Text", panel, 19, TextAnchor.MiddleCenter);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.supportRichText = true;
        UiKit.Stretch(text.rectTransform, 8f);
    }
}
