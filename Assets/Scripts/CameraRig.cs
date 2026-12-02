using UnityEngine;

// Camera that follows the ball smoothly, can shake, and makes any pad that
// blocks the view of the ball semi-transparent.
public class CameraRig : MonoBehaviour
{
    public Transform target;
    public Camera cam;

    // how far behind and above the ball the camera sits
    public Vector3 offset = new Vector3(0f, 6f, -11f);
    public float followSpeed = 8f; // higher = camera sticks tighter to the ball

    float shake;
    Vector3 smooth;
    bool snap = true;

    public void Shake(float amount)
    {
        shake = Mathf.Max(shake, amount);
    }

    // jump the camera straight to the ball (used at game start and after a bounce-back)
    public void Snap()
    {
        snap = true;
    }

    void LateUpdate()
    {
        if (target == null || cam == null || GameManager.I == null) return;

        Vector3 look = target.position;
        if (snap) smooth = look;
        else smooth = Vector3.Lerp(smooth, look, 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime));
        snap = false;

        Vector3 pos = smooth + offset;
        if (shake > 0.01f)
        {
            pos += Random.insideUnitSphere * shake;
            shake = Mathf.Lerp(shake, 0f, 8f * Time.unscaledDeltaTime);
        }

        cam.transform.position = pos;
        cam.transform.LookAt(smooth + Vector3.up * 0.5f);

        UpdateSeeThrough();
    }

    // any pad between the camera and the ball fades out
    void UpdateSeeThrough()
    {
        PlatformSpawner sp = GameManager.I.spawner;
        if (sp == null) return;

        Vector3 a = cam.transform.position;
        Vector3 b = target.position;
        for (int i = 0; i < sp.platforms.Count; i++)
        {
            Platform p = sp.platforms[i];
            if (p == null || p.Dead) continue;
            p.SetOccluding(p.Blocks(a, b));
        }
    }
}
