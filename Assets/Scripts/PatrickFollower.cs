using UnityEngine;

/// <summary>
/// Patrick follows SpongeBob at a fixed offset (to his left side), waddling and hopping.
/// Speeds up when he falls behind so he never gets lost.
/// </summary>
public class PatrickFollower : MonoBehaviour
{
    public Transform target; // SpongeBob
    public float sideOffset = -2.1f;
    public float backOffset = 0.4f;

    Transform armL, armR, legL, legR;
    float armLZ, armRZ;
    float phase;

    void Start()
    {
        armL = transform.Find("ArmL"); armR = transform.Find("ArmR");
        legL = transform.Find("LegL"); legR = transform.Find("LegR");
        if (armL != null) armLZ = armL.localEulerAngles.z;
        if (armR != null) armRZ = armR.localEulerAngles.z;
        if (target == null && GameManager.Instance != null && GameManager.Instance.Player != null)
            target = GameManager.Instance.Player.transform;
    }

    void Update()
    {
        if (target == null) return;
        float t = Time.time;

        if (GameManager.Instance != null && GameManager.Instance.IsWin)
        {
            // Victory dance: spin + arms up + bounce
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + Time.deltaTime * 160f, 0f);
            transform.position.y = Mathf.Abs(Mathf.Sin(t * 6f + 1f)) * 0.3f;
            if (armL != null) armL.localRotation = Quaternion.Euler(0f, 0f, 140f);
            if (armR != null) armR.localRotation = Quaternion.Euler(0f, 0f, -140f);
            return;
        }

        Vector3 desired = target.position - target.forward * backOffset + target.right * sideOffset;
        desired.y = target.position.y;

        Vector3 to = desired - transform.position; to.y = 0f;
        float dist = to.magnitude;
        bool walking = dist > 0.4f;

        if (walking)
        {
            float sp = Mathf.Min(9f, 3.2f + dist * 1.1f);
            Vector3 dir = to.normalized;
            transform.position += dir * Mathf.Min(sp * Time.deltaTime, dist);
            float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(transform.eulerAngles.y, targetYaw, Time.deltaTime * 6f), 0f);
            phase += Time.deltaTime * sp * 1.6f;
        }

        transform.position.y = (walking ? Mathf.Abs(Mathf.Sin(phase)) * 0.16f : Mathf.Abs(Mathf.Sin(phase)) * 0.04f) + Mathf.Sin(t * 1.8f) * 0.02f;

        float sw = walking ? Mathf.Sin(phase) : Mathf.Sin(t * 1.6f) * 0.15f;
        if (legL != null) legL.localRotation = Quaternion.Euler(sw * 32f, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-sw * 32f, 0f, 0f);
        if (armL != null) armL.localRotation = Quaternion.Euler(-sw * 28f, 0f, armLZ + Mathf.Sin(t * 2f) * 3f);
        if (armR != null) armR.localRotation = Quaternion.Euler(sw * 28f, 0f, armRZ - Mathf.Sin(t * 2f) * 3f);
        transform.rotation = Quaternion.Euler(transform.eulerAngles.x, transform.eulerAngles.y, Mathf.Sin(phase) * 4f * (walking ? 1f : 0.3f));
    }
}
