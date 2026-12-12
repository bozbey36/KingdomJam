using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class IntroCinematic : MonoBehaviour
{
    [SerializeField] PlayerVitals player;
    [SerializeField] SpiritCompanion spirit;
    [SerializeField] CinemachineOrbitalFollow cameraOrbit;
    [SerializeField] CinemachineInputAxisController cameraInput;
    [SerializeField] bool playOnStart = true;
    [SerializeField] float walkStart = 14f;
    [SerializeField] float walkSpeed = 0.25f;
    [SerializeField] NoiseSettings handheld;
    [SerializeField] string heroName = "Alchemist";
    [TextArea] [SerializeField] string walkLine = "Damn it! I made myself small by mistake...";
    [TextArea] [SerializeField] string spotLine = "...Uh-oh.";
    [TextArea] [SerializeField] string arriveLine = "Well, well... what do we have here?";
    [TextArea] [SerializeField] string circleLine = "You look lost. And grey. Very, very grey.";
    [TextArea] [SerializeField] string buffLine = "Lucky for you, I'm bored. Let's fix that!";
    [TextArea] [SerializeField] string afterLine = "There! Now try not to break me, okay?";

    const float BarHeight = 120f;

    PlayerMotor motor;
    Behaviour[] controls;
    Canvas hud;
    RectTransform topBar, bottomBar;
    Image fade;
    TrailRenderer trail;
    Coroutine run;
    Vector3 spawn, rigCenter, rigVel;
    Quaternion spawnRotation;
    Transform focusTarget;
    bool followPlayer;
    EnemyBrain[] enemies;
    CinemachineCamera shotCam;
    Vector3 lookPoint, lookVel;
    float baseYaw, yaw, yawVel, dist, distVel, height, heightVel, focus, focusVel, fov, fovKick;
    float shotYaw, shotDist, shotHeight, shotFocus, shotTime = 1f, shotFov = 40f;
    float bars;
    bool playing, reachedSpawn;
    const float SkipHoldTime = 1f;
    Text skipText;
    Image skipFill;
    float skipHold, skipShow, skipAlpha;

    void Start()
    {
        if (!player) player = FindAnyObjectByType<PlayerVitals>();
        if (!spirit) spirit = FindAnyObjectByType<SpiritCompanion>();
        motor = player.GetComponent<PlayerMotor>();
        controls = new Behaviour[] { player.GetComponent<PlayerCombat>(), player.GetComponent<SpiritSkills>(), player.GetComponent<PlayerInteractor>(), player.GetComponent<LockOn>() };
        enemies = FindObjectsByType<EnemyBrain>();
        var hudComp = FindAnyObjectByType<PlayerHUD>();
        hud = hudComp ? hudComp.GetComponent<Canvas>() : null;
        trail = spirit.GetComponent<TrailRenderer>();
        BuildBars();
        BuildShotCam();
        if (playOnStart) run = StartCoroutine(Play());
    }

    void Update()
    {
        topBar.anchoredPosition = new Vector2(0f, Mathf.Lerp(BarHeight, 0f, bars));
        bottomBar.anchoredPosition = new Vector2(0f, Mathf.Lerp(-BarHeight, 0f, bars));
        UpdateSkip();
    }

    void UpdateSkip()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        bool keyHeld = kb != null && kb.spaceKey.isPressed;
        bool padHeld = pad != null && pad.buttonSouth.isPressed;
        bool held = playing && (keyHeld || padHeld);
        float dt = Time.unscaledDeltaTime;
        skipHold = held ? skipHold + dt : Mathf.MoveTowards(skipHold, 0f, dt * 2f);
        if (held)
        {
            skipShow = 2.5f;
            skipText.text = padHeld ? "Hold A to skip" : "Hold SPACE to skip";
        }
        else skipShow -= dt;
        skipAlpha = Mathf.MoveTowards(skipAlpha, playing && skipShow > 0f ? 1f : 0f, dt * 4f);
        skipText.color = new Color(1f, 1f, 1f, 0.8f * skipAlpha);
        skipFill.color = new Color(1f, 1f, 1f, 0.9f * skipAlpha);
        skipFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(skipHold / SkipHoldTime), 1f, 1f);
        if (playing && skipHold >= SkipHoldTime) Finish();
    }

    IEnumerator Play()
    {
        playing = true;
        Lock(true);
        player.SetBondSilently(false);
        spirit.enabled = false;
        Vector3 ahead = Flat(player.transform.forward);
        spawn = player.transform.position;
        spawnRotation = player.transform.rotation;
        Vector3 offset = ahead * walkStart;
        motor.Teleport(spawn + offset, spawnRotation);
        if (cameraOrbit && cameraOrbit.FollowTarget) CinemachineCore.OnTargetObjectWarped(cameraOrbit.FollowTarget, offset);
        spirit.transform.position = spawn + Vector3.up * 60f;
        if (trail) { trail.Clear(); trail.emitting = false; }
        bars = 1f;
        fade.color = Color.black;

        followPlayer = true;
        baseYaw = player.transform.eulerAngles.y;
        Shot(205f, 4.4f, 0.9f, 0f, 1.5f, 46f);
        Cut();
        shotCam.gameObject.SetActive(true);
        Shot(150f, 3.4f, 0.5f, 0f, 3f, 40f);

        float t = 0f;
        motor.ScriptedMove = ahead * walkSpeed;
        SpiritDialogue.SayAs(heroName, walkLine);
        while (t < 2.5f || SpiritDialogue.Speaking)
        {
            t += Time.deltaTime;
            fade.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / 1.2f));
            yield return null;
        }
        motor.ScriptedMove = Vector3.zero;
        fade.color = Color.clear;

        Transform enemy = NearestEnemy();
        if (enemy)
        {
            focusTarget = enemy;
            float away = Vector3.SignedAngle(ahead, Flat(player.transform.position - enemy.position), Vector3.up);
            Shot(away + 14f, 2.6f, 0.7f, 0.5f, 1.2f, 32f);
            yield return Wait(0.9f);
            SpiritDialogue.SayAs(heroName, spotLine);
            while (SpiritDialogue.Speaking) yield return null;
        }

        Vector3 forward = -ahead;
        followPlayer = false;
        focusTarget = null;
        baseYaw = Quaternion.LookRotation(forward).eulerAngles.y;
        Shot(15f, 7f, 0.45f, 0f, 1f, 38f);
        Cut();
        Shot(28f, 4.8f, 0.6f, 0f, 2.2f, 40f);
        motor.ScriptedMove = forward;
        var p = motor.Profile;
        float stop = p.runSpeed * p.runSpeed / (2f * p.acceleration);
        for (t = 0f; Vector3.Dot(player.transform.position - spawn, ahead) > stop && t < 6f; t += Time.deltaTime) yield return null;
        motor.ScriptedMove = Vector3.zero;
        reachedSpawn = true;
        spirit.transform.position = player.transform.position - forward * 18f + Flat(player.transform.right) * 5f + Vector3.up * 4f;
        if (trail) trail.Clear();
        yield return Wait(0.6f);

        Shot(48f, 4.8f, 0.7f, 0.1f, 1.8f, 44f);
        Vector3 start = spirit.transform.position;
        if (trail) trail.emitting = true;
        Sfx.Play("dash", 0.6f, 1.3f);
        for (t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
        {
            Vector3 to = Center() + forward * 1.4f;
            float e = 1f - (1f - t) * (1f - t);
            spirit.transform.position = Vector3.Lerp(start, to, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2.5f;
            yield return null;
        }
        if (trail) trail.emitting = false;
        SpiritDialogue.Say(arriveLine);
        Shot(40f, 3.4f, 1.0f, 0.3f, 2.5f, 38f);
        yield return Hover(forward);

        SpiritDialogue.Say(circleLine);
        Shot(95f, 3.8f, 0.35f, 0f, 3.5f, 44f);
        if (trail) trail.emitting = true;
        float angle = Mathf.Atan2(forward.z, forward.x) * Mathf.Rad2Deg;
        float speed = 140f;
        float total = 0f;
        while (total < 900f || SpiritDialogue.Speaking && total < 1500f)
        {
            speed = Mathf.Min(speed + 260f * Time.deltaTime, 620f);
            float step = speed * Time.deltaTime;
            angle += step;
            total += step;
            float rise = Mathf.Clamp01(total / 900f);
            float radius = Mathf.Lerp(1.6f, 0.9f, rise);
            float rad = angle * Mathf.Deg2Rad;
            spirit.transform.position = player.transform.position + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * radius + Vector3.up * Mathf.Lerp(-0.6f, 1.2f, rise);
            yield return null;
        }

        SpiritDialogue.Say(buffLine);
        Shot(58f, 2.9f, 0.7f, 0.12f, 2f, 36f);
        yield return Hover(forward);
        if (trail) trail.emitting = false;
        Bond();
        Shot(70f, 3.2f, 0.7f, 0f, 0.5f, 40f);
        yield return Wait(0.7f);
        Quaternion from = player.transform.rotation;
        for (t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
        {
            player.transform.rotation = Quaternion.Slerp(from, spawnRotation, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        player.transform.rotation = spawnRotation;

        SpiritDialogue.Say(afterLine);
        spirit.enabled = true;
        ReleaseCamera();
        while (SpiritDialogue.Speaking) yield return null;
        Finish();
    }

    void Shot(float yawDeg, float distance, float h, float spiritFocus, float seconds, float fieldOfView)
    {
        shotYaw = yawDeg; shotDist = distance; shotHeight = h; shotFocus = spiritFocus; shotTime = seconds; shotFov = fieldOfView;
    }

    void LateUpdate()
    {
        if (!shotCam || !shotCam.gameObject.activeSelf) return;
        float dt = Time.deltaTime;
        rigCenter = Vector3.SmoothDamp(rigCenter, followPlayer ? player.transform.position : spawn, ref rigVel, followPlayer ? 0.3f : 0.6f);
        float smooth = shotTime * 0.45f;
        yaw = Mathf.SmoothDampAngle(yaw, shotYaw, ref yawVel, smooth);
        dist = Mathf.SmoothDamp(dist, shotDist, ref distVel, smooth);
        height = Mathf.SmoothDamp(height, shotHeight, ref heightVel, smooth);
        focus = Mathf.SmoothDamp(focus, shotFocus, ref focusVel, 0.7f);
        fov = Mathf.Lerp(fov, shotFov, 1f - Mathf.Exp(-1.5f * dt));
        fovKick = Mathf.MoveTowards(fovKick, 0f, 5f * dt);
        Vector3 pos = rigCenter + Quaternion.Euler(0f, baseYaw + yaw, 0f) * Vector3.forward * dist + Vector3.up * height;
        lookPoint = Vector3.SmoothDamp(lookPoint, Vector3.Lerp(Head(), focusTarget ? focusTarget.position + Vector3.up * 1.2f : spirit.transform.position, focus), ref lookVel, 0.3f);
        shotCam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookPoint - pos));
        var lens = shotCam.Lens;
        lens.FieldOfView = fov + fovKick;
        shotCam.Lens = lens;
    }

    void Cut()
    {
        yaw = shotYaw; dist = shotDist; height = shotHeight; focus = shotFocus; fov = shotFov;
        yawVel = distVel = heightVel = focusVel = 0f;
        rigCenter = followPlayer ? player.transform.position : spawn;
        rigVel = lookVel = Vector3.zero;
        lookPoint = Head();
    }

    Transform NearestEnemy()
    {
        Transform best = null;
        float bestDist = 30f;
        foreach (var e in enemies)
        {
            if (!e) continue;
            float d = Vector3.Distance(e.transform.position, player.transform.position);
            if (d < bestDist) { bestDist = d; best = e.transform; }
        }
        return best;
    }

    void ReleaseCamera()
    {
        if (cameraOrbit) cameraOrbit.HorizontalAxis.Value = player.transform.eulerAngles.y;
        if (shotCam) shotCam.gameObject.SetActive(false);
    }

    void BuildShotCam()
    {
        var go = new GameObject("IntroCam");
        go.SetActive(false);
        shotCam = go.AddComponent<CinemachineCamera>();
        shotCam.Priority.Value = 50;
        var noise = go.AddComponent<CinemachineBasicMultiChannelPerlin>();
        noise.NoiseProfile = handheld;
        noise.AmplitudeGain = 0.7f;
        noise.FrequencyGain = 0.45f;
    }

    Vector3 Head() => player.transform.position + Vector3.up * 0.7f;

    IEnumerator Hover(Vector3 forward)
    {
        float t = 0f;
        while (SpiritDialogue.Speaking || t < 0.6f)
        {
            t += Time.deltaTime;
            Vector3 target = Center() + forward * 1.2f + Vector3.up * (0.3f + Mathf.Sin(t * 2.5f) * 0.12f);
            spirit.transform.position = Vector3.Lerp(spirit.transform.position, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            yield return null;
        }
    }

    IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
    }

    void Bond()
    {
        if (player.HasSpirit) return;
        player.SetBondSilently(true);
        if (SwordFold.Instance) SwordFold.Instance.Open();
        var visuals = player.GetComponent<BondVisuals>();
        if (visuals) visuals.OnBondRestored();
        var mood = FindAnyObjectByType<MoodFX>();
        if (mood) mood.OnBondRestored();
        HitFX.Spawn(Center(), Vector3.up, true);
        CameraFeel.Kick(-3f);
        fovKick = -7f;
        Sfx.Play("bond", 0.8f);
    }

    void Finish()
    {
        if (!playing) return;
        playing = false;
        if (run != null) StopCoroutine(run);
        StopAllCoroutines();
        SpiritDialogue.Hush();
        Bond();
        motor.ScriptedMove = Vector3.zero;
        motor.Teleport(reachedSpawn ? player.transform.position : spawn, spawnRotation);
        spirit.transform.position = Center() + Flat(player.transform.right) * 1.2f;
        spirit.enabled = true;
        if (trail) trail.emitting = false;
        ReleaseCamera();
        fade.color = Color.clear;
        Lock(false);
        StartCoroutine(HideBars());
    }

    IEnumerator HideBars()
    {
        while (bars > 0f)
        {
            bars = Mathf.MoveTowards(bars, 0f, Time.deltaTime / 0.5f);
            yield return null;
        }
    }

    void Lock(bool locked)
    {
        motor.Scripted = locked;
        foreach (var c in controls) if (c) c.enabled = !locked;
        foreach (var e in enemies) if (e) e.enabled = !locked;
        if (cameraInput) cameraInput.enabled = !locked;
        if (hud) hud.enabled = !locked;
    }

    Vector3 Center() => player.transform.position + Vector3.up * 0.9f;

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

    void BuildBars()
    {
        UiKit.MakeCanvas(gameObject, 4);
        topBar = Bar(new Vector2(0f, 1f));
        bottomBar = Bar(new Vector2(0f, 0f));
        fade = UiKit.MakeImage("Fade", transform, Color.clear);
        fade.raycastTarget = false;
        UiKit.Stretch(fade.rectTransform);
        var skip = UiKit.MakeRect("Skip", transform);
        skip.anchorMin = skip.anchorMax = skip.pivot = new Vector2(1f, 0f);
        skip.anchoredPosition = new Vector2(-60f, 38f);
        skip.sizeDelta = new Vector2(320f, 44f);
        skipText = UiKit.MakeText("Label", skip, 24, TextAnchor.UpperRight);
        skipText.raycastTarget = false;
        UiKit.Stretch(skipText.rectTransform);
        skipText.color = Color.clear;
        skipFill = UiKit.MakeImage("Fill", skip, Color.clear);
        skipFill.raycastTarget = false;
        var f = skipFill.rectTransform;
        f.anchorMin = f.anchorMax = new Vector2(1f, 0f);
        f.pivot = Vector2.zero;
        f.anchoredPosition = new Vector2(-220f, 0f);
        f.sizeDelta = new Vector2(220f, 3f);
        f.localScale = new Vector3(0f, 1f, 1f);
    }

    RectTransform Bar(Vector2 anchor)
    {
        var img = UiKit.MakeImage("Bar", transform, Color.black);
        img.raycastTarget = false;
        var r = img.rectTransform;
        r.anchorMin = anchor;
        r.anchorMax = new Vector2(1f, anchor.y);
        r.pivot = new Vector2(0.5f, anchor.y);
        r.sizeDelta = new Vector2(0f, BarHeight);
        return r;
    }
}
