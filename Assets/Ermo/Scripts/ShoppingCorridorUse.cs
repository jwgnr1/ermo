using UnityEngine;
using UnityEngine.InputSystem;

namespace Ermo
{
    // Raycasts from the centre of the screen for the corridor's door handles
    // and the backstage exit, draws the small IMGUI prompt (the scene itself
    // still has no text) and routes E to the focused interactable.
    public sealed class ShoppingCorridorUse : MonoBehaviour
    {
        private FirstPersonWalker walker;
        private ShoppingCorridorWorld world;
        private Camera view;
        private ShoppingCorridorDoor door;
        private ShoppingBackstageExit exit;
        private GUIStyle promptStyle;

        public void Initialize(FirstPersonWalker player, ShoppingCorridorWorld corridor)
        {
            walker = player;
            world = corridor;
            view = player != null ? player.View : null;
        }

        private void Update()
        {
            door = null;
            exit = null;
            if (view == null || walker == null || world == null) return;
            if (walker.MenuOpen || walker.TraversalActive) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;

            Ray ray = view.ViewportPointToRay(new Vector3(.5f, .5f));
            float range = world.Settings != null ? world.Settings.interactionRange : 2.8f;
            if (Physics.Raycast(ray, out var hit, range, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            {
                door = hit.collider.GetComponentInParent<ShoppingCorridorDoor>();
                if (door == null) exit = hit.collider.GetComponentInParent<ShoppingBackstageExit>();
            }

            // The backstage return panels are flat against a wall, so exact aim
            // can fail even when the player is clearly standing at the door.
            // Looking toward a nearby exit is enough to focus it.
            if (door == null && exit == null && world.InBackstage)
                exit = world.NearestExit(view.transform.position, view.transform.forward, range);

            if (GameInput.InteractPressed())
            {
                if (door != null) door.Toggle();
                else if (exit != null) exit.Interact();
            }
        }

        private void OnGUI()
        {
            if (walker == null || walker.MenuOpen || Cursor.lockState != CursorLockMode.Locked) return;
            string label = null;
            if (door != null) label = door.IsOpen ? GameInput.InteractPrompt + "  fechar a porta" : GameInput.InteractPrompt + "  abrir a porta";
            else if (exit != null) label = GameInput.InteractPrompt + "  voltar ao corredor";
            if (string.IsNullOrEmpty(label)) return;

            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold
                };
            }
            float scale = Mathf.Clamp(Screen.height / 800f, .8f, 1.8f);
            promptStyle.fontSize = Mathf.RoundToInt(15 * scale);
            float width = 260f * scale;
            var box = new Rect((Screen.width - width) * .5f, Screen.height * .74f, width, 30f * scale);
            GUI.color = new Color(0f, 0f, 0f, .55f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = new Color(.96f, .92f, .80f, .95f);
            GUI.Label(box, label, promptStyle);
            GUI.color = Color.white;
        }
    }
}
