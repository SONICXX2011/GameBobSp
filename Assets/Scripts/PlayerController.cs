using UnityEngine;
using System.Collections;

/// <summary>
/// SpongeBob movement: WASD / arrow keys on PC, MobileJoystick on Android, Space / jump button to jump.
/// Movement is relative to the camera yaw (CameraFollow.YawRad).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float speed = 6.2f;
    public float runMult = 1.45f;
    public float jumpForce = 8.6f;
    public float gravity = 23f;

    CharacterController cc;
    Transform armL, armR, legL, legR;
    float armLZ, armRZ;
    float vy;
    float walkPhase;
    Vector3 knockback;
    Coroutine blinkRoutine;

    public bool IsMoving { get; private set; }
    public float MoveSpeedNow { get; private set; }

    void Start()
    {
        cc = GetComponent<CharacterController>();
        cc.center = new Vector3(0f, 1f, 0f);
        cc.height = 2f;
        cc.radius = 0.45f;
        cc.skinWidth = 0.08f;
        cc.stepOffset = 0.3f;

        armL = transform.Find("ArmL"); armR = transform.Find("ArmR");
        legL = transform.Find("LegL"); legR = transform.Find("LegR");
        if (armL != null) armLZ = armL.localEulerAngles.z;
        if (armR != null) armRZ = armR.localEulerAngles.z;
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            // Idle breathing on the start screen
            AnimateLimbs(0f, true);
            return;
        }

        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        input += MobileJoystick.Value;
        if (input.sqrMagnitude > 1f) input.Normalize();

        float yaw = CameraFollow.YawRad;
        Vector3 fwd = new Vector3(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        Vector3 right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
        Vector3 move = fwd * input.y + right * input.x;
        if (move.sqrMagnitude > 1f) move.Normalize();

        bool run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || input.magnitude > 0.92f;
        float sp = speed * (run ? runMult : 1f);
        MoveSpeedNow = move.magnitude * sp;
        IsMoving = move.sqrMagnitude > 0.014f;

        bool grounded = cc.isGrounded;
        if ((Input.GetKeyDown(KeyCode.Space) || MobileJoystick.JumpQueued) && grounded)
            vy = jumpForce;
        MobileJoystick.JumpQueued = false;

        vy -= gravity * Time.deltaTime;
        if (grounded && vy < 0f) vy = -2f;

        Vector3 vel = move * sp;
        vel.y = vy;
        vel += knockback;
        knockback = Vector3.Lerp(knockback, Vector3.zero, Time.deltaTime * 4f);

        cc.Move(vel * Time.deltaTime);

        if (IsMoving)
        {
            float targetYaw = Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(transform.eulerAngles.y, targetYaw, Time.deltaTime * 10f), 0f);
            walkPhase += Time.deltaTime * sp * 1.9f;
        }

        AnimateLimbs(IsMoving ? Mathf.Sin(walkPhase) : 0f, false);
    }

    void AnimateLimbs(float sw, bool idle)
    {
        float t = Time.time;
        if (legL != null) legL.localRotation = Quaternion.Euler(sw * 43f, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-sw * 43f, 0f, 0f);
        if (armL != null) armL.localRotation = Quaternion.Euler(-sw * 40f, 0f, armLZ + (idle ? Mathf.Sin(t * 2f) * 5f : Mathf.Sin(t * 2f) * 3f));
        if (armR != null) armR.localRotation = Quaternion.Euler(sw * 40f, 0f, armRZ - (idle ? Mathf.Sin(t * 2f) * 5f : Mathf.Sin(t * 2f) * 3f));
    }

    public void ApplyKnockback(Vector3 fromPos)
    {
        Vector3 dir = transform.position - fromPos; dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = -transform.forward;
        knockback = dir.normalized * 9f;
        vy = 4f;
    }

    /// <summary>Blink the character visible/invisible for a few seconds after being stung.</summary>
    public void StartBlink(float duration)
    {
        if (blinkRoutine != null) StopCoroutine(blinkRoutine);
        blinkRoutine = StartCoroutine(BlinkRoutine(duration));
    }

    IEnumerator BlinkRoutine(float duration)
    {
        float end = Time.time + duration;
        while (Time.time < end)
        {
            SetRenderersVisible(Mathf.FloorToInt(Time.time * 10f) % 2 == 0);
            yield return null;
        }
        SetRenderersVisible(true);
        blinkRoutine = null;
    }

    void SetRenderersVisible(bool v)
    {
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = v;
    }
}
