using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Procedurally paints every piece of pixel art the game needs (backgrounds,
    /// ground, coins, stump, UI panels and icons) and writes them as PNG files.
    /// Pixel art is drawn at a small resolution and imported with Point filtering,
    /// so it stays crisp at any screen size.
    /// </summary>
    public static class ArtGenerator
    {
        // ------------------------------------------------------------ Palette
        private static readonly Color32 Transparent = new Color32(0, 0, 0, 0);
        private static readonly Color32 Gold = Rgb(255, 200, 61);
        private static readonly Color32 GoldLight = Rgb(255, 243, 176);
        private static readonly Color32 GoldDark = Rgb(227, 155, 30);
        private static readonly Color32 GoldOutline = Rgb(154, 101, 18);

        private static Color32 Rgb(int r, int g, int b, int a = 255)
        {
            return new Color32((byte)r, (byte)g, (byte)b, (byte)a);
        }

        private static Color32 WithAlpha(Color32 c, byte a)
        {
            return new Color32(c.r, c.g, c.b, a);
        }

        private static Color32 Mix(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.r, b.r, t)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.g, b.g, t)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.b, b.b, t)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.a, b.a, t)));
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // -------------------------------------------------------------- Entry

        public static void GenerateAll()
        {
            Directory.CreateDirectory(SetupPaths.Absolute(SetupPaths.BackgroundFolder));
            Directory.CreateDirectory(SetupPaths.Absolute(SetupPaths.CoinsFolder));
            Directory.CreateDirectory(SetupPaths.Absolute(SetupPaths.GroundFolder));
            Directory.CreateDirectory(SetupPaths.Absolute(SetupPaths.ObstaclesFolder));
            Directory.CreateDirectory(SetupPaths.Absolute(SetupPaths.UISpritesFolder));

            GenerateSky();
            GenerateMountains();
            GenerateClouds();
            GenerateTrees();
            GenerateGroundTile();
            GenerateCoinFrames();
            GenerateTreeStump();
            GenerateParticleDot();
            GeneratePanelAndButton();
            GenerateIcons();

            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------ Background

        private static void GenerateSky()
        {
            // 512 x 288 px at 16 PPU = 32 x 18 world units. In the scene the image is
            // centred on the camera (y = 2), so the ground line (y = 0) is row 112 and
            // the top of the camera view (y = 7) is row 224. The gradient is mapped to
            // that visible window, with warm fill below the ground line as a safety net.
            const int w = 512, h = 288;
            const int groundRow = 112;
            const int topRow = 224;

            Canvas2D canvas = new Canvas2D(w, h);

            Color32 top = Rgb(22, 16, 62);
            Color32 upperMid = Rgb(78, 42, 130);
            Color32 lowerMid = Rgb(214, 92, 112);
            Color32 horizon = Rgb(255, 156, 106);
            Color32 horizonGlow = Rgb(255, 196, 126);

            for (int y = 0; y < h; y++)
            {
                float v = Mathf.Clamp01((y - groundRow) / (float)(topRow - groundRow));
                float q = Mathf.Floor(v * 36f) / 36f;

                Color32 col;
                if (q > 0.55f) col = Mix(upperMid, top, Smooth((q - 0.55f) / 0.45f));
                else if (q > 0.22f) col = Mix(lowerMid, upperMid, Smooth((q - 0.22f) / 0.33f));
                else col = Mix(horizon, lowerMid, Smooth(q / 0.22f));

                if (y < groundRow) col = Mix(horizonGlow, horizon, Mathf.Clamp01(y / (float)groundRow));

                for (int x = 0; x < w; x++) canvas.Set(x, y, col);
            }

            // Sun in the upper-right of the visible window with a soft stepped glow.
            // (Visible columns are roughly 114..398 and rows 112..224.)
            const int sunX = 338, sunY = 168;
            for (int r = 72; r >= 34; r -= 3)
            {
                float a = Mathf.Lerp(0.015f, 0.14f, 1f - (r - 34) / 38f);
                canvas.FillEllipseBlend(sunX, sunY, r, r, Rgb(255, 208, 130, (byte)(a * 255)));
            }

            // Stars in the upper sky, kept away from the sun so no dotted halo forms.
            System.Random rng = new System.Random(1337);
            for (int i = 0; i < 130; i++)
            {
                int x = rng.Next(3, w - 4);
                int y = rng.Next(172, 224);
                if (Mathf.Abs(x - sunX) < 50 && Mathf.Abs(y - sunY) < 42) continue;

                byte alpha = (byte)rng.Next(90, 230);
                canvas.Set(x, y, Rgb(255, 250, 235, alpha));
                if (rng.NextDouble() < 0.3)
                {
                    canvas.Set(x + 1, y, Rgb(255, 250, 235, (byte)(alpha * 0.55f)));
                }
            }

            canvas.FillEllipse(sunX, sunY, 26, 26, Rgb(255, 206, 120));
            canvas.FillEllipse(sunX, sunY, 22, 22, Rgb(255, 228, 160));
            canvas.FillEllipse(sunX - 2, sunY + 2, 16, 16, Rgb(255, 243, 200));
            canvas.FillEllipse(sunX - 8, sunY + 9, 6, 5, Rgb(255, 253, 232));

            canvas.Save(SetupPaths.SkyPath);
            // Centre pivot: the scene places the sky at the camera's (1, 2) centre.
            SpriteImportSettings.ConfigureSprite(SetupPaths.SkyPath, 16f, new Vector2(0.5f, 0.5f));
        }

        private static void GenerateMountains()
        {
            const int w = 512, h = 160;
            Canvas2D canvas = new Canvas2D(w, h);

            Color32 farBase = Rgb(58, 37, 102);
            Color32 farTop = Rgb(118, 92, 176);
            Color32 snow = Rgb(224, 208, 250);
            Color32 nearBase = Rgb(36, 21, 69);
            Color32 nearTop = Rgb(72, 47, 120);

            // Far ridge: periodic sines keep the left and right edges identical.
            for (int x = 0; x < w; x++)
            {
                float a = (x / (float)w) * Mathf.PI * 2f;
                float ridge = 56f
                    + 22f * Mathf.Sin(a * 1f + 0.6f)
                    + 11f * Mathf.Sin(a * 3f + 2.2f)
                    + 5f * Mathf.Sin(a * 7f + 0.4f)
                    + 2f * Mathf.Sin(a * 13f + 1.1f);

                int topY = Mathf.FloorToInt(ridge);
                bool snowy = ridge > 76f;

                for (int y = 0; y <= topY; y++)
                {
                    float depth = (ridge - y);
                    Color32 col = Mix(farTop, farBase, Mathf.Clamp01(depth / 34f));
                    if (snowy && depth < 4f) col = Mix(snow, farTop, depth / 4f);
                    canvas.Set(x, y, col);
                }
            }

            // Near ridge covers the bottom of the far one for depth.
            for (int x = 0; x < w; x++)
            {
                float a = (x / (float)w) * Mathf.PI * 2f;
                float ridge = 34f
                    + 16f * Mathf.Sin(a * 2f + 1.3f)
                    + 8f * Mathf.Sin(a * 5f + 0.2f)
                    + 4f * Mathf.Sin(a * 11f + 2.0f);

                int topY = Mathf.FloorToInt(ridge);
                for (int y = 0; y <= topY; y++)
                {
                    float depth = ridge - y;
                    Color32 col = Mix(nearTop, nearBase, Mathf.Clamp01(depth / 28f));
                    if (depth < 2f) col = Mix(Rgb(98, 70, 150), nearTop, depth / 2f);
                    canvas.Set(x, y, col);
                }
            }

            canvas.Save(SetupPaths.MountainsPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.MountainsPath, 16f, new Vector2(0f, 0f));
        }

        private static void GenerateClouds()
        {
            const int w = 512, h = 128;
            Canvas2D canvas = new Canvas2D(w, h);

            Color32 shadow = Rgb(206, 138, 160);
            Color32 body = Rgb(247, 198, 208);
            Color32 highlight = Rgb(255, 232, 236);

            // Draw each cloud at x, x-w and x+w so clouds crossing the edge wrap.
            int[] xs = { 62, 228, 356, 466 };
            int[] ys = { 56, 78, 48, 70 };
            float[] scales = { 1.0f, 0.65f, 1.15f, 0.8f };

            for (int i = 0; i < xs.Length; i++)
            {
                DrawCloud(canvas, xs[i], ys[i], scales[i], shadow, body, highlight, w);
            }

            canvas.Save(SetupPaths.CloudsPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.CloudsPath, 16f, new Vector2(0f, 0f));
        }

        private static void DrawCloud(Canvas2D canvas, int cx, int cy, float s, Color32 shadow, Color32 body, Color32 highlight, int wrapWidth)
        {
            for (int wrap = -1; wrap <= 1; wrap++)
            {
                int ox = cx + wrap * wrapWidth;

                // Soft under-shadow and main body made from a few overlapping ellipses.
                canvas.FillEllipse(ox + (int)(2 * s), cy - (int)(5 * s), (int)(40 * s), (int)(8 * s), shadow);
                canvas.FillEllipse(ox - (int)(30 * s), cy, (int)(22 * s), (int)(10 * s), shadow);
                canvas.FillEllipse(ox + (int)(32 * s), cy, (int)(18 * s), (int)(9 * s), shadow);

                canvas.FillEllipse(ox, cy + (int)(2 * s), (int)(42 * s), (int)(13 * s), body);
                canvas.FillEllipse(ox - (int)(16 * s), cy + (int)(9 * s), (int)(22 * s), (int)(16 * s), body);
                canvas.FillEllipse(ox + (int)(8 * s), cy + (int)(12 * s), (int)(25 * s), (int)(19 * s), body);
                canvas.FillEllipse(ox + (int)(28 * s), cy + (int)(4 * s), (int)(19 * s), (int)(12 * s), body);

                canvas.FillEllipse(ox - (int)(10 * s), cy + (int)(17 * s), (int)(14 * s), (int)(9 * s), highlight);
                canvas.FillEllipse(ox + (int)(12 * s), cy + (int)(21 * s), (int)(13 * s), (int)(8 * s), highlight);
            }
        }

        private static void GenerateTrees()
        {
            const int w = 512, h = 128;
            Canvas2D canvas = new Canvas2D(w, h);

            Color32 backColor = Rgb(44, 53, 102);
            Color32 frontColor = Rgb(23, 20, 51);
            Color32 trunkColor = Rgb(20, 16, 38);

            // Back row (lighter, shorter trees).
            System.Random rng = new System.Random(77);
            for (int i = 0; i < 11; i++)
            {
                int x = (int)(i * (w / 11f) + rng.Next(-8, 9));
                int treeH = rng.Next(28, 40);
                DrawPine(canvas, x, 6, treeH, backColor, WithAlpha(backColor, 255), w, true);
            }

            // Front row (darker, taller trees).
            for (int i = 0; i < 9; i++)
            {
                int x = (int)(i * (w / 9f) + 22 + rng.Next(-10, 11));
                int treeH = rng.Next(42, 62);
                DrawPine(canvas, x, 0, treeH, frontColor, trunkColor, w, false);
            }

            // Solid strip along the bottom so no gaps show between trunks.
            canvas.FillRect(0, 0, w, 5, Rgb(18, 14, 36));

            canvas.Save(SetupPaths.TreesPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.TreesPath, 16f, new Vector2(0f, 0f));
        }

        private static void DrawPine(Canvas2D canvas, int cx, int baseY, int treeH, Color32 leaf, Color32 trunk, int wrapWidth, bool drawTrunkOnTop)
        {
            int trunkH = Mathf.Max(8, treeH / 7);
            int trunkHalf = Mathf.Max(2, treeH / 26);

            // Trunk.
            canvas.FillRectWrapped(cx - trunkHalf, baseY, trunkHalf * 2 + 1, trunkH + 4, trunk, wrapWidth);

            // Three stacked triangular layers.
            float[] layerBase = { 0.02f, 0.30f, 0.56f };
            float[] layerHeight = { 0.56f, 0.50f, 0.46f };
            float[] layerHalf = { 0.32f, 0.25f, 0.18f };

            for (int layer = 0; layer < 3; layer++)
            {
                int by = baseY + trunkH + Mathf.RoundToInt(layerBase[layer] * treeH);
                int lh = Mathf.RoundToInt(layerHeight[layer] * treeH);
                int half = Mathf.Max(4, Mathf.RoundToInt(layerHalf[layer] * treeH));
                canvas.FillTriangleWrapped(
                    new Vector2(cx, by + lh),
                    new Vector2(cx - half, by),
                    new Vector2(cx + half, by),
                    leaf, wrapWidth);
            }

            if (drawTrunkOnTop)
            {
                canvas.FillRectWrapped(cx - 1, baseY, 3, trunkH, trunk, wrapWidth);
            }
        }

        // --------------------------------------------------------------- Ground

        private static void GenerateGroundTile()
        {
            // 64x48 px at 16 PPU = 4 x 3 world units. The extra height makes sure the
            // ground reaches below the bottom of the camera (no background peeking through).
            const int w = 64, h = 48;
            const int grassHeight = 8;
            const int dirtTop = h - grassHeight; // 40
            Canvas2D canvas = new Canvas2D(w, h);
            System.Random rng = new System.Random(2024);

            Color32 dirtDark = Rgb(66, 43, 34);
            Color32 dirtMid = Rgb(109, 74, 57);
            Color32 dirtLight = Rgb(133, 93, 71);
            Color32 dirtSpeck = Rgb(53, 35, 27);
            Color32 rockDark = Rgb(59, 44, 39);
            Color32 rockLight = Rgb(139, 129, 120);

            // Dirt base with a gentle vertical shade (darker towards the bottom).
            for (int y = 0; y < dirtTop; y++)
            {
                float t = y / (float)dirtTop;
                Color32 baseCol = Mix(dirtDark, dirtMid, Mathf.Lerp(0.35f, 1f, t));
                for (int x = 0; x < w; x++)
                {
                    canvas.Set(x, y, baseCol);
                }
            }

            // Lower rock band: gives the ground a solid bottom edge.
            for (int y = 0; y < 12; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 col = Mix(dirtDark, rockDark, y / 12f);
                    canvas.Set(x, y, col);
                }
            }

            // Speckles and pebbles (kept away from the seam at x = 0 / 63).
            for (int i = 0; i < 60; i++)
            {
                int x = rng.Next(3, w - 3);
                int y = rng.Next(12, dirtTop - 3);
                Color32 col = rng.NextDouble() < 0.55 ? dirtLight : dirtSpeck;
                canvas.Set(x, y, col);
                if (rng.NextDouble() < 0.35)
                {
                    canvas.Set(x + 1, y, Mix(col, dirtMid, 0.35f));
                }
            }

            // Embedded rocks.
            for (int i = 0; i < 6; i++)
            {
                int x = rng.Next(6, w - 8);
                int y = rng.Next(14, dirtTop - 6);
                canvas.FillEllipse(x, y, 3, 2, rockDark);
                canvas.FillEllipse(x, y + 1, 2, 1, rockLight);
            }

            // Grass cap: 8 pixels tall, bright at the top.
            Color32 grassTop = Rgb(127, 224, 107);
            Color32 grassUpper = Rgb(102, 209, 88);
            Color32 grassMid = Rgb(79, 201, 74);
            Color32 grassLower = Rgb(61, 163, 67);
            Color32 grassDeep = Rgb(44, 130, 56);

            for (int x = 0; x < w; x++)
            {
                canvas.Set(x, dirtTop + 7, grassTop);
                canvas.Set(x, dirtTop + 6, grassUpper);
                canvas.Set(x, dirtTop + 5, Mix(grassUpper, grassMid, 0.5f));
                canvas.Set(x, dirtTop + 4, grassMid);
                canvas.Set(x, dirtTop + 3, Mix(grassMid, grassLower, 0.5f));
                canvas.Set(x, dirtTop + 2, grassLower);
                canvas.Set(x, dirtTop + 1, Mix(grassLower, grassDeep, 0.5f));
                canvas.Set(x, dirtTop, grassDeep);
            }

            // Irregular grass blades hanging over the dirt edge.
            for (int x = 0; x < w; x++)
            {
                double roll = rng.NextDouble();
                if (roll < 0.30)
                {
                    canvas.Set(x, dirtTop - 1, grassDeep);
                }
                if (roll < 0.12)
                {
                    canvas.Set(x, dirtTop - 2, Mix(grassDeep, dirtDark, 0.3f));
                }
                if (roll > 0.84)
                {
                    canvas.Set(x, dirtTop + 6, grassTop);
                    canvas.Set(x, dirtTop + 7, Rgb(160, 240, 130));
                }
            }

            // Darker grass notches for texture.
            for (int i = 0; i < 12; i++)
            {
                int x = rng.Next(1, w - 1);
                canvas.Set(x, dirtTop + 5, grassMid);
                canvas.Set(x, dirtTop + 4, grassLower);
            }

            canvas.Save(SetupPaths.GroundTilePath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.GroundTilePath, 16f, new Vector2(0.5f, 1f));
        }

        // ---------------------------------------------------------------- Coins

        private static void GenerateCoinFrames()
        {
            float[] widths = { 6.8f, 5.5f, 3.7f, 1.9f, 1.9f, 3.7f, 5.5f, 6.8f };

            for (int frame = 0; frame < widths.Length; frame++)
            {
                Canvas2D canvas = new Canvas2D(16, 16);
                DrawCoin(canvas, 7.5f, 7.5f, widths[frame], 6.8f);
                canvas.Save(SetupPaths.CoinFramePath(frame));
                SpriteImportSettings.ConfigureSprite(SetupPaths.CoinFramePath(frame), 16f, new Vector2(0.5f, 0.5f));
            }
        }

        private static void DrawCoin(Canvas2D canvas, float cx, float cy, float rx, float ry)
        {
            for (int y = 0; y < canvas.Height; y++)
            {
                for (int x = 0; x < canvas.Width; x++)
                {
                    float nx = (x + 0.5f - cx) / rx;
                    float ny = (y + 0.5f - cy) / ry;
                    float d = nx * nx + ny * ny;
                    if (d > 1f) continue;

                    Color32 col;
                    if (d > 0.80f)
                    {
                        col = GoldOutline;
                    }
                    else
                    {
                        col = Gold;
                        // Bottom-right shading.
                        if (ny < -0.25f && nx > -0.35f) col = Mix(col, GoldDark, 0.75f);
                        // Top-left highlight.
                        if (nx < -0.2f && ny > 0.15f && d < 0.62f) col = Mix(col, GoldLight, 0.85f);
                        // Inner ring.
                        if (d > 0.40f && d < 0.50f) col = Mix(col, GoldDark, 0.45f);
                        // Glossy vertical shine in the middle.
                        if (Mathf.Abs(nx) < 0.16f && ny > -0.2f && ny < 0.55f) col = GoldLight;
                    }

                    canvas.Set(x, y, col);
                }
            }
        }

        // ----------------------------------------------------------- Tree stump

        private static void GenerateTreeStump()
        {
            const int w = 24, h = 16;
            Canvas2D canvas = new Canvas2D(w, h);

            Color32 outline = Rgb(59, 36, 24);
            Color32 bark = Rgb(107, 66, 38);
            Color32 barkDark = Rgb(79, 47, 27);
            Color32 barkLight = Rgb(138, 88, 52);
            Color32 cutWood = Rgb(217, 160, 102);
            Color32 ring = Rgb(185, 122, 69);
            Color32 moss = Rgb(90, 166, 70);
            Color32 mossLight = Rgb(128, 196, 88);

            // Roots / base outline.
            canvas.FillEllipse(12, 3, 11, 4, outline);
            canvas.FillRect(2, 0, 20, 4, outline);

            // Trunk body.
            canvas.FillRect(4, 2, 16, 9, outline);
            canvas.FillRect(5, 2, 14, 9, bark);

            // Right side shading and left highlight.
            canvas.FillRect(16, 2, 3, 9, barkDark);
            canvas.FillRect(5, 4, 2, 6, barkLight);

            // Root bumps.
            canvas.FillEllipse(5, 2, 4, 2, bark);
            canvas.FillEllipse(19, 2, 4, 2, barkDark);
            canvas.FillEllipse(15, 1, 6, 2, barkDark);

            // Cut top: concentric ellipses for tree rings.
            canvas.FillEllipse(12, 11, 9, 4, outline);
            canvas.FillEllipse(12, 11, 8, 3, cutWood);
            canvas.FillEllipse(12, 11, 6, 2, ring);
            canvas.FillEllipse(12, 11, 5, 2, cutWood);
            canvas.FillEllipse(12, 11, 3, 1, ring);
            canvas.FillEllipse(12, 11, 2, 1, cutWood);
            canvas.Set(12, 11, ring);

            // Moss on the left side.
            canvas.Set(4, 8, moss);
            canvas.Set(5, 9, mossLight);
            canvas.Set(5, 8, moss);
            canvas.Set(6, 9, moss);
            canvas.Set(4, 7, moss);
            canvas.Set(6, 7, mossLight);
            canvas.Set(7, 6, moss);

            // Outline pixels along the top edge of the body.
            canvas.Set(4, 10, outline);
            canvas.Set(5, 10, outline);
            canvas.Set(19, 10, outline);

            canvas.Save(SetupPaths.TreeStumpPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.TreeStumpPath, 16f, new Vector2(0.5f, 0.5f));
        }

        // ------------------------------------------------------------------ UI

        private static void GenerateParticleDot()
        {
            const int size = 16;
            Canvas2D canvas = new Canvas2D(size, size);
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - d);
                    alpha = alpha * alpha;
                    canvas.Set(x, y, Rgb(255, 255, 255, (byte)(alpha * 255)));
                }
            }

            canvas.Save(SetupPaths.ParticleDotPath);
            SpriteImportSettings.ConfigureTexture(SetupPaths.ParticleDotPath);
        }

        private static void GeneratePanelAndButton()
        {
            // Panel: rounded 32x32 white sprite, 9-sliced with a 12 px border.
            Canvas2D panel = new Canvas2D(32, 32);
            DrawRoundedBeveled(panel, 0, 0, 32, 32, 9, 3, 220);
            panel.Save(SetupPaths.PanelPath);
            // UI sprites are imported at 100 PPU so 9-slice borders map 1:1 to canvas pixels.
            SpriteImportSettings.ConfigureSprite(SetupPaths.PanelPath, 100f, new Vector2(0.5f, 0.5f), new Vector4(12, 12, 12, 12));

            // Button: slightly more rounded with a stronger baked bevel.
            Canvas2D button = new Canvas2D(32, 32);
            DrawRoundedBeveled(button, 0, 0, 32, 32, 11, 5, 190);
            button.Save(SetupPaths.ButtonPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.ButtonPath, 100f, new Vector2(0.5f, 0.5f), new Vector4(13, 13, 13, 13));
        }

        private static void DrawRoundedBeveled(Canvas2D canvas, int rx, int ry, int w, int h, int radius, int bevelHeight, byte bottomShade)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!InsideRoundedRect(x, y, w, h, radius)) continue;

                    byte value = 255;
                    // Bottom rows are slightly darker: when tinted this reads as a soft bevel.
                    if (y < bevelHeight)
                    {
                        float t = 1f - (y / (float)bevelHeight);
                        value = (byte)Mathf.Lerp(255, bottomShade, t);
                    }

                    canvas.Set(rx + x, ry + y, Rgb(value, value, value));
                }
            }
        }

        private static bool InsideRoundedRect(int x, int y, int w, int h, int radius)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return false;

            float px = x + 0.5f;
            float py = y + 0.5f;

            float cx = Mathf.Clamp(px, radius, w - radius);
            float cy = Mathf.Clamp(py, radius, h - radius);

            float dx = px - cx;
            float dy = py - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        private static void GenerateIcons()
        {
            // Coin icon (gold, 32x32).
            Canvas2D coin = new Canvas2D(32, 32);
            DrawCoin(coin, 15.5f, 15.5f, 12.5f, 12.5f);
            coin.Save(SetupPaths.CoinIconPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.CoinIconPath, 16f, new Vector2(0.5f, 0.5f));

            // Pause icon.
            Canvas2D pause = new Canvas2D(32, 32);
            DrawRoundedBeveled(pause, 8, 6, 6, 20, 2, 0, 255);
            DrawRoundedBeveled(pause, 18, 6, 6, 20, 2, 0, 255);
            pause.Save(SetupPaths.PauseIconPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.PauseIconPath, 16f, new Vector2(0.5f, 0.5f));

            // Play icon (triangle).
            Canvas2D play = new Canvas2D(32, 32);
            play.FillTriangle(new Vector2(9, 26), new Vector2(9, 6), new Vector2(26, 16), Rgb(255, 255, 255));
            play.Save(SetupPaths.PlayIconPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.PlayIconPath, 16f, new Vector2(0.5f, 0.5f));

            // Home icon.
            Canvas2D home = new Canvas2D(32, 32);
            home.FillTriangle(new Vector2(16, 28), new Vector2(3, 15), new Vector2(29, 15), Rgb(255, 255, 255));
            home.FillRect(7, 5, 18, 12, Rgb(255, 255, 255));
            home.FillRect(13, 5, 7, 8, Transparent);
            home.Save(SetupPaths.HomeIconPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.HomeIconPath, 16f, new Vector2(0.5f, 0.5f));

            // Restart icon (circular arrow).
            Canvas2D restart = new Canvas2D(32, 32);
            DrawCircularArrow(restart, 16f, 16f, 11.5f, 7.2f, 52f, 118f, Rgb(255, 255, 255));
            restart.Save(SetupPaths.RestartIconPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.RestartIconPath, 16f, new Vector2(0.5f, 0.5f));

            // Jump icon (up arrow).
            Canvas2D jump = new Canvas2D(32, 32);
            jump.FillTriangle(new Vector2(16, 29), new Vector2(4, 15), new Vector2(28, 15), Rgb(255, 255, 255));
            jump.FillRect(12, 4, 8, 13, Rgb(255, 255, 255));
            jump.Save(SetupPaths.JumpIconPath);
            SpriteImportSettings.ConfigureSprite(SetupPaths.JumpIconPath, 16f, new Vector2(0.5f, 0.5f));
        }

        private static void DrawCircularArrow(Canvas2D canvas, float cx, float cy, float outer, float inner, float gapStartDeg, float gapEndDeg, Color32 color)
        {
            for (int y = 0; y < canvas.Height; y++)
            {
                for (int x = 0; x < canvas.Width; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < inner || r > outer) continue;

                    float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (angle < 0f) angle += 360f;
                    if (angle > gapStartDeg && angle < gapEndDeg) continue;

                    canvas.Set(x, y, color);
                }
            }

            // Arrow head at the clockwise end of the upper gap.
            float rad = gapEndDeg * Mathf.Deg2Rad;
            Vector2 point = new Vector2(cx + outer * Mathf.Cos(rad), cy + outer * Mathf.Sin(rad));
            Vector2 radial = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Vector2 tangent = new Vector2(Mathf.Sin(rad), -Mathf.Cos(rad)); // clockwise

            Vector2 tip = point + tangent * 8f + radial * 1.5f;
            Vector2 baseA = point + radial * 5.5f;
            Vector2 baseB = point - radial * 5.5f;

            canvas.FillTriangle(tip, baseA, baseB, color);
        }
    }

    /// <summary>
    /// Tiny RGBA pixel canvas. (0,0) is the bottom-left corner to match Unity's
    /// texture coordinates. All coordinates are pixels.
    /// </summary>
    public sealed class Canvas2D
    {
        public readonly int Width;
        public readonly int Height;
        private readonly Color32[] _pixels;

        public Canvas2D(int width, int height)
        {
            Width = width;
            Height = height;
            _pixels = new Color32[width * height];
            for (int i = 0; i < _pixels.Length; i++) _pixels[i] = new Color32(0, 0, 0, 0);
        }

        public void Set(int x, int y, Color32 color)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            _pixels[y * Width + x] = color;
        }

        public void SetWrappedX(int x, int y, Color32 color)
        {
            if (y < 0 || y >= Height) return;
            x %= Width;
            if (x < 0) x += Width;
            _pixels[y * Width + x] = color;
        }

        public Color32 Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return new Color32(0, 0, 0, 0);
            return _pixels[y * Width + x];
        }

        public void Blend(int x, int y, Color32 src)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            if (src.a == 0) return;
            if (src.a == 255) { _pixels[y * Width + x] = src; return; }

            Color32 dst = _pixels[y * Width + x];
            float sa = src.a / 255f;
            float da = dst.a / 255f;
            float outA = sa + da * (1f - sa);
            if (outA <= 0f)
            {
                _pixels[y * Width + x] = new Color32(0, 0, 0, 0);
                return;
            }

            float r = (src.r * sa + dst.r * da * (1f - sa)) / outA;
            float g = (src.g * sa + dst.g * da * (1f - sa)) / outA;
            float b = (src.b * sa + dst.b * da * (1f - sa)) / outA;
            _pixels[y * Width + x] = new Color32((byte)Mathf.RoundToInt(r), (byte)Mathf.RoundToInt(g), (byte)Mathf.RoundToInt(b), (byte)Mathf.RoundToInt(outA * 255f));
        }

        public void FillRect(int x, int y, int w, int h, Color32 color)
        {
            for (int yy = y; yy < y + h; yy++)
            {
                for (int xx = x; xx < x + w; xx++)
                {
                    Set(xx, yy, color);
                }
            }
        }

        public void FillRectWrapped(int x, int y, int w, int h, Color32 color, int wrapWidth)
        {
            for (int iy = y; iy < y + h; iy++)
            {
                for (int ix = x; ix < x + w; ix++)
                {
                    SetWrappedX(ix, iy, color);
                }
            }
        }

        public void FillEllipse(float cx, float cy, float rx, float ry, Color32 color)
        {
            if (rx <= 0f || ry <= 0f) return;

            int minX = Mathf.FloorToInt(cx - rx);
            int maxX = Mathf.CeilToInt(cx + rx);
            int minY = Mathf.FloorToInt(cy - ry);
            int maxY = Mathf.CeilToInt(cy + ry);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x + 0.5f - cx) / rx;
                    float ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny <= 1f)
                    {
                        Set(x, y, color);
                    }
                }
            }
        }

        public void FillEllipseBlend(float cx, float cy, float rx, float ry, Color32 color)
        {
            if (rx <= 0f || ry <= 0f) return;

            int minX = Mathf.FloorToInt(cx - rx);
            int maxX = Mathf.CeilToInt(cx + rx);
            int minY = Mathf.FloorToInt(cy - ry);
            int maxY = Mathf.CeilToInt(cy + ry);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x + 0.5f - cx) / rx;
                    float ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny <= 1f)
                    {
                        Blend(x, y, color);
                    }
                }
            }
        }

        public void FillTriangle(Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            int minX = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)));
            int maxX = Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
            int minY = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)));
            int maxY = Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)));

            float area = Edge(a, b, c);
            if (Mathf.Abs(area) < 0.0001f) return;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = Edge(b, c, p) / area;
                    float w1 = Edge(c, a, p) / area;
                    float w2 = Edge(a, b, p) / area;

                    if (w0 >= -0.001f && w1 >= -0.001f && w2 >= -0.001f)
                    {
                        Set(x, y, color);
                    }
                }
            }
        }

        public void FillTriangleWrapped(Vector2 a, Vector2 b, Vector2 c, Color32 color, int wrapWidth)
        {
            for (int wrap = -1; wrap <= 1; wrap++)
            {
                float offset = wrap * wrapWidth;
                FillTriangle(new Vector2(a.x + offset, a.y), new Vector2(b.x + offset, b.y), new Vector2(c.x + offset, c.y), color);
            }
        }

        private static float Edge(Vector2 a, Vector2 b, Vector2 p)
        {
            return (p.x - a.x) * (b.y - a.y) - (p.y - a.y) * (b.x - a.x);
        }

        public void Save(string assetPath)
        {
            Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(_pixels);
            texture.Apply(false, false);

            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);

            string fullPath = SetupPaths.Absolute(assetPath);
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            File.WriteAllBytes(fullPath, png);
        }
    }
}
