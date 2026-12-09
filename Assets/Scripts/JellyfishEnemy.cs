using UnityEngine;

/// <summary>
/// Jellyfish enemy: patrols an elliptical path, pulses its dome, waves its tentacles,
/// and stings SpongeBob on contact (distance check, via GameManager.DamagePlayer).
/// </summary>
public class JellyfishEnemy : MonoBehaviour
{
    public Vector3 center;
    public float radius = 5f;
    public float speed = 0.3f;
    public float phase = 0f;

    Transform dome;
    Transform[] tentacles;

    void Start()
    {
        if (transform.Find("Dome") != null) dome = transform.Find("Dome");
        var list = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in transform)
            if (child.name.StartsWith("Tent")) list.Add(child);
        tentacles = list.ToArray();
    }

    void Update()
    {
        float t = Time.time * speed + phase;
        float x = center.x + Mathf.Cos(t) * radius;
        float z = center.z + Mathf.Sin(t) * radius * 0.7f;
        float y = 1.25f + Mathf.Sin(Time.time * 1.8f + phase) * 0.35f;
        transform.position = new Vector3(x, y, z);

        if (dome != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 4f + phase) * 0.1f;
            dome.localScale = new Vector3(1.1f * pulse, 0.62f * (2f - pulse) + 0.1f, 1.1f * pulse);
        }
        if (tentacles != null)
        {
            for (int i = 0; i < tentacles.Length; i++)
            {
                tentacles[i].localRotation = Quaternion.Euler(
                    Mathf.Sin(Time.time * 3f + i + phase) * 17f, 0f,
                    Mathf.Cos(Time.time * 2.6f + i * 1.3f) * 17f);
            }
        }

        var gm = GameManager.Instance;
        if (gm != null && gm.IsPlaying && gm.Player != null)
        {
            Vector3 pp = gm.Player.transform.position;
            if (Vector3.Distance(new Vector3(pp.x, pp.y + 0.8f, pp.z), transform.position) < 1.15f)
                gm.DamagePlayer(transform.position);
        }
    }
}
