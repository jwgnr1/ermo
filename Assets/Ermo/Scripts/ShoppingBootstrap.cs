using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ermo
{
    // Standalone Shopping scene: builds the player rig, the digital-capture screen
    // and the menu around the mall that ShoppingWorld has already assembled.
    public sealed class ShoppingBootstrap : MonoBehaviour
    {
        [SerializeField] private Camera outputCamera;
        [SerializeField] private Shader lensShader;

        private ShoppingWorld world;
        private ShoppingAudio audio;
        private WorldSettings runtimeSettings;
        private CyberShotProfile runtimeProfile;
        private FirstPersonWalker walker;
        private PixelDisplay display;
        private GameObject playerRig;
        private bool showInfo = true;
        private bool started;
        private float startedAt;
        private const float IntroFadeDuration = 2.4f;
        private GUIStyle title, label, small;
        private Vector2 menuScroll;
        private int menuIndex;
        private const int MenuItems = 7;
        private const int MenuContinue = 4;

        private void Start()
        {
            world = GetComponent<ShoppingWorld>();
            if (world == null) world = FindFirstObjectByType<ShoppingWorld>();
            if (world == null || !world.Ready)
            {
                Debug.LogError("Ermo: the Shopping scene is missing its ShoppingWorld component.");
                enabled = false;
                return;
            }
            if (lensShader == null) lensShader = Shader.Find("Ermo/Pixel Lens");
            if (lensShader == null)
            {
                Debug.LogError("Ermo: the Pixel Lens shader is missing. Rebuild Shopping.unity from Ermo > Build Shopping Scene.");
                enabled = false;
                return;
            }

            runtimeSettings = ScriptableObject.CreateInstance<WorldSettings>();
            try { runtimeProfile = CyberShotProfile.CreateGameplayProfile(); }
            catch (System.InvalidOperationException exception)
            {
                Debug.LogError("Ermo: " + exception.Message);
                enabled = false;
                return;
            }
            runtimeProfile.ApplyTo(runtimeSettings);
            runtimeSettings.seed = world.Seed;
            runtimeSettings.chunkSize = 96;
            runtimeSettings.viewDistance = 2;
            runtimeSettings.fieldOfView = 64f;
            runtimeSettings.captureFourThree = true;
            runtimeSettings.audioVolume = .7f;
            runtimeSettings.renderHeight = 480;

            ConfigureAtmosphere();
            world.Validate();
            BuildPlayer();
            started = true;
            startedAt = Time.unscaledTime;
        }

        private void ConfigureAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.30f, .27f, .32f) * 1.45f;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            var skylight = new GameObject("Skylight after hours");
            skylight.transform.SetParent(transform, false);
            var sun = skylight.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(.82f, .90f, 1f);
            sun.intensity = .45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .5f;
            skylight.transform.rotation = Quaternion.Euler(58f, -34f, 0f);
            RenderSettings.sun = sun;
        }

        private void BuildPlayer()
        {
            playerRig = new GameObject("Player and digital capture rig");
            playerRig.transform.SetParent(transform, false);
            var player = new GameObject("Walker");
            player.transform.SetParent(playerRig.transform, false);
            player.transform.position = world.Spawn + Vector3.up * .05f;
            player.AddComponent<CharacterController>();
            walker = player.AddComponent<FirstPersonWalker>();
            walker.Initialize(runtimeSettings);
            audio = world.gameObject.GetComponent<ShoppingAudio>();
            if (audio == null) audio = world.gameObject.AddComponent<ShoppingAudio>();
            audio.Initialize(walker, runtimeSettings.audioVolume, world.Layout);
            display = playerRig.AddComponent<PixelDisplay>();
            display.Initialize(walker.View, runtimeSettings, lensShader, outputCamera);
            world.StartCorridor(walker);
        }

        private void Update()
        {
            if (!started || walker == null) return;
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
            // resumes the walk instead of landing on a slider or restart.
            if (open) menuIndex = MenuContinue;
            else walker.SuppressJumpThisFrame();
        }

        // Gamepad/keyboard navigation of the pause menu. The mouse still works
        // exactly as before; these bindings only mirror it.
        private void TickMenu()
        {
            if (GameInput.MenuUpPressed()) menuIndex = (menuIndex + MenuItems - 1) % MenuItems;
            if (GameInput.MenuDownPressed()) menuIndex = (menuIndex + 1) % MenuItems;
            float dt = Time.unscaledDeltaTime;
            switch (menuIndex)
            {
                case 0:
                    float direction = (GameInput.MenuRightHeld() ? 1f : 0f) -
                        (GameInput.MenuLeftHeld() ? 1f : 0f);
                    if (direction != 0f)
                    {
                        runtimeSettings.audioVolume = Mathf.Clamp01(
                            runtimeSettings.audioVolume + direction * .85f * dt);
                        if (audio != null) audio.Volume = runtimeSettings.audioVolume;
                    }
                    break;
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
                    if (GameInput.SubmitPressed()) SetMenuOpen(false);
                    break;
                case 5:
                    if (GameInput.SubmitPressed())
                    {
                        SetMenuOpen(false);
                        world.DebugEnterAnomalousCinema();
                    }
                    break;
                case 6:
                    if (GameInput.SubmitPressed()) RestartScene();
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
            if (!started || walker == null) return;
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
            if (showInfo && !walker.MenuOpen && Time.unscaledTime - startedAt < 16f)
                GUI.Label(new Rect(28, height - 62, 700, 48), HintText(), small);
            if (!walker.MenuOpen) { DrawIntroFade(width, height); return; }

            GUI.color = Color.white;
            float panelHeight = Mathf.Min(620, height - 24);
            var box = new Rect((width - 540) / 2, Mathf.Max(12, (height - panelHeight) / 2), 540, panelHeight);
            GUI.Box(box, GUIContent.none);
            GUILayout.BeginArea(new Rect(box.x + 26, box.y + 20, box.width - 52, box.height - 35));
            menuScroll = GUILayout.BeginScrollView(menuScroll);
            GUILayout.Label("E R M O  /  SHOPPING", title);
            GUILayout.Label("1985. O shopping fechou, mas as luzes ainda estão acesas.", label);
            GUILayout.Space(18);

            GUILayout.Label(MenuMark(0) + "Volume", label);
            runtimeSettings.audioVolume = GUILayout.HorizontalSlider(runtimeSettings.audioVolume, 0f, 1f);
            if (audio != null) audio.Volume = runtimeSettings.audioVolume;
            GUILayout.Space(10);
            runtimeSettings.captureFourThree = GUILayout.Toggle(runtimeSettings.captureFourThree,
                MenuMark(1) + " Enquadramento digital 4:3 (desmarque para widescreen)");
            GUILayout.Label(MenuMark(2) + "Resolução", label);
            string[] resolutionLabels = { "320×240", "640×480", "800×600", "Nativa" };
            int[] heights = { 240, 480, 600, 0 };
            int resolution = System.Array.IndexOf(heights, runtimeSettings.renderHeight);
            int chosen = GUILayout.SelectionGrid(resolution, resolutionLabels, 4);
            if (chosen >= 0 && chosen != resolution)
            {
                runtimeSettings.renderHeight = heights[chosen];
                runtimeSettings.godotPixelGrid = false;
            }
            runtimeSettings.pixelatedUpscale = GUILayout.Toggle(runtimeSettings.pixelatedUpscale,
                MenuMark(3) + " Upscale nearest (desmarque para bilinear)");
            GUILayout.Space(14);
            if (GUILayout.Button(MenuMark(4) + "Continuar caminhando", GUILayout.Height(34)))
            {
                SetMenuOpen(false);
            }
            if (GUILayout.Button(MenuMark(5) + "Debug: porta da sala anômala" +
                (GameInput.UsingGamepad ? "" : " (F8)"), GUILayout.Height(32)))
            {
                SetMenuOpen(false);
                world.DebugEnterAnomalousCinema();
            }
            if (GUILayout.Button(MenuMark(6) + "Voltar ao início do shopping", GUILayout.Height(32))) RestartScene();
            GUILayout.Space(10);
            GUILayout.Label(GameInput.UsingGamepad
                ? "Controle: direcional navega  •  A confirma  •  B / Start volta"
                : "Teclado: setas navegam  •  Enter confirma  •  Esc volta", small);
            GUILayout.Space(14);
            GUILayout.Label($"16 lojas  •  {world.LightCount} luzes  •  {world.SignCount} letreiros", small);
            if (world.Corridor != null)
                GUILayout.Label($"Corredor procedural: {world.Corridor.ActiveChunks} segmentos ativos  •  " +
                    $"{world.Corridor.Recycles} reciclados", small);
            GUILayout.Label($"Quadros capturados: {display.CapturedFrames}", small);
            GUILayout.Label("Corredor infinito: parede norte, atrás da praça de alimentação.", small);
            GUILayout.Label("Portas entre lojas: algumas levam a uma sala de cinema.", small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            DrawIntroFade(width, height);
        }

        private void DrawIntroFade(float width, float height)
        {
            float progress = Mathf.Clamp01((Time.unscaledTime - startedAt) / IntroFadeDuration);
            float eased = progress * progress * (3f - 2f * progress);
            float alpha = 1f - eased;
            if (alpha <= 0f) return;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void RestartScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        private void OnDestroy()
        {
            if (runtimeSettings != null) Destroy(runtimeSettings);
            if (runtimeProfile != null) Destroy(runtimeProfile);
            FirstPersonWalker.LockCursor(false);
        }
    }
}
