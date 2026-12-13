using System.Collections;
using Unity.Cinemachine;
using UnityEngine.Rendering.Universal;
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
    [Tooltip("Distance kept from ledges and props when fitting the opening walk into the spawn area.")]
    [SerializeField] float edgeMargin = 1.2f;
    [Tooltip("Seconds the camera stays on the hero's face after the bond, before gliding to the gameplay view.")]
    [SerializeField] float holdOnHero = 1.6f;
    [Tooltip("Seconds of the glide from the last shot into the gameplay camera.")]
    [SerializeField] float settleTime = 2.2f;
    [SerializeField] NoiseSettings handheld;
    [SerializeField] string heroName = "Alistair";
    [TextArea] [SerializeField] string walkLine = "Damn it! I made myself small by mistake...";
    [TextArea] [SerializeField] string spotLine = "...Uh-oh.";
    [TextArea] [SerializeField] string arriveLine = "Well, well... what do we have here?";
    [TextArea] [SerializeField] string circleLine = "You look lost. And grey. Very, very grey.";
    [TextArea] [SerializeField] string buffLine = "Lucky for you, I'm bored. Let's fix that!";
    [TextArea] [SerializeField] string afterLine = "There! Now try not to break me, okay?";
    [Header("First growth")]
    [TextArea] [SerializeField] string growSpiritLine = "Feel that? Every fight we win together, my spark flows into you.";
    [TextArea] [SerializeField] string growHeroLine = "I'm... bigger! Your bond is undoing my potion?";
    [TextArea] [SerializeField] string growPathLine = "It remembers your real size. Keep fighting, open those old locks, and you'll be yourself again!";
    [Header("Final")]
    [TextArea] [SerializeField] string finalSpiritLine = "Look at you! Full size, full color. Told you we'd fix it.";
    [TextArea] [SerializeField] string finalHeroLine = "Whole again... I couldn't have done it without you, Versatil.";
    [TextArea] [SerializeField] string finalByeLine = "Obviously. Now, about that old jar... I'm NOT going back in there.";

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
    Camera stageCam;
    bool followPlayer;
    EnemyBrain[] enemies;
    CinemachineCamera shotCam;
    Vector3 lookPoint, lookVel;
    float baseYaw, yaw, yawVel, dist, distVel, height, heightVel, focus, focusVel, fov, fovKick;
    float shotYaw, shotDist, shotHeight, shotFocus, shotTime = 1f, shotFov = 40f;
    float bars;
    SpiritBody spiritBody;
    Quaternion spiritRot = Quaternion.identity;
    Vector3 spiritLast, spiritVel;
    float spin;
    bool playing, reachedSpawn, settling, scene, sceneSkipped;
    public bool Playing => playing || scene;
    public static bool Cutscene { get; set; }
    public string HeroName => heroName;
    const float SkipHoldTime = 1f;
    Text skipText;
    Image skipFill;
    float skipHold, skipShow, skipAlpha;

    void Awake() => Cutscene = false;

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
        spiritBody = spirit.GetComponentInChildren<SpiritBody>();
        SpiritDialogue.Blip += OnBlip;
        BuildBars();
        BuildShotCam();
        if (playOnStart) run = StartCoroutine(Play());
    }

    void OnDestroy() => SpiritDialogue.Blip -= OnBlip;

    void OnBlip()
    {
        if (playing && spiritBody) spiritBody.Kick(0.3f);
    }

    void AnimateSpirit(float dt)
    {
        if (dt <= 0f) return;
        Vector3 p = spirit.transform.position;
        spiritVel = Vector3.Lerp(spiritVel, (p - spiritLast) / dt, 1f - Mathf.Exp(-10f * dt));
        spiritLast = p;
        Vector3 flatVel = new Vector3(spiritVel.x, 0f, spiritVel.z);
        Vector3 look = flatVel.sqrMagnitude > 9f ? flatVel.normalized : Flat(Head() - p);
        if (look.sqrMagnitude < 0.01f) return;
        float bank = Mathf.Clamp(-Vector3.Dot(spiritVel, Vector3.Cross(Vector3.up, look)) * 3f, -35f, 35f);
        spiritRot = Quaternion.Slerp(spiritRot, Quaternion.LookRotation(look) * Quaternion.Euler(0f, 0f, bank), 1f - Mathf.Exp(-10f * dt));
        spin = Mathf.MoveTowards(spin, 0f, 900f * dt);
        spirit.transform.rotation = spiritRot * Quaternion.Euler(0f, spin, 0f);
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
        bool held = (playing || scene) && (keyHeld || padHeld);
        float dt = Time.unscaledDeltaTime;
        skipHold = held ? skipHold + dt : Mathf.MoveTowards(skipHold, 0f, dt * 2f);
        if (held)
        {
            skipShow = 2.5f;
            skipText.text = padHeld ? "Hold A to skip" : "Hold SPACE to skip";
        }
        else skipShow -= dt;
        skipAlpha = Mathf.MoveTowards(skipAlpha, (playing || scene) && skipShow > 0f ? 1f : 0f, dt * 4f);
        skipText.color = new Color(1f, 1f, 1f, 0.8f * skipAlpha);
        skipFill.color = new Color(1f, 1f, 1f, 0.9f * skipAlpha);
        skipFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(skipHold / SkipHoldTime), 1f, 1f);
        if (skipHold < SkipHoldTime) return;
        if (playing) Finish();
        else if (scene) { sceneSkipped = true; skipHold = 0f; SpiritDialogue.Hush(); }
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
        float free = FreeDistance(spawn, ahead, walkStart + 4f);
        float walkEnd = Mathf.Max(0f, free - edgeMargin);
        Vector3 offset = ahead * Mathf.Clamp(walkEnd - 1.5f, 0f, walkStart);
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
        SpiritDialogue.SayAs(heroName, walkLine, true);
        while (t < 2.5f || SpiritDialogue.Speaking)
        {
            t += Time.deltaTime;
            fade.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / 1.2f));
            if (Vector3.Dot(player.transform.position - spawn, ahead) >= walkEnd) motor.ScriptedMove = Vector3.zero;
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
            SpiritDialogue.SayAs(heroName, spotLine, true);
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
        Quaternion turnFrom = player.transform.rotation;
        Quaternion face = Quaternion.LookRotation(forward);
        for (t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            player.transform.rotation = Quaternion.Slerp(turnFrom, face, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        player.transform.rotation = face;
        reachedSpawn = true;
        spirit.transform.position = player.transform.position - forward * 18f + Flat(player.transform.right) * 5f + Vector3.up * 4f;
        if (trail) trail.Clear();
        yield return Wait(0.6f);

        Shot(48f, 4.8f, 0.7f, 0.1f, 1.8f, 44f);
        Vector3 start = spirit.transform.position;
        spiritLast = start;
        spiritRot = Quaternion.LookRotation(Flat(Center() - start));
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        if (trail) trail.emitting = true;
        Sfx.Play("dash", 0.6f, 1.3f);
        for (t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
        {
            Vector3 to = Center() + forward * 1.4f;
            float e = 1f - (1f - t) * (1f - t);
            spirit.transform.position = Vector3.Lerp(start, to, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2.5f + side * Mathf.Sin(t * Mathf.PI) * 1.8f;
            yield return null;
        }
        if (trail) trail.emitting = false;
        spin = 360f;
        if (spiritBody) spiritBody.Kick(1f);
        SpiritDialogue.Say(arriveLine, true);
        Shot(40f, 3.4f, 1.0f, 0.3f, 2.5f, 38f);
        yield return Hover(forward, 1f);

        SpiritDialogue.Say(circleLine, true);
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

        SpiritDialogue.Say(buffLine, true);
        Shot(58f, 2.9f, 0.7f, 0.12f, 2f, 36f);
        yield return Hover(forward, 1.8f);
        if (trail) trail.emitting = false;
        Bond();
        spin = 720f;
        Shot(70f, 3.2f, 0.7f, 0f, 0.5f, 40f);
        yield return Wait(0.7f);
        Quaternion from = player.transform.rotation;
        for (t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
        {
            player.transform.rotation = Quaternion.Slerp(from, spawnRotation, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        player.transform.rotation = spawnRotation;

        SpiritDialogue.Say(afterLine, true);
        spirit.enabled = true;
        Shot(15f, 2.6f, 0.75f, 0f, 1.4f, 38f);
        yield return Wait(holdOnHero);
        yield return Settle(settleTime);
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
        if (playing && !spirit.enabled) AnimateSpirit(Time.deltaTime);
        if (!shotCam || !shotCam.gameObject.activeSelf || settling) return;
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
        pos = Unblocked(Head(), pos);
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
            if (d >= bestDist || Mathf.Abs(e.transform.position.y - player.transform.position.y) > 3f) continue;
            Vector3 eye = e.transform.position + Vector3.up * 1.2f;
            if (Physics.Linecast(Head(), eye, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(e.transform) && !hit.transform.IsChildOf(player.transform)) continue;
            bestDist = d;
            best = e.transform;
        }
        return best;
    }

    void ReleaseCamera()
    {
        AimPlayerCam();
        if (cameraOrbit)
        {
            cameraOrbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, player.transform.eulerAngles.y);
            cameraOrbit.VerticalAxis.Value = cameraOrbit.VerticalAxis.Center;
        }
        if (shotCam) shotCam.gameObject.SetActive(false);
    }

    IEnumerator Settle(float seconds)
    {
        if (!cameraOrbit || !cameraOrbit.FollowTarget) yield break;
        Vector3 rel = shotCam.transform.position - OrbitTarget();
        float fromYaw = Mathf.Atan2(-rel.x, -rel.z) * Mathf.Rad2Deg;
        float fromPitch = Mathf.Asin(Mathf.Clamp(rel.y / Mathf.Max(0.01f, rel.magnitude), -1f, 1f)) * Mathf.Rad2Deg;
        float fromDist = rel.magnitude;
        float fromFov = shotCam.Lens.FieldOfView;
        var playerCam = cameraOrbit.GetComponent<CinemachineCamera>();
        float toFov = playerCam ? playerCam.Lens.FieldOfView : fromFov;
        var standby = playerCam ? playerCam.StandbyUpdate : CinemachineVirtualCameraBase.StandbyUpdateMode.RoundRobin;
        if (playerCam) playerCam.StandbyUpdate = CinemachineVirtualCameraBase.StandbyUpdateMode.Always;
        cameraOrbit.HorizontalAxis.Value = Mathf.DeltaAngle(0f, player.transform.eulerAngles.y);
        cameraOrbit.VerticalAxis.Value = cameraOrbit.VerticalAxis.Center;
        var noise = shotCam.GetComponent<CinemachineBasicMultiChannelPerlin>();
        float gain = noise ? noise.AmplitudeGain : 0f;
        settling = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            AimPlayerCam();
            float e = Mathf.SmoothStep(0f, 1f, t);
            float yawNow = Mathf.LerpAngle(fromYaw, player.transform.eulerAngles.y, e);
            float pitchNow = Mathf.Lerp(fromPitch, cameraOrbit.VerticalAxis.Center, e);
            float distNow = Mathf.Lerp(fromDist, cameraOrbit.Radius, e);
            Vector3 target = OrbitTarget();
            Vector3 pos = Unblocked(target, target + Quaternion.Euler(pitchNow, yawNow, 0f) * Vector3.back * distNow);
            Vector3 look = Vector3.Lerp(lookPoint, target, e);
            Quaternion rot = Quaternion.LookRotation(look - pos);
            if (playerCam)
            {
                var st = playerCam.State;
                pos = Vector3.Lerp(pos, st.RawPosition + st.PositionCorrection, e);
                rot = Quaternion.Slerp(rot, st.RawOrientation * st.OrientationCorrection, e);
            }
            shotCam.transform.SetPositionAndRotation(pos, rot);
            var lens = shotCam.Lens;
            lens.FieldOfView = Mathf.Lerp(fromFov, toFov, e);
            shotCam.Lens = lens;
            if (noise) noise.AmplitudeGain = gain * (1f - e);
            yield return null;
        }
        settling = false;
        if (playerCam) playerCam.StandbyUpdate = standby;
    }

    Vector3 OrbitTarget() => cameraOrbit.FollowTarget.position + cameraOrbit.TargetOffset;

    void AimPlayerCam()
    {
        var playerCam = cameraOrbit ? cameraOrbit.GetComponent<CinemachineCamera>() : null;
        if (playerCam && playerCam.LookAt && cameraOrbit.FollowTarget) playerCam.LookAt.position = OrbitTarget();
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

    Vector3 Head() => player.transform.position + Vector3.up * (0.7f * player.transform.localScale.y);

    IEnumerator FadeTo(float alpha, float seconds)
    {
        float from = fade.color.a;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, alpha, t / seconds));
            yield return null;
        }
        fade.color = new Color(0f, 0f, 0f, alpha);
    }

    Vector3 Unblocked(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        float len = dir.magnitude;
        if (len < 0.01f) return to;
        dir /= len;
        float best = len;
        foreach (var hit in Physics.SphereCastAll(from, 0.3f, dir, len, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance <= 0f || hit.transform.IsChildOf(player.transform) || hit.transform.IsChildOf(spirit.transform)) continue;
            best = Mathf.Min(best, hit.distance);
        }
        return from + dir * Mathf.Max(0.6f, best);
    }

    float FreeDistance(Vector3 from, Vector3 dir, float max)
    {
        var cc = player.GetComponent<CharacterController>();
        float feet = from.y + cc.center.y - cc.height * 0.5f;
        float r = cc.radius;
        for (float d = 0.25f; d <= max; d += 0.25f)
        {
            Vector3 p = new Vector3(from.x, feet, from.z) + dir * d;
            if (!Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out RaycastHit ground, 3f, ~0, QueryTriggerInteraction.Ignore)
                || Mathf.Abs(ground.point.y - feet) > cc.stepOffset) return d - 0.25f;
            foreach (var c in Physics.OverlapCapsule(p + Vector3.up * (r + cc.stepOffset), p + Vector3.up * (cc.height - r), r, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(player.transform)) return d - 0.25f;
        }
        return max;
    }

    IEnumerator Hover(Vector3 forward, float energy)
    {
        float t = 0f;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        while (SpiritDialogue.Speaking || t < 0.6f)
        {
            t += Time.deltaTime;
            Vector3 target = Center() + forward * 1.2f + side * Mathf.Sin(t * 1.7f) * 0.35f * energy + Vector3.up * (0.3f + Mathf.Sin(t * 2.9f) * 0.15f * energy);
            spirit.transform.position = Vector3.Lerp(spirit.transform.position, target, 1f - Mathf.Exp(-5f * Time.deltaTime));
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

    public IEnumerator GrowthScene(IEnumerator grow)
    {
        scene = true;
        Cutscene = true;
        sceneSkipped = false;
        Lock(true);
        StartCoroutine(ShowBars());
        followPlayer = true;
        focusTarget = null;
        baseYaw = player.transform.eulerAngles.y;
        Shot(12f, 3.4f, 0.7f, 0f, 1.2f, 40f);
        Cut();
        shotCam.gameObject.SetActive(true);
        SpiritDialogue.Say(growSpiritLine, true);
        yield return Wait(1.4f);
        Shot(-20f, 4.8f, 1.3f, 0f, 1.6f, 42f);
        yield return grow;
        yield return Talk();
        if (!sceneSkipped) SpiritDialogue.SayAs(heroName, growHeroLine, true);
        yield return Talk();
        Shot(25f, 3.8f, 1f, 0.5f, 1.5f, 40f);
        if (!sceneSkipped) SpiritDialogue.Say(growPathLine, true);
        yield return Talk();
        if (!sceneSkipped) yield return Settle(1.6f);
        ReleaseCamera();
        Lock(false);
        StartCoroutine(HideBars());
        scene = false;
        Cutscene = false;
    }

    public IEnumerator FinalScene(IEnumerator grow)
    {
        scene = true;
        sceneSkipped = false;
        Lock(true);
        StartCoroutine(ShowBars());
        yield return FadeTo(1f, 0.5f);
        BuildStage();
        yield return FadeTo(0f, 0.6f);
        SpiritDialogue.Say(finalSpiritLine, true);
        yield return Wait(1.2f);
        yield return grow;
        var mood = FindAnyObjectByType<MoodFX>();
        if (mood) mood.OnBondRestored();
        var visuals = player.GetComponent<BondVisuals>();
        if (visuals) visuals.OnBondRestored();
        yield return Talk();
        if (!sceneSkipped) SpiritDialogue.SayAs(heroName, finalHeroLine, true);
        yield return Talk();
        if (!sceneSkipped) SpiritDialogue.Say(finalByeLine, true);
        yield return Talk();
        yield return Wait(1f);
        scene = false;
    }

    void BuildStage()
    {
        int layer = 31;
        for (int i = 31; i > 7; i--)
            if (string.IsNullOrEmpty(LayerMask.LayerToName(i))) { layer = i; break; }
        SetLayer(player.transform, layer);
        if (spirit) SetLayer(spirit.transform, layer);

        var body = player.GetComponent<CharacterController>();
        float s = player.transform.localScale.y;
        Vector3 feet = player.transform.position - Vector3.up * ((body.height * 0.5f - body.center.y) * s);
        motor.enabled = false;
        body.enabled = false;
        var growth = player.GetComponent<Growth>();
        float height = body.height * (growth ? growth.FinalSize : s * 2f);

        Vector3 face = Flat(player.transform.forward);
        stageCam = new GameObject("FinalStageCam").AddComponent<Camera>();
        stageCam.clearFlags = CameraClearFlags.SolidColor;
        stageCam.backgroundColor = Color.black;
        stageCam.cullingMask = 1 << layer;
        stageCam.fieldOfView = 40f;
        stageCam.depth = (Camera.main ? Camera.main.depth : 0f) + 10f;
        stageCam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        stageCam.transform.position = feet + face * (height * 1.75f) + Vector3.up * (height * 0.55f);
        stageCam.transform.LookAt(feet + Vector3.up * (height * 0.48f));

        var key = new GameObject("FinalKeyLight").AddComponent<Light>();
        key.transform.SetParent(stageCam.transform, false);
        key.type = LightType.Point;
        key.range = height * 4f;
        key.intensity = 3f;
        key.color = new Color(1f, 0.92f, 0.8f);
        key.cullingMask = 1 << layer;

        if (spirit)
        {
            spirit.enabled = false;
            StartCoroutine(FlySpirit(feet));
        }
    }

    IEnumerator FlySpirit(Vector3 feet)
    {
        var body = player.GetComponent<CharacterController>();
        float t = 0f;
        bool first = true;
        while (stageCam)
        {
            t += Time.unscaledDeltaTime;
            float h = body.height * player.transform.localScale.y;
            Vector3 right = stageCam.transform.right;
            Vector3 toCam = Flat(stageCam.transform.position - feet);
            Vector3 target = feet + right * (Mathf.Sin(t * 1.1f) * h * 0.75f)
                           + toCam * (h * 0.3f + Mathf.Cos(t * 1.1f) * h * 0.2f)
                           + Vector3.up * (h * (0.6f + 0.22f * Mathf.Sin(t * 2.3f)));
            spirit.transform.position = first ? target : Vector3.Lerp(spirit.transform.position, target, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            first = false;
            yield return null;
        }
    }

    static void SetLayer(Transform root, int layer)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    public void ShowCredits(string text)
    {
        var t = UiKit.MakeText("Credits", transform, 56, TextAnchor.MiddleCenter);
        t.raycastTarget = false;
        UiKit.Stretch(t.rectTransform);
        t.text = text;
        StartCoroutine(FadeIn(t, 1.5f));
    }

    IEnumerator FadeIn(Text t, float seconds)
    {
        for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / seconds)
        {
            t.color = new Color(1f, 1f, 1f, k);
            fade.color = new Color(0f, 0f, 0f, 0.55f * k);
            yield return null;
        }
        t.color = Color.white;
    }

    IEnumerator Talk()
    {
        while (SpiritDialogue.Speaking && !sceneSkipped) yield return null;
    }

    IEnumerator ShowBars()
    {
        while (bars < 1f && scene)
        {
            bars = Mathf.MoveTowards(bars, 1f, Time.unscaledDeltaTime / 0.4f);
            yield return null;
        }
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
        Cutscene = locked;
        if (locked) enemies = FindObjectsByType<EnemyBrain>();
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
