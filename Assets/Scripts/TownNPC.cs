using UnityEngine;

/// <summary>
/// Bikini Bottom citizen walking around the town streets.
/// </summary>
public class TownNPC : MonoBehaviour
{
    public Vector3 center;
    public float wanderRadius = 10f;
    public float speed = 2.1f;

    Vector3 targetPos;
    float waitTimer;

    void Start()
    {
        PickNext();
    }

    void PickNext()
    {
        float a = Random.Range(0f, Mathf.PI * 2f);
        float r = Random.Range(2f, wanderRadius);
        targetPos = new Vector3(center.x + Mathf.Cos(a) * r, 0f, center.z + Mathf.Sin(a) * r);
    }

    void Update()
    {
        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        Vector3 diff = targetPos - transform.position;
        diff.y = 0f;
        if (diff.magnitude < 0.5f)
        {
            waitTimer = Random.Range(0.8f, 2.2f);
            PickNext();
            return;
        }

        Vector3 dir = diff.normalized;
        transform.position += dir * speed * Time.deltaTime;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 6f * Time.deltaTime);
        transform.position = new Vector3(transform.position.x, Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.08f, transform.position.z);
    }
}
