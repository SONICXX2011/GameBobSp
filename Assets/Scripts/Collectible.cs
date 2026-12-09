using UnityEngine;

public enum CollectType { Patty, Coin, Spatula }

/// <summary>
/// Spinning/bobbing pickup. Collection is checked by distance each frame
/// (reliable with CharacterController, which does not fire trigger events the same way).
/// </summary>
public class Collectible : MonoBehaviour
{
    public CollectType type;
    public float bobAmp = 0.16f;
    public float bobSpeed = 2f;

    Vector3 startPos;
    bool taken;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        if (taken) return;
        transform.Rotate(0f, 90f * Time.deltaTime, 0f);
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + startPos.x) * bobAmp);

        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || gm.Player == null) return;

        float dist = Vector3.Distance(gm.Player.transform.position + Vector3.up * 0.8f, transform.position);
        float need = type == CollectType.Spatula ? 1.9f : 1.25f;
        if (dist < need)
        {
            taken = true;
            gm.Collect(type, transform.position);
            Destroy(gameObject);
        }
    }
}
