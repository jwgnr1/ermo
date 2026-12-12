using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ermo
{
    // The mall's hum, escalator, arcade bleeps, food-court murmur and footsteps
    // are synthesised when the scene loads. The background song is the only
    // imported audio asset; it plays like a distant mall radio speaker, mono,
    // quiet and low-pass filtered.
    public sealed class ShoppingAudio : MonoBehaviour
    {
        // The imported radio bed sits well below the old synthetic muzak so it
        // reads as speakers far away in the concourse.
        public const float RadioLevel = .16f;

        public AudioSource Muzak { get; private set; }
        public AudioSource Footsteps { get; private set; }
        public float Volume
        {
            get => volume;
            set { volume = Mathf.Clamp01(value); ApplyVolume(); }
        }

        private const float Tau = Mathf.PI * 2f;
        private const int Rate = 22050;
        private readonly List<AudioClip> clips = new List<AudioClip>();
        private readonly List<(AudioSource source, float level)> beds = new List<(AudioSource, float)>();
        private readonly StepCadence cadence = new StepCadence();
        private FirstPersonWalker walker;
        private AudioClip footstep;
        private System.Random variation;
        private Vector3 previousPosition;
        private bool leftFoot;
        private float volume = .7f;

        public void Initialize(FirstPersonWalker player, float masterVolume, ShoppingLayout layout)
        {
            walker = player;
            volume = Mathf.Clamp01(masterVolume);
            variation = new System.Random(1985);
            previousPosition = player != null ? player.transform.position : transform.position;

            // Prefer the imported song; the synthesised loop is only a fallback
            // for builds where the resource was stripped.
            var radio = Resources.Load<AudioClip>("Ermo/ShoppingRadio");
            var muzak = radio != null ? radio : Register(CreateMuzak());
            var hum = Register(CreateEscalatorHum());
            var arcade = Register(CreateArcade());
            var murmur = Register(CreateFoodCourt());
            var room = Register(CreateRoomTone());
            footstep = Register(CreateFootstep());

            Muzak = Bed("Rádio do shopping", muzak, Vector3.zero, false, RadioLevel, 0f, 0f, 1000f);
            Bed("Ar condicionado", room, Vector3.zero, false, .16f, 0f, 0f, 620f);
            if (layout != null)
            {
                for (int i = 0; i < layout.escalators.Count; i++)
                {
                    var escalator = layout.escalators[i];
                    var midpoint = transform.TransformPoint((escalator.lower + escalator.upper) * .5f);
                    Bed("Escada rolante " + (i + 1), hum, midpoint, true, .34f, 2.5f, 10f, 0f);
                }
            }
            Bed("Fliperama", arcade, new Vector3(0f, 2.4f, 36f), true, .34f, 3f, 22f, 0f);
            Bed("Praça de alimentação", murmur, new Vector3(0f, 6.4f, 37f), true, .26f, 3f, 17f, 0f);

            var steps = new GameObject("Footsteps");
            steps.transform.SetParent(transform, false);
            Footsteps = steps.AddComponent<AudioSource>();
            Footsteps.playOnAwake = false;
            Footsteps.loop = false;
            Footsteps.spatialBlend = 0f;
            Footsteps.dopplerLevel = 0f;
        }

        private void LateUpdate()
        {
            if (walker == null || Footsteps == null || footstep == null) return;
            Vector3 position = walker.transform.position;
            Vector3 delta = position - previousPosition;
            previousPosition = position;
            float distance = new Vector2(delta.x, delta.z).magnitude;
            if (walker.MenuOpen && Footsteps.isPlaying) Footsteps.Stop();
            if (!cadence.Advance(distance, walker.Grounded, walker.MenuOpen, walker.IsRunning)) return;
            leftFoot = !leftFoot;
            Footsteps.panStereo = leftFoot ? -.06f : .06f;
            Footsteps.pitch = .93f + (float)variation.NextDouble() * .13f + (walker.IsRunning ? .05f : 0f);
            Footsteps.PlayOneShot(footstep, volume * (walker.IsRunning ? .55f : .40f));
        }

        private AudioSource Bed(string name, AudioClip clip, Vector3 position, bool spatial, float level,
            float minDistance, float maxDistance, float lowpass)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.clip = clip;
            source.spatialBlend = spatial ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = Mathf.Max(.1f, minDistance);
            source.maxDistance = Mathf.Max(minDistance + 1f, maxDistance);
            source.dopplerLevel = 0f;
            if (lowpass > 0f)
            {
                var filter = go.AddComponent<AudioLowPassFilter>();
                filter.cutoffFrequency = lowpass;
                filter.lowpassResonanceQ = .8f;
            }
            beds.Add((source, level));
            source.volume = level * volume;
            if (clip != null) source.Play();
            return source;
        }

        private void ApplyVolume()
        {
            foreach (var bed in beds)
                if (bed.source != null) bed.source.volume = bed.level * volume;
        }

        private AudioClip Register(AudioClip clip)
        {
            if (clip != null) clips.Add(clip);
            return clip;
        }

        private void OnDestroy()
        {
            foreach (var clip in clips)
                if (clip != null) Destroy(clip);
            clips.Clear();
            beds.Clear();
        }

        // ---------------------------------------------------------------- synthesis

        private static AudioClip Create(string name, float[] source, float fade, float gain)
        {
            var data = Loopify(source, Rate, fade);
            for (int i = 0; i < data.Length; i++)
                data[i] = (float)Math.Tanh(data[i] * gain);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Crossfades the tail into the head so the loop point has no click.
        private static float[] Loopify(float[] source, int rate, float fade)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(fade * rate), 1, source.Length / 4);
            var data = new float[source.Length - n];
            for (int i = n; i < data.Length; i++) data[i] = source[i];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                data[i] = source[source.Length - n + i] * (1f - t) + source[i] * t;
            }
            return data;
        }

        // Slow four-chord loop: Am / F / C / Am through a department-store speaker.
        private static float[] MuzakSamples()
        {
            const float seconds = 16f;
            var data = new float[Mathf.RoundToInt(Rate * seconds)];
            float[][] chords =
            {
                new[] { 220f, 261.63f, 329.63f },
                new[] { 174.61f, 220f, 261.63f },
                new[] { 261.63f, 329.63f, 392f },
                new[] { 220f, 261.63f, 329.63f }
            };
            float[] melody =
            {
                440f, 523.25f, 659.25f, 523.25f, 392f, 440f, 329.63f, 392f,
                440f, 659.25f, 783.99f, 659.25f, 523.25f, 440f, 392f, 329.63f
            };
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                int bar = Mathf.FloorToInt(t / 4f) & 3;
                float local = t - bar * 4f;
                float envelope = Mathf.Clamp01(local / .35f) * Mathf.Clamp01((4f - local) / .6f);
                var chord = chords[bar];
                float pad = 0f;
                for (int c = 0; c < chord.Length; c++)
                {
                    float f = chord[c];
                    pad += Mathf.Sin(Tau * f * t + c * .55f) * (c == 0 ? .55f : .36f);
                    pad += Mathf.Sin(Tau * f * 2f * t) * .07f;
                }
                float bass = Mathf.Sin(Tau * chord[0] * .5f * t) * .30f;
                int slot = Mathf.FloorToInt(t / .5f) % melody.Length;
                float noteTime = t - Mathf.Floor(t / .5f) * .5f;
                float noteEnvelope = Mathf.Exp(-noteTime * 3.1f) * Mathf.Clamp01(noteTime * 40f);
                float note = Mathf.Sin(Tau * melody[slot] * t * (1f + .0022f * Mathf.Sin(Tau * 5.1f * t)))
                    * noteEnvelope * .17f;
                data[i] = pad * envelope * .20f + bass * envelope * .45f + note;
            }
            return data;
        }

        private static float[] EscalatorSamples()
        {
            const float seconds = 6f;
            var data = new float[Mathf.RoundToInt(Rate * seconds)];
            var rng = new System.Random(1985);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * .05f;
                float tremolo = .82f + .18f * Mathf.Sin(Tau * .55f * t);
                float hum = Mathf.Sin(Tau * 54f * t) * .40f
                    + Mathf.Sin(Tau * 108f * t) * .15f
                    + Mathf.Sin(Tau * 162f * t) * .06f;
                data[i] = hum * tremolo + low * .9f;
            }
            return data;
        }

        private static float[] ArcadeSamples()
        {
            const float seconds = 12f;
            var data = new float[Mathf.RoundToInt(Rate * seconds)];
            var rng = new System.Random(13);
            var starts = new List<float>();
            var lengths = new List<float>();
            var frequencies = new List<float>();
            float cursor = .18f;
            while (cursor < seconds - .5f)
            {
                starts.Add(cursor);
                lengths.Add(.05f + (float)rng.NextDouble() * .10f);
                frequencies.Add(196f * Mathf.Pow(2f, rng.Next(19) / 12f));
                cursor += .14f + (float)rng.NextDouble() * .75f;
            }
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float value = Mathf.Sin(Tau * 59f * t) * .09f + Mathf.Sin(Tau * 118f * t) * .03f;
                for (int e = 0; e < starts.Count; e++)
                {
                    float local = t - starts[e];
                    if (local < 0f || local >= lengths[e]) continue;
                    float envelope = Mathf.Exp(-local * 26f);
                    value += Mathf.Sign(Mathf.Sin(Tau * frequencies[e] * t)) * envelope * .20f;
                }
                data[i] = value;
            }
            return data;
        }

        private static float[] FoodCourtSamples()
        {
            const float seconds = 10f;
            var data = new float[Mathf.RoundToInt(Rate * seconds)];
            var rng = new System.Random(85);
            var clinkStart = new List<float>();
            var clinkFrequency = new List<float>();
            for (int e = 0; e < 7; e++)
            {
                clinkStart.Add(.4f + (float)rng.NextDouble() * (seconds - 1.2f));
                clinkFrequency.Add(1500f + (float)rng.NextDouble() * 1900f);
            }
            float low = 0f, slower = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * .10f;
                slower += (low - slower) * .02f;
                float murmur = slower * 1.8f * (.72f + .28f * Mathf.Sin(Tau * .13f * t + 1.4f));
                for (int e = 0; e < clinkStart.Count; e++)
                {
                    float local = t - clinkStart[e];
                    if (local < 0f || local >= .45f) continue;
                    murmur += Mathf.Sin(Tau * clinkFrequency[e] * local) * Mathf.Exp(-local * 24f) * .09f;
                }
                data[i] = murmur;
            }
            return data;
        }

        private static float[] RoomToneSamples()
        {
            const float seconds = 8f;
            var data = new float[Mathf.RoundToInt(Rate * seconds)];
            var rng = new System.Random(1985);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * .02f;
                data[i] = low * 2.4f + Mathf.Sin(Tau * 50f * t) * .05f
                    + Mathf.Sin(Tau * 100f * t) * .02f;
            }
            return data;
        }

        private static float[] FootstepSamples()
        {
            const float seconds = .18f;
            var data = new float[Mathf.RoundToInt(Rate * seconds)];
            var rng = new System.Random(1985);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * .16f;
                float envelope = Mathf.Exp(-t * 30f);
                float thud = Mathf.Sin(Tau * 74f * t) * Mathf.Exp(-t * 26f) * .55f;
                data[i] = (white * .30f + low * 1.5f) * envelope + thud;
            }
            return data;
        }

        private static AudioClip CreateMuzak() => Create("Muzak do shopping", MuzakSamples(), .8f, 1.35f);
        private static AudioClip CreateEscalatorHum() => Create("Escada rolante", EscalatorSamples(), .5f, 1.6f);
        private static AudioClip CreateArcade() => Create("Fliperama", ArcadeSamples(), .5f, 1.5f);
        private static AudioClip CreateFoodCourt() => Create("Praça de alimentação", FoodCourtSamples(), .6f, 1.5f);
        private static AudioClip CreateRoomTone() => Create("Ar condicionado", RoomToneSamples(), .6f, 1.2f);
        private static AudioClip CreateFootstep() => Create("Passo no shopping", FootstepSamples(), 0f, 1.4f);
    }
}
