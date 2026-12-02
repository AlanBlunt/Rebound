using UnityEngine;

// The player. Custom bounce physics: simple, predictable, and identical in the editor and in WebGL.
public class Ball : MonoBehaviour
{
    public const float Radius = 0.5f;

    public Vector3 vel;
    public bool active;

    public float gravity = 20f;
    public float gravityMul = 1f;     // "Feather" upgrade lowers this
    public float bounceSpeed = 14f;   // "Springy" upgrade raises this
    public float moveSpeed = 6f;      // "Zippy" upgrade raises this

    void Update()
    {
        GameManager gm = GameManager.I;
        if (gm == null) return;

        float dt = Mathf.Min(Time.deltaTime, 0.033f);
        if (active && gm.state == GameManager.State.Playing && dt > 0f)
            Step(dt, gm);

        // squash & stretch: long when moving fast, flat right after landing
        float stretch = 1f + Mathf.Clamp(Mathf.Abs(vel.y) * 0.012f, 0f, 0.25f);
        float side = 1f / Mathf.Sqrt(stretch);
        Vector3 target = active ? new Vector3(side, stretch, side) : Vector3.one;
        transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
    }

    void Step(float dt, GameManager gm)
    {
        // steering (works in the air, the ball is always bouncing)
        Vector3 move = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        if (move.sqrMagnitude > 1f) move.Normalize();
        vel.x = Mathf.MoveTowards(vel.x, move.x * moveSpeed, 50f * dt);
        vel.z = Mathf.MoveTowards(vel.z, move.z * moveSpeed, 50f * dt);
        vel.y -= gravity * gravityMul * dt;

        Vector3 prev = transform.position;
        Vector3 next = prev + vel * dt;

        // only check for landings while falling
        if (vel.y < 0f)
        {
            Platform hit = gm.spawner.FindLanding(prev, next);
            if (hit != null)
            {
                next.y = hit.Top + Radius;
                vel.y = gm.OnLand(hit, next); // GameManager decides how high we bounce
                transform.localScale = new Vector3(1.4f, 0.55f, 1.4f); // squash
            }
        }

        transform.position = next;
    }
}
