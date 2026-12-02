using UnityEngine;

// Makes coloured primitives with no asset files.
// It copies the default material of a built-in cube, so it works in
// both the Built-in and URP pipelines and never gets stripped from WebGL builds.
public static class Gfx
{
    static Material template;

    public static Material Mat(Color c)
    {
        if (template == null)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            template = p.GetComponent<Renderer>().sharedMaterial;
            Object.Destroy(p);
        }
        Material m = new Material(template);
        m.color = c;
        return m;
    }

    public static GameObject Prim(PrimitiveType type, Color c)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        Object.Destroy(g.GetComponent<Collider>()); // we do our own collision
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        return g;
    }
}
