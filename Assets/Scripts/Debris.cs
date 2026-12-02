using UnityEngine;

// Tiny cube that flies out when you land, shrinks, then disappears.
public class Debris : MonoBehaviour
{
    public Vector3 vel;
    float t;
    const float Life = 0.7f;
    Renderer rend;

    public static void Burst(Vector3 pos, Color c, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Color piece = Color.Lerp(c, Color.HSVToRGB(Random.value, 0.7f, 1f), 0.5f); // confetti

        }
    }
}
