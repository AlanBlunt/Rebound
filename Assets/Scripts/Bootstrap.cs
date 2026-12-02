using UnityEngine;

// The ONLY script you attach to anything. Put it on an empty GameObject in an empty scene
// and it builds the whole game (camera, light, ball, tower, sound, UI) from code.
public class Bootstrap : MonoBehaviour
{
    void Awake()
    {
        Application.targetFrameRate = 60;

        // camera (reuse the scene's Main Camera if there is one)
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject cg = new GameObject("Main Camera");
            cg.tag = "MainCamera";
            cam = cg.AddComponent<Camera>();
            cg.AddComponent<AudioListener>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.15f, 0.3f);
        cam.fieldOfView = 60f;
        cam.farClipPlane = 200f;

        // light (reuse the scene's light if there is one)
        Light light = FindFirstObjectByType<Light>();
        if (light == null)
        {
            GameObject lg = new GameObject("Light");
            light = lg.AddComponent<Light>();
            light.type = LightType.Directional;
        }
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        light.intensity = 1.1f;
        light.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

        // the ball
        GameObject ballGo = Gfx.Prim(PrimitiveType.Sphere, new Color(1f, 0.55f, 0.1f));
        ballGo.name = "Ball";
        Ball ball = ballGo.AddComponent<Ball>();

        // sound
        new GameObject("Sfx").AddComponent<Sfx>();

        // pad spawner
        PlatformSpawner spawner = new GameObject("Platforms").AddComponent<PlatformSpawner>();

        // camera rig
        CameraRig rig = new GameObject("CameraRig").AddComponent<CameraRig>();
        rig.cam = cam;
        rig.target = ballGo.transform;

        // game manager
        GameManager gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.ball = ball;
        gm.spawner = spawner;
        gm.rig = rig;
        gm.cam = cam;
        gm.sun = light;
    }
}
