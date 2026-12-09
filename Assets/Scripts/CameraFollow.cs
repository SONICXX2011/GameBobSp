using UnityEngine;

/// <summary>
/// Third-person follow camera. Drag with mouse / finger to orbit (yaw + pitch).
/// PlayerController reads YawRad so movement is camera-relative.
/// Touch drags starting in the bottom-left joystick area are ignored here.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float distance = 8.5f;
    public float menuDistance = 6f;

    public static float YawRad = 0f; // 0 = camera behind player looking toward -Z
    float pitch = 0.32f;

    void Start()
    {
        if (target == null && GameManager.Instance != null && GameManager.Instance.Player != null)
            target = GameManager.Instance.Player.transform;
    }

    void Update()
    {
        // Mouse drag (PC editor testing)
        if (Input.GetMouseButton(0))
        {
            YawRad -= Input.GetAxis("Mouse X") * 0.12f;
            pitch = Mathf.Clamp(pitch + Input.GetAxis("Mouse Y") * 0.08f, 0.06f, 1.05f);
        }

        // Touch drag (Android) — skip touches that start on the joystick (bottom-left corner)
        if (Input.touchCount > 0)
        {
            var touch = Input.GetTouch(0);
            bool onJoystick = touch.position.x < 220f && touch.position.y < 220f;
            if (!onJoystick && (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary))
            {
                YawRad -= touch.deltaPosition.x * 0.005f;
                pitch = Mathf.Clamp(pitch + touch.deltaPosition.y * 0.004f, 0.06f, 1.05f);
            }
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        bool menu = GameManager.Instance == null || !GameManager.Instance.IsPlaying;
        float dist = menu ? menuDistance : distance;
        if (menu) YawRad += Time.deltaTime * 0.08f; // slow orbit on start screen

        Vector3 focus = target.position + Vector3.up * 1.5f;
        Vector3 offset = new Vector3(
            Mathf.Sin(YawRad) * Mathf.Cos(pitch) * dist,
            Mathf.Sin(pitch) * dist,
            Mathf.Cos(YawRad) * Mathf.Cos(pitch) * dist);
        Vector3 desired = focus + offset;
        desired.y = Mathf.Max(desired.y, 0.7f);

        float k = 1f - Mathf.Exp(-7f * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desired, menu ? 0.08f : k);
        transform.LookAt(focus);
    }
}
