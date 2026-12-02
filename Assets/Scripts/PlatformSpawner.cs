using System.Collections.Generic;
using UnityEngine;

// Builds the endless tower: one pad every 'Spacing' units of height.
public class PlatformSpawner : MonoBehaviour
{
    public const float Spacing = 3.4f;

    public List<Platform> platforms = new List<Platform>();
    public float widthBonus; // raised by the "Wide Pads" upgrade

    int nextFloor;
    Vector3 lastPos;
    PlatType lastType;

    public void Begin()
    {
        for (int i = 0; i < platforms.Count; i++)
            if (platforms[i] != null) Destroy(platforms[i].gameObject);
        platforms.Clear();

        nextFloor = 0;
        lastPos = Vector3.zero;
        lastType = PlatType.Normal;
        Spawn(true);
        Tick(0f, 0f);
    }

    // Spawn pads ahead of the ball, delete pads far below.
    public void Tick(float ballY, float bestTop)
    {
        while (nextFloor * Spacing < ballY + 45f) Spawn(false);

        for (int i = platforms.Count - 1; i >= 0; i--)
        {
            Platform p = platforms[i];
            if (p == null || p.Dead)
            {
                platforms.RemoveAt(i);
                continue;
            }
            if (p.transform.position.y < bestTop - 28f)
            {
                Destroy(p.gameObject);
                platforms.RemoveAt(i);
            }
        }
    }

    void Spawn(bool start)
    {
        int f = nextFloor++;
        Vector3 pos;
        Vector3 size;
        PlatType type = PlatType.Normal;

        if (start)
        {
            pos = Vector3.zero;
            size = new Vector3(8f, 0.5f, 8f);
        }
        else
        {
            // next pad is a random direction away from the last one,
            // and gets further away the higher you climb
            float reach = 2.5f + Mathf.Min(f * 0.05f, 3f);
            float ang = Random.value * Mathf.PI * 2f;
            float dist = Random.Range(2.2f, reach);
            Vector3 flat = new Vector3(lastPos.x + Mathf.Cos(ang) * dist, 0f, lastPos.z + Mathf.Sin(ang) * dist);
            flat = Vector3.ClampMagnitude(flat, 7f); // keep the tower roughly centred
            pos = new Vector3(flat.x, f * Spacing, flat.z);

            // pads get smaller the higher you go
            float w = Mathf.Lerp(4.6f, 2.4f, Mathf.Clamp01(f / 80f)) + widthBonus + Random.Range(-0.3f, 0.3f);
            size = new Vector3(w, 0.5f, w * Random.Range(0.8f, 1.2f));

            if (f >= 8 && Random.value < 0.22f) type = PlatType.Moving;
            else if (f >= 15 && lastType != PlatType.Crumble && Random.value < 0.2f) type = PlatType.Crumble;
        }

        float hue = (0.55f + f * 0.02f + Random.Range(-0.05f, 0.05f) + 1f) % 1f;
        Color c = Color.HSVToRGB(hue, 0.7f, 1f);
        if (type == PlatType.Crumble) c = new Color(0.9f, 0.25f, 0.25f);
        if (type == PlatType.Moving) c = new Color(0.95f, 0.95f, 1f);

        GameObject go = Gfx.Prim(PrimitiveType.Cube, c);
        go.name = "Platform " + f;
        go.transform.position = pos;
        go.transform.SetParent(transform);

        Platform pl = go.AddComponent<Platform>();
        pl.Setup(type, size, f, c);
        if (type == PlatType.Moving)
        {
            pl.moveAmp = Random.Range(1.2f, 2.4f);
            pl.moveSpeed = Random.Range(0.8f, 1.6f);
            pl.phase = Random.value * 6.28f;
        }

        platforms.Add(pl);
        lastPos = pos;
        lastType = type;
    }

    // Did the ball cross the top of a pad between 'prev' and 'next'?
    public Platform FindLanding(Vector3 prev, Vector3 next)
    {
        Platform best = null;
        float prevBottom = prev.y - Ball.Radius;
        float nextBottom = next.y - Ball.Radius;
        for (int i = 0; i < platforms.Count; i++)
        {
            Platform p = platforms[i];
            if (p == null || p.Dead) continue;
            float top = p.Top;
            if (prevBottom >= top - 0.05f && nextBottom <= top && p.Covers(next, Ball.Radius * 0.5f))
            {
                if (best == null || top > best.Top) best = p;
            }
        }
        return best;
    }

    // Pad whose top is closest to height y (used by the bounce-back rescue).
    public Platform Nearest(float y)
    {
        Platform best = null;
        float bestDist = 1e9f;
        for (int i = 0; i < platforms.Count; i++)
        {
            Platform p = platforms[i];
            if (p == null || p.Dead) continue;
            float d = Mathf.Abs(p.Top - y);
            if (d < bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
    }
}
