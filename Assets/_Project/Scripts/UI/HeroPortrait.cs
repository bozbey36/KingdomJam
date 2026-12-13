using UnityEngine;
using UnityEngine.UI;

public class HeroPortrait : MonoBehaviour
{
    Transform rig, pivot;
    Camera cam;
    RenderTexture rt;
    RawImage image;
    float show, bob;

    public bool Shown { get; set; }

    public static HeroPortrait Create(RectTransform view, PlayerVitals vitals)
    {
        var source = vitals ? vitals.GetComponentInChildren<Animator>() : null;
        if (!source) return null;
        var p = view.gameObject.AddComponent<HeroPortrait>();
        p.Build(view, source);
        return p;
    }

    void Build(RectTransform view, Animator source)
    {
        rig = new GameObject("HeroPortraitRig").transform;
        rig.position = new Vector3(40f, -2000f, 0f);
        pivot = new GameObject("Pivot").transform;
        pivot.SetParent(rig, false);

        var clone = Instantiate(source.gameObject, pivot, false);
        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = Quaternion.identity;
        foreach (var r in clone.GetComponentsInChildren<Renderer>(true))
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) r.enabled = false;
        var aura = clone.transform.Find("BondAura");
        if (aura) aura.gameObject.SetActive(false);
        var anim = clone.GetComponent<Animator>();
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.applyRootMotion = false;
        anim.Update(0f);
        var headBone = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
        Vector3 head = headBone ? headBone.position : rig.position + Vector3.up * 1.6f;

        cam = new GameObject("Cam").AddComponent<Camera>();
        cam.transform.SetParent(rig, false);
        cam.transform.position = head + rig.forward * 2.2f + Vector3.up * 0.1f;
        cam.transform.LookAt(head + Vector3.up * 0.05f);
        cam.fieldOfView = 22f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        rt = new RenderTexture(320, 320, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        var key = new GameObject("Key").AddComponent<Light>();
        key.transform.SetParent(rig, false);
        key.transform.position = head + new Vector3(0.8f, 0.6f, 1.4f);
        key.type = LightType.Point;
        key.range = 5f;
        key.intensity = 3f;

        image = new GameObject("HeroPortrait").AddComponent<RawImage>();
        image.transform.SetParent(view, false);
        image.texture = rt;
        image.raycastTarget = false;
        UiKit.Stretch(image.rectTransform);
    }

    void OnDestroy()
    {
        if (rig) Destroy(rig.gameObject);
        if (rt) rt.Release();
    }

    public void Talk() => bob = 1f;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        show = Mathf.MoveTowards(show, Shown ? 1f : 0f, dt * 8f);
        bob = Mathf.MoveTowards(bob, 0f, dt * 5f);
        pivot.localPosition = Vector3.up * Mathf.Sin(bob * Mathf.PI) * 0.03f;
        pivot.localRotation = Quaternion.Euler(Mathf.Sin(bob * Mathf.PI) * 4f, 22f + (Mathf.PerlinNoise(Time.unscaledTime * 0.2f, 7f) - 0.5f) * 16f, 0f);
        image.enabled = cam.enabled = show > 0.01f;
        image.color = new Color(1f, 1f, 1f, show);
    }
}
