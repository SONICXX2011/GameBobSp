using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>
/// Builds the ENTIRE game at runtime: camera, light, ground, houses, decorations,
/// SpongeBob + Patrick, patties/coins/spatula, jellyfish, fish, bubbles and all UI.
/// => In Unity you only need an empty scene with ONE GameObject that has this script,
///    then press Play — or use the editor menu "SpongeBob > Build Android APK".
/// </summary>
public class WorldBuilder : MonoBehaviour
{
    Font uiFont;
    Sprite circleSprite;

    readonly List<Transform> seaweedBlades = new List<Transform>();
    readonly List<GameObject> bubbleList = new List<GameObject>();
    readonly List<float> bubbleSpeeds = new List<float>();

    class FishData { public Transform o; public float r, h, sp, ph; }
    readonly List<FishData> fishes = new List<FishData>();

    void Start()
    {
        Build();
    }

    void Update()
    {
        float t = Time.time;
        for (int i = 0; i < seaweedBlades.Count; i++)
        {
            var b = seaweedBlades[i];
            b.localRotation = Quaternion.Euler(Mathf.Cos(t * 1.1f + i) * 6f, 0f, Mathf.Sin(t * 1.4f + i * 1.7f) * 9f);
        }
        for (int i = 0; i < bubbleList.Count; i++)
        {
            var b = bubbleList[i];
            b.transform.position += Vector3.up * bubbleSpeeds[i] * Time.deltaTime;
            b.transform.position.x += Mathf.Sin(t * 2f + i) * Time.deltaTime * 0.4f;
            if (b.transform.position.y > 11f)
                b.transform.position = new Vector3(Random.Range(-40f, 40f), 0.2f, Random.Range(-40f, 40f));
        }
        foreach (var f in fishes)
        {
            float a = t * f.sp + f.ph;
            f.o.position = new Vector3(Mathf.Cos(a) * f.r, f.h + Mathf.Sin(t * 0.8f + f.ph) * 0.4f, Mathf.Sin(a) * f.r);
            f.o.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + (f.sp > 0 ? 90f : -90f), 0f);
        }
    }

    // ================================ Build ================================
    void Build()
    {
        uiFont = LoadFont();
        circleSprite = MakeCircleSprite();

        SetupCameraAndLight();

        var gm = gameObject.AddComponent<GameManager>();

        // Ground
        var ground = CharacterBuilder.Prim(PrimitiveType.Plane, "Ground", Vector3.zero, new Vector3(12f, 1f, 12f), new Color(0.9f, 0.81f, 0.57f), null, gloss: 0.1f);
        ground.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Boundary rock ring (radius 47, player clamped by physics/colliders)
        for (int i = 0; i < 28; i++)
        {
            float a = i / 28f * Mathf.PI * 2f;
            float s = 3.6f + Mathf.Abs(Mathf.Sin(i * 2.3f)) * 2.4f;
            var rock = CharacterBuilder.Prim(PrimitiveType.Sphere, "BoundaryRock",
                new Vector3(Mathf.Cos(a) * 47f, 0.6f, Mathf.Sin(a) * 47f), new Vector3(s, s * 0.65f, s),
                new Color(0.49f, 0.55f, 0.59f), null, gloss: 0.1f);
            rock.transform.rotation = Quaternion.Euler(0f, i * 37f, 0f);
        }

        BuildHouses();
        BuildCityProps();
        BuildDecorations();

        // ---- Player (SpongeBob) ----
        var player = CharacterBuilder.BuildSpongeBob();
        player.transform.position = new Vector3(0f, 0f, 15f);
        player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        player.tag = "Player";
        player.AddComponent<CharacterController>();
        var playerCtrl = player.AddComponent<PlayerController>();
        player.AddComponent<BubbleGun>();

        // ---- Patrick ----
        var patrick = CharacterBuilder.BuildPatrick();
        patrick.transform.position = new Vector3(2.2f, 0f, 17.5f);
        var patCtrl = patrick.AddComponent<PatrickFollower>();
        patCtrl.target = player.transform;

        // ---- Camera follow ----
        var cam = Camera.main;
        if (cam != null)
        {
            var cf = cam.GetComponent<CameraFollow>();
            if (cf == null) cf = cam.gameObject.AddComponent<CameraFollow>();
            cf.target = player.transform;
        }

        gm.Player = playerCtrl;

        BuildCollectibles();
        BuildJellyfish();
        BuildTownNPCs();
        BuildFishAndBubbles();
        BuildUI(gm);
    }

    Font LoadFont()
    {
        // Optional: drop a Persian font (e.g. Vazirmatn.ttf) into Assets/Resources/Fonts/ to use it.
        var f = Resources.Load<Font>("Fonts/Vazirmatn");
        if (f != null) return f;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f != null) return f;
        try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        return f;
    }

    void SetupCameraAndLight()
    {
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.18f, 0.61f, 0.79f);
        RenderSettings.fogDensity = 0.016f;
        RenderSettings.ambientLight = new Color(0.55f, 0.7f, 0.8f);

        if (Camera.main == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.backgroundColor = new Color(0.18f, 0.61f, 0.79f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.farClipPlane = 300f;
        }
        else
        {
            Camera.main.backgroundColor = new Color(0.18f, 0.61f, 0.79f);
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.farClipPlane = 300f;
        }

        bool hasDirectional = false;
        foreach (var l in FindObjectsOfType<Light>()) if (l.type == LightType.Directional) hasDirectional = true;
        if (!hasDirectional)
        {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            light.color = new Color(1f, 0.96f, 0.85f);
            lightGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            light.shadows = LightShadows.Soft;
        }
        else
        {
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { l.intensity = 1.6f; l.shadows = LightShadows.Soft; }
        }
    }

    // ================================ Houses ================================
    GameObject HouseGroup(string name, Vector3 pos, float rotY)
    {
        var g = new GameObject(name);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        return g;
    }

    void BuildHouses()
    {
        // ---- Pineapple house ----
        {
            var g = HouseGroup("PineappleHouse", new Vector3(-10f, 0f, -9f), 28f);
            var orange = new Color(0.91f, 0.51f, 0.16f);
            var body = CharacterBuilder.Prim(PrimitiveType.Sphere, "Body", new Vector3(0f, 2.1f, 0f), new Vector3(3.8f, 4.94f, 3.8f), orange, g.transform, gloss: 0.5f);
            body.transform.localScale = new Vector3(3.8f, 4.94f, 3.8f);
            for (int i = 0; i < 5; i++)
            {
                float y = 0.9f + i * 0.62f;
                float rr = 3.8f * 0.5f * Mathf.Sqrt(Mathf.Max(0.1f, 1f - Mathf.Pow((y - 2.1f) / 2.47f, 2f)));
                var ring = CharacterBuilder.Prim(PrimitiveType.Cylinder, "Ring", new Vector3(0f, y, 0f), new Vector3(rr * 2.02f, 0.07f, rr * 2.02f), new Color(0.71f, 0.37f, 0.08f), g.transform, gloss: 0.3f);
                ring.GetComponent<Collider>().enabled = false;
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                CharacterBuilder.Prim(PrimitiveType.Cone, "Leaf",
                    new Vector3(Mathf.Cos(a) * 0.55f, 4.85f, Mathf.Sin(a) * 0.55f), new Vector3(0.56f, 1.7f, 0.56f),
                    new Color(0.18f, 0.62f, 0.31f), g.transform,
                    new Vector3(Mathf.Sin(a) * 37f, 0f, -Mathf.Cos(a) * 37f));
            }
            CharacterBuilder.Prim(PrimitiveType.Cube, "Door", new Vector3(0f, 0.95f, 1.72f), new Vector3(0.95f, 1.6f, 0.18f), new Color(0.43f, 0.27f, 0.09f), g.transform);
            CharacterBuilder.Prim(PrimitiveType.Sphere, "DoorKnob", new Vector3(0.32f, 0.95f, 1.86f), new Vector3(0.18f, 0.18f, 0.18f), new Color(1f, 0.85f, 0.23f), g.transform, gloss: 0.7f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "Chimney", new Vector3(1.1f, 4.1f, -0.4f), new Vector3(0.44f, 0.9f, 0.44f), new Color(0.6f, 0.65f, 0.68f), g.transform);
        }

        // ---- Patrick's rock ----
        {
            var g = HouseGroup("PatrickRock", new Vector3(9f, 0f, -11f), -23f);
            var rock = CharacterBuilder.Prim(PrimitiveType.Sphere, "Rock", new Vector3(0f, 0.35f, 0f), new Vector3(4.8f, 3.0f, 4.0f), new Color(0.55f, 0.6f, 0.64f), g.transform, gloss: 0.15f);
            rock.GetComponent<Collider>().enabled = true;
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "Door", new Vector3(0f, 0.62f, 2.1f), new Vector3(1.24f, 0.1f, 1.24f), new Color(0.17f, 0.17f, 0.2f), g.transform, new Vector3(90f, 0f, 0f));
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "AntennaPole", new Vector3(1.5f, 1.5f, 0.6f), new Vector3(0.1f, 1.5f, 0.1f), new Color(0.36f, 0.27f, 0.19f), g.transform, new Vector3(0f, 0f, 14f));
            CharacterBuilder.Prim(PrimitiveType.Sphere, "AntennaBall", new Vector3(1.68f, 2.25f, 0.6f), new Vector3(0.32f, 0.32f, 0.32f), new Color(1f, 0.36f, 0.42f), g.transform);
        }

        // ---- Squidward's Easter Island head ----
        {
            var g = HouseGroup("SquidHead", new Vector3(-15f, 0f, 5f), 66f);
            var stone = new Color(0.58f, 0.65f, 0.71f);
            CharacterBuilder.Prim(PrimitiveType.Cube, "Face", new Vector3(0f, 1.9f, 0f), new Vector3(2.2f, 3.4f, 1.7f), stone, g.transform, gloss: 0.15f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "Top", new Vector3(0f, 3.85f, 0f), new Vector3(2.5f, 0.7f, 2.5f), new Color(0.53f, 0.6f, 0.66f), g.transform);
            CharacterBuilder.Prim(PrimitiveType.Cube, "Nose", new Vector3(0f, 1.7f, 1.25f), new Vector3(0.55f, 1.7f, 0.6f), stone, g.transform, new Vector3(20f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                CharacterBuilder.Prim(PrimitiveType.Cylinder, "Ear", new Vector3(s * 1.25f, 2.6f, 0f), new Vector3(0.68f, 0.5f, 0.68f), stone, g.transform, new Vector3(0f, 0f, 90f));
                CharacterBuilder.Prim(PrimitiveType.Cylinder, "EyeSocket", new Vector3(s * 0.45f, 2.85f, 0.87f), new Vector3(0.6f, 0.12f, 0.6f), new Color(0.14f, 0.2f, 0.24f), g.transform, new Vector3(90f, 0f, 0f));
            }
            CharacterBuilder.Prim(PrimitiveType.Cube, "Door", new Vector3(0f, 0.85f, 0.87f), new Vector3(0.9f, 1.7f, 0.14f), new Color(0.29f, 0.21f, 0.13f), g.transform);
        }

        // ---- Krusty Krab ----
        {
            var g = HouseGroup("KrustyKrab", new Vector3(14f, 0f, 9f), -135f);
            var wood = new Color(0.66f, 0.48f, 0.27f);
            CharacterBuilder.Prim(PrimitiveType.Cube, "Main", new Vector3(0f, 1.7f, 0f), new Vector3(7.5f, 3.4f, 4.6f), wood, g.transform, gloss: 0.3f);
            for (int i = 0; i < 6; i++)
            {
                var plank = CharacterBuilder.Prim(PrimitiveType.Cube, "Plank", new Vector3(0f, 0.5f + i * 0.55f, 2.32f), new Vector3(7.6f, 0.1f, 0.1f), new Color(0.49f, 0.34f, 0.16f), g.transform);
                plank.GetComponent<Collider>().enabled = false;
            }
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "Roof", new Vector3(0f, 3.3f, 0f), new Vector3(4.8f, 7.8f, 4.8f), new Color(0.54f, 0.37f, 0.19f), g.transform, new Vector3(0f, 0f, 90f), gloss: 0.3f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "Chimney", new Vector3(2.6f, 4.6f, -1f), new Vector3(0.8f, 1.6f, 0.8f), new Color(0.6f, 0.65f, 0.68f), g.transform);
            CharacterBuilder.Prim(PrimitiveType.Cube, "SignBoard", new Vector3(0f, 4.15f, 2.45f), new Vector3(5.6f, 1.7f, 0.12f), new Color(0.48f, 0.29f, 0.09f), g.transform, new Vector3(-10f, 0f, 0f));
            var signGo = new GameObject("SignText");
            signGo.transform.SetParent(g.transform, false);
            signGo.transform.localPosition = new Vector3(0f, 4.15f, 2.56f);
            signGo.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            var tm = signGo.AddComponent<TextMesh>();
            tm.text = "KRUSTY KRAB";
            tm.fontSize = 48;
            tm.characterSize = 0.045f;
            tm.color = new Color(1f, 0.85f, 0.23f);
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            CharacterBuilder.Prim(PrimitiveType.Cube, "Door", new Vector3(1.6f, 1.1f, 2.34f), new Vector3(1.3f, 2.2f, 0.16f), new Color(0.33f, 0.21f, 0.06f), g.transform);
            foreach (float wx in new float[] { -2.6f, 0.2f, 3f })
                CharacterBuilder.Prim(PrimitiveType.Cube, "Window", new Vector3(wx, 2f, 2.34f), new Vector3(1.1f, 1.1f, 0.12f), new Color(0.75f, 0.92f, 1f), g.transform, gloss: 0.8f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "FlagPole", new Vector3(-3.4f, 4.4f, 1.8f), new Vector3(0.14f, 2.4f, 0.14f), new Color(0.36f, 0.27f, 0.19f), g.transform);
        }
    }

    // ================================ City Props (Roads, Chum Bucket, Boatmobile, Lamps) ================================
    void BuildCityProps()
    {
        // Main Bikini Bottom Street (stone-sand road)
        var roadColor = new Color(0.42f, 0.45f, 0.48f);
        var road = CharacterBuilder.Prim(PrimitiveType.Cube, "MainRoad", new Vector3(0f, 0.02f, 2f), new Vector3(5.2f, 0.05f, 46f), roadColor, null, gloss: 0.1f);
        road.GetComponent<Collider>().enabled = false;
        var crossRoad = CharacterBuilder.Prim(PrimitiveType.Cube, "CrossRoad", new Vector3(0f, 0.025f, 2f), new Vector3(36f, 0.05f, 4.8f), roadColor, null, gloss: 0.1f);
        crossRoad.GetComponent<Collider>().enabled = false;

        // Road dashed lines
        for (int i = -18; i <= 18; i += 4)
        {
            var dash = CharacterBuilder.Prim(PrimitiveType.Cube, "RoadDash", new Vector3(0f, 0.055f, 2f + i), new Vector3(0.22f, 0.02f, 1.8f), new Color(0.95f, 0.85f, 0.35f), null);
            dash.GetComponent<Collider>().enabled = false;
        }

        // Chum Bucket (across from Krusty Krab)
        {
            var g = HouseGroup("ChumBucket", new Vector3(-16f, 0f, -15f), 40f);
            var metal = new Color(0.35f, 0.4f, 0.45f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "BucketBody", new Vector3(0f, 2.4f, 0f), new Vector3(4.2f, 4.8f, 4.2f), metal, g.transform, gloss: 0.6f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "BucketRim", new Vector3(0f, 4.7f, 0f), new Vector3(4.6f, 0.3f, 4.6f), new Color(0.25f, 0.28f, 0.32f), g.transform, gloss: 0.7f);
            CharacterBuilder.Prim(PrimitiveType.Cube, "GloveArm", new Vector3(0f, 5.5f, 0f), new Vector3(0.9f, 1.8f, 0.9f), new Color(0.85f, 0.2f, 0.22f), g.transform);
            CharacterBuilder.Prim(PrimitiveType.Sphere, "GloveFist", new Vector3(0f, 6.6f, 0f), new Vector3(1.5f, 1.4f, 1.5f), new Color(0.9f, 0.22f, 0.25f), g.transform);
            CharacterBuilder.Prim(PrimitiveType.Cube, "Door", new Vector3(0f, 1.0f, 2.1f), new Vector3(1.2f, 2.0f, 0.18f), new Color(0.18f, 0.2f, 0.24f), g.transform);
        }

        // Boatmobile parked near Krusty Krab
        {
            var g = HouseGroup("Boatmobile", new Vector3(7.5f, 0f, 5.5f), -35f);
            var hull = new Color(0.2f, 0.65f, 0.9f);
            CharacterBuilder.Prim(PrimitiveType.Cube, "Hull", new Vector3(0f, 0.55f, 0f), new Vector3(1.8f, 0.7f, 3.6f), hull, g.transform, gloss: 0.6f);
            CharacterBuilder.Prim(PrimitiveType.Cube, "Windshield", new Vector3(0f, 1.05f, 0.5f), new Vector3(1.5f, 0.5f, 0.1f), new Color(0.75f, 0.94f, 1f), g.transform, new Vector3(-25f, 0f, 0f), gloss: 0.9f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "Steering", new Vector3(0.35f, 0.95f, 0.2f), new Vector3(0.4f, 0.08f, 0.4f), new Color(0.15f, 0.15f, 0.18f), g.transform, new Vector3(60f, 0f, 0f));
            foreach (float wx in new float[] { -0.95f, 0.95f })
                foreach (float wz in new float[] { -1.1f, 1.1f })
                    CharacterBuilder.Prim(PrimitiveType.Cylinder, "Wheel", new Vector3(wx, 0.35f, wz), new Vector3(0.65f, 0.22f, 0.65f), new Color(0.12f, 0.12f, 0.14f), g.transform, new Vector3(0f, 0f, 90f));
        }

        // Streetlamps along the road
        float[][] lampSpots = {
            new float[]{-3.2f, -10f}, new float[]{3.2f, -4f}, new float[]{-3.2f, 6f}, new float[]{3.2f, 12f}
        };
        foreach (var ls in lampSpots)
        {
            var g = HouseGroup("StreetLamp", new Vector3(ls[0], 0f, ls[1]), 0f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "Pole", new Vector3(0f, 1.9f, 0f), new Vector3(0.14f, 3.8f, 0.14f), new Color(0.28f, 0.33f, 0.38f), g.transform);
            var bulb = CharacterBuilder.Prim(PrimitiveType.Sphere, "Bulb", new Vector3(0f, 3.9f, 0f), new Vector3(0.55f, 0.55f, 0.55f), new Color(1f, 0.93f, 0.55f), g.transform, gloss: 0.9f);
            bulb.GetComponent<Collider>().enabled = false;
        }

        // Mailboxes in front of SpongeBob & Patrick's houses
        CharacterBuilder.Prim(PrimitiveType.Cube, "SB_Mailbox", new Vector3(-7.2f, 0.65f, -5.8f), new Vector3(0.35f, 1.3f, 0.45f), new Color(0.9f, 0.3f, 0.3f), null);
        CharacterBuilder.Prim(PrimitiveType.Cube, "Pat_Mailbox", new Vector3(6.8f, 0.65f, -7.8f), new Vector3(0.35f, 1.3f, 0.45f), new Color(0.3f, 0.7f, 0.9f), null);
    }

    // ================================ Decorations ================================
    static void DisableAllColliders(GameObject root)
    {
        foreach (var c in root.GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    void BuildDecorations()
    {
        var rnd = new System.Random(42);
        var coralColors = new Color[] { new Color(1f, 0.48f, 0.58f), new Color(1f, 0.62f, 0.26f), new Color(0.77f, 0.42f, 0.94f), new Color(1f, 0.42f, 0.42f) };
        float[][] coralSpots = {
            new float[]{-6,-3}, new float[]{5,2}, new float[]{-3,8}, new float[]{11,-3}, new float[]{-12,-2},
            new float[]{2,-14}, new float[]{16,2}, new float[]{-8,13}, new float[]{7,14}, new float[]{-18,-8},
            new float[]{18,-9}, new float[]{0,19} };
        for (int i = 0; i < coralSpots.Length; i++)
        {
            var g = new GameObject("Coral");
            g.transform.position = new Vector3(coralSpots[i][0], 0f, coralSpots[i][1]);
            var mat = coralColors[i % coralColors.Length];
            for (int j = 0; j < 5; j++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float h = 0.7f + (float)rnd.NextDouble() * 1.1f;
                CharacterBuilder.Prim(PrimitiveType.Cylinder, "Branch",
                    new Vector3(Mathf.Cos(a) * 0.3f, h / 2f, Mathf.Sin(a) * 0.3f), new Vector3(0.28f, h, 0.28f), mat, g.transform,
                    new Vector3((float)(rnd.NextDouble() - 0.5) * 40f, 0f, (float)(rnd.NextDouble() - 0.5) * 40f));
                CharacterBuilder.Prim(PrimitiveType.Sphere, "Tip",
                    new Vector3(Mathf.Cos(a) * 0.5f, h + 0.15f, Mathf.Sin(a) * 0.5f), new Vector3(0.26f, 0.26f, 0.26f), mat, g.transform);
            }
            DisableAllColliders(g);
        }

        float[][] seaweedSpots = {
            new float[]{-5,12}, new float[]{13,-6}, new float[]{-16,11}, new float[]{4,-18}, new float[]{-2,-8}, new float[]{19,13} };
        foreach (var s in seaweedSpots)
        {
            var g = new GameObject("Seaweed");
            g.transform.position = new Vector3(s[0], 0f, s[1]);
            for (int i = 0; i < 3; i++)
            {
                float h = 1.6f + (float)rnd.NextDouble() * 1.6f;
                var blade = new GameObject("Blade");
                blade.transform.SetParent(g.transform, false);
                blade.transform.localPosition = new Vector3((float)(rnd.NextDouble() - 0.5) * 0.5f, 0f, (float)(rnd.NextDouble() - 0.5) * 0.5f);
                var cone = CharacterBuilder.Prim(PrimitiveType.Cone, "BladeMesh", new Vector3(0f, h / 2f, 0f), new Vector3(0.32f, h, 0.32f),
                    i % 2 == 0 ? new Color(0.18f, 0.68f, 0.37f) : new Color(0.12f, 0.54f, 0.3f), blade.transform);
                cone.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                seaweedBlades.Add(blade.transform);
            }
            DisableAllColliders(g);
        }

        float[][] rockSpots = {
            new float[]{-4,-15,1.1f}, new float[]{17,-4,1.4f}, new float[]{-19,2,1.7f},
            new float[]{6,18,0.9f}, new float[]{-13,16,1.2f}, new float[]{21,6,1.8f} };
        foreach (var r in rockSpots)
        {
            var rock = CharacterBuilder.Prim(PrimitiveType.Sphere, "Rock", new Vector3(r[0], r[2] * 0.3f, r[1]),
                new Vector3(r[2] * 2f, r[2] * 1.3f, r[2] * 2f), new Color(0.52f, 0.58f, 0.63f), null, gloss: 0.15f);
            rock.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 0f);
        }

        float[][] starSpots = {
            new float[]{3,-6}, new float[]{-7,3}, new float[]{12,4}, new float[]{-11,-14}, new float[]{8,-17}, new float[]{-3,15} };
        for (int i = 0; i < starSpots.Length; i++)
        {
            var g = new GameObject("Starfish");
            g.transform.position = new Vector3(starSpots[i][0], 0.07f, starSpots[i][1]);
            g.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 0f);
            var c = i % 2 == 0 ? new Color(1f, 0.56f, 0.66f) : new Color(1f, 0.66f, 0.3f);
            for (int j = 0; j < 5; j++)
            {
                float a = j / 5f * Mathf.PI * 2f;
                CharacterBuilder.Prim(PrimitiveType.Cone, "Arm",
                    new Vector3(Mathf.Cos(a) * 0.28f, 0f, Mathf.Sin(a) * 0.28f), new Vector3(0.32f, 0.62f, 0.32f), c, g.transform,
                    new Vector3(Mathf.Sin(a) * 77f, 0f, -Mathf.Cos(a) * 77f));
            }
            CharacterBuilder.Prim(PrimitiveType.Sphere, "Center", new Vector3(0f, 0.05f, 0f), new Vector3(0.44f, 0.24f, 0.44f), c, g.transform);
            DisableAllColliders(g);
        }

        // Shells
        var shellColors = new Color[] { new Color(1f, 0.84f, 0.88f), new Color(1f, 0.95f, 0.75f), new Color(0.86f, 0.92f, 1f) };
        for (int i = 0; i < 16; i++)
        {
            var shell = CharacterBuilder.Prim(PrimitiveType.Sphere, "Shell",
                new Vector3((float)(rnd.NextDouble() - 0.5) * 70f, 0.05f, (float)(rnd.NextDouble() - 0.5) * 70f),
                new Vector3(0.44f, 0.3f, 0.44f), shellColors[i % 3], null);
            shell.GetComponent<Collider>().enabled = false;
        }

        // Light rays
        var rayMat = CharacterBuilder.TransparentMat(new Color(0.75f, 0.94f, 1f), 0.06f);
        rayMat.SetInt("_ZWrite", 0);
        for (int i = 0; i < 5; i++)
        {
            var ray = CharacterBuilder.Prim(PrimitiveType.Cone, "LightRay",
                new Vector3((float)(rnd.NextDouble() - 0.5) * 55f, 13f, (float)(rnd.NextDouble() - 0.5) * 55f),
                new Vector3(3.5f, 26f, 3.5f), new Color(0.75f, 0.94f, 1f), null, new Vector3(0f, 0f, 180f + 12f));
            ray.GetComponent<Renderer>().material = rayMat;
            ray.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ray.GetComponent<Collider>().enabled = false;
        }
    }

    // ================================ Collectibles ================================
    GameObject MakePattyObject(Vector3 pos)
    {
        var g = new GameObject("KrabbyPatty");
        g.transform.position = pos;
        var bun = new Color(0.95f, 0.76f, 0.47f);
        CharacterBuilder.Prim(PrimitiveType.Cylinder, "BottomBun", new Vector3(0f, 0.07f, 0f), new Vector3(0.84f, 0.13f, 0.84f), bun, g.transform);
        CharacterBuilder.Prim(PrimitiveType.Cylinder, "Lettuce", new Vector3(0f, 0.17f, 0f), new Vector3(0.98f, 0.12f, 0.98f), new Color(0.41f, 0.86f, 0.49f), g.transform);
        CharacterBuilder.Prim(PrimitiveType.Cylinder, "Patty", new Vector3(0f, 0.26f, 0f), new Vector3(0.88f, 0.13f, 0.88f), new Color(0.48f, 0.29f, 0.13f), g.transform);
        CharacterBuilder.Prim(PrimitiveType.Cube, "Cheese", new Vector3(0f, 0.35f, 0f), new Vector3(0.72f, 0.05f, 0.72f), new Color(1f, 0.66f, 0.3f), g.transform, new Vector3(0f, 28f, 0f));
        CharacterBuilder.Prim(PrimitiveType.Cylinder, "Tomato", new Vector3(0f, 0.42f, 0f), new Vector3(0.8f, 0.09f, 0.8f), new Color(1f, 0.36f, 0.36f), g.transform);
        CharacterBuilder.Prim(PrimitiveType.Sphere, "TopBun", new Vector3(0f, 0.55f, 0f), new Vector3(0.86f, 0.62f, 0.86f), new Color(0.97f, 0.8f, 0.54f), g.transform);
        var rnd = new System.Random(7);
        for (int i = 0; i < 7; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float r = (float)rnd.NextDouble() * 0.28f;
            CharacterBuilder.Prim(PrimitiveType.Sphere, "Sesame", new Vector3(Mathf.Cos(a) * r, 0.82f - Mathf.Abs(r) * 0.35f, Mathf.Sin(a) * r), new Vector3(0.09f, 0.05f, 0.14f), new Color(1f, 0.95f, 0.75f), g.transform, new Vector3(0f, a * Mathf.Rad2Deg, 0f));
        }
        DisableAllColliders(g);
        var sc = g.AddComponent<SphereCollider>();
        sc.isTrigger = true; sc.radius = 0.85f;
        var col = g.AddComponent<Collectible>();
        col.type = CollectType.Patty;
        return g;
    }

    void BuildCollectibles()
    {
        float[][] spots = {
            new float[]{-6,-6}, new float[]{6,-5}, new float[]{-13,10}, new float[]{10,14}, new float[]{0,-19},
            new float[]{-19,-4}, new float[]{19,-12}, new float[]{-4,4}, new float[]{15,1}, new float[]{3,9} };
        foreach (var s in spots) MakePattyObject(new Vector3(s[0], 0.85f, s[1]));

        // Coins in a ring
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2f;
            float r = 13f + (i % 3) * 7f;
            var coin = CharacterBuilder.Prim(PrimitiveType.Cylinder, "Coin",
                new Vector3(Mathf.Cos(a) * r, 1.0f, Mathf.Sin(a) * r), new Vector3(0.68f, 0.09f, 0.68f),
                new Color(1f, 0.85f, 0.23f), null, new Vector3(90f, 0f, 0f), gloss: 0.85f);
            var rend = coin.GetComponent<Renderer>();
            if (rend != null) { rend.material.SetFloat("_Metallic", 0.85f); rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var col = coin.GetComponent<Collider>(); if (col != null) col.enabled = false;
            var sc = coin.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 0.6f;
            var cc = coin.AddComponent<Collectible>(); cc.type = CollectType.Coin;
        }

        // Golden spatula on a rock pedestal (bonus)
        {
            var g = new GameObject("GoldenSpatula");
            g.transform.position = new Vector3(0f, 0f, -26f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "Pedestal", new Vector3(0f, 0.4f, 0f), new Vector3(2.2f, 0.8f, 2.2f), new Color(0.52f, 0.58f, 0.63f), g.transform, gloss: 0.15f);
            CharacterBuilder.Prim(PrimitiveType.Cylinder, "Handle", new Vector3(0f, 1.7f, 0f), new Vector3(0.14f, 1.3f, 0.14f), new Color(0.75f, 0.78f, 0.82f), g.transform, new Vector3(0f, 0f, 28f), gloss: 0.8f);
            var blade = CharacterBuilder.Prim(PrimitiveType.Cube, "Blade", new Vector3(0.38f, 2.2f, 0f), new Vector3(0.55f, 0.75f, 0.08f), new Color(1f, 0.85f, 0.23f), g.transform, new Vector3(0f, 0f, 28f), gloss: 0.9f);
            blade.GetComponent<Renderer>().material.SetFloat("_Metallic", 0.9f);
            DisableAllColliders(g);
            var sc = g.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.6f; sc.center = new Vector3(0f, 1.4f, 0f);
            var cc = g.AddComponent<Collectible>(); cc.type = CollectType.Spatula; cc.bobAmp = 0.05f;
        }
    }

    // ================================ Jellyfish ================================
    void BuildJellyfish()
    {
        float[][] spots = {
            new float[]{-6,-12,5}, new float[]{12,-2,6}, new float[]{-2,6,5}, new float[]{17,14,5}, new float[]{-15,-10,6} };
        var rnd = new System.Random(99);
        for (int i = 0; i < spots.Length; i++)
        {
            var g = new GameObject("Jellyfish");
            float cx = spots[i][0], cz = spots[i][1];
            g.transform.position = new Vector3(cx, 1.25f, cz);

            var dome = CharacterBuilder.Prim(PrimitiveType.Sphere, "Dome", Vector3.zero, new Vector3(1.1f, 0.62f, 1.1f), new Color(1f, 0.56f, 0.66f), g.transform);
            dome.GetComponent<Renderer>().material = CharacterBuilder.TransparentMat(new Color(1f, 0.56f, 0.66f), 0.82f);
            dome.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var inner = CharacterBuilder.Prim(PrimitiveType.Sphere, "Inner", new Vector3(0f, -0.05f, 0f), new Vector3(0.6f, 0.5f, 0.6f), new Color(1f, 0.84f, 0.88f), g.transform);
            inner.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            for (int j = 0; j < 6; j++)
            {
                float a = j / 6f * Mathf.PI * 2f;
                var tent = new GameObject("Tent" + j);
                tent.transform.SetParent(g.transform, false);
                tent.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.35f, -0.05f, Mathf.Sin(a) * 0.35f);
                var t = CharacterBuilder.Prim(PrimitiveType.Cylinder, "Tentacle", new Vector3(0f, -0.42f, 0f), new Vector3(0.09f, 0.85f, 0.09f), new Color(1f, 0.66f, 0.77f), tent.transform);
                t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            DisableAllColliders(g);
            var sc = g.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.1f;
            var je = g.AddComponent<JellyfishEnemy>();
            je.center = new Vector3(cx, 0f, cz);
            je.radius = spots[i][2];
            je.speed = 0.25f + (float)rnd.NextDouble() * 0.2f;
            je.phase = i * 1.7f;
        }
    }

    // ================================ Town NPCs ================================
    void BuildTownNPCs()
    {
        Color[] skinColors = {
            new Color(0.42f, 0.72f, 0.85f), new Color(0.55f, 0.82f, 0.45f),
            new Color(0.85f, 0.58f, 0.75f), new Color(0.95f, 0.72f, 0.42f)
        };
        Color[] shirtColors = {
            new Color(0.9f, 0.35f, 0.35f), new Color(0.25f, 0.55f, 0.9f),
            new Color(0.95f, 0.8f, 0.25f), new Color(0.55f, 0.35f, 0.85f)
        };
        float[][] spots = {
            new float[]{2, 2}, new float[]{-4, -3}, new float[]{8, -4},
            new float[]{-8, 6}, new float[]{0, -10}, new float[]{10, 4}
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var g = new GameObject("TownNPC_" + i);
            g.transform.position = new Vector3(spots[i][0], 0f, spots[i][1]);
            var skin = skinColors[i % skinColors.Length];
            var shirt = shirtColors[i % shirtColors.Length];

            CharacterBuilder.Prim(PrimitiveType.Capsule, "Body", new Vector3(0f, 0.9f, 0f), new Vector3(0.55f, 0.65f, 0.45f), shirt, g.transform);
            CharacterBuilder.Prim(PrimitiveType.Sphere, "Head", new Vector3(0f, 1.7f, 0f), new Vector3(0.52f, 0.62f, 0.52f), skin, g.transform);
            CharacterBuilder.Prim(PrimitiveType.Sphere, "EyeL", new Vector3(-0.12f, 1.78f, 0.22f), new Vector3(0.12f, 0.14f, 0.1f), Color.white, g.transform);
            CharacterBuilder.Prim(PrimitiveType.Sphere, "EyeR", new Vector3(0.12f, 1.78f, 0.22f), new Vector3(0.12f, 0.14f, 0.1f), Color.white, g.transform);
            DisableAllColliders(g);

            var npc = g.AddComponent<TownNPC>();
            npc.center = new Vector3(spots[i][0], 0f, spots[i][1]);
            npc.wanderRadius = 8f;
            npc.speed = 1.6f + (i % 3) * 0.4f;
        }
    }

    // ================================ Fish & bubbles ================================
    void BuildFishAndBubbles()
    {
        var colors = new Color[] { new Color(1f, 0.57f, 0.17f), new Color(0.3f, 0.67f, 0.97f), new Color(0.98f, 0.32f, 0.32f), new Color(0.41f, 0.86f, 0.49f), new Color(0.97f, 0.52f, 0.67f) };
        var rnd = new System.Random(5);
        for (int i = 0; i < 9; i++)
        {
            var g = new GameObject("Fish");
            var c = colors[i % colors.Length];
            var body = CharacterBuilder.Prim(PrimitiveType.Sphere, "Body", Vector3.zero, new Vector3(0.96f, 0.54f, 0.32f), c, g.transform, gloss: 0.5f);
            body.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tail = CharacterBuilder.Prim(PrimitiveType.Cone, "Tail", new Vector3(-0.55f, 0f, 0f), new Vector3(0.6f, 0.45f, 0.08f), c, g.transform, new Vector3(0f, 0f, 90f));
            tail.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            CharacterBuilder.Prim(PrimitiveType.Sphere, "Eye", new Vector3(0.32f, 0.08f, 0.13f), new Vector3(0.14f, 0.14f, 0.14f), new Color(0.08f, 0.08f, 0.11f), g.transform);
            DisableAllColliders(g);
            fishes.Add(new FishData
            {
                o = g.transform,
                r = 10f + (float)rnd.NextDouble() * 22f,
                h = 2.5f + (float)rnd.NextDouble() * 3.5f,
                sp = (0.08f + (float)rnd.NextDouble() * 0.12f) * (i % 2 == 0 ? 1f : -1f),
                ph = (float)rnd.NextDouble() * 6.28f
            });
        }

        var bubbleMat = CharacterBuilder.TransparentMat(new Color(0.87f, 0.97f, 1f), 0.4f);
        for (int i = 0; i < 110; i++)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "Bubble";
            float s = 0.08f + (float)rnd.NextDouble() * 0.22f;
            b.transform.position = new Vector3((float)(rnd.NextDouble() - 0.5) * 80f, (float)rnd.NextDouble() * 11f, (float)(rnd.NextDouble() - 0.5) * 80f);
            b.transform.localScale = Vector3.one * s;
            b.GetComponent<Renderer>().material = bubbleMat;
            b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var col = b.GetComponent<Collider>(); if (col != null) Destroy(col);
            bubbleList.Add(b);
            bubbleSpeeds.Add(0.5f + (float)rnd.NextDouble() * 1.1f);
        }
    }

    // ================================ UI ================================
    Sprite MakeCircleSprite()
    {
        int s = 128;
        var tex = new Texture2D(s, s);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x - s / 2f, dy = y - s / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / (s / 2f);
                float a = d < 0.92f ? 1f : Mathf.Clamp01(1f - (d - 0.92f) / 0.08f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    Image MakeImage(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
    {
        var rt = MakeRect(name, parent, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (sprite != null) img.sprite = sprite;
        return img;
    }

    Text MakeText(string name, Transform parent, string text, int fontSize, Color color, Vector2 anchor, Vector2 pos, Vector2 size, TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = true)
    {
        var rt = MakeRect(name, parent, anchor, pos, size);
        var t = rt.gameObject.AddComponent<Text>();
        t.text = text;
        t.font = uiFont;
        t.fontSize = fontSize;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.color = color;
        t.alignment = alignment;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    Button MakeButton(string name, Transform parent, string text, int fontSize, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, Color textColor, System.Action onClick)
    {
        var img = MakeImage(name, parent, anchor, pos, size, bgColor, circleSprite);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var label = MakeText(name + "Label", img.transform, text, fontSize, textColor, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        label.raycastTarget = false;
        if (onClick != null) btn.onClick.AddListener(() => onClick());
        return btn;
    }

    Text MakePill(string name, Transform parent, string text, int fontSize, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        MakeImage(name + "Bg", parent, anchor, pos, size, new Color(0.02f, 0.18f, 0.29f, 0.72f), circleSprite);
        return MakeText(name, parent, text, fontSize, Color.white, anchor, pos, size);
    }

    void BuildUI(GameManager gm)
    {
        // EventSystem (needed for UI buttons/joystick)
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // Canvas
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // HUD root (hidden until start)
        var hud = MakeRect("HUD", canvasGo.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one; hud.sizeDelta = Vector2.zero; hud.anchoredPosition = Vector2.zero;
        hud.gameObject.SetActive(false);
        gm.hudRoot = hud.gameObject;

        var hearts = MakePill("HeartsText", hud, "♥♥♥", 28, new Vector2(1f, 1f), new Vector2(-110f, -34f), new Vector2(170f, 52f));
        var timer = MakePill("TimerText", hud, "TIME 00:00", 22, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(210f, 52f));
        var score = MakePill("ScoreText", hud, "PATTIES 0/10   COINS 0", 20, new Vector2(0f, 1f), new Vector2(150f, -34f), new Vector2(330f, 52f));
        gm.heartsText = hearts; gm.timerText = timer; gm.scoreText = score;

        // Objective pill
        MakeImage("ObjectiveBg", hud, new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(700f, 46f), new Color(1f, 0.84f, 0.23f, 0.92f), circleSprite);
        MakeText("ObjectiveText", hud, "Collect 10 Krabby Patties! Avoid the jellyfish!", 20, new Color(0.35f, 0.23f, 0f),
            new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(680f, 46f));

        // Patrick speech bubble
        var speech = MakeImage("Speech", hud, new Vector2(0.5f, 0f), new Vector2(0f, 165f), new Vector2(640f, 60f), new Color(1f, 1f, 1f, 0.96f), circleSprite);
        var speechText = MakeText("SpeechText", speech.transform, "", 21, new Color(0.07f, 0.13f, 0.2f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 56f));
        speech.gameObject.SetActive(false);
        gm.speechRoot = speech.gameObject;
        gm.speechText = speechText;

        // Joystick (bottom-left)
        var joyBase = MakeImage("JoystickBase", canvasGo.transform, new Vector2(0f, 0f), new Vector2(95f, 95f), new Vector2(150f, 150f), new Color(1f, 1f, 1f, 0.18f), circleSprite);
        var knob = MakeImage("JoystickKnob", joyBase.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f), new Color(1f, 0.84f, 0.23f, 0.95f), circleSprite);
        var joystick = joyBase.gameObject.AddComponent<MobileJoystick>();
        joystick.knob = knob.GetComponent<RectTransform>();
        joystick.radius = 42f;

        // Jump button (bottom-right)
        MakeButton("JumpButton", canvasGo.transform, "JUMP", 22, new Vector2(1f, 0f), new Vector2(-95f, 100f), new Vector2(105f, 105f),
            new Color(1f, 0.42f, 0.42f, 0.92f), Color.white, () => { MobileJoystick.JumpQueued = true; });

        // Bubble Blaster Shoot button (next to Jump)
        MakeButton("ShootButton", canvasGo.transform, "SHOOT", 19, new Vector2(1f, 0f), new Vector2(-215f, 95f), new Vector2(95f, 95f),
            new Color(0.22f, 0.72f, 0.96f, 0.92f), Color.white, () => { BubbleGun.ShootQueued = true; });

        // Camera hint
        MakeText("CamHint", canvasGo.transform, "Drag to rotate camera", 16, new Color(1f, 1f, 1f, 0.85f),
            new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(400f, 30f));

        // Win / lose panels (created before start panel so start stays on top)
        var winPanel = MakeFullPanel("WinPanel", canvasGo.transform, new Color(0.04f, 0.35f, 0.2f, 0.9f));
        MakeText("WinTitle", winPanel.transform, "YOU WIN!", 54, new Color(1f, 0.85f, 0.23f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(800f, 80f));
        var winStats = MakeText("WinStats", winPanel.transform, "", 26, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(700f, 160f));
        MakeButton("RestartButtonWin", winPanel.transform, "PLAY AGAIN", 26, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(340f, 76f),
            new Color(1f, 0.85f, 0.23f), new Color(0.42f, 0.21f, 0f), () => gm.Restart());
        winPanel.SetActive(false);
        gm.winPanel = winPanel; gm.winStatsText = winStats;

        var losePanel = MakeFullPanel("LosePanel", canvasGo.transform, new Color(0.35f, 0.08f, 0.12f, 0.9f));
        MakeText("LoseTitle", losePanel.transform, "OUCH! STUNG!", 54, new Color(1f, 0.85f, 0.23f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(800f, 80f));
        var loseStats = MakeText("LoseStats", losePanel.transform, "", 26, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(700f, 160f));
        MakeButton("RestartButtonLose", losePanel.transform, "TRY AGAIN", 26, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(340f, 76f),
            new Color(1f, 0.85f, 0.23f), new Color(0.42f, 0.21f, 0f), () => gm.Restart());
        losePanel.SetActive(false);
        gm.losePanel = losePanel; gm.loseStatsText = loseStats;

        // Start panel (topmost)
        var startPanel = MakeFullPanel("StartPanel", canvasGo.transform, new Color(0.04f, 0.3f, 0.55f, 0.88f));
        MakeText("Title", startPanel.transform, "SpongeBob & Patrick", 58, new Color(1f, 0.85f, 0.23f), new Vector2(0.5f, 0.5f), new Vector2(0f, 210f), new Vector2(1000f, 90f));
        MakeText("Subtitle", startPanel.transform, "3D Underwater Adventure in Bikini Bottom", 27, new Color(1f, 0.7f, 0.76f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(900f, 50f));
        MakeText("HowTo", startPanel.transform,
            "Collect 10 Krabby Patties hidden around Bikini Bottom!\n" +
            "Grab coins and the Golden Spatula bonus.\n" +
            "Avoid the jellyfish — they sting!\n\n" +
            "PC: WASD / Arrows + Space to jump, drag mouse to rotate camera\n" +
            "Android: joystick + JUMP button, drag to rotate camera",
            22, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(850f, 220f));
        MakeButton("StartButton", startPanel.transform, "START GAME", 30, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(380f, 84f),
            new Color(1f, 0.85f, 0.23f), new Color(0.42f, 0.21f, 0f), () => gm.StartGame());
        gm.startPanel = startPanel;
    }

    GameObject MakeFullPanel(string name, Transform parent, Color color)
    {
        var rt = MakeRect(name, parent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return rt.gameObject;
    }
}
