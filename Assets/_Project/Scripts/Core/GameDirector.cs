using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Run rules:
// - Death (only possible without the spirit): slow-mo, fade to black, respawn at the last checkpoint with
//   full health. The spirit keeps waiting in its sanctuary; energy and cooldowns stay.
// - Reclaiming the spirit at a sanctuary also makes that spot the respawn point.
// - Win: every sanctuary opened. Enter restarts.
public class GameDirector : MonoBehaviour
{
    [SerializeField] PlayerVitals player;
    [SerializeField] float deathSlowTime = 0.9f;
    [SerializeField] float deathSlowScale = 0.25f;
    [SerializeField] float fadeTime = 0.45f;
    [SerializeField] float blackHold = 0.35f;

    public static GameDirector Instance { get; private set; }
    public PlayerVitals Player => player;
    public bool PlayerAlive => !dying;

    PlayerMotor motor;
    Behaviour[] controls;
    Checkpoint current;
    Vector3 respawnPos;
    Quaternion respawnRot;
    bool dying, won;

    void Awake()
    {
        Instance = this;
        motor = player.GetComponent<PlayerMotor>();
        controls = new Behaviour[]
        {
            motor, player.GetComponent<PlayerCombat>(), player.GetComponent<SpiritSkills>(),
            player.GetComponent<PlayerInteractor>(),
        };
        respawnPos = player.transform.position;
        respawnRot = player.transform.rotation;
    }

    void OnEnable()
    {
        player.Died += OnDied;
        player.BondRestored += OnBondRestored;
    }

    void OnDisable()
    {
        player.Died -= OnDied;
        player.BondRestored -= OnBondRestored;
    }

    public void SetCheckpoint(Checkpoint cp)
    {
        if (current) current.IsCurrent = false;
        current = cp;
        cp.IsCurrent = true;
        respawnPos = cp.SpawnPoint.position;
        respawnRot = cp.SpawnPoint.rotation;
        PlayerHUD.ShowBanner("Checkpoint", 1.5f);
    }

    void OnBondRestored()
    {
        respawnPos = player.transform.position;
        respawnRot = player.transform.rotation;
        PlayerHUD.ShowBanner("Bond restored", 1.5f);
    }

    void OnDied()
    {
        if (!dying) StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        dying = true;
        SetControls(false);
        HitStop.Slow(deathSlowTime, deathSlowScale);
        var wallet = player.GetComponent<PlayerWallet>();
        int lost = wallet ? wallet.LoseAll() : 0;
        string text = lost > 0 ? "You fell\n<size=30>-" + lost + " gold</size>" : "You fell";
        PlayerHUD.ShowBanner(text, deathSlowTime + fadeTime + blackHold);
        yield return new WaitForSecondsRealtime(deathSlowTime * 0.8f);

        PlayerHUD.Fade(1f, fadeTime);
        yield return new WaitForSecondsRealtime(fadeTime + blackHold);

        motor.Teleport(respawnPos, respawnRot);
        player.Revive();
        SetControls(true);
        PlayerHUD.Fade(0f, fadeTime);
        dying = false;
    }

    void SetControls(bool on)
    {
        foreach (var c in controls) if (c) c.enabled = on;
    }

    void Update()
    {
        if (won)
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.enterKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame))
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }
    }

    public void Win()
    {
        if (won) return;
        won = true;
        Sfx.Play("bond", 1f, 0.8f);
        const string credits = "Whole again!\n<size=26>Code: Bozhan\nLevels, Props & Music: Efe\nUI & Puzzle Props: Ahmet</size>\n<size=22>Thanks for playing!  Enter: restart</size>";
        var intro = FindAnyObjectByType<IntroCinematic>();
        if (intro) intro.ShowCredits(credits);
        else PlayerHUD.ShowBanner(credits, 0f);
    }
}
