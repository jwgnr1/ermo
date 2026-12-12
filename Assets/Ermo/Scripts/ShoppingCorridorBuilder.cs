using System.Collections.Generic;
using UnityEngine;

namespace Ermo
{
    // Builds the reusable corridor modules. A chunk is assembled once from
    // primitives and then only reconfigured (materials and active children) when
    // it is recycled; no geometry is created or destroyed while walking.
    public sealed class ShoppingCorridorBuilder
    {
        public sealed class Chunk
        {
            public GameObject Root { get; }
            public int Index { get; private set; } = -1;
            public bool Assigned { get; private set; }
            public bool Upper { get; }
            public bool AllowDoors { get; }
            public bool AllowEscalators { get; }
            public float BaseY { get; }
            private readonly StoreBay[] bays = new StoreBay[4];
            private readonly Divider[] piers = new Divider[2];
            private readonly DoorPanel[] doors = new DoorPanel[2];
            private readonly EscalatorPanel[] escalators = new EscalatorPanel[2];
            private readonly Transform[] hatches = new Transform[2];
            private readonly Transform[] rails = new Transform[2];
            private readonly Transform[] outerPlugs = new Transform[2];
            private Transform arcade, foodCourt;

            internal Chunk(GameObject root, bool upper, bool allowDoors, bool allowEscalators, float baseY)
            {
                Root = root;
                Upper = upper;
                AllowDoors = allowDoors;
                AllowEscalators = allowEscalators;
                BaseY = baseY;
                Root.SetActive(false);
            }

            internal void SetBay(int sideIndex, int slot, StoreBay bay) => bays[sideIndex * 2 + slot] = bay;
            internal void SetPier(int sideIndex, Divider pier) => piers[sideIndex] = pier;
            internal void SetDoor(int sideIndex, DoorPanel door) => doors[sideIndex] = door;
            internal void SetEscalator(int sideIndex, EscalatorPanel escalator) => escalators[sideIndex] = escalator;
            internal void SetHatch(int sideIndex, Transform hatch, Transform rail)
            {
                hatches[sideIndex] = hatch;
                rails[sideIndex] = rail;
            }
            internal void SetOuterPlug(int sideIndex, Transform plug) => outerPlugs[sideIndex] = plug;
            internal void SetSpecial(Transform arcade, Transform foodCourt)
            {
                this.arcade = arcade;
                this.foodCourt = foodCourt;
            }

            public void BindDoors(ShoppingCorridorWorld world)
            {
                for (int i = 0; i < doors.Length; i++)
                    if (doors[i] != null) doors[i].Bind(world);
            }

            // Door currently exposed on this chunk for the given side, or null
            // when the plan hides it.
            public ShoppingCorridorDoor ActiveDoor(int side)
            {
                var panel = doors[side >= 0 ? 1 : 0];
                return panel != null && panel.Active ? panel.Door : null;
            }

            public void Move(float localZ)
                => Root.transform.localPosition = new Vector3(0f, BaseY, localZ);

            internal void MarkAssigned(int index, float localZ)
            {
                Index = index;
                Assigned = true;
                Move(localZ);
            }

            public void Apply(ShoppingCorridorPlan plan, ShoppingCorridorSettings settings,
                Material[] neon, Material[] sign, Material[] paint,
                Material glassDark, Material glassWarm, Material trimA, Material trimB)
            {
                // A special segment replaces the whole shop side with a themed
                // set piece. It is mutually exclusive with doors and escalators.
                bool special = plan.IsSpecial;
                if (arcade != null)
                    arcade.gameObject.SetActive(special && plan.special == ShoppingCorridorSpecial.Arcade);
                if (foodCourt != null)
                    foodCourt.gameObject.SetActive(special && plan.special == ShoppingCorridorSpecial.FoodCourt);

                for (int sideIndex = 0; sideIndex < 2; sideIndex++)
                {
                    int side = sideIndex == 0 ? -1 : 1;
                    bool escalator = !special && plan.EscalatorOn(side);
                    bool door = !special && !escalator && plan.DoorOn(side) && AllowDoors;
                    // The upper floor keeps its shopfronts and its centre pier at
                    // an escalator segment: the aperture is in the floor strip in
                    // front of them, not over the divider.
                    bool showPier = !special && !door && (!escalator || Upper);
                    bool hideBays = special || (escalator && !Upper);
                    escalators[sideIndex].SetActive(!special && escalator && AllowEscalators);
                    doors[sideIndex].SetActive(door);
                    if (outerPlugs[sideIndex] != null)
                        outerPlugs[sideIndex].gameObject.SetActive(!door);
                    piers[sideIndex].SetActive(showPier);
                    if (hatches[sideIndex] != null)
                        hatches[sideIndex].gameObject.SetActive(!escalator);
                    if (rails[sideIndex] != null)
                        rails[sideIndex].gameObject.SetActive(escalator && Upper);
                    if (!special && !escalator)
                    {
                        if (door)
                        {
                            doors[sideIndex].Apply(settings.doorAccent,
                                (plan.index + sideIndex) % 2 == 0 ? trimA : trimB);
                            doors[sideIndex].Configure(plan.index, side);
                        }
                        else
                        {
                            piers[sideIndex].Apply((plan.index + sideIndex) % 2 == 0 ? trimA : trimB);
                        }
                    }
                    else if (!special && escalator)
                    {
                        if (AllowEscalators)
                            escalators[sideIndex].Apply((plan.index + sideIndex) % 2 == 0 ? trimA : trimB);
                        if (showPier)
                            piers[sideIndex].Apply((plan.index + sideIndex) % 2 == 0 ? trimA : trimB);
                    }

                    for (int slot = 0; slot < 2; slot++)
                    {
                        var bay = bays[sideIndex * 2 + slot];
                        bay.SetActive(!hideBays);
                        if (hideBays) continue;
                        int variationIndex = plan.Variation(side, slot);
                        var variation = settings.variations[variationIndex % settings.variations.Length];
                        bay.Apply(variation, variationIndex, neon, sign, paint, glassDark, glassWarm);
                    }
                }
            }

            public void SetActive(bool active) => Root.SetActive(active);
        }

        internal sealed class StoreBay
        {
            private readonly Transform root;
            private readonly Transform[] styles = new Transform[4];
            private readonly List<Renderer> neon = new List<Renderer>();
            private readonly List<Renderer> panels = new List<Renderer>();
            private readonly List<Renderer> paints = new List<Renderer>();
            private readonly List<Renderer> glasses = new List<Renderer>();

            internal StoreBay(Transform root) { this.root = root; }

            internal Transform Style(ShoppingStoreStyle style) => styles[(int)style];
            internal void RegisterStyle(ShoppingStoreStyle style, Transform group) => styles[(int)style] = group;
            internal void AddNeon(Renderer renderer) => neon.Add(renderer);
            internal void AddPanel(Renderer renderer) => panels.Add(renderer);
            internal void AddPaint(Renderer renderer) => paints.Add(renderer);
            internal void AddGlass(Renderer renderer) => glasses.Add(renderer);

            public void SetActive(bool active) => root.gameObject.SetActive(active);

            public void Apply(ShoppingStoreVariation variation, int variationIndex,
                Material[] neonMaterials, Material[] signMaterials, Material[] paintMaterials,
                Material glassDark, Material glassWarm)
            {
                for (int i = 0; i < styles.Length; i++)
                    if (styles[i] != null) styles[i].gameObject.SetActive(i == (int)variation.style);
                var neonMaterial = neonMaterials[variationIndex % neonMaterials.Length];
                var signMaterial = signMaterials[variationIndex % signMaterials.Length];
                var paintMaterial = paintMaterials[variationIndex % paintMaterials.Length];
                foreach (var renderer in neon) if (renderer != null) renderer.sharedMaterial = neonMaterial;
                foreach (var renderer in panels) if (renderer != null) renderer.sharedMaterial = signMaterial;
                foreach (var renderer in paints) if (renderer != null) renderer.sharedMaterial = paintMaterial;
                var glass = variation.lit ? glassWarm : glassDark;
                foreach (var renderer in glasses) if (renderer != null) renderer.sharedMaterial = glass;
            }
        }

        internal sealed class Divider
        {
            private readonly Transform root;
            private readonly List<Renderer> trims = new List<Renderer>();
            internal Divider(Transform root) { this.root = root; }
            internal void AddTrim(Renderer renderer) => trims.Add(renderer);
            public void SetActive(bool active) => root.gameObject.SetActive(active);
            public void Apply(Material trim)
            {
                foreach (var renderer in trims) if (renderer != null) renderer.sharedMaterial = trim;
            }
        }

        internal sealed class DoorPanel
        {
            private readonly Transform root;
            private readonly ShoppingCorridorDoor door;
            private readonly List<Renderer> accents = new List<Renderer>();
            private readonly List<Renderer> trims = new List<Renderer>();
            internal DoorPanel(Transform root, ShoppingCorridorDoor door)
            {
                this.root = root;
                this.door = door;
            }
            internal void AddAccent(Renderer renderer) => accents.Add(renderer);
            internal void AddTrim(Renderer renderer) => trims.Add(renderer);
            public void SetActive(bool active) => root.gameObject.SetActive(active);
            public bool Active => root.gameObject.activeSelf;
            public void Configure(int index, int side) => door.Configure(index, side);
            public void Bind(ShoppingCorridorWorld world) => door.Bind(world);
            public ShoppingCorridorDoor Door => door;
            public void Apply(Color doorColor, Material trim)
            {
                var neon = ownerDoorNeon;
                if (neon == null) neon = trims.Count > 0 ? trims[0].sharedMaterial : null;
                foreach (var renderer in accents) if (renderer != null) renderer.sharedMaterial = neon;
                foreach (var renderer in trims) if (renderer != null) renderer.sharedMaterial = trim;
            }
            // Assigned once by the builder after the door neon material exists.
            public Material ownerDoorNeon;
        }

        internal sealed class EscalatorPanel
        {
            private readonly Transform root;
            private readonly List<Renderer> accents = new List<Renderer>();
            internal EscalatorPanel(Transform root) { this.root = root; }
            internal void AddAccent(Renderer renderer) => accents.Add(renderer);
            public void SetActive(bool active) => root.gameObject.SetActive(active);
            public void Apply(Material accent)
            {
                foreach (var renderer in accents) if (renderer != null) renderer.sharedMaterial = accent;
            }
        }

        private readonly ShoppingCorridorSettings settings;
        private readonly Transform root;
        private readonly List<Object> owned;
        private readonly Shader surfaceShader;
        private readonly Shader neonShader;
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private readonly Material[] variationNeon;
        private readonly Material[] variationSign;
        private readonly Material[] variationPaint;
        private readonly Material floor, runway, runwayBlue, runwayYellow, wall, wallDark, ceiling;
        private readonly Material metal, darkMetal, chrome, glassDark, glassWarm, step, signBoard;
        private readonly Material cream, black, white, sepia, lamp, lampCool, doorLeaf;
        private readonly Material serviceWall, serviceFloor, serviceCeiling, serviceTube;
        private readonly Material trimA, trimB, doorNeon, curtain;
        private readonly Material arcadeCarpet, arcadeCabinet, foodCounter, foodTop, checker;
        private readonly Material arcadeNeonA, arcadeNeonB, foodNeon;

        public int LightCount { get; private set; }

        public ShoppingCorridorBuilder(Transform parent, ShoppingCorridorSettings config, List<Object> resources)
        {
            root = parent;
            settings = config;
            owned = resources;
            surfaceShader = Resources.Load<Shader>("Ermo/MallSurface");
            neonShader = Resources.Load<Shader>("Ermo/MallNeon");
            if (surfaceShader == null) surfaceShader = Shader.Find("Ermo/Mall Surface");
            if (neonShader == null) neonShader = Shader.Find("Ermo/Mall Neon");
            if (surfaceShader == null || neonShader == null)
                throw new System.InvalidOperationException("Ermo corridor shaders are missing from Resources/Ermo.");

            floor = Surface("Corridor terrazzo", new Color(.93f, .88f, .80f), "terrazzo", 1, .34f, .40f,
                new Color(.30f, .18f, .32f), .05f);
            runway = Surface("Corridor runway", new Color(.48f, .08f, .12f), "carpet", 1, .22f, .22f,
                new Color(.42f, .12f, .20f), .06f);
            runwayBlue = Surface("Corridor cobalt", new Color(.09f, .17f, .52f), "stripes", 1, 1.2f);
            runwayYellow = Surface("Corridor mustard", new Color(.86f, .64f, .12f), "stripes", 1, 1.2f);
            wall = Surface("Corridor plaster", new Color(.88f, .83f, .74f), "wall", 2, .45f);
            wallDark = Surface("Corridor umber base", new Color(.24f, .14f, .13f), "wall", 2, .5f);
            ceiling = Surface("Corridor acoustic ceiling", new Color(.80f, .78f, .72f), "ceiling", 1, .38f);
            metal = Surface("Corridor steel", new Color(.52f, .54f, .56f), "metal", 0, 1.4f, .30f);
            darkMetal = Surface("Corridor dark steel", new Color(.14f, .15f, .17f), "metal", 0, 1.8f, .22f);
            chrome = Surface("Corridor chrome", new Color(.83f, .85f, .87f), "metal", 0, 1f, .65f,
                new Color(.62f, .67f, .78f), .35f);
            glassDark = Surface("Corridor dark display glass", new Color(.035f, .055f, .085f), "glass", 0, 1f, .95f,
                new Color(.34f, .22f, .48f), .55f);
            glassWarm = Surface("Corridor warm display glass", new Color(.10f, .09f, .08f), "glass", 0, 1f, .8f,
                new Color(.72f, .44f, .22f), .42f, new Color(.14f, .10f, .07f), .42f);
            step = Surface("Corridor escalator treads", new Color(.56f, .57f, .58f), "steps", 0, 1f, .18f);
            signBoard = Surface("Corridor sign cabinet", settings.signBoardColor, "signblank", 1, .8f, .35f,
                new Color(.30f, .22f, .36f), .12f);
            cream = Surface("Corridor cream laminate", new Color(.90f, .86f, .72f), "signblank", 1, 1f, .2f);
            black = Surface("Corridor black lacquer", new Color(.045f, .045f, .05f), "signblank", 1, .8f, .35f);
            white = Surface("Corridor chalk plastic", new Color(.93f, .94f, .88f), "signblank", 1, 1f, .15f);
            sepia = Surface("Corridor sepia enamel", new Color(.52f, .42f, .30f), "metal", 0, 1.2f, .25f);
            doorLeaf = Surface("Corridor door enamel", new Color(.055f, .19f, .13f), "metal", 0, 1.2f, .32f);
            lamp = Surface("Corridor warm diffuser", new Color(1f, .93f, .76f), null, 0, 1f, 0f,
                Color.black, 0f, Color.white, .45f);
            lampCool = Surface("Corridor cool diffuser", new Color(.80f, .90f, .96f), null, 0, 1f, 0f,
                Color.black, 0f, Color.white, .40f);
            // The short passage behind a corridor door uses the same stained
            // plaster, bare concrete and cool tube as the old service wing.
            serviceWall = Surface("Corridor service plaster", new Color(.95f, .92f, .86f),
                "grime", 4, .55f, .55f);
            serviceFloor = Surface("Corridor service concrete", new Color(.84f, .81f, .76f),
                "concrete", 4, 1.05f, .40f);
            serviceCeiling = Surface("Corridor service ceiling", new Color(.34f, .33f, .31f),
                "concrete", 4, 1.35f, .30f);
            serviceTube = Neon("corridor-service-tube", new Color(.72f, .86f, .96f), 1.7f);

            // Rare set pieces: an arcade with glowing cabinets and a food court
            // with counters, checker tables and pendant lamps.
            arcadeCarpet = Surface("Corridor arcade carpet", new Color(.09f, .05f, .16f), "carpet", 1, .28f);
            arcadeCabinet = Surface("Corridor arcade cabinet", new Color(.055f, .055f, .075f), "metal", 0, 1.2f, .25f);
            foodCounter = Surface("Corridor food counter", new Color(.62f, .16f, .12f), "wall", 2, .55f, .3f);
            foodTop = Surface("Corridor food table", new Color(.93f, .87f, .72f), "terrazzo", 1, .5f, .3f);
            checker = Surface("Corridor checker", new Color(.86f, .82f, .70f), "checker", 1, .7f, .2f);
            arcadeNeonA = Neon("corridor-arcade-a", new Color(.95f, .22f, .72f), 2.2f, 1);
            arcadeNeonB = Neon("corridor-arcade-b", new Color(.18f, .82f, 1f), 2.2f, 1);
            foodNeon = Neon("corridor-food", new Color(1f, .62f, .18f), 2f);

            trimA = Neon("corridor-trim-a", settings.trimAccentA, 1.7f);
            trimB = Neon("corridor-trim-b", settings.trimAccentB, 1.7f);
            doorNeon = Neon("corridor-door", settings.doorAccent, 1.8f, 1);
            // A closed, almost black plane sits just beyond the streamed window:
            // the corridor reads as receding into haze instead of exposing the
            // open edge of the last chunk.
            curtain = Neon("corridor-end", new Color(.035f, .032f, .040f), 1f);

            int count = Mathf.Max(1, settings.variations.Length);
            variationNeon = new Material[count];
            variationSign = new Material[count];
            variationPaint = new Material[count];
            for (int i = 0; i < count; i++)
            {
                var variation = settings.variations[i];
                variationNeon[i] = Neon("corridor-store-" + i, variation.accent, variation.neonIntensity,
                    variation.neonPattern, 1f + i * .7f);
                variationSign[i] = Neon("corridor-store-face-" + i, variation.accent,
                    variation.neonIntensity * .33f, variation.neonPattern, 1f + i * .7f);
                variationPaint[i] = Paint("corridor-awning-" + i, variation.accent);
            }
        }

        public Chunk BuildChunk(string name, bool upper = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            float baseY = upper ? settings.UpperFloorY : 0f;
            go.transform.localPosition = new Vector3(0f, baseY, 0f);
            // The upper floor is the same corridor without doors and without a
            // second ramp: the first floor's escalator arrives through the
            // aperture in its slab.
            var chunk = new Chunk(go, upper, !upper, !upper, baseY);
            var shell = go.transform;
            BuildShell(go.transform, chunk);
            float centerZ = settings.chunkLength * .5f;
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                int side = sideIndex == 0 ? -1 : 1;
                float yaw = side > 0 ? 0f : 180f;
                for (int slot = 0; slot < 2; slot++)
                {
                    float z = slot == 0 ? settings.BayWidth * .5f
                        : settings.chunkLength - settings.BayWidth * .5f;
                    chunk.SetBay(sideIndex, slot, BuildStoreBay(shell, z, yaw));
                }
                chunk.SetPier(sideIndex, BuildPier(shell, centerZ, yaw));
                chunk.SetDoor(sideIndex, BuildDoor(shell, centerZ, yaw));
                chunk.SetEscalator(sideIndex, BuildEscalator(shell, centerZ, yaw));
            }
            chunk.SetSpecial(BuildArcade(shell), BuildFoodCourt(shell));
            return chunk;
        }

        // Reconfigures a pooled chunk for one plan index without touching any
        // geometry: only its transform, its active children and its shared
        // materials change when the corridor streams.
        public void Configure(Chunk chunk, int index)
        {
            if (chunk == null) throw new System.InvalidOperationException("Corridor chunk is missing.");
            chunk.MarkAssigned(index, index * settings.chunkLength);
            chunk.Apply(new ShoppingCorridorPlan(settings, index, chunk.AllowDoors), settings,
                variationNeon, variationSign, variationPaint,
                glassDark, glassWarm, trimA, trimB);
        }

        // One reusable dark plane per streamed end. It has no collider, so it
        // only hides the open edge of the pool beyond the fog.
        public GameObject BuildCurtain(string name, float baseY = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, baseY + settings.ceilingHeight * .5f, 0f);
            go.transform.localScale = new Vector3(settings.OuterWallX * 2f, settings.ceilingHeight, 1f);
            go.GetComponent<Renderer>().sharedMaterial = curtain;
            Discard(go.GetComponent<Collider>());
            return go;
        }

        // ---------------------------------------------------------------- shell

        private void BuildShell(Transform parent, Chunk chunk)
        {
            float h = settings.ceilingHeight;
            float half = settings.halfWidth;
            float outer = settings.OuterWallX;
            float length = settings.chunkLength;

            // The floor of the upper level and the ceiling of the ground level
            // both get a reusable hatch over the escalator. The hatch is closed
            // on ordinary segments and removed where the ramp passes through.
            if (chunk.Upper)
            {
                BuildHatchedSlab(parent, chunk, true);
                Box("Forro do corredor", parent, new Vector3(0f, h + .10f, length * .5f),
                    new Vector3(outer * 2f, .20f, length), ceiling);
            }
            else
            {
                Box("Laje do corredor", parent, new Vector3(0f, -.12f, length * .5f),
                    new Vector3(outer * 2f, .24f, length), floor);
                BuildHatchedSlab(parent, chunk, false);
            }
            Box("Tapete oxblood", parent, new Vector3(0f, .012f, length * .5f),
                new Vector3(7.6f, .025f, length), runway, false);
            Box("Borda cobalt", parent, new Vector3(-3.9f, .028f, length * .5f),
                new Vector3(.14f, .014f, length), runwayBlue, false);
            Box("Borda mostarda", parent, new Vector3(3.9f, .028f, length * .5f),
                new Vector3(.14f, .014f, length), runwayYellow, false);
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
                BuildOuterWall(parent, chunk, sideIndex, length);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * half;
                Box("Pilar de módulo", parent, new Vector3(x, h * .5f, 0f),
                    new Vector3(settings.pilasterWidth, h, settings.pilasterWidth), wall);
                Box("Base do pilar", parent, new Vector3(x, .22f, 0f),
                    new Vector3(settings.pilasterWidth + .08f, .44f, settings.pilasterWidth + .08f),
                    darkMetal, false);
                Box("Neon do pilar", parent, new Vector3(x - side * (settings.pilasterWidth * .5f + .025f),
                    h * .5f, 0f), new Vector3(.04f, h - .55f, .04f),
                    side < 0 ? trimA : trimB, false);
            }

            Box("Viga do teto", parent, new Vector3(0f, h - .11f, 0f),
                new Vector3(outer * 2f, .22f, .26f), darkMetal, false);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (half - 1.05f);
                Box("Neon de teto", parent, new Vector3(x, h - .08f, length * .5f),
                    new Vector3(.04f, .04f, length), side < 0 ? trimA : trimB, false);
                Box("Neon de piso", parent, new Vector3(x, .035f, length * .5f),
                    new Vector3(.04f, .02f, length), side < 0 ? trimB : trimA, false);
            }

            int lights = Mathf.Max(1, Mathf.CeilToInt(length / settings.lightSpacing));
            for (int i = 0; i < lights; i++)
            {
                bool warm = i % 2 == 0;
                float z = (i + .5f) * length / lights;
                Box("Luminária do corredor", parent, new Vector3(0f, h - .035f, z),
                    new Vector3(4.8f, .06f, .70f), warm ? lamp : lampCool, false);
                Point("Luz do corredor", parent, new Vector3(0f, h - .32f, z),
                    warm ? settings.lightColor : settings.fillLightColor,
                    settings.lightIntensity * (warm ? 1f : .7f), settings.lightRange);
            }
        }

        // The corridor's outer wall is also the back of the shop block. Where a
        // door exists it gets a doorway so the service passage behind it keeps
        // going instead of dead-ending against a flat lit wall. The opening is
        // plugged whenever the pooled chunk does not show a door, so the wall
        // stays solid for shopfront and special segments.
        private void BuildOuterWall(Transform parent, Chunk chunk, int sideIndex, float length)
        {
            float h = settings.ceilingHeight;
            float x = (sideIndex == 0 ? -1f : 1f) * settings.OuterWallX;
            string label = sideIndex == 0 ? "oeste" : "leste";
            float opening = Mathf.Max(.9f, Mathf.Min(settings.doorWidth, settings.dividerWidth - .4f)) + .20f;
            float centerZ = length * .5f;
            if (!chunk.AllowDoors)
            {
                Box("Parede " + label + " do corredor", parent,
                    new Vector3(x, h * .5f, centerZ), new Vector3(.30f, h, length), wall);
                return;
            }

            float sideLength = Mathf.Max(.05f, (length - opening) * .5f);
            Box("Parede " + label + " do corredor", parent,
                new Vector3(x, h * .5f, sideLength * .5f), new Vector3(.30f, h, sideLength), wall);
            Box("Parede " + label + " do corredor", parent,
                new Vector3(x, h * .5f, length - sideLength * .5f),
                new Vector3(.30f, h, sideLength), wall);
            Box("Verga da passagem", parent, new Vector3(x, (2.36f + h) * .5f, centerZ),
                new Vector3(.30f, h - 2.36f, opening), wall);
            var plug = Box("Tampa do vão da passagem", parent,
                new Vector3(x, h * .5f, centerZ), new Vector3(.30f, h, opening), wall);
            chunk.SetOuterPlug(sideIndex, plug.transform);
        }

        private void BuildHatchedSlab(Transform parent, Chunk chunk, bool floorSlab)
        {
            float half = settings.halfWidth;
            float outer = settings.OuterWallX;
            float length = settings.chunkLength;
            float h = settings.ceilingHeight;
            float holeInner = Mathf.Clamp(half - settings.escalatorWidth - .65f, 1.5f, half - .8f);
            float holeOuter = half - .02f;
            float centerZ = length * .5f;
            float holeStart = Mathf.Clamp(centerZ - length * .32f - .25f, 0f, length);
            // The opening stops where the top landing overlaps the solid upper
            // slab, so stepping off the escalator never meets a gap.
            float holeEnd = Mathf.Clamp(centerZ + length * .32f + .65f, 0f, length);
            float y = floorSlab ? -.12f : h + .10f;
            float thickness = floorSlab ? .24f : .20f;
            Material material = floorSlab ? floor : ceiling;
            float holeWidth = holeOuter - holeInner;

            Box("Laje central", parent, new Vector3(0f, y, length * .5f),
                new Vector3(holeInner * 2f, thickness, length), material);
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                float xHole = side * (holeInner + holeOuter) * .5f;
                Box("Laje lateral", parent, new Vector3(side * (holeOuter + outer) * .5f, y, length * .5f),
                    new Vector3(outer - holeOuter, thickness, length), material);
                if (holeStart > .001f)
                    Box("Laje frontal", parent, new Vector3(xHole, y, holeStart * .5f),
                        new Vector3(holeWidth, thickness, holeStart), material);
                if (holeEnd < length - .001f)
                    Box("Laje posterior", parent, new Vector3(xHole, y, (holeEnd + length) * .5f),
                        new Vector3(holeWidth, thickness, length - holeEnd), material);
                var cover = Box("Tampa do vão", parent,
                    new Vector3(xHole, y, (holeStart + holeEnd) * .5f),
                    new Vector3(holeWidth, thickness + .004f, holeEnd - holeStart), material);
                Transform rail = floorSlab
                    ? BuildHatchRail(parent, side, holeInner, holeOuter, holeStart, holeEnd, centerZ, length)
                    : null;
                chunk.SetHatch(sideIndex, cover.transform, rail);
            }

            if (floorSlab) return;
            // The visible shaft between the ground ceiling and the upper slab.
            float shaft = Mathf.Max(.05f, settings.UpperFloorY - h);
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                Box("Poço do vão", parent,
                    new Vector3(side * holeInner, h + shaft * .5f, (holeStart + holeEnd) * .5f),
                    new Vector3(.08f, shaft, holeEnd - holeStart), wall);
                foreach (float z in new[] { holeStart, holeEnd })
                    Box("Poço do vão", parent,
                        new Vector3(side * (holeInner + holeOuter) * .5f, h + shaft * .5f, z),
                        new Vector3(holeWidth, shaft, .08f), wall);
            }
        }

        private Transform BuildHatchRail(Transform parent, float side, float inner, float outer,
            float start, float end, float centerZ, float length)
        {
            var group = Group("Guarda-corpo do vão", parent, Vector3.zero);
            float landing = centerZ + length * .32f + .35f;
            const float gap = 1.05f;
            float firstEnd = Mathf.Min(end, landing - gap);
            float secondStart = Mathf.Max(start, landing + gap);
            float x = side * inner;
            if (firstEnd - start > .05f)
                RailSegment(group, new Vector3(x, .55f, (start + firstEnd) * .5f),
                    new Vector3(.06f, 1.10f, firstEnd - start));
            if (end - secondStart > .05f)
                RailSegment(group, new Vector3(x, .55f, (secondStart + end) * .5f),
                    new Vector3(.06f, 1.10f, end - secondStart));
            // The start edge is guarded, but the landing edge stays open: the
            // escalator platform overlaps the solid slab there, so the player
            // can step off without a rail across the path.
            RailSegment(group, new Vector3(side * (inner + outer) * .5f, .55f,
                start + .03f), new Vector3(outer - inner, 1.10f, .06f));
            return group;
        }

        private void RailSegment(Transform parent, Vector3 center, Vector3 size)
        {
            Box("Guarda-corpo", parent, center, size, glassDark);
            Box("Corrimão", parent, center + Vector3.up * (size.y * .5f + .03f),
                new Vector3(size.x + .04f, .06f, size.z + .04f), chrome, false);
        }

        // ---------------------------------------------------------------- shops

        private StoreBay BuildStoreBay(Transform parent, float z, float yaw)
        {
            var pivot = Group("Vitrine", parent, new Vector3(0f, 0f, z), yaw);
            var bay = new StoreBay(pivot);
            float half = settings.halfWidth;
            float width = settings.BayWidth;
            float depth = settings.storeDepth;
            float h = settings.ceilingHeight;
            float backX = half + depth - .12f;
            float facadeX = half - .04f;
            float plinth = .45f;
            float signBottom = Mathf.Min(2.72f, h - 1.05f);
            float signTop = h - .35f;
            if (signTop - signBottom < .55f) { signBottom = h - 1.15f; signTop = h - .35f; }
            float glassBottom = plinth + .02f;
            float glassTop = signBottom - .10f;
            float glassHeight = Mathf.Max(.3f, glassTop - glassBottom);

            // Shallow, closed interior. The player sees a dark display, not a room.
            Box("Fundo da loja", pivot, new Vector3(backX, h * .5f, 0f),
                new Vector3(.16f, h, width - .08f), wall);
            foreach (float edge in new[] { -1f, 1f })
                Box("Parede lateral da loja", pivot,
                    new Vector3((facadeX + backX) * .5f, h * .5f, edge * (width * .5f - .06f)),
                    new Vector3(backX - facadeX, h, .12f), wall);
            Box("Soleira da vitrine", pivot, new Vector3(facadeX - .02f, plinth * .5f, 0f),
                new Vector3(.24f, plinth, width - .06f), wallDark);
            Box("Faixa superior da fachada", pivot, new Vector3(facadeX - .02f, (signTop + h) * .5f, 0f),
                new Vector3(.20f, h - signTop, width - .06f), wall);

            Box("Placa da loja", pivot, new Vector3(facadeX - .13f, (signBottom + signTop) * .5f, 0f),
                new Vector3(.22f, signTop - signBottom, width - .42f), signBoard);
            var neon = Box("Moldura superior", pivot, new Vector3(facadeX - .25f, signTop, 0f),
                new Vector3(.06f, .06f, width - .62f), null, false);
            bay.AddNeon(neon.GetComponent<Renderer>());
            var lower = Box("Moldura inferior", pivot, new Vector3(facadeX - .25f, signBottom, 0f),
                new Vector3(.06f, .06f, width - .62f), null, false);
            bay.AddNeon(lower.GetComponent<Renderer>());
            foreach (float edge in new[] { -1f, 1f })
            {
                var side = Box("Moldura lateral", pivot,
                    new Vector3(facadeX - .25f, (signBottom + signTop) * .5f, edge * (width - .62f) * .5f),
                    new Vector3(.06f, signTop - signBottom, .06f), null, false);
                bay.AddNeon(side.GetComponent<Renderer>());
            }
            var face = Box("Painel luminoso vazio", pivot,
                new Vector3(facadeX - .28f, (signBottom + signTop) * .5f, 0f),
                new Vector3(.02f, (signTop - signBottom) * .55f, width * .55f), null, false);
            bay.AddPanel(face.GetComponent<Renderer>());

            var sill = Box("Neon do peitoril", pivot, new Vector3(facadeX - .23f, signBottom - .045f, 0f),
                new Vector3(.04f, .04f, width - .58f), null, false);
            bay.AddNeon(sill.GetComponent<Renderer>());
            var floorStrip = Box("Neon de rodapé", pivot, new Vector3(facadeX - .20f, .06f, 0f),
                new Vector3(.05f, .03f, width - .45f), null, false);
            bay.AddNeon(floorStrip.GetComponent<Renderer>());
            foreach (float edge in new[] { -1f, 1f })
            {
                var edgeStrip = Box("Neon da vitrine", pivot,
                    new Vector3(facadeX - .22f, (glassBottom + glassTop) * .5f, edge * (width * .5f - .05f)),
                    new Vector3(.05f, glassHeight, .05f), null, false);
                bay.AddNeon(edgeStrip.GetComponent<Renderer>());
            }

            // A couple of silhouettes behind the dark glass keep the display from
            // reading as a flat black rectangle.
            Box("Balcão interno", pivot, new Vector3(half + depth * .48f, .55f, -width * .17f),
                new Vector3(.75f, 1.0f, 2.0f), sepia, false);
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float y = .72f + shelf * .62f;
                Box("Prateleira interna", pivot, new Vector3(backX - .42f, y, 0f),
                    new Vector3(.35f, .06f, width - .7f), metal, false);
                for (int i = 0; i < 4; i++)
                {
                    float zz = -width * .32f + i * (width * .64f / 3f);
                    Box("Produto", pivot, new Vector3(backX - .42f, y + .19f, zz),
                        new Vector3(.28f, .26f + (i % 2) * .08f, .24f),
                        Paint("corridor-product-" + i + "-" + shelf, Color.HSVToRGB(
                            (i * .17f + shelf * .1f) % 1f, .55f, .78f)), false);
                }
            }

            BuildDisplayStyle(pivot, bay, facadeX, width, glassBottom, glassHeight, signBottom);
            BuildAwningStyle(pivot, bay, facadeX, width, glassBottom, glassHeight, signBottom);
            BuildPosterStyle(pivot, bay, facadeX, width, glassBottom, glassHeight, signBottom);
            BuildGrilleStyle(pivot, bay, facadeX, width, glassBottom, glassHeight, signBottom);
            return bay;
        }

        private void BuildDisplayStyle(Transform pivot, StoreBay bay, float facadeX, float width,
            float glassBottom, float glassHeight, float signBottom)
        {
            var style = Group("Estilo vitrine", pivot, Vector3.zero);
            bay.RegisterStyle(ShoppingStoreStyle.Display, style);
            var glass = Box("Vitrine apagada", style, new Vector3(facadeX - .15f,
                glassBottom + glassHeight * .5f, 0f), new Vector3(.06f, glassHeight, width - .26f), glassDark);
            bay.AddGlass(glass.GetComponent<Renderer>());
            for (int i = -1; i <= 1; i++)
                Box("Montante", style, new Vector3(facadeX - .20f, glassBottom + glassHeight * .5f,
                    i * (width - .5f) / 3f), new Vector3(.09f, glassHeight, .05f), darkMetal, false);
            var strip = Box("Neon interno", style, new Vector3(facadeX - .21f, glassBottom + .08f, 0f),
                new Vector3(.04f, .03f, width - .62f), null, false);
            bay.AddNeon(strip.GetComponent<Renderer>());
        }

        private void BuildAwningStyle(Transform pivot, StoreBay bay, float facadeX, float width,
            float glassBottom, float glassHeight, float signBottom)
        {
            var style = Group("Estilo toldo", pivot, Vector3.zero);
            bay.RegisterStyle(ShoppingStoreStyle.Awning, style);
            var glass = Box("Vitrine apagada", style, new Vector3(facadeX - .15f,
                glassBottom + glassHeight * .5f, 0f), new Vector3(.06f, glassHeight, width - .26f), glassDark);
            bay.AddGlass(glass.GetComponent<Renderer>());
            int panels = 6;
            float panelWidth = (width - .34f) / panels;
            for (int i = 0; i < panels; i++)
            {
                float z = -(width - .34f) * .5f + panelWidth * (i + .5f);
                var panel = Box("Toldo listrado", style,
                    new Vector3(facadeX - .58f, signBottom - .05f, z),
                    new Vector3(.95f, .06f, panelWidth - .02f), i % 2 == 0 ? null : cream, false);
                if (i % 2 == 0) bay.AddPaint(panel.GetComponent<Renderer>());
            }
            var edge = Box("Borda do toldo", style, new Vector3(facadeX - 1.06f, signBottom - .09f, 0f),
                new Vector3(.04f, .04f, width - .38f), null, false);
            bay.AddNeon(edge.GetComponent<Renderer>());
        }

        private void BuildPosterStyle(Transform pivot, StoreBay bay, float facadeX, float width,
            float glassBottom, float glassHeight, float signBottom)
        {
            // Storefronts never get a door of their own: the only doors in the
            // corridor are the event doors between shops. This variation is a
            // lit poster cabinet flanked by two dark display windows.
            var style = Group("Estilo painel", pivot, Vector3.zero);
            bay.RegisterStyle(ShoppingStoreStyle.Poster, style);
            float cabinet = Mathf.Min(1.2f, width * .32f);
            float pane = Mathf.Max(.5f, (width - .34f - cabinet) * .5f);
            float y = glassBottom + glassHeight * .5f;
            foreach (float edge in new[] { -1f, 1f })
            {
                var glass = Box("Vitrine apagada", style,
                    new Vector3(facadeX - .15f, y, edge * (cabinet * .5f + pane * .5f)),
                    new Vector3(.06f, glassHeight, pane), glassDark);
                bay.AddGlass(glass.GetComponent<Renderer>());
            }
            Box("Armário de cartaz", style, new Vector3(facadeX - .12f, y, 0f),
                new Vector3(.16f, glassHeight - .10f, cabinet), signBoard);
            // The lit face is a framed poster at eye level, not a full-height
            // slab, so the pillar never reads as a doorway.
            float posterHeight = Mathf.Min(1.55f, glassHeight - .85f);
            float posterWidth = cabinet - .22f;
            float posterY = glassBottom + glassHeight * .56f;
            var face = Box("Cartaz iluminado", style, new Vector3(facadeX - .21f, posterY, 0f),
                new Vector3(.04f, posterHeight, posterWidth), null, false);
            bay.AddPanel(face.GetComponent<Renderer>());
            foreach (float edge in new[] { -1f, 1f })
            {
                var trim = Box("Neon do cartaz", style,
                    new Vector3(facadeX - .24f, posterY, edge * (posterWidth * .5f + .035f)),
                    new Vector3(.04f, posterHeight + .07f, .04f), null, false);
                bay.AddNeon(trim.GetComponent<Renderer>());
            }
            foreach (float edge in new[] { -1f, 1f })
            {
                var trim = Box("Neon do cartaz", style,
                    new Vector3(facadeX - .24f, posterY + edge * (posterHeight * .5f + .035f), 0f),
                    new Vector3(.04f, .04f, posterWidth + .14f), null, false);
                bay.AddNeon(trim.GetComponent<Renderer>());
            }
        }

        private void BuildGrilleStyle(Transform pivot, StoreBay bay, float facadeX, float width,
            float glassBottom, float glassHeight, float signBottom)
        {
            // A closed shop with a security grille over dark glass. Same idea as
            // the shutter it replaces, but the facade stays a display window and
            // never reads as a walk-through door.
            var style = Group("Estilo grade", pivot, Vector3.zero);
            bay.RegisterStyle(ShoppingStoreStyle.Grille, style);
            var glass = Box("Vitrine apagada", style, new Vector3(facadeX - .15f,
                glassBottom + glassHeight * .5f, 0f), new Vector3(.06f, glassHeight, width - .26f), glassDark);
            bay.AddGlass(glass.GetComponent<Renderer>());
            int bars = Mathf.Max(3, Mathf.RoundToInt((width - .6f) / .38f));
            for (int i = 0; i < bars; i++)
            {
                float z = -(width - .6f) * .5f + (width - .6f) * i / (bars - 1);
                Box("Barra da grade", style,
                    new Vector3(facadeX - .22f, glassBottom + glassHeight * .5f, z),
                    new Vector3(.04f, glassHeight - .05f, .035f), darkMetal, false);
            }
            foreach (float t in new[] { .08f, .5f, .92f })
            {
                Box("Travessa da grade", style,
                    new Vector3(facadeX - .24f, glassBottom + glassHeight * t, 0f),
                    new Vector3(.04f, .035f, width - .5f), darkMetal, false);
            }
            var strip = Box("Neon da grade", style, new Vector3(facadeX - .25f, glassBottom + .08f, 0f),
                new Vector3(.04f, .03f, width - .55f), null, false);
            bay.AddNeon(strip.GetComponent<Renderer>());
        }

        // ---------------------------------------------------------------- doors

        private Divider BuildPier(Transform parent, float z, float yaw)
        {
            var pivot = Group("Pilar entre lojas", parent, new Vector3(0f, 0f, z), yaw);
            var pier = new Divider(pivot);
            float h = settings.ceilingHeight;
            float width = settings.dividerWidth;
            Box("Parede entre lojas", pivot, new Vector3(settings.halfWidth, h * .5f, 0f),
                new Vector3(.30f, h, width), wall);
            var trim = Box("Neon do pilar", pivot, new Vector3(settings.halfWidth - .18f, h * .5f, 0f),
                new Vector3(.05f, h - .55f, .05f), null, false);
            pier.AddTrim(trim.GetComponent<Renderer>());
            Box("Placa do pilar", pivot, new Vector3(settings.halfWidth - .19f, 2.35f, 0f),
                new Vector3(.06f, .72f, width - .34f), signBoard, false);
            var top = Box("Moldura do pilar", pivot, new Vector3(settings.halfWidth - .23f, 2.72f, 0f),
                new Vector3(.03f, .04f, width - .32f), null, false);
            pier.AddTrim(top.GetComponent<Renderer>());
            return pier;
        }

        private DoorPanel BuildDoor(Transform parent, float z, float yaw)
        {
            var pivot = Group("Porta entre lojas", parent, new Vector3(0f, 0f, z), yaw);
            float h = settings.ceilingHeight;
            float width = settings.dividerWidth;
            float opening = Mathf.Min(settings.doorWidth, width - .4f);
            float wallX = settings.halfWidth;
            float panel = Mathf.Max(.12f, (width - opening) * .5f);

            // Split the wall around a real opening: the player must be able to
            // step through once the leaf is open.
            foreach (float edge in new[] { -1f, 1f })
                Box("Parede da porta", pivot,
                    new Vector3(wallX, h * .5f, edge * (opening * .5f + panel * .5f)),
                    new Vector3(.30f, h, panel), wall);
            Box("Verga da porta", pivot, new Vector3(wallX, (2.30f + h) * .5f, 0f),
                new Vector3(.30f, h - 2.30f, width), wall);

            // The leaf swings on a hinge against the store side, so the
            // corridor side stays clear when it opens.
            var hinge = Group("Dobradiça", pivot, new Vector3(wallX, 0f, -opening * .5f), 0f);
            Box("Folha da porta", hinge, new Vector3(0f, 1.15f, opening * .5f),
                new Vector3(.09f, 2.28f, opening), doorLeaf);
            Box("Puxador da porta", hinge, new Vector3(-.09f, 1.02f, opening * .72f),
                new Vector3(.06f, .17f, .05f), chrome, false);

            // A service passage behind the opening reads as the start of the L
            // corridor. It runs through the shop block and keeps going past the
            // outer wall, fading into a dark end, so opening the door reveals a
            // lit corridor with depth instead of a bright flat wall.
            float outer = settings.OuterWallX;
            float passageLength = Mathf.Max(1.5f, outer - wallX);
            float continuation = 3.6f;
            float totalLength = passageLength + continuation;
            float passageCenter = wallX + totalLength * .5f;
            Box("Piso da passagem", pivot, new Vector3(passageCenter, .015f, 0f),
                new Vector3(totalLength, .03f, opening + .40f), serviceFloor, false);
            Box("Forro da passagem", pivot, new Vector3(passageCenter, 2.30f, 0f),
                new Vector3(totalLength + .08f, .10f, opening + .28f), serviceCeiling);
            foreach (float edge in new[] { -1f, 1f })
                Box("Parede da passagem", pivot,
                    new Vector3(passageCenter, 1.15f, edge * (opening * .5f + .08f)),
                    new Vector3(totalLength + .08f, 2.30f, .12f), serviceWall);
            Box("Cano da passagem", pivot, new Vector3(passageCenter, 2.16f, -opening * .32f),
                new Vector3(totalLength - .2f, .06f, .06f), metal, false);
            Box("Luz da passagem", pivot, new Vector3(outer - 1.1f, 2.24f, 0f),
                new Vector3(1.2f, .05f, .14f), serviceTube, false);
            Point("Luz da passagem", pivot, new Vector3(outer - 1.1f, 1.95f, 0f),
                new Color(.70f, .84f, .95f), .55f, 3.2f);
            // One dim fixture deep into the continuation hints that the
            // corridor goes on without lighting the far end.
            Box("Luz da passagem", pivot, new Vector3(outer + 1.55f, 2.24f, 0f),
                new Vector3(.9f, .05f, .12f), serviceTube, false);
            Point("Luz da passagem", pivot, new Vector3(outer + 1.55f, 1.95f, 0f),
                new Color(.62f, .76f, .90f), .22f, 2.4f);
            Box("Fim da passagem", pivot,
                new Vector3(wallX + totalLength - .03f, 1.15f, 0f),
                new Vector3(.04f, 2.30f, opening + .40f), curtain, false);

            var door = new DoorPanel(pivot, pivot.gameObject.AddComponent<ShoppingCorridorDoor>());
            door.Door.Initialize(hinge, wallX, opening, settings.doorOpenAngle, settings.doorOpenSeconds);
            foreach (float edge in new[] { -1f, 1f })
            {
                Box("Batente", pivot, new Vector3(wallX - .17f, 1.20f, edge * (opening * .5f + .06f)),
                    new Vector3(.14f, 2.40f, .10f), metal, false);
                var accent = Box("Neon da porta", pivot,
                    new Vector3(wallX - .25f, 1.25f, edge * (opening * .5f + .14f)),
                    new Vector3(.03f, 2.20f, .03f), null, false);
                door.AddAccent(accent.GetComponent<Renderer>());
            }
            var top = Box("Neon da porta", pivot, new Vector3(wallX - .25f, 2.42f, 0f),
                new Vector3(.03f, .03f, opening + .16f), null, false);
            door.AddAccent(top.GetComponent<Renderer>());
            Box("Placa da porta", pivot, new Vector3(wallX - .19f, 3.06f, 0f),
                new Vector3(.06f, .42f, width - .36f), signBoard, false);
            var trim = Box("Moldura da placa", pivot, new Vector3(wallX - .23f, 3.28f, 0f),
                new Vector3(.03f, .04f, width - .34f), null, false);
            door.AddAccent(trim.GetComponent<Renderer>());
            door.ownerDoorNeon = doorNeon;
            return door;
        }

        // ------------------------------------------------------------ escalator

        private EscalatorPanel BuildEscalator(Transform parent, float z, float yaw)
        {
            var pivot = Group("Escada rolante", parent, new Vector3(0f, 0f, z), yaw);
            var escalator = new EscalatorPanel(pivot);
            float h = settings.ceilingHeight;
            float half = settings.halfWidth;
            float length = settings.chunkLength;
            float rampWidth = settings.escalatorWidth;
            float rampX = half - rampWidth * .5f - .28f;
            float baseZ = -length * .32f;
            float topZ = length * .32f;
            float baseY = .14f;
            float topY = settings.RampTopY;
            float run = topZ - baseZ;
            float rise = topY - baseY;

            Box("Fundo da escada", pivot, new Vector3(half - .01f, h * .5f, 0f),
                new Vector3(.26f, h, length), wall);
            // The header sits above the player's head so the landing stays
            // walkable; it only frames the top of the shaft.
            foreach (float edge in new[] { -1f, 1f })
            {
                var trim = Box("Moldura do portal", pivot,
                    new Vector3(half - .25f, topY + 2.05f, topZ + .45f + edge * (rampWidth * .5f + .18f)),
                    new Vector3(.04f, .50f, .04f), null, false);
                escalator.AddAccent(trim.GetComponent<Renderer>());
            }
            var header = Box("Moldura do portal", pivot, new Vector3(half - .25f, topY + 2.32f, topZ + .45f),
                new Vector3(.04f, .04f, rampWidth + .40f), null, false);
            escalator.AddAccent(header.GetComponent<Renderer>());

            // Enough short steps to stay under the walker's stepOffset, and a
            // smooth invisible ramp collider so the climb never catches on a
            // riser. The treads are visual only.
            int steps = 18;
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)(steps - 1);
                float y = Mathf.Lerp(baseY, topY, t);
                float stepZ = Mathf.Lerp(baseZ, topZ, t);
                float tread = run / (steps - 1) + .04f;
                Box("Degrau", pivot, new Vector3(rampX, (baseY - .05f + y) * .5f, stepZ),
                    new Vector3(rampWidth, Mathf.Max(.12f, y - baseY + .05f), tread), step, false);
            }

            float slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float slopeLength = Mathf.Sqrt(run * run + rise * rise);
            float midY = (baseY + topY) * .5f;

            var ramp = new GameObject("Rampa invisível da escada");
            ramp.transform.SetParent(pivot, false);
            ramp.transform.localPosition = new Vector3(rampX, midY - .06f, 0f);
            ramp.transform.localRotation = Quaternion.Euler(-slope, 0f, 0f);
            var rampCollider = ramp.AddComponent<BoxCollider>();
            rampCollider.size = new Vector3(rampWidth - .04f, .12f, slopeLength);
            foreach (float edge in new[] { -1f, 1f })
            {
                float x = rampX + edge * (rampWidth * .5f + .05f);
                var glass = Box("Baliza da escada", pivot,
                    new Vector3(x, midY + .55f, 0f),
                    new Vector3(.06f, 1.0f, slopeLength * .92f), glassDark, false);
                glass.transform.localRotation = Quaternion.Euler(-slope, 0f, 0f);
                var rail = Box("Corrimão da escada", pivot,
                    new Vector3(x, midY + 1.12f, 0f),
                    new Vector3(.07f, .07f, slopeLength * .95f), chrome, false);
                rail.transform.localRotation = Quaternion.Euler(-slope, 0f, 0f);
                var neon = Box("Neon da escada", pivot,
                    new Vector3(x + edge * .04f, midY + .34f, 0f),
                    new Vector3(.03f, .03f, slopeLength * .92f), null, false);
                neon.transform.localRotation = Quaternion.Euler(-slope, 0f, 0f);
                escalator.AddAccent(neon.GetComponent<Renderer>());
            }

            Box("Patamar inferior", pivot, new Vector3(rampX, .055f, baseZ - .42f),
                new Vector3(rampWidth + .55f, .10f, 1.10f), metal);
            // The landing stays over the shaft strip so it can bridge the upper
            // slab's opening without cutting into the shopfronts.
            Box("Patamar superior", pivot, new Vector3(rampX, topY, topZ + .35f),
                new Vector3(rampWidth + .35f, .14f, .90f), metal);
            // A pair of low posts marks the bottom of the ride without blocking
            // it: the escalator must be usable.
            foreach (float edge in new[] { -1f, 1f })
            {
                Box("Poste do patamar", pivot,
                    new Vector3(rampX + edge * (rampWidth * .5f + .10f), .60f, baseZ - .85f),
                    new Vector3(.07f, 1.20f, .07f), chrome, false);
                var rope = Box("Sinal do patamar", pivot,
                    new Vector3(rampX + edge * (rampWidth * .5f + .10f), 1.10f, baseZ - .85f),
                    new Vector3(.04f, .04f, .04f), null, false);
                escalator.AddAccent(rope.GetComponent<Renderer>());
            }
            var barrierNeon = Box("Neon do patamar", pivot, new Vector3(rampX, 1.06f, baseZ - .85f),
                new Vector3(rampWidth, .04f, .04f), null, false);
            escalator.AddAccent(barrierNeon.GetComponent<Renderer>());
            return escalator;
        }

        // -------------------------------------------------------------- specials

        // Rare set piece that takes over both shop sides: a dark arcade with
        // glowing cabinets. It replaces the shopfronts, never overlaps a door or
        // an escalator, and leaves the central runway clear.
        private Transform BuildArcade(Transform parent)
        {
            float h = settings.ceilingHeight;
            float half = settings.halfWidth;
            float outer = settings.OuterWallX;
            float length = settings.chunkLength;
            var group = Group("Fliperama", parent, Vector3.zero);

            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                Material neon = side < 0 ? arcadeNeonB : arcadeNeonA;
                float depth = outer - half;

                Box("Carpete do fliperama", group,
                    new Vector3(side * (half + depth * .5f), .02f, length * .5f),
                    new Vector3(depth - .08f, .04f, length - .08f), arcadeCarpet, false);
                Box("Parede do fliperama", group,
                    new Vector3(side * (outer - .16f), h * .5f, length * .5f),
                    new Vector3(.28f, h, length), arcadeCabinet, false);
                Box("Neon do fliperama", group,
                    new Vector3(side * (outer - .34f), 2.92f, length * .5f),
                    new Vector3(.04f, .05f, length - .5f), neon, false);

                for (int i = 0; i < 4; i++)
                {
                    float z = (i + .5f) * length / 4f;
                    float bodyX = half + 1.10f;
                    Box("Gabinete do fliperama", group,
                        new Vector3(side * bodyX, .92f, z),
                        new Vector3(.86f, 1.84f, .92f), arcadeCabinet);
                    Box("Tela do fliperama", group,
                        new Vector3(side * (bodyX - .44f), 1.44f, z),
                        new Vector3(.03f, .50f, .62f), i % 2 == 0 ? arcadeNeonA : arcadeNeonB, false);
                    Box("Comando do fliperama", group,
                        new Vector3(side * (bodyX - .47f), .98f, z),
                        new Vector3(.10f, .10f, .56f), metal, false);
                    Box("Marquise do fliperama", group,
                        new Vector3(side * bodyX, 1.90f, z),
                        new Vector3(.94f, .12f, .98f), neon, false);
                }

                foreach (float x in new[] { half + .18f, half + 2.55f })
                    Box("Neon de piso do fliperama", group,
                        new Vector3(side * x, .06f, length * .5f),
                        new Vector3(.05f, .03f, length - .25f), neon, false);
                Box("Neon de teto do fliperama", group,
                    new Vector3(side * (half + 1.35f), h - .16f, length * .5f),
                    new Vector3(.05f, .04f, length - .35f), neon, false);

                Point("Luz do fliperama", group,
                    new Vector3(side * (half + 1.25f), h - .70f, length * .5f),
                    side < 0 ? new Color(.18f, .82f, 1f) : new Color(.95f, .22f, .72f), 1.25f, 8f);
            }

            return group;
        }

        // Rare set piece on the other side of the coin: a small food court with
        // a counter, checker tables, stools and pendant lamps.
        private Transform BuildFoodCourt(Transform parent)
        {
            float h = settings.ceilingHeight;
            float half = settings.halfWidth;
            float outer = settings.OuterWallX;
            float length = settings.chunkLength;
            var group = Group("Praça de alimentação", parent, Vector3.zero);

            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                float depth = outer - half;

                Box("Piso xadrez da praça", group,
                    new Vector3(side * (half + depth * .5f), .025f, length * .5f),
                    new Vector3(depth - .08f, .035f, length - .08f), checker, false);
                Box("Rodapé da praça", group,
                    new Vector3(side * (outer - .16f), .16f, length * .5f),
                    new Vector3(.22f, .32f, length), foodCounter, false);

                // Counter against the outer wall, with a blank lit menu board.
                Box("Balcão da praça", group,
                    new Vector3(side * (outer - .88f), .55f, length * .5f),
                    new Vector3(1.05f, 1.10f, length * .60f), foodCounter);
                Box("Tampo do balcão", group,
                    new Vector3(side * (outer - .88f), 1.14f, length * .5f),
                    new Vector3(1.18f, .08f, length * .62f), foodTop, false);
                Box("Painel da praça", group,
                    new Vector3(side * (outer - .36f), 2.34f, length * .5f),
                    new Vector3(.08f, 1.00f, length * .52f), signBoard, false);
                Box("Neon do balcão", group,
                    new Vector3(side * (outer - .43f), 2.90f, length * .5f),
                    new Vector3(.05f, .05f, length * .56f), foodNeon, false);

                for (int i = 0; i < 3; i++)
                {
                    float z = (i + .5f) * length / 3f;
                    float tableX = half + 1.60f;
                    Box("Mesa da praça", group,
                        new Vector3(side * tableX, .72f, z),
                        new Vector3(.96f, .08f, .96f), checker, false);
                    Box("Pé da mesa", group,
                        new Vector3(side * tableX, .36f, z),
                        new Vector3(.12f, .72f, .12f), darkMetal, false);
                    foreach (float oz in new[] { -.62f, .62f })
                    {
                        Box("Banco da praça", group,
                            new Vector3(side * tableX, .45f, z + oz),
                            new Vector3(.38f, .07f, .38f), foodCounter, false);
                        Box("Pé do banco", group,
                            new Vector3(side * tableX, .22f, z + oz),
                            new Vector3(.09f, .44f, .09f), darkMetal, false);
                    }
                    Box("Luminária da praça", group,
                        new Vector3(side * tableX, h - .58f, z),
                        new Vector3(.54f, .08f, .54f), lamp, false);
                    Box("Cabo da luminária", group,
                        new Vector3(side * tableX, h - .30f, z),
                        new Vector3(.03f, .56f, .03f), darkMetal, false);
                }

                Point("Luz da praça", group,
                    new Vector3(side * (half + 1.55f), h - .80f, length * .5f),
                    new Color(1f, .84f, .60f), 1.05f, 9f);
            }

            return group;
        }

        // --------------------------------------------------------------- helpers

        private float Range(float a, float b)
            => Mathf.Lerp(a, b, (WorldHash.Of(settings.seed + ":" + a + ":" + b) & 0xffff) / 65535f);

        private Material Surface(string name, Color color, string texture = null, float uvMode = 1f,
            float textureScale = 1f, float gloss = .05f, Color reflection = default,
            float reflectionStrength = 0f, Color ambient = default, float emission = 0f)
        {
            if (materials.TryGetValue(name, out var cached)) return cached;
            var material = new Material(surfaceShader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_UVMode", uvMode);
            material.SetFloat("_TextureScale", textureScale);
            material.SetFloat("_Gloss", gloss);
            material.SetFloat("_ReflectionStrength", reflectionStrength);
            material.SetColor("_ReflectionColor", reflection.a <= 0f
                ? new Color(.32f, .20f, .38f, 1f) : reflection);
            material.SetColor("_AmbientColor", ambient.a <= 0f
                ? new Color(.24f, .215f, .245f, 1f) : ambient);
            material.SetColor("_EmissionColor", color);
            material.SetFloat("_EmissionStrength", emission);
            material.SetFloat("_Cull", 2);
            material.SetTexture("_MainTex", Texture(texture ?? "flat"));
            owned.Add(material);
            materials.Add(name, material);
            return material;
        }

        private Material Neon(string key, Color color, float intensity, int pattern = 0, float speed = 1f)
        {
            if (materials.TryGetValue("neon/" + key, out var cached)) return cached;
            var material = new Material(neonShader) { name = "Corridor neon / " + key };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Intensity", intensity);
            material.SetFloat("_Pattern", pattern);
            material.SetFloat("_Speed", speed);
            material.SetFloat("_Phase", (WorldHash.Of(key) % 628) / 100f);
            material.SetFloat("_Cull", 2);
            owned.Add(material);
            materials.Add("neon/" + key, material);
            return material;
        }

        private Material Paint(string key, Color color)
            => Surface("paint/" + key, color, "flat", 0, 1f, .12f);

        private Texture2D Texture(string kind)
        {
            if (textures.TryGetValue(kind, out var cached)) return cached;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false)
            {
                name = "Corridor / " + kind,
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
                case "steps":
                {
                    bool rib = y % 10 < 2;
                    bool yellow = y % 40 < 3;
                    if (yellow) return new Color(.92f, .72f, .10f);
                    float v = rib ? .30f : .58f + noise * .10f;
                    return new Color(v, v * 1.01f, v * 1.03f);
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
                case "checker":
                {
                    bool light = ((x / 16) + (y / 16)) % 2 == 0;
                    return light ? Color.white : new Color(.10f, .08f, .12f);
                }
                default:
                    return Color.white;
            }
        }

        private Transform Group(string name, Transform parent, Vector3 position, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go.transform;
        }

        private GameObject Box(string name, Transform parent, Vector3 center, Vector3 size,
            Material material, bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Discard(go.GetComponent<Collider>());
            return go;
        }

        private Light Point(string name, Transform parent, Vector3 position, Color color,
            float intensity, float range)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var light = go.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity * 4f;
            light.range = range;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.colorTemperature = 3400f;
            LightCount++;
            return light;
        }

        private static void Discard(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
