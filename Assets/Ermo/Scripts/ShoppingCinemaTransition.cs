using System.Collections;
using UnityEngine;

namespace Ermo
{
    // The corridor behind an anomalous screen. It starts the asynchronous load
    // of the next phase as soon as the player crosses the slit, shows progress
    // on the gate at the far end, and hands the already-loaded scene to
    // PhaseTransition when the player reaches the gate. There is no loading
    // screen: the destination is ready before the brief fade.
    public sealed class ShoppingCinemaTransition : MonoBehaviour
    {
        private ShoppingCorridorWorld corridor;
        private ShoppingCorridorSettings settings;
        private PhaseDestination destination;
        private Material gate;
        private Vector3 exitLocal;
        private Vector3 outwardLocal;
        private AsyncOperation load;
        private bool started;
        private bool exitReached;
        private bool ready;
        private bool activating;
        private float progress;
        private float elapsed;
        private readonly Color cold = new Color(.55f, .10f, .10f);
        private readonly Color warm = new Color(1f, .82f, .58f);

        public bool Started => started;
        public bool Ready => ready;
        public bool ExitReached => exitReached;
        public bool Activating => activating;
        public float Progress => progress;
        public PhaseDestination Destination => destination;
        public bool HasGate => gate != null;

        public void Initialize(ShoppingCorridorSettings config, Material gateMaterial,
            Vector3 exitPoint, Vector3 outward)
        {
            settings = config;
            gate = gateMaterial;
            exitLocal = exitPoint;
            outwardLocal = outward.normalized;
            PrepareDestination(config != null ? config.cinemaNextPhase : null);
        }

        public void Bind(ShoppingCorridorWorld world) => corridor = world;

        public void PrepareDestination(PhaseDestination next)
        {
            if (started) return;
            destination = next;
            exitReached = false;
            ready = false;
            progress = 0f;
            UpdateGate();
        }

        // Called by the room when the player crosses the anomalous slit.
        public void Begin()
        {
            if (started) return;
            started = true;
            StartCoroutine(PreloadRoutine());
        }

        private IEnumerator PreloadRoutine()
        {
            elapsed = 0f;
            if (destination == null || !destination.IsValid)
            {
                Debug.LogWarning("Cinema: a próxima fase não está configurada; o portal ficará fechado.");
                ready = true;
                progress = 1f;
                UpdateGate();
                yield break;
            }

            load = PhaseTransition.Preload(destination);
            if (load == null)
            {
                Debug.LogWarning("Cinema: não foi possível pré-carregar " + destination.scenePath + ".");
                ready = true;
                progress = 1f;
                UpdateGate();
                yield break;
            }

            float maxWait = settings != null ? Mathf.Max(1f, settings.cinemaPreloadSeconds) : 8f;
            const float held = .89f;
            while (load.progress < held && elapsed < maxWait)
            {
                elapsed += Time.unscaledDeltaTime;
                progress = Mathf.Clamp01(load.progress / held);
                UpdateGate();
                yield return null;
            }

            progress = 1f;
            ready = true;
            if (load.progress < held)
                Debug.LogWarning("Cinema: pré-carregamento excedeu " + maxWait.ToString("F1") +
                    "s; a cena será ativada mesmo assim.");
            UpdateGate();
            if (exitReached) Activate();
        }

        // Called by the end trigger (and by the Update fallback).
        public void AtExit()
        {
            if (!started) Begin();
            exitReached = true;
            if (ready) Activate();
        }

        private void Activate()
        {
            if (activating) return;
            activating = true;
            if (!PhaseTransition.ActivatePreloaded(load, destination, new Color(.02f, .015f, .02f)))
            {
                activating = false;
                if (!PhaseTransition.Busy)
                    PhaseTransition.Go(destination, new Color(.02f, .015f, .02f));
            }
        }

        private void Update()
        {
            if (!started) return;
            UpdateGate();
            if (!exitReached && PlayerReachedExit()) AtExit();
        }

        private bool PlayerReachedExit()
        {
            var walker = corridor != null ? corridor.Walker : null;
            if (walker == null) return false;
            Vector3 local = transform.InverseTransformPoint(walker.transform.position);
            Vector3 delta = local - exitLocal;
            float along = Vector3.Dot(delta, outwardLocal);
            float lateral = Mathf.Abs(local.z - exitLocal.z);
            return along > -.6f && lateral < 2.4f;
        }

        // The gate doubles as the preload indicator: noisy static while loading,
        // a clean warm image when the next phase is ready.
        private void UpdateGate()
        {
            if (gate == null) return;
            float p = ready ? 1f : Mathf.Clamp01(progress);
            gate.SetFloat("_Glitch", Mathf.Clamp01(1f - p));
            gate.SetFloat("_GlitchIntensity", .55f + (1f - p) * .75f);
            gate.SetFloat("_Brightness", .45f + p * .65f);
            gate.SetColor("_Tint", Color.Lerp(cold, warm, p));
            gate.SetFloat("_CrackReveal", 0f);
        }
    }
}
