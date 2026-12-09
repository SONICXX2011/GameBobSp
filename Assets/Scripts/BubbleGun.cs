using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Bubble Blaster gun for SpongeBob!
/// Press F / LeftClick (PC) or tap the SHOOT button (Android) to fire bubbles.
/// Bubbles pop Jellyfish enemies for bonus coins!
/// </summary>
public class BubbleGun : MonoBehaviour
{
    public static bool ShootQueued;

    float cooldown;
    class BubbleProj { public GameObject go; public Vector3 vel; public float life; }
    readonly List<BubbleProj> shots = new List<BubbleProj>();

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

        if (cooldown > 0f) cooldown -= Time.deltaTime;

        bool fire = ShootQueued || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.E);
        ShootQueued = false;

        if (fire && cooldown <= 0f)
        {
            cooldown = 0.28f;
            FireBubble();
        }

        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var s = shots[i];
            s.life -= Time.deltaTime;
            s.go.transform.position += s.vel * Time.deltaTime;

            // Check hit against Jellyfish
            bool hit = false;
            foreach (var jf in FindObjectsOfType<JellyfishEnemy>())
            {
                if (Vector3.Distance(s.go.transform.position, jf.transform.position) < 1.35f)
                {
                    GameManager.Instance.PlayTone(950f, 1400f, 0.12f, 0.16f);
                    GameManager.Instance.Collect(CollectType.Coin, jf.transform.position);
                    jf.phase += 3.14f; // bounce jellyfish away
                    hit = true;
                    break;
                }
            }

            if (hit || s.life <= 0f)
            {
                Destroy(s.go);
                shots.RemoveAt(i);
            }
        }
    }

    void FireBubble()
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        b.name = "BubbleShot";
        b.transform.position = transform.position + Vector3.up * 1.1f + transform.forward * 0.9f;
        b.transform.localScale = Vector3.one * 0.42f;
        var col = b.GetComponent<Collider>();
        if (col != null) Destroy(col);
        var rend = b.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material = CharacterBuilder.TransparentMat(new Color(0.75f, 0.96f, 1f), 0.7f);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        GameManager.Instance.PlayTone(520f, 880f, 0.1f, 0.14f);
        shots.Add(new BubbleProj { go = b, vel = transform.forward * 14f, life = 1.8f });
    }
}
