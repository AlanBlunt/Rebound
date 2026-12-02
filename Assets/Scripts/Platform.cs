using UnityEngine;

public enum PlatType { Normal, Moving, Crumble }

// One floating pad. Collision is done by math (see Ball.cs), not by Unity physics.
public class Platform : MonoBehaviour
{
    public PlatType type;
    public Vector3 size;
    public int floor;
    public float moveAmp, moveSpeed, phase;
    public bool Dead;
    public Color baseColor;

    const float GhostAlpha = 0.3f; // how see-through a pad gets when it blocks the view

    static Shader ghostShader;
    static bool shaderLooked;

    Vector3 origin;
    Renderer rend;
    Material solidMat, ghostMat;
    bool touched, wantGhost;
    float crumbleTimer, flash, alpha = 1f;

    public float Top { get { return transform.position.y + size.y * 0.5f; } }

    public void Setup(PlatType t, Vector3 s, int f, Color c)
    {
        type = t;
        size = s;
        floor = f;
        baseColor = c;
        transform.localScale = s;
        origin = transform.position;
        rend = GetComponent<Renderer>();
        solidMat = rend.sharedMaterial;

        // a built-in unlit shader that supports transparency in any render pipeline
        if (!shaderLooked)
        {
            shaderLooked = true;
            ghostShader = Shader.Find("Sprites/Default");
        }
        ApplyLook(c);
    }

    public void Touch()
    {
        touched = true;
    }

    // brief white flash when the ball lands
    public void Flash()
    {
        flash = 1f;
    }

    public void SetOccluding(bool b)
    {
        wantGhost = b;
    }

    // Does the line from a to b pass through this pad? (slab test against its box)
    public bool Blocks(Vector3 a, Vector3 b)
    {
        Vector3 c = transform.position;
        Vector3 h = size * 0.5f + Vector3.one * 0.25f;
        Vector3 d = b - a;
        float t0 = 0f, t1 = 1f;
        for (int i = 0; i < 3; i++)
        {
            float o = a[i] - c[i];
            float di = d[i];
            if (Mathf.Abs(di) < 1e-6f)
            {
                if (Mathf.Abs(o) > h[i]) return false;
            }
            else
            {
                float ta = (-h[i] - o) / di;
                float tb = (h[i] - o) / di;
                if (ta > tb) { float tmp = ta; ta = tb; tb = tmp; }
                t0 = Mathf.Max(t0, ta);
                t1 = Mathf.Min(t1, tb);
                if (t0 > t1) return false;
            }
        }
        return true;
    }

    // Is this point (the ball) above the pad's footprint?
    public bool Covers(Vector3 p, float margin)
    {
        Vector3 c = transform.position;
        return Mathf.Abs(p.x - c.x) <= size.x * 0.5f + margin &&
               Mathf.Abs(p.z - c.z) <= size.z * 0.5f + margin;
    }

    // Horizontal distance from the pad's centre (used for PERFECT landings).
    public float CenterDist(Vector3 p)
    {
        Vector3 c = transform.position;
        return new Vector2(p.x - c.x, p.z - c.z).magnitude;
    }

    void Update()
    {
        if (type == PlatType.Moving)
        {
            Vector3 p = origin;
            p.x += Mathf.Sin(Time.time * moveSpeed + phase) * moveAmp;
            transform.position = p;
        }

        Color col = baseColor;
        if (touched && type == PlatType.Crumble)
        {
            crumbleTimer += Time.deltaTime;
            col = Color.Lerp(baseColor, Color.white, Mathf.PingPong(crumbleTimer * 12f, 1f));
            if (crumbleTimer > 0.5f)
            {
                Dead = true;
                Destroy(gameObject);
                return;
            }
        }
        else if (flash > 0f)
        {
            flash -= Time.deltaTime * 4f;
            col = Color.Lerp(baseColor, Color.white, Mathf.Max(0f, flash));
        }

        alpha = Mathf.MoveTowards(alpha, wantGhost ? GhostAlpha : 1f, Time.unscaledDeltaTime * 6f);
        ApplyLook(col);
    }

    // chooses the solid or see-through material and sets its colour
    void ApplyLook(Color col)
    {
        bool ghost = alpha < 0.99f;
        if (ghost && ghostMat == null && ghostShader != null) ghostMat = new Material(ghostShader);

        if (ghost && ghostMat == null)
        {
            rend.enabled = false; // shader not available: just hide the pad while it blocks the view
            return;
        }

        rend.enabled = true;
        Material m = ghost ? ghostMat : solidMat;
        if (rend.sharedMaterial != m) rend.sharedMaterial = m;
        col.a = ghost ? alpha : 1f;
        m.color = col;
    }

    void OnDestroy()
    {
        if (solidMat != null) Destroy(solidMat);
        if (ghostMat != null) Destroy(ghostMat);
    }
}
