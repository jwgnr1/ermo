using UnityEngine;

namespace Ermo
{
    // Presentation only: drives the security feed, the anomaly glitch and the
    // distance-faded crack on one cinema screen. The room decides whether the
    // screen is normal or anomalous; this component just shows it.
    public sealed class ShoppingCinemaScreen : MonoBehaviour
    {
        private ShoppingCorridorWorld corridor;
        private ShoppingCorridorSettings settings;
        private Material material;
        private Texture2D[] feeds;
        private bool anomaly;
        private int feedIndex;
        private float crackReveal;
        private float baseGlitch;
        private float seedValue;

        public bool IsAnomaly => anomaly;
        public int FeedIndex => feedIndex;
        public Material Material => material;
        public float CrackReveal => crackReveal;
        public Vector3 ScreenPoint => transform.position;
        public Vector3 ScreenNormal => transform.right;

        public void Initialize(ShoppingCorridorWorld world, ShoppingCorridorSettings config,
            Material screenMaterial, Texture2D[] feedTextures)
        {
            corridor = world;
            settings = config;
            material = screenMaterial;
            feeds = feedTextures;
            ApplyCrackSize();
        }

        public void Bind(ShoppingCorridorWorld world) => corridor = world;

        // Called by ShoppingCinemaRoom whenever its door is resolved. Both rooms
        // share the same shader; normal rooms simply leave glitch at zero.
        public void Configure(bool isAnomaly, int feed, float seed)
        {
            anomaly = isAnomaly;
            feedIndex = feeds != null && feeds.Length > 0 ? Mathf.Abs(feed) % feeds.Length : 0;
            seedValue = seed;
            baseGlitch = settings != null ? Mathf.Max(0f, settings.cinemaGlitchIntensity) : 1f;
            crackReveal = 0f;
            if (material == null) return;
            if (feeds != null && feeds.Length > 0) material.SetTexture("_MainTex", feeds[feedIndex]);
            material.SetFloat("_Glitch", anomaly ? 1f : 0f);
            material.SetFloat("_GlitchIntensity", anomaly ? baseGlitch : 0f);
            material.SetFloat("_Seed", seedValue);
            material.SetFloat("_CrackReveal", 0f);
            ApplyCrackSize();
        }

        // Screen size is a runtime cube scale, so the crack is expressed as a
        // fraction of the actual screen in UV space.
        private void ApplyCrackSize()
        {
            if (material == null) return;
            float screenWidth = Mathf.Max(.1f, transform.lossyScale.z);
            float screenHeight = Mathf.Max(.1f, transform.lossyScale.y);
            float crackWidth = settings != null ? settings.cinemaCrackWidth : .62f;
            float crackHeight = settings != null ? settings.cinemaCrackHeight : 2f;
            float widthFraction = Mathf.Clamp(crackWidth / screenWidth, .005f, .8f);
            float heightFraction = Mathf.Clamp(crackHeight / screenHeight, .05f, .98f);
            material.SetVector("_CrackSize", new Vector4(widthFraction, heightFraction, 0f, 0f));
            // Anchor the tear to the bottom of the screen, where the physical
            // opening is, so the visible hole and the walkable gap line up.
            material.SetVector("_CrackCenter", new Vector4(.5f, heightFraction * .5f, 0f, 0f));
        }

        private void Update() => Refresh();

        // Public so the batch validation can sample the reveal without waiting a
        // frame after teleporting the walker.
        public void Refresh()
        {
            if (material == null) return;
            float visible = settings != null ? Mathf.Max(.1f, settings.cinemaCrackVisibleDistance) : 4.5f;
            float distance = DistanceToPlayer();
            float near = visible * .3f;
            float reveal = anomaly
                ? Mathf.Clamp01(1f - (distance - near) / Mathf.Max(.01f, visible - near))
                : 0f;
            crackReveal = reveal;
            material.SetFloat("_CrackReveal", reveal);
            if (anomaly)
                material.SetFloat("_GlitchIntensity", baseGlitch * (.85f + reveal * .85f));
        }

        public float DistanceToPlayer()
        {
            var walker = corridor != null ? corridor.Walker : null;
            if (walker == null) return 999f;
            return Vector3.Distance(walker.transform.position, transform.position);
        }
    }
}
