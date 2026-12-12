using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ermo
{
    public sealed class ErmoBootstrap : MonoBehaviour
    {
        [SerializeField] private WorldSettings settings;
        [SerializeField] private Shader surfaceShader;
        [SerializeField] private Shader skyShader;
        [SerializeField] private Shader lensShader;
        [SerializeField] private Camera outputCamera;
        public WorldSettings Configuration => settings;
        public Shader SurfaceShader => surfaceShader;
        private WorldSettings runtimeSettings;
        private CyberShotProfile runtimeCameraProfile;
        private ProceduralWorld world;
        private FirstPersonWalker walker;
        private PixelDisplay display;
        private GameObject session;
        private GameObject playerRig;
        private Material sky;
        private string seedInput;
        private bool showInfo = true;
        private GUIStyle title, label, small;
        private float startedAt;
        private const float IntroFadeDuration = 2.2f;
        private Vector2 menuScroll;
        private int menuIndex;
        private const int MenuItems = 7;
        private const int MenuContinue = 6;

        private void Start()
        {
            foreach (var preview in ErmoPreview.FindLive())
            {
                preview.gameObject.SetActive(false); Destroy(preview.gameObject);
            }
            if (settings == null || surfaceShader == null || skyShader == null || lensShader == null)
            {
                Debug.LogError("Ermo: scene references are missing. Open Assets/Ermo/Scenes/Sitios.unity.");
                enabled = false; return;
            }
            seedInput = settings.seed;
            StartWorld(seedInput);
        }

        private void StartWorld(string seed)
        {
            SceneManager.SetActiveScene(gameObject.scene);
            if (WaterWorld.Instance != null) WaterWorld.Instance.SetVisible(false);
            if (playerRig != null) { playerRig.SetActive(false); Destroy(playerRig); }
            if (session != null) { session.SetActive(false); Destroy(session); }
            if (sky != null) Destroy(sky);
            if (runtimeSettings != null) Destroy(runtimeSettings);
            if (runtimeCameraProfile != null) Destroy(runtimeCameraProfile);
            runtimeSettings = Instantiate(settings);
            runtimeCameraProfile = CyberShotProfile.CreateGameplayProfile();
            runtimeCameraProfile.ApplyTo(runtimeSettings);
            runtimeSettings.fogStyle = FogStyle.GodotExponential;
            runtimeSettings.seed = seed.Trim(); seedInput = runtimeSettings.seed;
            session = new GameObject("Ermo — " + seedInput); session.transform.SetParent(transform, false);
            playerRig = new GameObject("Player and digital capture rig"); playerRig.transform.SetParent(session.transform,false);
            var player = new GameObject("Walker"); player.transform.SetParent(playerRig.transform, false);
            // WorldStore restores saved terrain parameters before the spawn height is sampled.
            world = session.AddComponent<ProceduralWorld>();
            world.Initialize(runtimeSettings, player.transform, surfaceShader);
            ConfigureAtmosphere();
            float z = 7, x = world.Sampler.RoadX(z);
            player.transform.position = world.Sampler.Point(x, z) + Vector3.up * .6f;
            player.AddComponent<CharacterController>();
            walker = player.AddComponent<FirstPersonWalker>(); walker.Initialize(runtimeSettings);
            player.AddComponent<HouseInteraction>().Initialize(walker.View);
            player.AddComponent<RuralAudio>().Initialize(walker,world,runtimeSettings);
            playerRig.AddComponent<WaterPassage>().Initialize(walker,session,runtimeSettings);
            display = playerRig.AddComponent<PixelDisplay>(); display.Initialize(walker.View, runtimeSettings, lensShader, outputCamera);
            PhaseHotkeys.CompletePendingBalnearioEntry(playerRig.GetComponent<WaterPassage>());
            startedAt = Time.unscaledTime;
        }

        private void ConfigureAtmosphere()
        {
            GodotAtmosphere.Apply(runtimeSettings);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.84f,.63f,.51f)*.22f;
            sky = new Material(skyShader); RenderSettings.skybox = sky;
            var sunObject = new GameObject("Low sunset"); sunObject.transform.SetParent(session.transform, false);
            var sun = sunObject.AddComponent<Light>(); sun.type = LightType.Directional;
            sun.color = new Color(1f,.80f,.58f); sun.intensity = 1.45f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(12,-38,0); RenderSettings.sun = sun;
            Shader.SetGlobalVector("_ErmoSunDirection", -sun.transform.forward);
        }

        private void Update()
        {
            if (walker == null) return;
            if (GameInput.PausePressed())
            {
                SetMenuOpen(!walker.MenuOpen);
                return;
            }
            if (walker.MenuOpen)
            {
                if (GameInput.CancelPressed())
                {
                    SetMenuOpen(false);
                    return;
                }
                TickMenu();
                return;
            }
            if (GameInput.InfoPressed()) showInfo = !showInfo;
        }

        private void SetMenuOpen(bool open)
        {
            walker.MenuOpen = open;
            FirstPersonWalker.LockCursor(!open);
            // A opens the menu on "Continuar", so the confirm button
            // resumes the walk instead of landing on a text field.
            if (open) menuIndex = MenuContinue;
            else walker.SuppressJumpThisFrame();
        }

        // Gamepad/keyboard navigation of the pause menu. The seed field stays
        // keyboard-editable; everything else works with the d-pad and A.
        private void TickMenu()
        {
            if (GameInput.MenuUpPressed()) menuIndex = (menuIndex + MenuItems - 1) % MenuItems;
            if (GameInput.MenuDownPressed()) menuIndex = (menuIndex + 1) % MenuItems;
            float dt = Time.unscaledDeltaTime;
            switch (menuIndex)
            {
                case 1:
                    if (GameInput.SubmitPressed())
                        runtimeSettings.captureFourThree = !runtimeSettings.captureFourThree;
                    break;
                case 2:
                    if (GameInput.MenuLeftPressed()) CycleResolution(-1);
                    if (GameInput.MenuRightPressed()) CycleResolution(1);
                    break;
                case 3:
                    if (GameInput.SubmitPressed())
                        runtimeSettings.pixelatedUpscale = !runtimeSettings.pixelatedUpscale;
                    break;
                case 4:
                    float direction = (GameInput.MenuRightHeld() ? 1f : 0f) -
                        (GameInput.MenuLeftHeld() ? 1f : 0f);
                    if (direction != 0f)
                        runtimeSettings.audioVolume = Mathf.Clamp01(
                            runtimeSettings.audioVolume + direction * .85f * dt);
                    break;
                case 5:
                    if (GameInput.SubmitPressed() && !string.IsNullOrWhiteSpace(seedInput))
                    {
                        StartWorld(seedInput);
                        return;
                    }
                    break;
                case 6:
                    if (GameInput.SubmitPressed()) SetMenuOpen(false);
                    break;
            }
        }

        private void CycleResolution(int step)
        {
            int[] heights = { 240, 480, 600, 0 };
            int index = System.Array.IndexOf(heights, runtimeSettings.renderHeight);
            if (index < 0) index = 1;
            index = (index + step + heights.Length) % heights.Length;
            runtimeSettings.renderHeight = heights[index];
            runtimeSettings.godotPixelGrid = false;
        }

        private string MenuMark(int index) => index == menuIndex ? "> " : "   ";

        private static string HintText()
        {
            if (GameInput.UsingGamepad)
                return "Analógico esq.  caminhar    LB  correr    A  pular    Analógico dir.  olhar\n" +
                       "X  interagir    Y  interface    Start  opções    B  voltar";
            return "WASD  caminhar    SHIFT  correr    ESPAÇO  pular    MOUSE  olhar\n" +
                   "E  interagir    H  interface    ESC  opções";
        }

        private void OnGUI()
        {
            if (walker == null) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 29, fontStyle = FontStyle.Bold };
                label = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
                small = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            }
            float scale = Mathf.Clamp(Screen.height / 800f, .8f, 1.8f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float width = Screen.width / scale, height = Screen.height / scale;
            GUI.color = new Color(.94f, .97f, .83f, .9f);
            if (showInfo && !walker.MenuOpen && !(walker.GetComponent<WaterPassage>()?.InWaterWorld ?? false))
            {
                if (Time.unscaledTime - startedAt < 14)
                    GUI.Label(new Rect(28, height - 62, 700, 48), HintText(), small);
            }
            if (!walker.MenuOpen) { DrawIntroFade(width, height); return; }
            GUI.color = Color.white;
            float panelHeight = Mathf.Min(600,height-24);
            var box = new Rect((width - 530) / 2, Mathf.Max(12, (height - panelHeight) / 2), 530, panelHeight);
            GUI.Box(box, GUIContent.none);
            GUILayout.BeginArea(new Rect(box.x + 26, box.y + 20, box.width - 52, box.height - 35));
            menuScroll = GUILayout.BeginScrollView(menuScroll);
            GUILayout.Label("E R M O  /  MUNDO", title);
            GUILayout.Label("Morros sem fim. Você já esteve aqui?", label);
            GUILayout.Space(20);
            GUILayout.Label(MenuMark(0) + "Seed do mundo", label);
            seedInput = GUILayout.TextField(seedInput, 100, GUILayout.Height(30));
            GUILayout.Label("A mesma seed reencontra os chunks salvos. Uma nova seed cria outro mundo sem apagar o anterior.", small);
            GUILayout.Label("Use o teclado para editar a seed.", small);
            GUILayout.Space(12);
            runtimeSettings.captureFourThree = GUILayout.Toggle(runtimeSettings.captureFourThree,
                MenuMark(1) + " Enquadramento digital 4:3 (desmarque para widescreen)");
            GUILayout.Label("ERMO Dreamcore • captura a 30 fps",small);
            GUILayout.Label(MenuMark(2) + "Resolução", label);
            string[] resolutionLabels = { "320×240", "640×480", "800×600", "Nativa" };
            int[] heights = { 240, 480, 600, 0 };
            int resolution = System.Array.IndexOf(heights,runtimeSettings.renderHeight);
            int chosen = GUILayout.SelectionGrid(resolution,resolutionLabels,4);
            if (chosen >= 0 && chosen != resolution) { runtimeSettings.renderHeight = heights[chosen]; runtimeSettings.godotPixelGrid = false; }
            runtimeSettings.pixelatedUpscale = GUILayout.Toggle(runtimeSettings.pixelatedUpscale,
                MenuMark(3) + " Upscale nearest (desmarque para bilinear)");
            GUILayout.Label(MenuMark(4) + "Volume — brisa e passos",small);
            runtimeSettings.audioVolume = GUILayout.HorizontalSlider(runtimeSettings.audioVolume,0,1);
            GUILayout.Space(14);
            GUI.enabled = !string.IsNullOrWhiteSpace(seedInput);
            if (GUILayout.Button(MenuMark(5) + "Entrar nesta seed (voltar ao início)", GUILayout.Height(34)))
            {
                StartWorld(seedInput); GUIUtility.ExitGUI();
            }
            GUI.enabled = true;
            if (GUILayout.Button(MenuMark(6) + "Continuar caminhando", GUILayout.Height(32)))
            {
                SetMenuOpen(false);
            }
            GUILayout.Space(10);
            GUILayout.Label(GameInput.UsingGamepad
                ? "Controle: direcional navega  •  A confirma  •  B / Start volta"
                : "Teclado: setas navegam  •  Enter confirma  •  Esc volta", small);
            GUILayout.Space(15);
            GUILayout.Label($"Chunk {world.CurrentChunk.x}, {world.CurrentChunk.y}  /  {world.LoadedCount} carregados", small);
            GUILayout.Label("Seed ativa: " + runtimeSettings.seed, small);
            GUILayout.Label(world.Store.LastError == null ? "Chunks persistentes • salvamento automático" : "Falha no salvamento: " + world.Store.LastError, small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            DrawIntroFade(width, height);
        }

        private void DrawIntroFade(float width, float height)
        {
            float progress = Mathf.Clamp01((Time.unscaledTime - startedAt) / IntroFadeDuration);
            float easedProgress = progress * progress * (3f - 2f * progress);
            float alpha = 1f - easedProgress;
            if (alpha <= 0f) return;
            GUI.color = new Color(0, 0, 0, alpha);
            GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void OnDestroy()
        {
            if (playerRig != null && playerRig.transform.parent == null) Destroy(playerRig);
            if (runtimeSettings != null) Destroy(runtimeSettings);
            if (runtimeCameraProfile != null) Destroy(runtimeCameraProfile);
            if (sky != null) Destroy(sky);
            FirstPersonWalker.LockCursor(false);
        }
    }
}
