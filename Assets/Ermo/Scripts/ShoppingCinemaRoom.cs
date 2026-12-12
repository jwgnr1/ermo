using UnityEngine;

namespace Ermo
{
    // Room logic for one cinema. It reads the deterministic anomaly flag from
    // the corridor plan and switches the shared room between the two states:
    //
    //   normal    - the plug fills the wall opening, the screen is solid-looking;
    //   anomalous - the plug is removed, the screen glitches and its crack opens
    //               with proximity, and a trigger reports the crossing.
    //
    // Geometry, screen presentation and the transition corridor are separate
    // components; this class only coordinates them.
    public sealed class ShoppingCinemaRoom : MonoBehaviour
    {
        private ShoppingCorridorWorld corridor;
        private ShoppingCorridorSettings settings;
        private ShoppingCinemaScreen screen;
        private ShoppingCinemaTransition transition;
        private GameObject plug;
        private GameObject slitTrigger;
        private Vector3 slitLocal;
        private Vector3 outwardLocal;
        private float slitWidth;
        private bool anomaly;
        private bool crossed;
        private int doorIndex = -1;
        private int doorSide = 1;

        public bool IsAnomaly => anomaly;
        public bool PlugActive => plug != null && plug.activeSelf;
        public bool SlitOpen => anomaly;
        public int FeedIndex { get; private set; }
        public int DoorIndex => doorIndex;
        public int DoorSide => doorSide;
        public ShoppingCinemaScreen Screen => screen;
        public ShoppingCinemaTransition Transition => transition;
        public Vector3 ScreenPoint => screen != null ? screen.ScreenPoint : transform.position;
        public Vector3 TowardCinema => -OutwardWorld;
        public Vector3 OutwardWorld => transform.TransformDirection(outwardLocal);
        public Vector3 SlitCenter => transform.TransformPoint(slitLocal);
        public float CinemaFloorWorldY => transform.position.y;

        public void Initialize(ShoppingCorridorSettings config, ShoppingCinemaScreen cinemaScreen,
            ShoppingCinemaTransition cinemaTransition, GameObject wallPlug, GameObject trigger,
            Vector3 slitCenter, Vector3 outward)
        {
            settings = config;
            screen = cinemaScreen;
            transition = cinemaTransition;
            plug = wallPlug;
            slitTrigger = trigger;
            slitLocal = slitCenter;
            outwardLocal = outward.normalized;
            slitWidth = settings != null ? settings.cinemaSlitWidth : 1.2f;
            if (screen != null) screen.Bind(corridor);
            if (transition != null) transition.Bind(corridor);
        }

        public void Bind(ShoppingCorridorWorld world)
        {
            corridor = world;
            if (screen != null) screen.Bind(world);
            if (transition != null) transition.Bind(world);
        }

        public void Configure(int index, int side, bool isAnomaly, int feedIndex)
        {
            doorIndex = index;
            doorSide = side;
            anomaly = isAnomaly;
            crossed = false;
            FeedIndex = feedIndex;
            if (plug != null) plug.SetActive(!isAnomaly);
            if (slitTrigger != null) slitTrigger.SetActive(isAnomaly);
            if (screen != null)
            {
                string seed = settings != null ? settings.seed : "shopping-1985";
                float noiseSeed = (WorldHash.Of(seed + "/screen/" + index + "/" + side) % 997u) / 97f;
                screen.Configure(isAnomaly, feedIndex, noiseSeed);
            }
            if (transition != null)
                transition.PrepareDestination(settings != null ? settings.cinemaNextPhase : null);
        }

        // The physical trigger and the Update fallback both land here.
        public void Crossed()
        {
            if (!anomaly || crossed) return;
            crossed = true;
            if (transition != null) transition.Begin();
        }

        private void Update()
        {
            if (!anomaly || crossed || transition == null || transition.Started) return;
            var walker = corridor != null ? corridor.Walker : null;
            if (walker == null) return;
            Vector3 local = transform.InverseTransformPoint(walker.transform.position);
            Vector3 delta = local - slitLocal;
            float along = Vector3.Dot(delta, outwardLocal);
            float lateral = Mathf.Abs(local.z - slitLocal.z);
            // Just past the screen plane, still inside the short corridor mouth.
            if (along > .2f && along < 1.8f && lateral < Mathf.Max(1.1f, slitWidth))
                Crossed();
        }
    }
}
