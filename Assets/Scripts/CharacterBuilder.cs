using UnityEngine;

/// <summary>
/// Builds SpongeBob and Patrick out of Unity primitives (cubes, spheres, cylinders).
/// No external meshes/models needed — this is what makes the project open-and-build friendly.
/// Limb groups are named ArmL / ArmR / LegL / LegR / EyeL / EyeR so the controllers can animate them.
/// </summary>
public static class CharacterBuilder
{
    public static Material Mat(Color c, float gloss = 0.25f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", gloss);
        m.SetFloat("_Metallic", 0f);
        return m;
    }

    public static Material TransparentMat(Color c, float alpha, float gloss = 0.4f)
    {
        var m = Mat(c, gloss);
        m.SetFloat("_Mode", 3f); // Fade
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_ALPHABLEND_ON");
        m.renderQueue = 3000;
        var col = m.color; col.a = alpha; m.color = col;
        return m;
    }

    /// <summary>Create a primitive, parent it, position/rotate/scale it, color it.</summary>
    public static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color,
        Transform parent, Vector3 eulerDeg = default(Vector3), float gloss = 0.25f)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(eulerDeg);
        go.transform.localScale = scale;
        var rend = go.GetComponent<Renderer>();
        if (rend != null) rend.material = Mat(color, gloss);
        return go;
    }

    static GameObject Group(string name, Vector3 pos, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go;
    }

    static void DisableColliders(GameObject root)
    {
        foreach (var col in root.GetComponentsInChildren<Collider>()) col.enabled = false;
    }

    static void SmileDotted(Transform parent, Vector3 center, float radius, float dotSize, Color color)
    {
        for (int i = 0; i <= 6; i++)
        {
            float a = Mathf.PI + (i / 6f) * Mathf.PI; // bottom half arc
            var p = center + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
            Prim(PrimitiveType.Sphere, "SmileDot", p, new Vector3(dotSize, dotSize, dotSize * 0.4f), color, parent);
        }
    }

    // ============================ SpongeBob ============================
    public static GameObject BuildSpongeBob()
    {
        var root = new GameObject("SpongeBob");
        var yellow = new Color(1f, 0.85f, 0.23f);
        var yellowDark = new Color(0.78f, 0.62f, 0f);

        // Legs (pivot at hip for walk swing)
        for (int s = -1; s <= 1; s += 2)
        {
            var hip = Group(s < 0 ? "LegL" : "LegR", new Vector3(s * 0.24f, 0.62f, 0f), root.transform);
            Prim(PrimitiveType.Cylinder, "Leg", new Vector3(0f, -0.17f, 0f), new Vector3(0.18f, 0.34f, 0.18f), yellow, hip.transform);
            Prim(PrimitiveType.Cylinder, "Sock", new Vector3(0f, -0.38f, 0f), new Vector3(0.2f, 0.14f, 0.2f), Color.white, hip.transform);
            Prim(PrimitiveType.Cylinder, "SockStripe", new Vector3(0f, -0.33f, 0f), new Vector3(0.21f, 0.05f, 0.21f), new Color(0.23f, 0.51f, 0.96f), hip.transform);
            Prim(PrimitiveType.Cube, "Shoe", new Vector3(0f, -0.5f, 0.07f), new Vector3(0.24f, 0.16f, 0.42f), new Color(0.11f, 0.11f, 0.13f), hip.transform, gloss: 0.5f);
        }

        // Pants + shirt + tie
        Prim(PrimitiveType.Cube, "Pants", new Vector3(0f, 0.72f, 0f), new Vector3(0.94f, 0.3f, 0.54f), new Color(0.54f, 0.35f, 0.14f), root.transform);
        Prim(PrimitiveType.Cube, "Shirt", new Vector3(0f, 0.9f, 0f), new Vector3(0.96f, 0.1f, 0.56f), Color.white, root.transform);
        for (int i = -1; i <= 1; i++)
            Prim(PrimitiveType.Cube, "BeltLoop", new Vector3(i * 0.3f, 0.88f, 0.28f), new Vector3(0.13f, 0.09f, 0.03f), new Color(0.11f, 0.11f, 0.13f), root.transform);
        Prim(PrimitiveType.Cone, "Tie", new Vector3(0f, 0.76f, 0.31f), new Vector3(0.22f, 0.34f, 0.22f), new Color(0.88f, 0.19f, 0.19f), root.transform, new Vector3(180f, 45f, 0f));

        // Body
        Prim(PrimitiveType.Cube, "Body", new Vector3(0f, 1.47f, 0f), new Vector3(0.98f, 1.06f, 0.56f), yellow, root.transform, gloss: 0.45f);
        // Pores (front)
        Vector3[] pores = {
            new Vector3(-0.36f,1.82f,0.285f), new Vector3(0.38f,1.78f,0.285f), new Vector3(-0.42f,1.2f,0.285f),
            new Vector3(0.42f,1.32f,0.285f), new Vector3(0.3f,1.05f,0.285f), new Vector3(-0.28f,1.02f,0.285f) };
        foreach (var p in pores)
            Prim(PrimitiveType.Sphere, "Pore", p, new Vector3(0.1f, 0.1f, 0.02f), yellowDark, root.transform);

        // Eyes
        for (int s = -1; s <= 1; s += 2)
        {
            var eye = Group(s < 0 ? "EyeL" : "EyeR", new Vector3(s * 0.23f, 1.66f, 0.27f), root.transform);
            Prim(PrimitiveType.Sphere, "EyeWhite", Vector3.zero, new Vector3(0.37f, 0.44f, 0.18f), Color.white, eye.transform, gloss: 0.65f);
            Prim(PrimitiveType.Sphere, "Iris", new Vector3(0f, 0f, 0.075f), new Vector3(0.2f, 0.23f, 0.1f), new Color(0.3f, 0.67f, 0.97f), eye.transform);
            Prim(PrimitiveType.Sphere, "Pupil", new Vector3(0f, 0f, 0.12f), new Vector3(0.11f, 0.13f, 0.06f), new Color(0.08f, 0.08f, 0.11f), eye.transform);
            for (int i = -1; i <= 1; i++)
                Prim(PrimitiveType.Cube, "Lash", new Vector3(i * 0.09f, 0.24f, 0.03f), new Vector3(0.03f, 0.11f, 0.02f), new Color(0.08f, 0.08f, 0.11f), eye.transform, new Vector3(0f, 0f, i * 20f));
        }

        // Nose (pointing forward +Z)
        Prim(PrimitiveType.Cylinder, "Nose", new Vector3(0.08f, 1.5f, 0.5f), new Vector3(0.13f, 0.5f, 0.13f), yellow, root.transform, new Vector3(90f, 0f, 0f));
        Prim(PrimitiveType.Sphere, "NoseTip", new Vector3(0.08f, 1.5f, 0.75f), new Vector3(0.15f, 0.15f, 0.15f), yellow, root.transform);

        // Mouth + teeth + freckles
        SmileDotted(root.transform, new Vector3(0f, 1.38f, 0.29f), 0.3f, 0.07f, new Color(0.36f, 0.23f, 0.03f));
        Prim(PrimitiveType.Cube, "ToothL", new Vector3(-0.09f, 1.26f, 0.29f), new Vector3(0.13f, 0.16f, 0.03f), Color.white, root.transform);
        Prim(PrimitiveType.Cube, "ToothR", new Vector3(0.09f, 1.26f, 0.29f), new Vector3(0.13f, 0.16f, 0.03f), Color.white, root.transform);
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 3; i++)
                Prim(PrimitiveType.Sphere, "Freckle", new Vector3(s * (0.3f + i * 0.07f), 1.34f - (i % 2) * 0.05f, 0.286f), new Vector3(0.045f, 0.045f, 0.015f), yellowDark, root.transform);

        // Arms (pivot at shoulder)
        for (int s = -1; s <= 1; s += 2)
        {
            var sh = Group(s < 0 ? "ArmL" : "ArmR", new Vector3(s * 0.52f, 1.32f, 0f), root.transform);
            Prim(PrimitiveType.Cylinder, "Arm", new Vector3(s * 0.05f, -0.22f, 0f), new Vector3(0.14f, 0.46f, 0.14f), yellow, sh.transform, new Vector3(0f, 0f, s * 10f));
            Prim(PrimitiveType.Sphere, "Hand", new Vector3(s * 0.1f, -0.48f, 0f), new Vector3(0.22f, 0.19f, 0.22f), yellow, sh.transform);
            sh.transform.localRotation = Quaternion.Euler(0f, 0f, s * -8f);
        }

        DisableColliders(root);
        return root;
    }

    // ============================ Patrick ============================
    public static GameObject BuildPatrick()
    {
        var root = new GameObject("Patrick");
        root.transform.localScale = Vector3.one * 0.68f; // built tall, scaled to ~SpongeBob height
        var pink = new Color(1f, 0.64f, 0.71f);
        var pinkLight = new Color(1f, 0.79f, 0.83f);

        // Legs
        for (int s = -1; s <= 1; s += 2)
        {
            var hip = Group(s < 0 ? "LegL" : "LegR", new Vector3(s * 0.3f, 0.62f, 0f), root.transform);
            Prim(PrimitiveType.Cylinder, "Leg", new Vector3(s * 0.06f, -0.25f, 0f), new Vector3(0.26f, 0.5f, 0.26f), pink, hip.transform, new Vector3(0f, 0f, s * 12f));
            var foot = Prim(PrimitiveType.Sphere, "Foot", new Vector3(s * 0.42f, 0.09f, 0.1f), new Vector3(0.42f, 0.18f, 0.36f), pink, root.transform);
            foot.transform.localRotation = Quaternion.Euler(0f, s * 15f, 0f);
        }

        // Shorts (green with purple flowers)
        Prim(PrimitiveType.Cylinder, "Shorts", new Vector3(0f, 0.78f, 0f), new Vector3(1.0f, 0.52f, 1.0f), new Color(0.32f, 0.81f, 0.4f), root.transform);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f + 0.3f;
            var fl = Prim(PrimitiveType.Sphere, "Flower", new Vector3(Mathf.Cos(a) * 0.5f, 0.78f + (i % 2 == 0 ? 0.12f : -0.1f), Mathf.Sin(a) * 0.5f),
                new Vector3(0.15f, 0.15f, 0.06f), new Color(0.8f, 0.36f, 0.91f), root.transform);
            fl.transform.LookAt(root.transform.TransformPoint(fl.transform.localPosition * 2f + new Vector3(0f, 0.78f, 0f)));
        }

        // Pear-shaped body: sphere + cone head
        Prim(PrimitiveType.Sphere, "Body", new Vector3(0f, 1.45f, 0f), new Vector3(1.2f, 1.5f, 0.85f), pink, root.transform, gloss: 0.5f);
        Prim(PrimitiveType.Cone, "HeadCone", new Vector3(0f, 2.35f, 0f), new Vector3(0.75f, 1.1f, 0.55f), pink, root.transform, gloss: 0.5f);
        Prim(PrimitiveType.Sphere, "Belly", new Vector3(0f, 1.35f, 0.3f), new Vector3(0.8f, 1.1f, 0.35f), pinkLight, root.transform);

        // Eyes on top front
        for (int s = -1; s <= 1; s += 2)
        {
            var eye = Group(s < 0 ? "EyeL" : "EyeR", new Vector3(s * 0.16f, 2.52f, 0.3f), root.transform);
            Prim(PrimitiveType.Sphere, "EyeWhite", Vector3.zero, new Vector3(0.22f, 0.28f, 0.12f), Color.white, eye.transform, gloss: 0.65f);
            Prim(PrimitiveType.Sphere, "Pupil", new Vector3(0f, 0.03f, 0.06f), new Vector3(0.1f, 0.13f, 0.06f), new Color(0.08f, 0.08f, 0.11f), eye.transform);
        }
        SmileDotted(root.transform, new Vector3(0f, 2.18f, 0.38f), 0.2f, 0.055f, new Color(0.54f, 0.23f, 0.3f));
        Prim(PrimitiveType.Cone, "Nose", new Vector3(0f, 2.32f, 0.45f), new Vector3(0.18f, 0.28f, 0.18f), new Color(0.97f, 0.51f, 0.61f), root.transform, new Vector3(80f, 0f, 0f));

        // Arms
        for (int s = -1; s <= 1; s += 2)
        {
            var sh = Group(s < 0 ? "ArmL" : "ArmR", new Vector3(s * 0.55f, 1.95f, 0f), root.transform);
            Prim(PrimitiveType.Cylinder, "Arm", new Vector3(s * 0.12f, -0.28f, 0f), new Vector3(0.2f, 0.62f, 0.2f), pink, sh.transform, new Vector3(0f, 0f, s * 20f));
            Prim(PrimitiveType.Sphere, "Hand", new Vector3(s * 0.24f, -0.58f, 0f), new Vector3(0.26f, 0.26f, 0.26f), pink, sh.transform);
            sh.transform.localRotation = Quaternion.Euler(0f, 0f, s * -11f);
        }

        DisableColliders(root);
        return root;
    }
}
