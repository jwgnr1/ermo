using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ermo
{
    // Procedural 1985 mall. Every mesh, texture, material and light is owned by the
    // world and released with it. Layout decisions live in ShoppingLayout.
    public sealed partial class ShoppingGeometry
    {
        public sealed class FlickerTarget
        {
            public Material material;
            public Light light;
            public Color color = Color.white;
            public float baseIntensity = 2.4f;
            public float lightBase;
            public float phase;
            public int mode; // 0 gentle neon pulse, 1 faulty ballast
        }

        public sealed class ScrollTarget
        {
            public Material material;
            public Vector2 speed;
        }

        public readonly List<FlickerTarget> flickers = new List<FlickerTarget>();
        public readonly List<ScrollTarget> scrolls = new List<ScrollTarget>();
        public readonly List<Object> owned;
        public int LightCount { get; private set; }
        public int SignCount { get; private set; }

        private readonly Transform root;
        private readonly ShoppingLayout plan;
        private readonly System.Random random;
        private readonly Shader surfaceShader;
        private readonly Shader neonShader;
        private readonly float portalHalfWidth;
        private readonly float portalHeight;
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        private Material floor, upperFloor, runway, runwayBlue, runwayYellow;
        private Material wall, wallDark, ceiling, ceilingDark, shopCeiling, concrete, grime;
        private Material metal, darkMetal, chrome, glassDark, glassWarm, step, skylight, lamp, lampCool;
        private Material wood, black, white, cream, signBoard, carpet, checker, plant, planter, brass;
        private Material fabricRed, fabricBlue, fabricYellow, cabinet, counterTop, fascia;

        public ShoppingGeometry(Transform parent, ShoppingLayout layout, List<Object> resources,
            float corridorHalfWidth = ShoppingCorridorSettings.DefaultHalfWidth,
            float corridorCeiling = ShoppingCorridorSettings.DefaultCeilingHeight)
        {
            root = parent; plan = layout; owned = resources;
            portalHalfWidth = Mathf.Clamp(corridorHalfWidth, 2f, ShoppingLayout.HalfWidth - 1f);
            portalHeight = Mathf.Clamp(corridorCeiling, 2.6f, ShoppingLayout.RoofY - .5f);
            random = new System.Random(layout.seed);
            surfaceShader = Resources.Load<Shader>("Ermo/MallSurface");
            neonShader = Resources.Load<Shader>("Ermo/MallNeon");
            if (surfaceShader == null) surfaceShader = Shader.Find("Ermo/Mall Surface");
            if (neonShader == null) neonShader = Shader.Find("Ermo/Mall Neon");
            if (surfaceShader == null || neonShader == null)
                throw new System.InvalidOperationException("Ermo mall shaders are missing from Resources/Ermo.");

            floor = Surface("Terrazzo concourse", new Color(.93f, .88f, .80f), "terrazzo", 1, .34f, .42f,
                new Color(.30f, .18f, .32f), .05f);
            upperFloor = Surface("Rose upper gallery", new Color(.88f, .78f, .72f), "tile", 1, .42f, .40f,
                new Color(.30f, .18f, .32f), .04f);
            runway = Surface("Oxblood centre runway", new Color(.48f, .08f, .12f), "carpet", 1, .22f, .22f,
                new Color(.42f, .12f, .20f), .06f);
            runwayBlue = Surface("Cobalt runway border", new Color(.09f, .17f, .52f), "stripes", 1, 1.2f);
            runwayYellow = Surface("Mustard runway border", new Color(.86f, .64f, .12f), "stripes", 1, 1.2f);
            wall = Surface("Ivory mall plaster", new Color(.88f, .83f, .74f), "wall", 2, .45f);
            wallDark = Surface("Deep umber wall base", new Color(.24f, .14f, .13f), "wall", 2, .5f);
            ceiling = Surface("Acoustic ceiling", new Color(.80f, .78f, .72f), "ceiling", 1, .38f);
            ceilingDark = Surface("Charcoal service ceiling", new Color(.16f, .15f, .14f), "concrete", 1, .3f);
            shopCeiling = Surface("Shop ceiling", new Color(.72f, .69f, .62f), "ceiling", 1, .55f);
            concrete = Surface("Service concrete", new Color(.50f, .48f, .44f), "concrete", 1, .4f);
            grime = Surface("Stained service plaster", new Color(.44f, .42f, .37f), "grime", 2, .55f);
            metal = Surface("Escalator steel", new Color(.52f, .54f, .56f), "metal", 0, 1.4f, .30f);
            darkMetal = Surface("Dark structural steel", new Color(.14f, .15f, .17f), "metal", 0, 1.8f, .22f);
            chrome = Surface("Polished chrome", new Color(.83f, .85f, .87f), "metal", 0, 1f, .65f,
                new Color(.62f, .67f, .78f), .35f);
            glassDark = Surface("Dark display glass", new Color(.035f, .055f, .085f), "glass", 0, 1f, .95f,
                new Color(.34f, .22f, .48f), .55f);
            glassWarm = Surface("Subdued lit window", new Color(.10f, .09f, .08f), "glass", 0, 1f, .8f,
                new Color(.72f, .44f, .22f), .42f, new Color(.14f, .10f, .07f), .42f);
            step = Surface("Escalator treads", new Color(.56f, .57f, .58f), "steps", 0, 1f, .18f);
            skylight = Surface("Skylight glow", new Color(.63f, .73f, .79f), "skylight", 0, .22f, 0f,
                new Color(.35f, .48f, .58f), 0f, Color.white, 1.12f);
            // The diffusers sample a white ambient, so the lit colour alone is
            // already at full white; a high emission value on top of it clipped
            // the globes into featureless discs. Keep just enough glow to bloom.
            lamp = Surface("Warm fluorescent diffuser", new Color(1f, .93f, .76f), null, 0, 1f, 0f,
                Color.black, 0f, Color.white, .45f);
            lampCool = Surface("Cool fluorescent diffuser", new Color(.80f, .90f, .96f), null, 0, 1f, 0f,
                Color.black, 0f, Color.white, .40f);
            wood = Surface("Weathered teak", new Color(.38f, .24f, .14f), "wood", 1, .7f);
            black = Surface("Black lacquer", new Color(.045f, .045f, .05f), "signblank", 1, .8f, .35f);
            white = Surface("Chalk white plastic", new Color(.93f, .94f, .88f), "signblank", 1, 1f, .15f);
            cream = Surface("Cream laminate", new Color(.90f, .86f, .72f), "signblank", 1, 1f, .2f);
            signBoard = Surface("Backlit sign cabinet", new Color(.08f, .075f, .085f), "signblank", 1, .8f, .35f,
                new Color(.30f, .22f, .36f), .12f);
            carpet = Surface("Fliperama carpet", new Color(.12f, .16f, .28f), "arcadecarpet", 1, .34f);
            checker = Surface("Food court checker", new Color(.92f, .86f, .78f), "checker", 1, .55f, .18f);
            plant = Surface("Plastic palm fronds", new Color(.22f, .42f, .16f), "plant", 0, 1f, .08f);
            planter = Surface("Terracotta planter", new Color(.55f, .28f, .18f), "wall", 1, 1f, .12f);
            brass = Surface("Brass trim", new Color(.80f, .62f, .24f), "metal", 0, 1f, .55f);
            fabricRed = Surface("Faded red upholstery", new Color(.56f, .10f, .12f), "wall", 0, 3f);
            fabricBlue = Surface("Faded blue upholstery", new Color(.09f, .20f, .42f), "wall", 0, 3f);
            fabricYellow = Surface("Faded yellow upholstery", new Color(.78f, .58f, .14f), "wall", 0, 3f);
            cabinet = Surface("Arcade cabinet shell", new Color(.12f, .10f, .14f), "signblank", 0, 1f, .25f);
            counterTop = Surface("Speckled counter top", new Color(.86f, .82f, .72f), "terrazzo", 1, .8f, .35f);
            // The gallery edge was painted with the near-black wall base, which
            // read as a heavy brown band cutting the atrium in half. A warm
            // painted-concrete tone keeps the 1985 palette without the slab.
            fascia = Surface("Gallery fascia", new Color(.46f, .40f, .36f), "wall", 2, .5f);

            plan.Validate();
        }

        public void Build()
        {
            BuildShell();
            BuildUpperGallery();
            BuildRoof();
            BuildBalconyRailings();
            BuildEscalators();
            foreach (var store in plan.stores) BuildStore(store);
            BuildAtrium();
            BuildCinema();
            BuildArcade();
            BuildFoodCourt();
            BuildCeilingLights();
            BuildHangingSigns();
            Physics.SyncTransforms();
        }

        // ---------------------------------------------------------------- helpers

        private float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        private int Pick(int count) => random.Next(count);

        private Material Surface(string name, Color color, string texture = null, float uvMode = 1f,
            float textureScale = 1f, float gloss = .05f, Color reflection = default,
            float reflectionStrength = 0f, Color ambient = default, float emission = 0f, bool unique = false)
        {
            if (!unique && materials.TryGetValue(name, out var cached)) return cached;
            var material = new Material(surfaceShader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_UVMode", uvMode);
            material.SetFloat("_TextureScale", textureScale);
            material.SetFloat("_Gloss", gloss);
            material.SetFloat("_ReflectionStrength", reflectionStrength);
            material.SetColor("_ReflectionColor", reflection.a <= 0f ? new Color(.32f, .20f, .38f, 1f) : reflection);
            material.SetColor("_AmbientColor", ambient.a <= 0f ? new Color(.24f, .215f, .245f, 1f) : ambient);
            material.SetColor("_EmissionColor", color);
            material.SetFloat("_EmissionStrength", emission);
            material.SetFloat("_Cull", 2);
            material.SetTexture("_MainTex", Texture(texture ?? "flat"));
            owned.Add(material);
            if (!unique) materials.Add(name, material);
            return material;
        }

        private Material LitSurface(string name, Color color, string texture, float emissionColorScale)
        {
            var material = Surface(name, color, texture, 1, .45f, .1f, Color.black, 0f,
                new Color(.20f, .17f, .15f, 1f), emissionColorScale, true);
            return material;
        }

        private Material Neon(string key, Color color, float intensity = 2.3f, int pattern = 0,
            bool unique = false, float speed = 1f)
        {
            if (!unique && materials.TryGetValue("neon/" + key, out var cached)) return cached;
            var material = new Material(neonShader) { name = "Neon / " + key };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Intensity", intensity);
            material.SetFloat("_Pattern", pattern);
            material.SetFloat("_Speed", speed);
            material.SetFloat("_Phase", Range(0f, 6.28f));
            material.SetFloat("_Cull", 2);
            owned.Add(material);
            if (!unique) materials.Add("neon/" + key, material);
            return material;
        }

        private Material FlickerNeon(string name, Color color, float intensity, float phase, int mode)
        {
            var material = Neon(name, color, intensity, 0, true);
            flickers.Add(new FlickerTarget
            {
                material = material, color = color, baseIntensity = intensity, phase = phase, mode = mode
            });
            return material;
        }

        private Texture2D Texture(string kind)
        {
            if (textures.TryGetValue(kind, out var cached)) return cached;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false)
            {
                name = "Shopping / " + kind,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = Pixel(kind, x, y, size);
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            owned.Add(texture);
            textures.Add(kind, texture);
            return texture;
        }

        private static float Hash01(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return (h & 0xffffff) / 16777215f;
            }
        }

        private static Color Pixel(string kind, int x, int y, int size)
        {
            float noise = Mathf.PerlinNoise(x * .17f + 5, y * .17f + 9);
            float grain = Hash01(x, y);
            switch (kind)
            {
                case "terrazzo":
                {
                    float v = .80f + noise * .14f + (grain - .5f) * .045f;
                    if (grain < .012f) return new Color(.62f, .20f, .18f);
                    if (grain < .022f) return new Color(.14f, .28f, .48f);
                    if (grain < .028f) return new Color(.72f, .60f, .22f);
                    return new Color(v, v * .97f, v * .92f);
                }
                case "tile":
                {
                    bool grout = x % 32 < 2 || y % 32 < 2;
                    bool light = ((x / 32) + (y / 32)) % 2 == 0;
                    if (grout) return new Color(.55f, .50f, .44f);
                    float v = .9f + noise * .08f;
                    return light ? new Color(.94f * v, .86f * v, .78f * v) : new Color(.82f * v, .58f * v, .52f * v);
                }
                case "wall":
                {
                    float streak = Mathf.PerlinNoise(x * .04f, y * .9f) * .06f;
                    float v = .88f + noise * .07f - streak;
                    return new Color(v, v * .965f, v * .90f);
                }
                case "ceiling":
                {
                    bool seam = x % 32 < 1 || y % 32 < 1;
                    float stipple = grain < .18f ? -.05f : 0f;
                    float v = seam ? .62f : .84f + noise * .05f + stipple;
                    return new Color(v, v * .985f, v * .94f);
                }
                case "glass":
                {
                    float streak = Mathf.PerlinNoise(x * .8f, y * .05f);
                    float v = .72f + streak * .28f;
                    return new Color(v * .92f, v * .96f, v);
                }
                case "carpet":
                {
                    float v = .22f + noise * .10f;
                    if ((x + y) % 64 < 2) return new Color(.55f, .12f, .38f);
                    if ((x - y + size * 2) % 80 < 1) return new Color(.10f, .38f, .52f);
                    return new Color(v * .8f, v, v * 1.35f);
                }
                case "arcadecarpet":
                {
                    float v = .18f + noise * .12f;
                    if ((x + y) % 48 < 2) return new Color(.10f, .66f, .72f);
                    if ((x - y + size * 2) % 56 < 2) return new Color(.72f, .10f, .58f);
                    if (grain < .02f) return new Color(.85f, .72f, .18f);
                    return new Color(v * .55f, v * .8f, v * 1.45f);
                }
                case "checker":
                {
                    bool red = ((x / 16) + (y / 16)) % 2 == 0;
                    return red ? new Color(.62f, .10f, .12f) : new Color(.90f, .86f, .78f);
                }
                case "wood":
                {
                    float v = .55f + Mathf.PerlinNoise(x * .9f, y * .05f) * .35f;
                    return new Color(v, v * .72f, v * .46f);
                }
                case "metal":
                {
                    float v = .50f + Mathf.PerlinNoise(x * .5f, y * .02f) * .28f;
                    return new Color(v, v * 1.01f, v * 1.04f);
                }
                case "concrete":
                {
                    float v = .48f + noise * .14f;
                    bool crack = Mathf.Abs(Mathf.PerlinNoise(x * .09f + 3, y * .04f) - .5f) < .007f;
                    if (crack) v *= .62f;
                    return new Color(v, v * .98f, v * .93f);
                }
                case "grime":
                {
                    float v = .46f + noise * .12f;
                    float drip = Mathf.PerlinNoise(x * .35f, y * .015f);
                    if (drip > .62f) v *= .55f;
                    if (grain < .008f) v *= .7f;
                    return new Color(v, v * .97f, v * .88f);
                }
                case "steps":
                {
                    bool rib = y % 10 < 2;
                    bool yellow = y % 40 < 3;
                    if (yellow) return new Color(.92f, .72f, .10f);
                    float v = rib ? .30f : .58f + noise * .10f;
                    return new Color(v, v * 1.01f, v * 1.03f);
                }
                case "skylight":
                {
                    float cloud = Mathf.PerlinNoise(x * .04f + 7, y * .07f + 2);
                    float v = .72f + cloud * .28f;
                    return new Color(v * .84f, v * .94f, v);
                }
                case "signblank":
                {
                    float v = .10f + Mathf.PerlinNoise(x * .8f, y * .02f) * .05f;
                    return new Color(v, v, v * 1.04f);
                }
                case "stripes":
                {
                    float band = Mathf.Repeat(x / 16f, 2f);
                    return band < 1f ? Color.white : new Color(.16f, .16f, .16f);
                }
                case "plant":
                {
                    float v = .55f + noise * .40f;
                    return new Color(v * .55f, v, v * .38f);
                }
                case "flat":
                    return Color.white;
                default:
                    return Color.white;
            }
        }

        private Transform Group(string name, Vector3 position, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go.transform;
        }

        private GameObject Box(string name, Vector3 center, Vector3 size, Material material, bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Discard(go.GetComponent<Collider>());
            return go;
        }

        private GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material,
            bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Discard(go.GetComponent<Collider>());
            return go;
        }

        // Size.y is the full height: the built-in cylinder mesh is two units tall.
        private GameObject Cylinder(string name, Transform parent, Vector3 center, Vector3 size, Material material,
            bool solid = false, Quaternion rotation = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = rotation == default ? Quaternion.identity : rotation;
            go.transform.localScale = new Vector3(size.x, size.y * .5f, size.z);
            go.GetComponent<Renderer>().sharedMaterial = material;
            // The primitive ships with a capsule collider, which becomes a giant
            // sphere on wide, flat cylinders. Always swap it for a box.
            Discard(go.GetComponent<Collider>());
            if (solid)
            {
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(.86f, 2f, .86f);
            }
            return go;
        }

        private void Pole(string name, Transform parent, Vector3 a, Vector3 b, float radius, Material material,
            bool solid = false)
        {
            Vector3 delta = b - a;
            float length = delta.magnitude;
            if (length < .0001f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) * .5f;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta / length);
            go.transform.localScale = new Vector3(radius * 2f, length * .5f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Discard(go.GetComponent<Collider>());
        }

        private GameObject MeshObject(string name, Transform parent, List<Vector3> vertices, List<int> triangles,
            Material material, bool solid = false)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            var uv = new List<Vector2>(vertices.Count);
            foreach (var vertex in vertices) uv.Add(new Vector2(vertex.x + vertex.z, vertex.y));
            mesh.SetUVs(0, uv);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            owned.Add(mesh);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private static void Quad(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        private Light Point(string name, Vector3 position, Color color, float intensity, float range,
            bool shadows = false)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            var light = go.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            // 1985 malls were overlit; URP point lights fall off fast, so the
            // authored values are lifted here instead of in every call site.
            light.intensity = intensity * 4.0f;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.colorTemperature = 3400f;
            LightCount++;
            return light;
        }

        private Light FlickerLight(string name, Vector3 position, Color color, float intensity, float range,
            float phase)
        {
            var light = Point(name, position, color, intensity, range);
            var target = new FlickerTarget
            {
                light = light, lightBase = light.intensity, phase = phase, mode = 1
            };
            flickers.Add(target);
            return light;
        }

        private void NeonBar(string name, Transform parent, Vector3 a, Vector3 b, float thickness, Material material)
            => Pole(name, parent, a, b, thickness, material);

        private static void Discard(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
