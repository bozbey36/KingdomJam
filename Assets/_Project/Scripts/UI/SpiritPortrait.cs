using UnityEngine;
using UnityEngine.UI;

public class SpiritPortrait : MonoBehaviour
{
    PlayerVitals vitals;
    Transform rig, pivot;
    SpiritBody body;
    Camera cam;
    RenderTexture rt;
    RawImage image;
    float present = 1f, shake, nextTalk;

    public bool Hidden { get; set; }

    public static SpiritPortrait Create(RectTransform view, PlayerVitals vitals)
    {
        var model = Resources.Load<GameObject>("SM_SpiritV3");
        if (!model || !vitals) return null;
        var p = view.gameObject.AddComponent<SpiritPortrait>();
        p.Build(view, model, vitals);
        return p;
    }

    void Build(RectTransform view, GameObject model, PlayerVitals owner)
    {
        vitals = owner;
        rig = new GameObject("SpiritPortraitRig").transform;
        rig.position = new Vector3(0f, -2000f, 0f);

        pivot = new GameObject("Pivot").transform;
        pivot.SetParent(rig, false);
        var bodyRoot = new GameObject("Body").transform;
        bodyRoot.SetParent(pivot, false);
        Instantiate(model, bodyRoot, false);
        body = bodyRoot.gameObject.AddComponent<SpiritBody>();

        cam = new GameObject("Cam").AddComponent<Camera>();
        cam.transform.SetParent(rig, false);
        cam.transform.localPosition = new Vector3(0f, 0.3f, 1.6f);
        cam.transform.LookAt(rig.position + Vector3.up * 0.27f);
        cam.fieldOfView = 20f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        rt = new RenderTexture(320, 320, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        var key = new GameObject("Key").AddComponent<Light>();
        key.transform.SetParent(rig, false);
        key.transform.localPosition = new Vector3(0.8f, 1.2f, 1.4f);
        key.type = LightType.Point;
        key.range = 5f;
        key.intensity = 3f;

        image = new GameObject("SpiritPortrait").AddComponent<RawImage>();
        image.transform.SetParent(view, false);
        image.texture = rt;
        image.raycastTarget = false;
        UiKit.Stretch(image.rectTransform);

        vitals.Damaged += OnDamaged;
        vitals.BondRestored += OnRestored;
    }

    void OnDestroy()
    {
        if (vitals)
        {
            vitals.Damaged -= OnDamaged;
            vitals.BondRestored -= OnRestored;
        }
        if (rig) Destroy(rig.gameObject);
        if (rt) rt.Release();
    }

    void OnDamaged(float amount, bool shieldHit)
    {
        if (!shieldHit) return;
        shake = 1f;
        body.Kick(0.6f);
    }

    void OnRestored() => body.Kick(1f);

    public void Talk()
    {
        if (Time.unscaledTime < nextTalk) return;
        nextTalk = Time.unscaledTime + 0.16f;
        body.Kick(0.22f);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;
        present = Mathf.MoveTowards(present, vitals.HasSpirit ? 1f : 0f, dt * 2.5f);
        shake = Mathf.MoveTowards(shake, 0f, dt * 3f);
        float ratio = vitals.MaxShield > 0f ? vitals.Shield / vitals.MaxShield : 0f;
        float tremble = Mathf.InverseLerp(0.3f, 0f, ratio) * 0.012f + shake * 0.04f;

        float e = present * present * (3f - 2f * present);
        pivot.localPosition = new Vector3(Random.Range(-tremble, tremble), (1f - e) * 0.9f + Random.Range(-tremble, tremble), 0f);
        pivot.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, e);
        float look = (Mathf.PerlinNoise(t * 0.25f, 3f) - 0.5f) * 60f;
        pivot.localRotation = Quaternion.Euler(0f, look, 0f);
        image.color = new Color(1f, 1f, 1f, e);
        cam.enabled = present > 0.01f && !Hidden;
        image.enabled = !Hidden;
    }
}
