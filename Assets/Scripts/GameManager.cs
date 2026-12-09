using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Game state: hearts, patties, coins, timer, win/lose, Patrick's speech lines,
/// simple procedural sound effects and burst particles.
/// All UI references are wired up by WorldBuilder at runtime.
/// UI text is in English on purpose: Unity's built-in font has no Persian/Arabic glyphs
/// (see README_FA.md for how to add a Persian font + Arabic shaping).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public PlayerController Player;
    public bool IsPlaying { get; private set; }
    public bool IsWin { get; private set; }
    public bool IsLose { get; private set; }

    public int hearts = 3;
    public int pattyCount;
    public int coinCount;
    public float elapsed;

    public const int PattiesToWin = 10;

    // UI (assigned by WorldBuilder)
    public Text heartsText, scoreText, timerText, speechText, winStatsText, loseStatsText;
    public GameObject hudRoot, speechRoot, startPanel, winPanel, losePanel;

    float invincibleTimer;
    float speechTimer;
    bool spatulaTaken;
    AudioSource audioSource;

    class Particle { public GameObject o; public Vector3 v; public float t; public float life; }
    readonly List<Particle> particles = new List<Particle>();

    readonly string[] patrickLines = {
        "Patrick: I'm hungry! Bring me a Krabby Patty!",
        "Patrick: Awesome! It smells delicious!",
        "Patrick: You're the best friend ever!",
        "Patrick: Let's explore all of Bikini Bottom!"
    };
    readonly string[] patrickPickupLines = {
        "Patrick: Way to go, buddy! Tasty!",
        "Patrick: One more! You're amazing!",
        "Patrick: My mouth is watering!",
        "Patrick: You're a Krabby Patty hero!"
    };

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
    }

    public void StartGame()
    {
        IsPlaying = true;
        CameraFollow.YawRad = 0f;
        if (startPanel != null) startPanel.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(true);
        UpdateHUD();
        Say(patrickLines[0], 4.2f);
        PlayTone(660f, 990f, 0.15f, 0.15f);
    }

    void Update()
    {
        if (invincibleTimer > 0f) invincibleTimer -= Time.deltaTime;

        if (IsPlaying && !IsWin && !IsLose)
        {
            elapsed += Time.deltaTime;
            if (timerText != null) timerText.text = "TIME " + FormatTime(elapsed);
        }

        if (speechTimer > 0f)
        {
            speechTimer -= Time.deltaTime;
            if (speechTimer <= 0f && speechRoot != null) speechRoot.SetActive(false);
        }

        // Burst particles
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            var p = particles[i];
            p.t += Time.deltaTime;
            p.v.y -= 6f * Time.deltaTime;
            p.o.transform.position += p.v * Time.deltaTime;
            float a = 1f - p.t / p.life;
            var rend = p.o.GetComponent<Renderer>();
            if (rend != null && rend.material != null)
            {
                var c = rend.material.color; c.a = Mathf.Clamp01(a); rend.material.color = c;
            }
            if (p.t >= p.life)
            {
                Destroy(p.o);
                particles.RemoveAt(i);
            }
        }
    }

    static string FormatTime(float s)
    {
        int m = Mathf.FloorToInt(s / 60f);
        int ss = Mathf.FloorToInt(s % 60f);
        return m.ToString("00") + ":" + ss.ToString("00");
    }

    public void UpdateHUD()
    {
        if (heartsText != null)
        {
            string filled = "<color=#ff5b6a>" + new string('♥', Mathf.Max(0, hearts)) + "</color>";
            string empty = "<color=#7d93a8>" + new string('♥', Mathf.Max(0, 3 - hearts)) + "</color>";
            heartsText.text = filled + empty;
        }
        if (scoreText != null)
            scoreText.text = "PATTIES " + pattyCount + "/" + PattiesToWin + "   COINS " + coinCount;
    }

    public void Say(string text, float duration = 3.2f)
    {
        if (speechText != null) speechText.text = text;
        if (speechRoot != null) speechRoot.SetActive(true);
        speechTimer = duration;
    }

    public void Collect(CollectType type, Vector3 pos)
    {
        if (!IsPlaying || IsWin || IsLose) return;

        if (type == CollectType.Patty)
        {
            pattyCount++;
            PlayPickupSound();
            SpawnBurst(pos, new Color(1f, 0.85f, 0.23f), 20);
            SpawnBurst(pos, new Color(1f, 0.57f, 0.17f), 12);
            if (pattyCount == 5) Say("Patrick: Halfway there! 5 more to go!");
            else if (pattyCount < PattiesToWin) Say(patrickPickupLines[Random.Range(0, patrickPickupLines.Length)]);
            UpdateHUD();
            if (pattyCount >= PattiesToWin) WinGame();
        }
        else if (type == CollectType.Coin)
        {
            coinCount++;
            PlayTone(1568f, 2093f, 0.12f, 0.12f);
            SpawnBurst(pos, new Color(1f, 0.85f, 0.23f), 10);
            UpdateHUD();
        }
        else if (type == CollectType.Spatula)
        {
            spatulaTaken = true;
            coinCount += 5;
            PlayTone(880f, 1760f, 0.25f, 0.18f);
            SpawnBurst(pos, new Color(1f, 0.85f, 0.23f), 30);
            Say("Patrick: The GOLDEN SPATULA! Legendary!");
            UpdateHUD();
        }
    }

    public void DamagePlayer(Vector3 fromPos)
    {
        if (!IsPlaying || IsWin || IsLose || invincibleTimer > 0f || Player == null) return;
        hearts--;
        invincibleTimer = 2f;
        PlayTone(300f, 90f, 0.35f, 0.2f);
        SpawnBurst(Player.transform.position + Vector3.up * 1.4f, new Color(1f, 0.56f, 0.66f), 18);
        Player.ApplyKnockback(fromPos);
        Player.StartBlink(2f);
        UpdateHUD();

        if (hearts <= 0)
        {
            IsLose = true;
            Say("Patrick: Ouch! Are you okay, buddy?!", 3f);
            if (loseStatsText != null)
                loseStatsText.text = "Patties: " + pattyCount + "/" + PattiesToWin + "\nCoins: " + coinCount + "\nTime: " + FormatTime(elapsed);
            StartCoroutine(ShowPanelDelayed(winPanel, losePanel, 0.7f));
        }
        else
        {
            Say("Patrick: Ouch! That jellyfish stung you! Careful!");
        }
    }

    void WinGame()
    {
        IsWin = true;
        StartCoroutine(WinSequence());
    }

    IEnumerator WinSequence()
    {
        float[] notes = { 523f, 659f, 784f, 1046f, 784f, 1046f, 1318f };
        for (int i = 0; i < notes.Length; i++)
        {
            PlayTone(notes[i], notes[i], 0.22f, 0.18f);
            yield return new WaitForSeconds(0.13f);
        }
        if (winStatsText != null)
            winStatsText.text = "You found all 10 Krabby Patties!\nCoins: " + coinCount +
                (spatulaTaken ? "\nYou also got the Golden Spatula!" : "") +
                "\nTime: " + FormatTime(elapsed) + "\nHearts left: " + hearts;
        Say("Patrick: We did it! Krabby Patty party!", 5f);
        if (Player != null)
            for (int i = 0; i < 5; i++)
            {
                SpawnBurst(Player.transform.position + Vector3.up * 2.5f + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f)),
                    new Color[] { new Color(1f, 0.85f, 0.23f), new Color(1f, 0.56f, 0.66f), new Color(0.41f, 0.86f, 0.49f), new Color(0.3f, 0.67f, 0.97f) }[i % 4], 26);
                yield return new WaitForSeconds(0.18f);
            }
        if (winPanel != null) winPanel.SetActive(true);
    }

    IEnumerator ShowPanelDelayed(GameObject winP, GameObject loseP, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (loseP != null) loseP.SetActive(true);
    }

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------- Particles ----------
    void SpawnBurst(Vector3 pos, Color color, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.18f;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = CharacterBuilder.TransparentMat(color, 1f);
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            particles.Add(new Particle
            {
                o = go,
                v = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2f, 7f), Random.Range(-2.5f, 2.5f)),
                t = 0f,
                life = Random.Range(0.7f, 1.1f)
            });
        }
    }

    // ---------- Procedural sound effects ----------
    AudioClip MakeToneClip(float f0, float f1, float duration)
    {
        int sampleRate = 44100;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        var clip = AudioClip.Create("tone", samples, 1, sampleRate, false);
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float f = Mathf.Lerp(f0, f1, i / (float)samples);
            float env = 1f - (i / (float)samples);
            data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.6f;
        }
        clip.SetData(data, 0);
        return clip;
    }

    public void PlayTone(float f0, float f1, float duration, float volume)
    {
        if (audioSource == null) return;
        var clip = MakeToneClip(f0, f1, duration);
        audioSource.PlayOneShot(clip, volume);
        Destroy(clip, duration + 0.1f);
    }

    void PlayPickupSound()
    {
        PlayTone(880f, 880f, 0.1f, 0.18f);
        StartCoroutine(DelayedTone(0.08f, 1318f, 1318f, 0.16f, 0.18f));
    }

    IEnumerator DelayedTone(float delay, float f0, float f1, float dur, float vol)
    {
        yield return new WaitForSeconds(delay);
        PlayTone(f0, f1, dur, vol);
    }
}
