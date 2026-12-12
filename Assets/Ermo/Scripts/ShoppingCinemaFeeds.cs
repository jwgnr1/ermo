using System.Collections.Generic;
using UnityEngine;

namespace Ermo
{
    // Builds the low-resolution stills shown on the cinema screen. Five
    // compositions (service corridor, shops, escalators, arcade and food court)
    // are painted once and shared by every room; the screen shader adds the
    // grain, scanlines, desaturation and the anomaly glitch. Nothing here draws
    // any lettering, so the scene stays free of text.
    //
    // settings.securityFeedTextures can replace the generated set with imported
    // images; it has to contain at least FeedCount entries to be accepted.
    public static class ShoppingCinemaFeeds
    {
        public const int FeedCount = 5;
        public const int FeedWidth = 320;
        public const int FeedHeight = 200;
        public const int PreviewWidth = 256;
        public const int PreviewHeight = 160;

        public static readonly string[] DesignNames =
        {
            "corredor", "lojas", "escadas rolantes", "fliperama", "praça de alimentação"
        };

        public static Texture2D[] Build(ShoppingCorridorSettings settings, List<UnityEngine.Object> owned)
        {
            if (settings != null && settings.securityFeedTextures != null)
            {
                var supplied = new List<Texture2D>();
                foreach (var texture in settings.securityFeedTextures)
                    if (texture != null) supplied.Add(texture);
                if (supplied.Count >= FeedCount) return supplied.ToArray();
            }

            int count = Mathf.Max(FeedCount, settings != null ? settings.securityFeedCount : FeedCount);
            var feeds = new Texture2D[count];
            for (int i = 0; i < count; i++)
            {
                feeds[i] = BuildFeed(i % FeedCount, i);
                if (owned != null) owned.Add(feeds[i]);
            }
            return feeds;
        }

        // A warm countryside still used by the transition gate: it materialises
        // from glitchy static into a clean image as the next phase preloads.
        public static Texture2D DestinationPreview(List<UnityEngine.Object> owned)
        {
            var canvas = new Painter(PreviewWidth, PreviewHeight, new Color32(18, 22, 28, 255));
            canvas.Gradient(0f, 0f, 1f, .62f, new Color32(54, 60, 68, 255), new Color32(214, 148, 98, 255));
            canvas.Gradient(0f, .62f, 1f, 1f, new Color32(226, 168, 116, 255), new Color32(124, 152, 168, 255));
            canvas.Disc(.72f, .60f, .060f, .090f, new Color32(255, 224, 168, 255));
            canvas.Disc(.72f, .60f, .095f, .142f, new Color32(220, 176, 126, 90));
            // Rolling hills, from dark and near to pale and far.
            canvas.Ellipse(.20f, .53f, .34f, .12f, new Color32(42, 62, 54, 255));
            canvas.Ellipse(.70f, .51f, .40f, .10f, new Color32(50, 72, 60, 255));
            canvas.Ellipse(.48f, .42f, .30f, .09f, new Color32(34, 50, 44, 255));
            // A pale road running to the horizon.
            canvas.Trapezoid(.46f, .06f, .54f, .06f, .50f, .46f, .52f, .46f, new Color32(132, 128, 112, 255));
            // Fence posts on the near hill.
            for (int i = 0; i < 7; i++)
            {
                float x = .08f + i * .13f;
                canvas.Rect(x, .40f, x + .006f, .47f, new Color32(28, 30, 28, 255));
            }
            canvas.Grain(new System.Random(1985), 10, 40);
            var texture = canvas.ToTexture("Cinema — prévia da próxima fase");
            if (owned != null) owned.Add(texture);
            return texture;
        }

        private static Texture2D BuildFeed(int design, int variant)
        {
            var rng = new System.Random(unchecked((int)WorldHash.Of("cinema-feed/" + design + "/" + variant)));
            var canvas = new Painter(FeedWidth, FeedHeight, new Color32(22, 24, 24, 255));
            switch (design)
            {
                case 0: PaintCorridor(canvas, rng); break;
                case 1: PaintShops(canvas, rng); break;
                case 2: PaintEscalators(canvas, rng); break;
                case 3: PaintArcade(canvas, rng); break;
                default: PaintFoodCourt(canvas, rng); break;
            }
            canvas.Vignette(.45f);
            canvas.Grain(rng, 12, 55);
            return canvas.ToTexture("Cinema — " + DesignNames[Mathf.Clamp(design, 0, DesignNames.Length - 1)] + " " + (variant + 1));
        }

        // ------------------------------------------------------------- paintings

        private static void PaintCorridor(Painter c, System.Random rng)
        {
            c.Fill(new Color32(42, 44, 42, 255));
            c.Gradient(0f, 0f, 1f, .46f, new Color32(34, 36, 34, 255), new Color32(58, 60, 56, 255));
            c.Gradient(0f, .52f, 1f, 1f, new Color32(46, 50, 48, 255), new Color32(28, 30, 30, 255));

            // Perspective lines from the frame corners to the vanishing point.
            c.Line(0f, 0f, .5f, .48f, new Color32(74, 78, 72, 255), 2);
            c.Line(1f, 0f, .5f, .48f, new Color32(74, 78, 72, 255), 2);
            c.Line(0f, 1f, .5f, .52f, new Color32(64, 68, 64, 255), 2);
            c.Line(1f, 1f, .5f, .52f, new Color32(64, 68, 64, 255), 2);

            // Receding ceiling light bars.
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float y = .56f + .38f * t;
                float half = .035f + .23f * t;
                c.Rect(.5f - half, y, .5f + half, y + .008f + .010f * t, new Color32(198, 196, 168, 255));
            }

            // Storefront bays on both sides.
            for (int i = 0; i < 4; i++)
            {
                float t = i / 4f;
                float inset = .035f + .16f * t;
                float height = .22f - .13f * t;
                float y = .28f + .08f * t;
                c.Frame(inset, y, inset + .09f + .05f * t, y + height, 2, new Color32(96, 106, 96, 255));
                c.Frame(1f - inset - .09f - .05f * t, y, 1f - inset, y + height, 2,
                    new Color32(96, 106, 96, 255));
                c.Rect(inset + .012f, y + .02f, inset + .078f + .05f * t, y + height - .02f,
                    new Color32(58, 70, 64, 255));
                c.Rect(1f - inset - .078f - .05f * t, y + .02f, 1f - inset - .012f, y + height - .02f,
                    new Color32(58, 70, 64, 255));
            }

            // A lone silhouette at the far end.
            c.Ellipse(.5f, .40f, .012f, .028f, new Color32(20, 22, 22, 255));
            c.Rect(.487f, .27f, .513f, .40f, new Color32(20, 22, 22, 255));
        }

        private static void PaintShops(Painter c, System.Random rng)
        {
            c.Fill(new Color32(36, 38, 38, 255));
            c.Gradient(0f, 0f, 1f, .24f, new Color32(48, 46, 42, 255), new Color32(60, 58, 52, 255));
            c.Gradient(0f, .24f, 1f, 1f, new Color32(40, 44, 44, 255), new Color32(24, 26, 28, 255));

            float[] left = { .05f, .37f, .69f };
            float[] right = { .29f, .61f, .93f };
            for (int i = 0; i < 3; i++)
            {
                float x0 = left[i], x1 = right[i];
                c.Frame(x0, .20f, x1, .78f, 3, new Color32(120, 112, 96, 255));
                c.Rect(x0 + .012f, .22f, x1 - .012f, .76f, new Color32(44, 52, 52, 255));
                // Awning stripes over the window.
                for (int stripe = 0; stripe < 8; stripe++)
                {
                    float sx0 = Mathf.Lerp(x0, x1, stripe / 8f);
                    float sx1 = Mathf.Lerp(x0, x1, (stripe + 1) / 8f);
                    Color32 tone = stripe % 2 == 0
                        ? new Color32(150, 82, 70, 255)
                        : new Color32(186, 174, 142, 255);
                    c.Rect(sx0, .72f, sx1, .79f, tone);
                }
                // Two mannequins and a low display.
                Mannequin(c, x0 + (x1 - x0) * .28f, .40f);
                Mannequin(c, x0 + (x1 - x0) * .70f, .36f);
                c.Rect(x0 + .02f, .22f, x1 - .02f, .29f, new Color32(64, 58, 50, 255));
                c.Rect(x0 + (x1 - x0) * .42f, .30f, x0 + (x1 - x0) * .58f, .46f,
                    new Color32(98, 88, 74, 255));
            }
        }

        private static void Mannequin(Painter c, float x, float bottom)
        {
            c.Ellipse(x, bottom + .17f, .014f, .018f, new Color32(116, 120, 112, 255));
            c.Rect(x - .018f, bottom + .02f, x + .018f, bottom + .15f, new Color32(108, 114, 108, 255));
            c.Rect(x - .028f, bottom, x + .028f, bottom + .026f, new Color32(78, 82, 78, 255));
        }

        private static void PaintEscalators(Painter c, System.Random rng)
        {
            c.Fill(new Color32(28, 30, 32, 255));
            c.Gradient(0f, 0f, 1f, .30f, new Color32(40, 42, 42, 255), new Color32(58, 60, 58, 255));
            c.Gradient(0f, .30f, 1f, 1f, new Color32(34, 36, 40, 255), new Color32(18, 20, 24, 255));

            // Two ramps criss-crossing the atrium.
            Escalator(c, .08f, .04f, .58f, .96f, new Color32(66, 72, 70, 255), new Color32(148, 164, 150, 255));
            Escalator(c, .92f, .04f, .42f, .96f, new Color32(58, 64, 68, 255), new Color32(138, 146, 168, 255));

            // Neon rails above the landing.
            c.Line(.10f, .88f, .92f, .88f, new Color32(176, 96, 120, 255), 2);
            c.Line(.10f, .90f, .92f, .90f, new Color32(96, 170, 172, 255), 1);
            // Floor reflection.
            c.Rect(0f, 0f, 1f, .04f, new Color32(22, 24, 26, 255));
        }

        private static void Escalator(Painter c, float x0, float y0, float x1, float y1, Color32 body, Color32 rail)
        {
            c.Line(x0, y0, x1, y1, body, 34);
            c.Line(x0 - .015f, y0, x1 - .015f, y1, rail, 3);
            c.Line(x0 + .015f, y0, x1 + .015f, y1, new Color32(110, 116, 108, 255), 3);
            // Step stripes along the ramp.
            for (int i = 1; i < 18; i++)
            {
                float t = i / 18f;
                float x = Mathf.Lerp(x0, x1, t);
                float y = Mathf.Lerp(y0, y1, t);
                c.Line(x - .030f, y, x + .030f, y, new Color32(34, 38, 36, 255), 2);
            }
        }

        private static void PaintArcade(Painter c, System.Random rng)
        {
            c.Fill(new Color32(20, 20, 26, 255));
            c.Gradient(0f, 0f, 1f, .30f, new Color32(28, 26, 34, 255), new Color32(40, 34, 46, 255));

            // Neon carpet dots.
            for (int i = 0; i < 90; i++)
            {
                float x = (float)rng.NextDouble();
                float y = (float)rng.NextDouble() * .26f;
                Color32 dot = rng.Next(2) == 0
                    ? new Color32(96, 70, 110, 255)
                    : new Color32(60, 92, 96, 255);
                c.Rect(x, y, x + .006f, y + .012f, dot);
            }

            float[] left = { .07f, .28f, .63f, .84f };
            Color32[] glow =
            {
                new Color32(88, 196, 190, 255), new Color32(196, 92, 132, 255),
                new Color32(206, 190, 88, 255), new Color32(110, 148, 210, 255)
            };
            for (int i = 0; i < left.Length; i++)
            {
                float x0 = left[i], x1 = x0 + .115f;
                c.Rect(x0, .14f, x1, .79f, new Color32(30, 28, 34, 255));
                c.Frame(x0, .14f, x1, .79f, 2, new Color32(66, 62, 74, 255));
                c.Rect(x0 + .012f, .55f, x1 - .012f, .74f, glow[i]);
                c.Rect(x0 + .006f, .47f, x1 - .006f, .53f, new Color32(42, 40, 48, 255));
                c.Rect(x0 + .022f, .42f, x0 + .042f, .45f, new Color32(180, 170, 148, 255));
                c.Rect(x0 + .060f, .42f, x0 + .090f, .45f, new Color32(150, 90, 80, 255));
                // Screen glow bleeding onto the floor.
                c.Rect(x0 - .012f, .11f, x1 + .012f, .16f, new Color32(44, 60, 62, 255));
            }
            // Black-light tube across the ceiling.
            c.Rect(0f, .88f, 1f, .92f, new Color32(78, 66, 102, 255));
            c.Rect(0f, .905f, 1f, .918f, new Color32(150, 120, 190, 255));
        }

        private static void PaintFoodCourt(Painter c, System.Random rng)
        {
            c.Fill(new Color32(40, 34, 30, 255));
            c.Gradient(0f, 0f, 1f, .24f, new Color32(58, 44, 34, 255), new Color32(72, 56, 42, 255));
            c.Gradient(0f, .24f, 1f, 1f, new Color32(44, 38, 34, 255), new Color32(26, 24, 24, 255));

            // Counter along the back with a lit edge.
            c.Rect(.04f, .44f, .96f, .66f, new Color32(70, 54, 42, 255));
            c.Rect(.04f, .64f, .96f, .67f, new Color32(188, 156, 96, 255));
            c.Rect(.04f, .44f, .96f, .47f, new Color32(96, 78, 58, 255));
            for (int i = 0; i < 4; i++)
                c.Rect(.10f + i * .22f, .50f, .18f + i * .22f, .60f, new Color32(54, 44, 36, 255));

            // Hanging lamps.
            for (int i = 0; i < 3; i++)
            {
                float x = .20f + i * .30f;
                c.Rect(x - .002f, .74f, x + .002f, .88f, new Color32(40, 36, 32, 255));
                c.Ellipse(x, .73f, .030f, .018f, new Color32(222, 186, 118, 255));
                c.Disc(x, .73f, .045f, .030f, new Color32(110, 88, 52, 70));
            }

            // Checker-topped tables and chairs in the foreground.
            for (int i = 0; i < 3; i++)
            {
                float cx = .18f + i * .32f;
                c.Rect(cx - .09f, .12f, cx + .09f, .24f, new Color32(58, 48, 40, 255));
                for (int row = 0; row < 2; row++)
                    for (int column = 0; column < 4; column++)
                        c.Rect(cx - .09f + column * .045f, .12f + row * .06f,
                            cx - .09f + (column + 1) * .045f, .12f + (row + 1) * .06f,
                            (row + column) % 2 == 0
                                ? new Color32(206, 198, 168, 255)
                                : new Color32(132, 54, 48, 255));
                c.Rect(cx - .004f, .02f, cx + .004f, .12f, new Color32(42, 36, 32, 255));
                c.Rect(cx - .07f, .02f, cx - .05f, .07f, new Color32(54, 44, 38, 255));
                c.Rect(cx + .05f, .02f, cx + .07f, .07f, new Color32(54, 44, 38, 255));
            }
        }

        // ------------------------------------------------------------- painter

        private sealed class Painter
        {
            private readonly int width;
            private readonly int height;
            private readonly Color32[] pixels;

            public Painter(int width, int height, Color32 background)
            {
                this.width = width;
                this.height = height;
                pixels = new Color32[width * height];
                Fill(background);
            }

            public void Fill(Color32 color)
            {
                for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            }

            public void Gradient(float x0, float y0, float x1, float y1, Color32 bottom, Color32 top)
            {
                int px0 = ToX(x0), px1 = ToX(x1), py0 = ToY(y0), py1 = ToY(y1);
                for (int y = py0; y < py1; y++)
                {
                    float t = py1 <= py0 ? 0f : (y - py0) / (float)(py1 - py0);
                    Color32 tone = Lerp(bottom, top, t);
                    for (int x = px0; x < px1; x++) pixels[y * width + x] = tone;
                }
            }

            public void Rect(float x0, float y0, float x1, float y1, Color32 color)
            {
                int px0 = ToX(Mathf.Min(x0, x1)), px1 = ToX(Mathf.Max(x0, x1));
                int py0 = ToY(Mathf.Min(y0, y1)), py1 = ToY(Mathf.Max(y0, y1));
                for (int y = py0; y < py1; y++)
                    for (int x = px0; x < px1; x++) pixels[y * width + x] = color;
            }

            public void Frame(float x0, float y0, float x1, float y1, int thickness, Color32 color)
            {
                Rect(x0, y0, x1, y0 + thickness / (float)height, color);
                Rect(x0, y1 - thickness / (float)height, x1, y1, color);
                Rect(x0, y0, x0 + thickness / (float)width, y1, color);
                Rect(x1 - thickness / (float)width, y0, x1, y1, color);
            }

            public void Line(float ax, float ay, float bx, float by, Color32 color, int thickness)
            {
                float dx = bx - ax, dy = by - ay;
                int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx) * width,
                    Mathf.Abs(dy) * height)));
                float radius = Mathf.Max(.5f, thickness * .5f) / width;
                float radiusY = Mathf.Max(.5f, thickness * .5f) / height;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Rect(ax + dx * t - radius, ay + dy * t - radiusY,
                        ax + dx * t + radius, ay + dy * t + radiusY, color);
                }
            }

            public void Disc(float cx, float cy, float rx, float ry, Color32 color)
                => Ellipse(cx, cy, rx, ry, color);

            public void Ellipse(float cx, float cy, float rx, float ry, Color32 color)
            {
                int px0 = ToX(cx - rx), px1 = ToX(cx + rx);
                int py0 = ToY(cy - ry), py1 = ToY(cy + ry);
                for (int y = py0; y < py1; y++)
                {
                    float ny = (y / (float)height - cy) / Mathf.Max(.0001f, ry);
                    for (int x = px0; x < px1; x++)
                    {
                        float nx = (x / (float)width - cx) / Mathf.Max(.0001f, rx);
                        if (nx * nx + ny * ny <= 1f) pixels[y * width + x] = color;
                    }
                }
            }

            public void Trapezoid(float ax, float ay, float bx, float by,
                float cx, float cy, float dx, float dy, Color32 color)
            {
                for (int y = 0; y < height; y++)
                {
                    float ny = (y + .5f) / height;
                    float t = Mathf.InverseLerp(ay, cy, ny);
                    if (t < 0f || t > 1f) continue;
                    float left = Mathf.Lerp(ax, cx, t);
                    float right = Mathf.Lerp(bx, dx, t);
                    int px0 = ToX(Mathf.Min(left, right)), px1 = ToX(Mathf.Max(left, right));
                    for (int x = px0; x < px1; x++) pixels[y * width + x] = color;
                }
            }

            public void Vignette(float strength)
            {
                for (int y = 0; y < height; y++)
                {
                    float ny = (y + .5f) / height - .5f;
                    for (int x = 0; x < width; x++)
                    {
                        float nx = (x + .5f) / width - .5f;
                        float shade = 1f - strength * (nx * nx + ny * ny) * 1.8f;
                        pixels[y * width + x] = Scale(pixels[y * width + x], Mathf.Clamp01(shade));
                    }
                }
            }

            public void Grain(System.Random rng, int amount, int percent)
            {
                for (int i = 0; i < pixels.Length; i++)
                {
                    if (rng.Next(100) >= percent) continue;
                    int delta = rng.Next(-amount, amount + 1);
                    var color = pixels[i];
                    pixels[i] = new Color32(Clamp(color.r + delta), Clamp(color.g + delta),
                        Clamp(color.b + delta), 255);
                }
            }

            public Texture2D ToTexture(string name)
            {
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false)
                {
                    name = name,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                return texture;
            }

            private int ToX(float value) => Mathf.Clamp(Mathf.RoundToInt(value * width), 0, width);
            private int ToY(float value) => Mathf.Clamp(Mathf.RoundToInt(value * height), 0, height);

            private static Color32 Lerp(Color32 a, Color32 b, float t) => new Color32(
                Clamp(Mathf.RoundToInt(Mathf.Lerp(a.r, b.r, t))),
                Clamp(Mathf.RoundToInt(Mathf.Lerp(a.g, b.g, t))),
                Clamp(Mathf.RoundToInt(Mathf.Lerp(a.b, b.b, t))), 255);

            private static Color32 Scale(Color32 color, float factor) => new Color32(
                Clamp(Mathf.RoundToInt(color.r * factor)),
                Clamp(Mathf.RoundToInt(color.g * factor)),
                Clamp(Mathf.RoundToInt(color.b * factor)), 255);

            private static byte Clamp(int value) => (byte)Mathf.Clamp(value, 0, 255);
        }
    }
}
