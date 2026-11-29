using UnityEngine;

// A small, unrigged vehicle for the station overview. All parked copies share the same geometry.
internal sealed class ChargingVehicleModel
{
    private readonly Mesh body, glass, roof, wheel, trim;
    private readonly Material[] paint;
    private readonly Material glazing, rubber, alloy, headlamp, taillamp;

    private struct Section
    {
        public float Z, Width, Bottom, Top, Shoulder;

        public Section(float z, float width, float bottom, float top, float shoulder)
        {
            Z = z;
            Width = width;
            Bottom = bottom;
            Top = top;
            Shoulder = shoulder;
        }
    }

    public ChargingVehicleModel(Shader shader)
    {
        body = Shell(
            new Section(-2.12f, .73f, .26f, .64f, .83f),
            new Section(-1.83f, .90f, .24f, .82f, .87f),
            new Section(-1.24f, .92f, .22f, .87f, .87f),
            new Section(.94f, .91f, .22f, .82f, .86f),
            new Section(1.76f, .86f, .24f, .68f, .85f),
            new Section(2.13f, .72f, .28f, .57f, .82f));
        glass = Shell(
            new Section(-1.24f, .70f, .79f, .86f, .92f),
            new Section(-.63f, .69f, .80f, 1.37f, .78f),
            new Section(.34f, .67f, .79f, 1.38f, .77f),
            new Section(.97f, .68f, .78f, .83f, .92f));
        roof = Shell(
            new Section(-.74f, .49f, 1.26f, 1.32f, .90f),
            new Section(-.51f, .55f, 1.34f, 1.44f, .95f),
            new Section(.27f, .54f, 1.35f, 1.45f, .94f),
            new Section(.46f, .47f, 1.27f, 1.36f, .90f));
        trim = Shell(new Section(-.5f, .5f, -.5f, .5f, .84f), new Section(.5f, .5f, -.5f, .5f, .84f));
        wheel = Wheel();
        paint = new[]
        {
            Finish(shader, new Color32(68, 144, 150, 255), .55f),
            Finish(shader, new Color32(173, 195, 203, 255), .52f),
            Finish(shader, new Color32(68, 100, 161, 255), .56f)
        };
        glazing = Finish(shader, new Color32(23, 40, 57, 255), .71f);
        rubber = Finish(shader, new Color32(18, 25, 33, 255), .12f);
        alloy = Finish(shader, new Color32(128, 150, 164, 255), .43f);
        headlamp = Finish(shader, new Color32(189, 232, 242, 255), .62f);
        taillamp = Finish(shader, new Color32(215, 97, 105, 255), .55f);
    }

    public GameObject Create(string name, Transform parent, int paintIndex, Vector3 position, Quaternion rotation, float scale)
    {
        var vehicle = new GameObject(name) { layer = parent.gameObject.layer };
        vehicle.transform.SetParent(parent, false);
        vehicle.transform.SetPositionAndRotation(position, rotation);
        vehicle.transform.localScale = Vector3.one * scale;
        var finish = paint[paintIndex % paint.Length];
        Part(vehicle, "车身", body, finish, Vector3.zero, Vector3.one);
        Part(vehicle, "玻璃", glass, glazing, Vector3.zero, Vector3.one);
        Part(vehicle, "车顶", roof, finish, Vector3.zero, Vector3.one);
        foreach (int side in new[] { -1, 1 })
        {
            foreach (float axle in new[] { -1.27f, 1.32f })
            {
                Part(vehicle, "轮胎", wheel, rubber, new Vector3(side * .86f, .31f, axle), new Vector3(.26f, .62f, .62f));
                Part(vehicle, "轮毂", wheel, alloy, new Vector3(side * .989f, .31f, axle), new Vector3(.025f, .35f, .35f));
            }
            Part(vehicle, "前灯", trim, headlamp, new Vector3(side * .50f, .521f, 2.124f), new Vector3(.31f, .09f, .06f));
            Part(vehicle, "尾灯", trim, taillamp, new Vector3(side * .50f, .573f, -2.122f), new Vector3(.28f, .07f, .05f));
        }
        return vehicle;
    }

    public void Release()
    {
        foreach (var mesh in new[] { body, glass, roof, wheel, trim }) Object.Destroy(mesh);
        foreach (var material in paint) Object.Destroy(material);
        foreach (var material in new[] { glazing, rubber, alloy, headlamp, taillamp }) Object.Destroy(material);
    }

    private static Material Finish(Shader shader, Color color, float gloss)
    {
        var material = new Material(shader) { color = color };
        material.SetFloat("_Glossiness", gloss);
        return material;
    }

    private static void Part(GameObject vehicle, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
    {
        var child = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = vehicle.layer };
        child.transform.SetParent(vehicle.transform, false);
        child.transform.localPosition = position;
        child.transform.localScale = scale;
        child.GetComponent<MeshFilter>().sharedMesh = mesh;
        child.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Mesh Shell(params Section[] sections)
    {
        const int sides = 8;
        var points = new Vector3[sections.Length * sides];
        for (int index = 0; index < sections.Length; index++)
        {
            var section = sections[index];
            float x = section.Width, z = section.Z;
            float low = section.Bottom, high = section.Top;
            float shoulder = x * section.Shoulder;
            float sideRise = (high - low) * .16f;
            int start = index * sides;
            points[start] = new Vector3(-x * .88f, low, z);
            points[start + 1] = new Vector3(x * .88f, low, z);
            points[start + 2] = new Vector3(x, low + sideRise, z);
            points[start + 3] = new Vector3(x, high - sideRise, z);
            points[start + 4] = new Vector3(shoulder, high, z);
            points[start + 5] = new Vector3(-shoulder, high, z);
            points[start + 6] = new Vector3(-x, high - sideRise, z);
            points[start + 7] = new Vector3(-x, low + sideRise, z);
        }
        return ClosedRings(points, sides, "Vehicle shell");
    }

    private static Mesh Wheel()
    {
        const int sides = 16;
        var points = new Vector3[sides * 2];
        for (int index = 0; index < sides; index++)
        {
            float angle = index * Mathf.PI * 2f / sides;
            float y = Mathf.Cos(angle) * .5f, z = Mathf.Sin(angle) * .5f;
            points[index] = new Vector3(-.5f, y, z);
            points[index + sides] = new Vector3(.5f, y, z);
        }
        return ClosedRings(points, sides, "Vehicle wheel");
    }

    private static Mesh ClosedRings(Vector3[] vertices, int sides, string name)
    {
        int last = vertices.Length - sides;
        var indices = new System.Collections.Generic.List<int>(vertices.Length * 6);
        for (int offset = 0; offset < last; offset += sides)
        {
            for (int index = 0; index < sides; index++)
            {
                int a = offset + index;
                int b = offset + (index + 1) % sides;
                indices.Add(a); indices.Add(b); indices.Add(a + sides);
                indices.Add(b); indices.Add(b + sides); indices.Add(a + sides);
            }
        }
        for (int index = 1; index < sides - 1; index++)
        {
            indices.Add(0); indices.Add(index + 1); indices.Add(index);
            indices.Add(last); indices.Add(last + index); indices.Add(last + index + 1);
        }
        var mesh = new Mesh { name = name, vertices = vertices };
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
