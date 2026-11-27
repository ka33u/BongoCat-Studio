using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace BongoCatWin
{
    public sealed class HudHitLayout
    {
        public readonly RectangleF[] BreedDotRects = new RectangleF[6];
        public RectangleF ModeButtonRect = RectangleF.Empty;
        public RectangleF SettingsButtonRect = RectangleF.Empty;
        public RectangleF DockBounds = RectangleF.Empty;
    }

    public static class CatRenderer
    {
        public const float BaseWidth = 320f;
        public const float BaseHeight = 248f;

        private struct TransitionTransform
        {
            public float ScaleX;
            public float ScaleY;
            public float OffsetY;
            public float RotationDeg;

            public static TransitionTransform Identity()
            {
                TransitionTransform t;
                t.ScaleX = 1f;
                t.ScaleY = 1f;
                t.OffsetY = 0f;
                t.RotationDeg = 0f;
                return t;
            }
        }

        public static void RenderScene(
            Graphics g,
            float scale,
            AnimationEngine engine,
            AppSettings settings,
            bool isHovering,
            int hoveredBreedDot,
            HudHitLayout hitLayout)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            GraphicsState rootState = g.Save();
            g.ScaleTransform(scale, scale);

            CatBreedInfo breed = CatCatalog.Get(engine.DisplayedBreed);
            CatPalette palette = breed.Palette;

            // Mirror transform only affects the cat + desk scene (not readable HUD text!)
            GraphicsState sceneState = g.Save();
            if (settings.Mirrored)
            {
                g.TranslateTransform(BaseWidth, 0f);
                g.ScaleTransform(-1f, 1f);
            }

            float breath = (float)Math.Sin(engine.Time * (engine.SleepState == SleepState.Sleeping ? 1.6 : 3.0));
            float bounceY = -engine.HeadBob * 5.5f + breath * 1.6f;
            TransitionTransform trans = ComputeTransitionTransform(engine.TransitionProgress, engine.IsTransitioning);

            // 1. Fever aura glow behind cat
            if (engine.FeverLevel >= 1 && engine.SleepState == SleepState.Awake)
            {
                DrawFeverAura(g, engine.FeverLevel, engine.Time, palette.AccentColor);
            }

            // 2. Tail
            DrawTail(g, breed, engine.Time, engine.FeverLevel, engine.SleepState == SleepState.Sleeping, trans);

            // 3. Cat Body + Head + Ears + Face + Accessory
            GraphicsState catState = g.Save();
            g.TranslateTransform(160f, 158f + trans.OffsetY);
            g.RotateTransform((float)(engine.HeadTilt * 180.0 / Math.PI) + trans.RotationDeg);
            g.ScaleTransform(trans.ScaleX * breed.Chubbiness, trans.ScaleY);
            g.TranslateTransform(-160f, -158f + bounceY);

            DrawCatBodyAndHead(g, breed);
            DrawCatEars(g, breed, engine);
            DrawCatFace(g, breed, engine);
            DrawCatAccessory(g, breed, engine);
            g.Restore(catState);

            // 4. Desk surface & peripherals
            DrawDeskSurface(g, palette);

            DeskMode mode = settings.DeskMode;
            if (mode == DeskMode.Standard)
            {
                DrawCompactKeyboard(g, engine.ActiveKeyIndices, palette.AccentColor);
                PointF mousePos = DrawMouseAndPad(g, engine, palette.AccentColor);
                DrawKeyboardPaw(g, false, engine.LeftPawColumn, engine.LeftPawDown, breed, true, trans);
                DrawMousePaw(g, mousePos, (engine.IsLeftMouseDown || engine.IsRightMouseDown) ? 1f : 0f, breed, trans);
            }
            else if (mode == DeskMode.Keyboard)
            {
                DrawWideKeyboard(g, engine.ActiveKeyIndices, palette.AccentColor);
                DrawKeyboardPaw(g, false, engine.LeftPawColumn, engine.LeftPawDown, breed, false, trans);
                DrawKeyboardPaw(g, true, engine.RightPawColumn, engine.RightPawDown, breed, false, trans);
            }
            else
            {
                DrawBongoDrums(g, engine.LeftDrumImpact, engine.RightDrumImpact);
                DrawBongoPaw(g, false, engine.LeftPawDown, breed, trans);
                DrawBongoPaw(g, true, engine.RightPawDown, breed, trans);
            }

            // 5. Wake-up exclamation mark
            if (engine.WakeStartleTimer > 0.0)
            {
                int alpha = ClampByte(Math.Min(1.0, engine.WakeStartleTimer * 2.5) * 255.0);
                float wy = 44f - (float)((0.65 - engine.WakeStartleTimer) * 14.0);
                using (Font f = new Font("Segoe UI", 17f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, 255, 92, 97)))
                {
                    DrawCenteredString(g, "!", f, b, 222f, wy);
                }
            }

            // 6. Particles
            DrawParticles(g, engine.Particles);

            g.Restore(sceneState);

            // 7. Un-mirrored UI Overlays (Breed switch toast + Hover quick-switch dock + Stats pill)
            if (!string.IsNullOrEmpty(engine.SwitchBannerText) && engine.SwitchBannerAlpha > 0.01)
            {
                DrawSwitchToast(g, engine.SwitchBannerText, engine.SwitchBannerAlpha, palette.AccentColor);
            }

            hitLayout.DockBounds = RectangleF.Empty;
            hitLayout.ModeButtonRect = RectangleF.Empty;
            hitLayout.SettingsButtonRect = RectangleF.Empty;
            for (int i = 0; i < hitLayout.BreedDotRects.Length; i++)
            {
                hitLayout.BreedDotRects[i] = RectangleF.Empty;
            }

            if (isHovering && !settings.ClickThrough)
            {
                DrawQuickSwitchDock(g, settings, hoveredBreedDot, hitLayout);
            }

            if (settings.ShowStatsHUD)
            {
                DrawStatsPill(g, settings, engine);
            }

            g.Restore(rootState);
        }

        // MARK: - Transition Kinematics

        private static TransitionTransform ComputeTransitionTransform(double p, bool active)
        {
            if (!active) return TransitionTransform.Identity();
            TransitionTransform t = TransitionTransform.Identity();

            if (p < 0.22)
            {
                float u = (float)(p / 0.22);
                t.ScaleX = 1f + 0.16f * u;
                t.ScaleY = 1f - 0.24f * u;
                t.OffsetY = 8f * u;
                t.RotationDeg = -2.8f * u;
            }
            else if (p < 0.36)
            {
                float u = (float)((p - 0.22) / 0.14);
                t.ScaleX = 1.16f - 0.82f * u;
                t.ScaleY = 0.76f - 0.42f * u;
                t.OffsetY = 8f - 22f * u;
                t.RotationDeg = -2.8f + 16f * u;
            }
            else
            {
                double u = (p - 0.36) / 0.64;
                double spring = 1.0 - Math.Exp(-6.5 * u) * Math.Cos(11.0 * u);
                float s = (float)(0.34 + 0.66 * spring);
                float overshootY = (float)(Math.Exp(-6.0 * u) * Math.Sin(9.5 * u) * -14.0);
                float stretch = (float)(Math.Exp(-7.0 * u) * Math.Cos(10.0 * u) * 0.12);
                t.ScaleX = Math.Max(0.25f, s - stretch);
                t.ScaleY = Math.Max(0.25f, s + stretch);
                t.OffsetY = overshootY;
                t.RotationDeg = (float)(Math.Exp(-7.5 * u) * Math.Sin(10.0 * u) * 4.5);
            }
            return t;
        }

        // MARK: - Fever Aura

        private static void DrawFeverAura(Graphics g, int level, double time, Color accent)
        {
            float pulse = (float)(0.92 + 0.08 * Math.Sin(time * (level >= 2 ? 14.0 : 8.0)));
            Color auraColor = level >= 2 ? Color.FromArgb(255, 255, 189, 51) : accent;
            RectangleF rect = new RectangleF(64f - 10f * pulse, 32f - 10f * pulse, 192f + 20f * pulse, 152f + 20f * pulse);

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(rect);
                using (PathGradientBrush pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor = Color.FromArgb(level >= 2 ? 105 : 68, auraColor);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, auraColor) };
                    g.FillEllipse(pgb, rect);
                }
            }
        }

        // MARK: - Tail

        private static void DrawTail(Graphics g, CatBreedInfo breed, double time, int fever, bool sleeping, TransitionTransform trans)
        {
            double speed = sleeping ? 1.3 : (fever >= 2 ? 9.5 : (fever == 1 ? 6.0 : 2.8));
            float amp = sleeping ? 6f : (fever >= 2 ? 16f : 10f);
            float sway = (float)Math.Sin(time * speed) * amp;

            GraphicsState st = g.Save();
            g.TranslateTransform(224f, 150f);
            g.ScaleTransform(trans.ScaleX, trans.ScaleY);
            g.TranslateTransform(-224f, -150f);

            using (GraphicsPath tailPath = new GraphicsPath())
            {
                tailPath.AddBezier(
                    new PointF(224f, 150f),
                    new PointF(256f, 152f),
                    new PointF(274f + sway * 0.2f, 134f),
                    new PointF(266f + sway * 0.4f, 112f + sway * 0.5f)
                );

                CatPalette p = breed.Palette;
                Color fur = (breed.Id == CatBreedId.Calico || breed.Id == CatBreedId.TuxedoCow) ? p.MarkingColor : p.BaseFur;

                using (Pen borderPen = new Pen(p.Outline, 16f))
                using (Pen furPen = new Pen(fur, 10.5f))
                {
                    borderPen.StartCap = LineCap.Round;
                    borderPen.EndCap = LineCap.Round;
                    furPen.StartCap = LineCap.Round;
                    furPen.EndCap = LineCap.Round;
                    g.DrawPath(borderPen, tailPath);
                    g.DrawPath(furPen, tailPath);
                }

                if (breed.Id == CatBreedId.OrangeTabby)
                {
                    using (Pen stripePen = new Pen(p.MarkingColor, 4.5f))
                    {
                        stripePen.StartCap = LineCap.Round;
                        stripePen.EndCap = LineCap.Round;
                        g.DrawLine(stripePen, 250f, 145f, 259f, 139f);
                        g.DrawLine(stripePen, 260f + sway * 0.15f, 130f + sway * 0.2f, 270f + sway * 0.2f, 125f + sway * 0.25f);
                    }
                }
                else if (breed.Id == CatBreedId.Ragdoll)
                {
                    using (GraphicsPath tipPath = new GraphicsPath())
                    {
                        tipPath.AddBezier(
                            new PointF(255f + sway * 0.12f, 139f + sway * 0.15f),
                            new PointF(268f + sway * 0.22f, 130f + sway * 0.25f),
                            new PointF(270f + sway * 0.30f, 121f + sway * 0.35f),
                            new PointF(266f + sway * 0.4f, 112f + sway * 0.5f)
                        );
                        using (Pen tipPen = new Pen(p.MarkingColor, 10f))
                        {
                            tipPen.StartCap = LineCap.Round;
                            tipPen.EndCap = LineCap.Round;
                            g.DrawPath(tipPen, tipPath);
                        }
                    }
                }
            }

            g.Restore(st);
        }

        // MARK: - Body & Head

        private static GraphicsPath CreateCatSilhouette(bool hasCheekFluff)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddBezier(86f, 170f, 82f, 142f, 84f, 118f, 94f, 104f);
            path.AddBezier(94f, 104f, 110f, 54f, 210f, 54f, 226f, 104f);
            path.AddBezier(226f, 104f, 236f, 118f, 238f, 142f, 234f, 170f);
            path.CloseFigure();

            if (hasCheekFluff)
            {
                path.FillMode = FillMode.Winding;
                path.AddEllipse(82f, 106f, 20f, 18f);
                path.AddEllipse(218f, 106f, 20f, 18f);
            }
            return path;
        }

        private static void DrawCatBodyAndHead(Graphics g, CatBreedInfo breed)
        {
            CatPalette p = breed.Palette;
            using (GraphicsPath silhouette = CreateCatSilhouette(breed.HasCheekFluff))
            {
                using (SolidBrush baseBrush = new SolidBrush(p.BaseFur))
                {
                    g.FillPath(baseBrush, silhouette);
                }

                // Clipped breed markings
                GraphicsState clipState = g.Save();
                g.SetClip(silhouette, CombineMode.Intersect);

                using (SolidBrush bellyBrush = new SolidBrush(Color.FromArgb(165, p.SecondaryFur)))
                {
                    g.FillEllipse(bellyBrush, 112f, 132f, 96f, 48f);
                }

                switch (breed.Pattern)
                {
                    case CatPattern.SolidWhite:
                        using (SolidBrush shade = new SolidBrush(Color.FromArgb(115, 230, 232, 245)))
                        {
                            g.FillEllipse(shade, 78f, 152f, 164f, 28f);
                        }
                        break;

                    case CatPattern.OrangeTabby:
                        using (SolidBrush cream = new SolidBrush(p.SecondaryFur))
                        {
                            g.FillEllipse(cream, 130f, 116f, 60f, 34f);
                            g.FillEllipse(cream, 116f, 142f, 88f, 42f);
                        }
                        using (Pen stripePen = new Pen(p.MarkingColor, 5.5f))
                        {
                            stripePen.StartCap = LineCap.Round;
                            stripePen.EndCap = LineCap.Round;
                            g.DrawLine(stripePen, 148f, 66f, 145f, 84f);
                            g.DrawLine(stripePen, 160f, 65f, 160f, 87f);
                            g.DrawLine(stripePen, 172f, 66f, 175f, 84f);
                        }
                        using (Pen cheekPen = new Pen(p.MarkingColor, 4.5f))
                        {
                            cheekPen.StartCap = LineCap.Round;
                            cheekPen.EndCap = LineCap.Round;
                            g.DrawLine(cheekPen, 84f, 104f, 105f, 107f);
                            g.DrawLine(cheekPen, 84f, 115f, 105f, 118f);
                            g.DrawLine(cheekPen, 236f, 104f, 215f, 107f);
                            g.DrawLine(cheekPen, 236f, 115f, 215f, 118f);
                        }
                        break;

                    case CatPattern.Calico:
                        using (SolidBrush orangeB = new SolidBrush(p.MarkingColor))
                        using (SolidBrush darkB = new SolidBrush(p.SecondaryMarking))
                        {
                            g.FillEllipse(orangeB, 78f, 58f, 78f, 64f);
                            g.FillEllipse(darkB, 178f, 62f, 68f, 62f);
                            g.FillEllipse(orangeB, 204f, 136f, 38f, 34f);
                            g.FillEllipse(darkB, 82f, 138f, 32f, 30f);
                        }
                        break;

                    case CatPattern.MidnightBlack:
                        using (Pen rim = new Pen(Color.FromArgb(36, 255, 255, 255), 6f))
                        {
                            rim.StartCap = LineCap.Round;
                            rim.EndCap = LineCap.Round;
                            g.DrawArc(rim, 108f, 60f, 104f, 104f, 215f, 110f);
                        }
                        break;

                    case CatPattern.Ragdoll:
                        using (SolidBrush maskB = new SolidBrush(Color.FromArgb(214, p.MarkingColor)))
                        using (SolidBrush blazeB = new SolidBrush(p.BaseFur))
                        using (SolidBrush shoulderB = new SolidBrush(Color.FromArgb(56, p.SecondaryMarking)))
                        {
                            g.FillEllipse(maskB, 104f, 84f, 52f, 42f);
                            g.FillEllipse(maskB, 164f, 84f, 52f, 42f);
                            g.FillPolygon(blazeB, new PointF[] { new PointF(160f, 84f), new PointF(138f, 136f), new PointF(182f, 136f) });
                            g.FillEllipse(shoulderB, 86f, 140f, 148f, 42f);
                        }
                        break;

                    case CatPattern.TuxedoCow:
                        using (SolidBrush blackB = new SolidBrush(p.MarkingColor))
                        {
                            g.FillEllipse(blackB, 80f, 56f, 84f, 68f);
                            g.FillEllipse(blackB, 184f, 56f, 52f, 44f);
                            g.FillEllipse(blackB, 202f, 132f, 38f, 36f);
                        }
                        break;
                }

                g.Restore(clipState);

                if (breed.Id == CatBreedId.MidnightBlack)
                {
                    using (Pen softRim = new Pen(Color.FromArgb(56, 255, 255, 255), 5.5f))
                    {
                        softRim.LineJoin = LineJoin.Round;
                        g.DrawPath(softRim, silhouette);
                    }
                }

                using (Pen outlinePen = new Pen(p.Outline, 3.4f))
                {
                    outlinePen.LineJoin = LineJoin.Round;
                    g.DrawPath(outlinePen, silhouette);
                }
            }
        }

        // MARK: - Animated Ears

        private static void DrawCatEars(Graphics g, CatBreedInfo breed, AnimationEngine engine)
        {
            CatPalette p = breed.Palette;
            float sleepDroop = engine.SleepState == SleepState.Sleeping ? 9.5f : (engine.SleepState == SleepState.Drowsy ? 4.8f : 0f);

            Color leftFill = (breed.Id == CatBreedId.Calico || breed.Id == CatBreedId.Ragdoll || breed.Id == CatBreedId.TuxedoCow)
                ? p.MarkingColor : p.BaseFur;
            Color rightFill = breed.Id == CatBreedId.Calico
                ? p.SecondaryMarking
                : ((breed.Id == CatBreedId.Ragdoll || breed.Id == CatBreedId.TuxedoCow) ? p.MarkingColor : p.BaseFur);

            DrawSingleEar(g, new PointF(112f, 78f), false, -10.5f - engine.LeftEarTwitch * 14f - sleepDroop, leftFill, p.InnerEar, p.Outline, breed.Id == CatBreedId.MidnightBlack);
            DrawSingleEar(g, new PointF(208f, 78f), true, 10.5f + engine.RightEarTwitch * 14f + sleepDroop, rightFill, p.InnerEar, p.Outline, breed.Id == CatBreedId.MidnightBlack);
        }

        private static void DrawSingleEar(
            Graphics g,
            PointF basePt,
            bool isRight,
            float angleDeg,
            Color outerFill,
            Color innerFill,
            Color outline,
            bool isBlackCat)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(basePt.X, basePt.Y);
            g.RotateTransform(angleDeg);

            float dir = isRight ? 1f : -1f;
            using (GraphicsPath outer = new GraphicsPath())
            using (GraphicsPath inner = new GraphicsPath())
            {
                AddQuadCurve(outer, -16f * dir, 6f, -12f * dir, -22f, 4f * dir, -32f);
                AddQuadCurve(outer, 4f * dir, -32f, 18f * dir, -18f, 18f * dir, 6f);
                outer.CloseFigure();

                AddQuadCurve(inner, -9f * dir, 2f, -6f * dir, -14f, 3f * dir, -21f);
                AddQuadCurve(inner, 3f * dir, -21f, 11f * dir, -12f, 11f * dir, 2f);
                inner.CloseFigure();

                if (isBlackCat)
                {
                    using (Pen rim = new Pen(Color.FromArgb(52, 255, 255, 255), 5f))
                    {
                        rim.LineJoin = LineJoin.Round;
                        g.DrawPath(rim, outer);
                    }
                }
                using (SolidBrush ob = new SolidBrush(outerFill))
                using (SolidBrush ib = new SolidBrush(innerFill))
                using (Pen op = new Pen(outline, 3.3f))
                {
                    op.LineJoin = LineJoin.Round;
                    g.FillPath(ob, outer);
                    g.FillPath(ib, inner);
                    g.DrawPath(op, outer);
                }
            }

            g.Restore(st);
        }

        // MARK: - Expressive Cat Face

        private static void DrawCatFace(Graphics g, CatBreedInfo breed, AnimationEngine engine)
        {
            CatPalette p = breed.Palette;
            float gazeX = (engine.SmoothedMouse.X - 0.5f) * 4.2f;
            float gazeY = (engine.SmoothedMouse.Y - 0.5f) * 2.6f;

            PointF[] eyeCenters = new PointF[] { new PointF(133f, 108f), new PointF(187f, 108f) };
            bool isHappyEyes = engine.PetHappyTimer > 0.0 || engine.FeverLevel >= 2 || (engine.LeftDrumImpact + engine.RightDrumImpact > 0.85f);
            bool isSleeping = engine.SleepState == SleepState.Sleeping;
            bool isDrowsy = engine.SleepState == SleepState.Drowsy;

            // Blush
            int blushAlpha = (engine.PetHappyTimer > 0.0 || engine.FeverLevel >= 1) ? 168 : 96;
            using (SolidBrush blushB = new SolidBrush(Color.FromArgb(blushAlpha, p.BlushColor)))
            {
                g.FillEllipse(blushB, 108f, 117f, 19f, 10f);
                g.FillEllipse(blushB, 193f, 117f, 19f, 10f);
            }

            Color exprLineColor = (breed.Id == CatBreedId.MidnightBlack) ? p.EyeColor : p.Outline;

            for (int i = 0; i < eyeCenters.Length; i++)
            {
                PointF c = eyeCenters[i];
                if (isSleeping)
                {
                    using (GraphicsPath arc = new GraphicsPath())
                    using (Pen ep = new Pen(exprLineColor, 3.0f))
                    {
                        ep.StartCap = LineCap.Round;
                        ep.EndCap = LineCap.Round;
                        AddQuadCurve(arc, c.X - 9f, c.Y, c.X, c.Y + 7f, c.X + 9f, c.Y);
                        g.DrawPath(ep, arc);
                    }
                }
                else if (isHappyEyes)
                {
                    using (GraphicsPath arc = new GraphicsPath())
                    using (Pen ep = new Pen(exprLineColor, 3.2f))
                    {
                        ep.StartCap = LineCap.Round;
                        ep.EndCap = LineCap.Round;
                        AddQuadCurve(arc, c.X - 9f, c.Y + 3f, c.X, c.Y - 9f, c.X + 9f, c.Y + 3f);
                        g.DrawPath(ep, arc);
                    }
                }
                else if (engine.BlinkProgress > 0.65f)
                {
                    using (Pen ep = new Pen(exprLineColor, 3.0f))
                    {
                        ep.StartCap = LineCap.Round;
                        ep.EndCap = LineCap.Round;
                        g.DrawLine(ep, c.X - 8f, c.Y + 1f, c.X + 8f, c.Y + 1f);
                    }
                }
                else
                {
                    float eyeH = isDrowsy ? 8.5f : Math.Max(3.0f, 14.5f * (1f - engine.BlinkProgress * 0.85f));
                    float eyeW = (breed.Id == CatBreedId.Ragdoll || breed.Id == CatBreedId.MidnightBlack) ? 14.5f : 13.0f;
                    RectangleF eyeRect = new RectangleF(c.X - eyeW / 2f + gazeX * 0.4f, c.Y - eyeH / 2f + gazeY * 0.4f, eyeW, eyeH);

                    using (SolidBrush eb = new SolidBrush(p.EyeColor))
                    {
                        g.FillEllipse(eb, eyeRect);
                    }

                    if (breed.Id == CatBreedId.MidnightBlack || breed.Id == CatBreedId.Ragdoll || breed.Id == CatBreedId.Calico || breed.Id == CatBreedId.TuxedoCow)
                    {
                        float pupilW = breed.Id == CatBreedId.MidnightBlack ? 4.8f : 7.0f;
                        float pupilH = Math.Min(eyeH * 0.72f, 9.2f);
                        float midX = eyeRect.X + eyeRect.Width / 2f;
                        float midY = eyeRect.Y + eyeRect.Height / 2f;
                        using (SolidBrush pb = new SolidBrush(Color.FromArgb(255, 20, 20, 30)))
                        {
                            g.FillEllipse(pb, midX - pupilW / 2f + gazeX * 0.35f, midY - pupilH / 2f + gazeY * 0.35f, pupilW, pupilH);
                        }
                    }

                    if (eyeH > 6f)
                    {
                        using (SolidBrush wb = new SolidBrush(Color.White))
                        {
                            g.FillEllipse(wb, eyeRect.Left + 3.0f, eyeRect.Top + 2.2f, 4.0f, 4.0f);
                            if (breed.Id == CatBreedId.Ragdoll || engine.FeverLevel >= 1)
                            {
                                g.FillEllipse(wb, eyeRect.Right - 5.2f, eyeRect.Bottom - 5.2f, 2.3f, 2.3f);
                            }
                        }
                    }

                    if (isDrowsy)
                    {
                        using (Pen lp = new Pen(exprLineColor, 2.6f))
                        {
                            lp.StartCap = LineCap.Round;
                            lp.EndCap = LineCap.Round;
                            g.DrawLine(lp, c.X - 9f, c.Y - 2f, c.X + 9f, c.Y - 2f);
                        }
                    }
                }
            }

            // Cute triangle nose
            using (SolidBrush nb = new SolidBrush(p.NoseColor))
            {
                g.FillPolygon(nb, new PointF[]
                {
                    new PointF(156.5f, 114.5f),
                    new PointF(163.5f, 114.5f),
                    new PointF(160f, 118.5f)
                });
            }

            // Mouth
            Color mouthColor = (breed.Id == CatBreedId.MidnightBlack) ? Color.FromArgb(255, 199, 194, 214) : p.Outline;
            if (engine.YawnProgress > 0.0)
            {
                float open = (float)Math.Sin(engine.YawnProgress * Math.PI);
                RectangleF yr = new RectangleF(154f, 120f, 12f, 4f + open * 11f);
                using (SolidBrush yb = new SolidBrush(Color.FromArgb(255, 240, 115, 138)))
                using (Pen yp = new Pen(mouthColor, 2.2f))
                {
                    g.FillEllipse(yb, yr);
                    g.DrawEllipse(yp, yr);
                }
            }
            else if (engine.FeverLevel >= 1 || engine.PetHappyTimer > 0.0)
            {
                using (GraphicsPath bag = new GraphicsPath())
                using (GraphicsPath wm = new GraphicsPath())
                using (SolidBrush bagB = new SolidBrush(Color.FromArgb(255, 245, 117, 143)))
                using (Pen mp = new Pen(mouthColor, 2.4f))
                {
                    mp.StartCap = LineCap.Round;
                    mp.EndCap = LineCap.Round;
                    mp.LineJoin = LineJoin.Round;

                    AddQuadCurve(bag, 153f, 122f, 160f, 135f, 167f, 122f);
                    bag.CloseFigure();
                    g.FillPath(bagB, bag);
                    using (Pen bp = new Pen(mouthColor, 2.0f)) { g.DrawPath(bp, bag); }

                    AddQuadCurve(wm, 150f, 120f, 155f, 125f, 160f, 121f);
                    AddQuadCurve(wm, 160f, 121f, 165f, 125f, 170f, 120f);
                    g.DrawPath(mp, wm);
                }
            }
            else
            {
                using (GraphicsPath wm = new GraphicsPath())
                using (Pen mp = new Pen(mouthColor, 2.5f))
                {
                    mp.StartCap = LineCap.Round;
                    mp.EndCap = LineCap.Round;
                    mp.LineJoin = LineJoin.Round;
                    AddQuadCurve(wm, 150f, 120f, 155f, 127f, 160f, 120f);
                    AddQuadCurve(wm, 160f, 120f, 165f, 127f, 170f, 120f);
                    g.DrawPath(mp, wm);
                }
            }

            // Whiskers
            Color whiskerColor = (breed.Id == CatBreedId.MidnightBlack)
                ? Color.FromArgb(82, 255, 255, 255)
                : Color.FromArgb(140, p.Outline);
            using (Pen wp = new Pen(whiskerColor, 1.8f))
            {
                wp.StartCap = LineCap.Round;
                wp.EndCap = LineCap.Round;
                g.DrawLine(wp, 102f, 112f, 84f, 109f);
                g.DrawLine(wp, 102f, 119f, 84f, 121f);
                g.DrawLine(wp, 218f, 112f, 236f, 109f);
                g.DrawLine(wp, 218f, 119f, 236f, 121f);
            }
        }

        // MARK: - Accessories

        private static void DrawCatAccessory(Graphics g, CatBreedInfo breed, AnimationEngine engine)
        {
            if (breed.Accessory == CatAccessory.None) return;
            CatPalette p = breed.Palette;
            float swing = (float)Math.Sin(engine.Time * 6.0) * engine.HeadBob * 3.5f;

            if (breed.Accessory == CatAccessory.GoldBellCollar)
            {
                using (GraphicsPath collar = new GraphicsPath())
                using (Pen cp = new Pen(p.CollarColor, 6.5f))
                {
                    cp.StartCap = LineCap.Round;
                    cp.EndCap = LineCap.Round;
                    AddQuadCurve(collar, 112f, 142f, 160f, 156f, 208f, 142f);
                    g.DrawPath(cp, collar);
                }
                float bx = 160f + swing;
                float by = 151f;
                using (SolidBrush goldB = new SolidBrush(Color.FromArgb(255, 255, 209, 61)))
                using (SolidBrush dotB = new SolidBrush(p.Outline))
                using (Pen bp = new Pen(p.Outline, 1.8f))
                {
                    g.FillEllipse(goldB, bx - 7f, by - 7f, 14f, 14f);
                    g.DrawEllipse(bp, bx - 7f, by - 7f, 14f, 14f);
                    g.FillEllipse(dotB, bx - 2f, by + 1f, 4f, 4f);
                }
            }
            else if (breed.Accessory == CatAccessory.FishCharm)
            {
                using (GraphicsPath collar = new GraphicsPath())
                using (Pen cp = new Pen(p.CollarColor, 5.5f))
                {
                    cp.StartCap = LineCap.Round;
                    cp.EndCap = LineCap.Round;
                    AddQuadCurve(collar, 114f, 144f, 160f, 156f, 206f, 144f);
                    g.DrawPath(cp, collar);
                }
                float fx = 160f + swing;
                float fy = 152f;
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(255, 255, 217, 89)))
                using (Pen fp = new Pen(p.Outline, 1.4f))
                {
                    g.FillEllipse(fb, fx - 7f, fy - 4f, 12f, 8f);
                    g.FillPolygon(fb, new PointF[] { new PointF(fx + 4f, fy), new PointF(fx + 10f, fy - 4f), new PointF(fx + 10f, fy + 4f) });
                    g.DrawEllipse(fp, fx - 7f, fy - 4f, 12f, 8f);
                }
            }
            else if (breed.Accessory == CatAccessory.PastelRibbon)
            {
                const float cx = 160f;
                const float cy = 148f;
                PointF[] leftBow = new PointF[] { new PointF(cx, cy), new PointF(cx - 15f, cy - 7f), new PointF(cx - 15f, cy + 7f) };
                PointF[] rightBow = new PointF[] { new PointF(cx, cy), new PointF(cx + 15f, cy - 7f), new PointF(cx + 15f, cy + 7f) };
                using (SolidBrush rb = new SolidBrush(p.CollarColor))
                using (SolidBrush cb = new SolidBrush(p.AccentColor))
                using (Pen rp = new Pen(p.Outline, 1.8f))
                {
                    rp.LineJoin = LineJoin.Round;
                    g.FillPolygon(rb, leftBow);
                    g.FillPolygon(rb, rightBow);
                    g.DrawPolygon(rp, leftBow);
                    g.DrawPolygon(rp, rightBow);
                    g.FillEllipse(cb, cx - 4f, cy - 4f, 8f, 8f);
                }
            }
            else if (breed.Accessory == CatAccessory.Scarf)
            {
                using (GraphicsPath scarf = new GraphicsPath())
                using (Pen sp = new Pen(p.CollarColor, 7.5f))
                using (SolidBrush sb = new SolidBrush(p.CollarColor))
                {
                    sp.StartCap = LineCap.Round;
                    sp.EndCap = LineCap.Round;
                    AddQuadCurve(scarf, 112f, 144f, 160f, 158f, 208f, 144f);
                    g.DrawPath(sp, scarf);
                    g.FillPolygon(sb, new PointF[] { new PointF(154f, 150f), new PointF(166f, 150f), new PointF(162f, 161f) });
                }
            }
        }

        // MARK: - Desk & Peripherals

        private static void DrawDeskSurface(Graphics g, CatPalette p)
        {
            RectangleF deskRect = new RectangleF(22f, 154f, 276f, 54f);

            // Soft layered drop shadow
            for (int i = 3; i >= 1; i--)
            {
                RectangleF sr = new RectangleF(deskRect.X - i * 0.5f, deskRect.Y + i * 2.0f, deskRect.Width + i, deskRect.Height);
                using (GraphicsPath sp = CreateRoundedRect(sr, 16f))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(20, 0, 0, 0)))
                {
                    g.FillPath(sb, sp);
                }
            }

            using (GraphicsPath dp = CreateRoundedRect(deskRect, 16f))
            using (LinearGradientBrush gb = new LinearGradientBrush(
                new PointF(160f, 154f),
                new PointF(160f, 208f),
                Color.FromArgb(255, 252, 250, 245),
                Color.FromArgb(255, 237, 235, 242)))
            using (Pen op = new Pen(p.Outline, 3.2f))
            using (Pen bevel = new Pen(Color.FromArgb(190, 255, 255, 255), 2f))
            {
                g.FillPath(gb, dp);
                g.DrawPath(op, dp);
                bevel.StartCap = LineCap.Round;
                bevel.EndCap = LineCap.Round;
                g.DrawLine(bevel, 38f, 159f, 282f, 159f);
            }
        }

        private static void DrawCompactKeyboard(Graphics g, Dictionary<int, double> activeKeys, Color accent)
        {
            RectangleF kbRect = new RectangleF(42f, 163f, 124f, 36f);
            using (GraphicsPath kb = CreateRoundedRect(kbRect, 7f))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(255, 56, 61, 74)))
            using (Pen border = new Pen(Color.FromArgb(255, 31, 33, 43), 2f))
            {
                g.FillPath(bg, kb);
                g.DrawPath(border, kb);
            }

            const int cols = 6;
            const int rows = 3;
            const float padX = 6f;
            const float padY = 5f;
            const float gap = 3f;
            float keyW = (kbRect.Width - padX * 2f - gap * (cols - 1)) / cols;
            float keyH = (kbRect.Height - padY * 2f - gap * (rows - 1)) / rows;

            using (SolidBrush normalKey = new SolidBrush(Color.FromArgb(255, 235, 237, 245)))
            using (SolidBrush activeKey = new SolidBrush(accent))
            {
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int idx = r * cols + c;
                        double rem;
                        bool pressed = (activeKeys.TryGetValue(idx, out rem) && rem > 0)
                            || (r == 1 && activeKeys.TryGetValue(idx % 12, out rem) && rem > 0);
                        float x = kbRect.X + padX + c * (keyW + gap);
                        float y = kbRect.Y + padY + r * (keyH + gap) + (pressed ? 1.2f : 0f);
                        using (GraphicsPath kp = CreateRoundedRect(new RectangleF(x, y, keyW, keyH), 2.5f))
                        {
                            g.FillPath(pressed ? activeKey : normalKey, kp);
                        }
                    }
                }
            }
        }

        private static void DrawWideKeyboard(Graphics g, Dictionary<int, double> activeKeys, Color accent)
        {
            RectangleF kbRect = new RectangleF(56f, 162f, 208f, 38f);
            using (GraphicsPath kb = CreateRoundedRect(kbRect, 8f))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(255, 51, 56, 71)))
            using (Pen border = new Pen(Color.FromArgb(255, 28, 31, 41), 2.2f))
            {
                g.FillPath(bg, kb);
                g.DrawPath(border, kb);
            }

            const int cols = 8;
            const int rows = 3;
            const float padX = 8f;
            const float padY = 5.5f;
            const float gap = 3.5f;
            float keyW = (kbRect.Width - padX * 2f - gap * (cols - 1)) / cols;
            float keyH = (kbRect.Height - padY * 2f - gap * (rows - 1)) / rows;

            using (SolidBrush normalKey = new SolidBrush(Color.FromArgb(255, 240, 242, 247)))
            using (SolidBrush activeKey = new SolidBrush(accent))
            {
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int idx = r * cols + c;
                        double rem;
                        bool pressed = activeKeys.TryGetValue(idx, out rem) && rem > 0;
                        float x = kbRect.X + padX + c * (keyW + gap);
                        float y = kbRect.Y + padY + r * (keyH + gap) + (pressed ? 1.4f : 0f);
                        using (GraphicsPath kp = CreateRoundedRect(new RectangleF(x, y, keyW, keyH), 2.8f))
                        {
                            g.FillPath(pressed ? activeKey : normalKey, kp);
                        }
                    }
                }
            }
        }

        private static PointF DrawMouseAndPad(Graphics g, AnimationEngine engine, Color accent)
        {
            RectangleF padRect = new RectangleF(184f, 161f, 92f, 40f);
            using (GraphicsPath pad = CreateRoundedRect(padRect, 10f))
            using (SolidBrush pb = new SolidBrush(Color.FromArgb(255, 61, 66, 82)))
            using (Pen pp = new Pen(Color.FromArgb(255, 36, 38, 48), 1.8f))
            {
                g.FillPath(pb, pad);
                g.DrawPath(pp, pad);
            }

            float mx = padRect.X + 18f + engine.SmoothedMouse.X * (padRect.Width - 36f);
            float my = padRect.Y + 12f + engine.SmoothedMouse.Y * (padRect.Height - 24f);
            RectangleF mouseRect = new RectangleF(mx - 13f, my - 9f, 26f, 18f);

            using (GraphicsPath mp = CreateRoundedRect(mouseRect, 8f))
            using (SolidBrush mb = new SolidBrush(Color.FromArgb(255, 245, 247, 252)))
            using (SolidBrush ab = new SolidBrush(accent))
            using (Pen border = new Pen(Color.FromArgb(255, 41, 43, 54), 2.0f))
            using (Pen wheel = new Pen(Color.FromArgb(255, 82, 87, 102), 1.8f))
            {
                g.FillPath(mb, mp);

                if (engine.IsLeftMouseDown)
                {
                    using (GraphicsPath lb = CreateRoundedRect(new RectangleF(mouseRect.X + 1f, mouseRect.Y + 1f, mouseRect.Width / 2f - 1f, 8f), 4f))
                    {
                        g.FillPath(ab, lb);
                    }
                }
                if (engine.IsRightMouseDown)
                {
                    using (GraphicsPath rb = CreateRoundedRect(new RectangleF(mouseRect.X + mouseRect.Width / 2f, mouseRect.Y + 1f, mouseRect.Width / 2f - 1f, 8f), 4f))
                    {
                        g.FillPath(ab, rb);
                    }
                }

                g.DrawPath(border, mp);
                wheel.StartCap = LineCap.Round;
                wheel.EndCap = LineCap.Round;
                g.DrawLine(wheel, mx, mouseRect.Y + 2f, mx, mouseRect.Y + 7f);
            }

            return new PointF(mx, my);
        }

        private static void DrawBongoDrums(Graphics g, float leftImpact, float rightImpact)
        {
            DrawSingleBongo(g, new PointF(108f, 176f), 34f, 14f, 24f, leftImpact);
            DrawSingleBongo(g, new PointF(212f, 176f), 30f, 13f, 22f, rightImpact);
        }

        private static void DrawSingleBongo(Graphics g, PointF center, float radiusX, float radiusY, float bodyHeight, float impact)
        {
            float rx = radiusX * (1f + impact * 0.08f);
            float ry = radiusY * (1f - impact * 0.14f);
            float cy = center.Y + impact * 2.5f;

            using (GraphicsPath shell = new GraphicsPath())
            {
                shell.AddLine(center.X - rx, cy, center.X - rx * 0.80f, cy + bodyHeight);
                AddQuadCurve(shell, center.X - rx * 0.80f, cy + bodyHeight, center.X, cy + bodyHeight + 10f, center.X + rx * 0.80f, cy + bodyHeight);
                shell.AddLine(center.X + rx * 0.80f, cy + bodyHeight, center.X + rx, cy);
                shell.CloseFigure();

                using (LinearGradientBrush gb = new LinearGradientBrush(
                    new PointF(center.X - rx, cy),
                    new PointF(center.X + rx, cy),
                    Color.FromArgb(255, 199, 112, 56),
                    Color.FromArgb(255, 143, 71, 33)))
                using (Pen sp = new Pen(Color.FromArgb(255, 66, 36, 20), 2.5f))
                {
                    sp.LineJoin = LineJoin.Round;
                    g.FillPath(gb, shell);
                    g.DrawPath(sp, shell);
                }
            }

            using (GraphicsPath hoop = new GraphicsPath())
            using (Pen hp = new Pen(Color.FromArgb(255, 240, 199, 107), 3.0f))
            {
                hp.StartCap = LineCap.Round;
                hp.EndCap = LineCap.Round;
                AddQuadCurve(hoop, center.X - rx * 0.94f, cy + 8f, center.X, cy + 16f, center.X + rx * 0.94f, cy + 8f);
                g.DrawPath(hp, hoop);
            }

            RectangleF headRect = new RectangleF(center.X - rx, cy - ry, rx * 2f, ry * 2f);
            using (SolidBrush hb = new SolidBrush(Color.FromArgb(255, 252, 240, 214)))
            using (Pen hp = new Pen(Color.FromArgb(255, 87, 48, 26), 2.8f))
            {
                g.FillEllipse(hb, headRect);
                g.DrawEllipse(hp, headRect);
            }

            if (impact > 0.08f)
            {
                float insetX = rx * (1f - impact) * 0.4f;
                float insetY = ry * (1f - impact) * 0.4f;
                RectangleF rip = new RectangleF(headRect.X + insetX, headRect.Y + insetY, Math.Max(2f, headRect.Width - insetX * 2f), Math.Max(2f, headRect.Height - insetY * 2f));
                using (Pen rp = new Pen(Color.FromArgb(ClampByte(impact * 178f), 245, 140, 61), 2.0f))
                {
                    g.DrawEllipse(rp, rip);
                }
            }
        }

        // MARK: - Animated Paws

        private static void DrawKeyboardPaw(Graphics g, bool isRight, float column, float downAmount, CatBreedInfo breed, bool isCompactDesk, TransitionTransform trans)
        {
            float targetX = isCompactDesk ? (58f + (column / 0.5f) * 90f) : (68f + column * 184f);
            float restX = isRight ? 222f : 98f;
            float pawX = restX + (targetX - restX) * (0.35f + downAmount * 0.65f);
            float pawY = 136f + (171f - 136f) * downAmount;

            DrawPawSprite(g, new PointF(pawX, pawY), isRight, downAmount, breed, trans);

            if (downAmount > 0.65f)
            {
                float lx = pawX + (isRight ? 18f : -18f);
                using (Pen lp = new Pen(Color.FromArgb(ClampByte(downAmount * 215f), breed.Palette.AccentColor), 2.2f))
                {
                    lp.StartCap = LineCap.Round;
                    lp.EndCap = LineCap.Round;
                    g.DrawLine(lp, lx, pawY - 12f, lx + (isRight ? 7f : -7f), pawY - 18f);
                    g.DrawLine(lp, lx + (isRight ? 3f : -3f), pawY - 4f, lx + (isRight ? 11f : -11f), pawY - 6f);
                }
            }
        }

        private static void DrawBongoPaw(Graphics g, bool isRight, float downAmount, CatBreedInfo breed, TransitionTransform trans)
        {
            float pawX = isRight ? 210f : 110f;
            float pawY = 130f + (169f - 130f) * downAmount;
            DrawPawSprite(g, new PointF(pawX, pawY), isRight, downAmount, breed, trans);
        }

        private static void DrawMousePaw(Graphics g, PointF mouseCenter, float clickDown, CatBreedInfo breed, TransitionTransform trans)
        {
            CatPalette p = breed.Palette;
            PointF shoulder = new PointF(220f, 146f);
            PointF pawTip = new PointF(mouseCenter.X + 2f, mouseCenter.Y - 3f + clickDown * 2.0f);

            GraphicsState st = g.Save();
            g.TranslateTransform(shoulder.X, shoulder.Y);
            g.ScaleTransform(trans.ScaleX, trans.ScaleY);
            g.TranslateTransform(-shoulder.X, -shoulder.Y);

            Color fur = (breed.Id == CatBreedId.Ragdoll) ? p.MarkingColor : p.BaseFur;
            using (GraphicsPath arm = new GraphicsPath())
            {
                AddQuadCurve(arm, shoulder.X, shoulder.Y, (shoulder.X + pawTip.X) / 2f + 12f, shoulder.Y + 8f, pawTip.X, pawTip.Y);
                if (breed.Id == CatBreedId.MidnightBlack)
                {
                    using (Pen rim = new Pen(Color.FromArgb(52, 255, 255, 255), 24f))
                    {
                        rim.StartCap = LineCap.Round;
                        rim.EndCap = LineCap.Round;
                        g.DrawPath(rim, arm);
                    }
                }
                using (Pen outlineP = new Pen(p.Outline, 21f))
                using (Pen furP = new Pen(fur, 15f))
                {
                    outlineP.StartCap = LineCap.Round;
                    outlineP.EndCap = LineCap.Round;
                    furP.StartCap = LineCap.Round;
                    furP.EndCap = LineCap.Round;
                    g.DrawPath(outlineP, arm);
                    g.DrawPath(furP, arm);
                }
            }

            RectangleF tip = new RectangleF(pawTip.X - 11f, pawTip.Y - 8f, 22f, 16f);
            using (SolidBrush fb = new SolidBrush(fur))
            using (Pen op = new Pen(p.Outline, 2.8f))
            {
                g.FillEllipse(fb, tip);
                g.DrawEllipse(op, tip);
            }

            g.Restore(st);
        }

        private static void DrawPawSprite(Graphics g, PointF center, bool isRight, float downAmount, CatBreedInfo breed, TransitionTransform trans)
        {
            CatPalette p = breed.Palette;
            Color fur = p.BaseFur;
            if (breed.Id == CatBreedId.Ragdoll) fur = p.MarkingColor;
            else if (breed.Id == CatBreedId.Calico) fur = isRight ? p.BaseFur : p.MarkingColor;

            GraphicsState st = g.Save();
            g.TranslateTransform(center.X, center.Y);
            float angleDeg = (isRight ? 1f : -1f) * (1f - downAmount) * 19.5f;
            g.RotateTransform(angleDeg);
            g.ScaleTransform((1f + downAmount * 0.16f) * trans.ScaleX, (1f - downAmount * 0.14f) * trans.ScaleY);

            RectangleF pawRect = new RectangleF(-14f, -11f, 28f, 22f);
            if (breed.Id == CatBreedId.MidnightBlack)
            {
                using (Pen rim = new Pen(Color.FromArgb(52, 255, 255, 255), 5f))
                {
                    g.DrawEllipse(rim, pawRect);
                }
            }
            using (SolidBrush fb = new SolidBrush(fur))
            using (Pen op = new Pen(p.Outline, 3.0f))
            {
                g.FillEllipse(fb, pawRect);
                g.DrawEllipse(op, pawRect);
            }

            // Cute paw pads when paw is lifted
            if (downAmount < 0.45f)
            {
                int padAlpha = ClampByte((1f - downAmount / 0.45f) * 255f);
                using (SolidBrush padB = new SolidBrush(Color.FromArgb(padAlpha, p.PawPadColor)))
                {
                    g.FillEllipse(padB, -5.5f, 0f, 11f, 7.5f);
                    g.FillEllipse(padB, -8.8f, -5.5f, 4.6f, 4.6f);
                    g.FillEllipse(padB, -2.3f, -5.5f, 4.6f, 4.6f);
                    g.FillEllipse(padB, 4.2f, -5.5f, 4.6f, 4.6f);
                }
            }

            g.Restore(st);
        }

        // MARK: - Particles

        private static void DrawParticles(Graphics g, List<FloatingParticle> particles)
        {
            for (int i = 0; i < particles.Count; i++)
            {
                FloatingParticle p = particles[i];
                double progress = p.Age / p.Lifetime;
                double alphaD = Math.Max(0.0, 1.0 - progress);
                int alpha = ClampByte(alphaD * 255.0);
                if (alpha <= 1) continue;

                switch (p.Kind)
                {
                    case ParticleKind.Spark:
                        {
                            float r = p.Size * (float)(1.0 - progress * 0.5);
                            using (SolidBrush sb = new SolidBrush(Color.FromArgb(alpha, p.Color)))
                            {
                                g.FillEllipse(sb, p.X - r / 2f, p.Y - r / 2f, r, r);
                            }
                            break;
                        }
                    case ParticleKind.Note:
                    case ParticleKind.Heart:
                        {
                            GraphicsState st = g.Save();
                            g.TranslateTransform(p.X, p.Y);
                            g.RotateTransform((float)(p.Rotation * 180.0 / Math.PI));
                            using (Font f = new Font("Segoe UI Symbol", p.Size, FontStyle.Bold, GraphicsUnit.Pixel))
                            using (SolidBrush sb = new SolidBrush(Color.FromArgb(alpha, p.Color)))
                            {
                                DrawCenteredString(g, p.Glyph ?? "\u266A", f, sb, 0f, 0f);
                            }
                            g.Restore(st);
                            break;
                        }
                    case ParticleKind.Zzz:
                        {
                            float s = p.Size * (float)(0.75 + progress * 0.45);
                            using (Font f = new Font("Segoe UI", s, FontStyle.Bold, GraphicsUnit.Pixel))
                            using (SolidBrush sb = new SolidBrush(Color.FromArgb(alpha, p.Color)))
                            {
                                DrawCenteredString(g, "Z", f, sb, p.X, p.Y);
                            }
                            break;
                        }
                    case ParticleKind.Puff:
                        {
                            float r = p.Size * (float)(0.65 + progress * 0.75);
                            using (SolidBrush sb = new SolidBrush(Color.FromArgb(ClampByte(alphaD * 224.0), p.Color)))
                            using (Pen sp = new Pen(Color.FromArgb(ClampByte(alphaD * 28.0), 0, 0, 0), 1.2f))
                            {
                                g.FillEllipse(sb, p.X - r / 2f, p.Y - r / 2f, r, r);
                                g.DrawEllipse(sp, p.X - r / 2f, p.Y - r / 2f, r, r);
                            }
                            break;
                        }
                    case ParticleKind.Star:
                        {
                            GraphicsState st = g.Save();
                            g.TranslateTransform(p.X, p.Y);
                            g.RotateTransform((float)(p.Rotation * 180.0 / Math.PI));
                            float r = p.Size * (float)(1.0 - progress * 0.3);
                            PointF[] pts = CreateFourPointStar(r);
                            using (SolidBrush sb = new SolidBrush(Color.FromArgb(alpha, p.Color)))
                            {
                                g.FillPolygon(sb, pts);
                            }
                            g.Restore(st);
                            break;
                        }
                    case ParticleKind.Shockwave:
                        {
                            float rad = p.Size * (float)(0.45 + progress * 1.45);
                            float lw = Math.Max(1.0f, 3.2f * (float)(1.0 - progress));
                            using (Pen rp = new Pen(Color.FromArgb(ClampByte(alphaD * 215.0), p.Color), lw))
                            {
                                g.DrawEllipse(rp, p.X - rad, p.Y - rad * 0.65f, rad * 2f, rad * 1.3f);
                            }
                            break;
                        }
                }
            }
        }

        // MARK: - Un-mirrored Overlays (Switch Toast, Hover Quick-Switch Dock, Stats HUD)

        private static void DrawSwitchToast(Graphics g, string text, double alphaD, Color accent)
        {
            int alpha = ClampByte(alphaD * 245.0);
            float y = 14f - (float)((1.0 - alphaD) * 8.0);

            using (Font f = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                SizeF sz = g.MeasureString(text, f);
                float w = sz.Width + 20f;
                float h = 23f;
                RectangleF pill = new RectangleF((BaseWidth - w) / 2f, y, w, h);

                using (GraphicsPath pp = CreateRoundedRect(pill, h / 2f))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(alpha, accent)))
                using (SolidBrush fg = new SolidBrush(Color.FromArgb(ClampByte(alphaD * 255.0), Color.White)))
                {
                    g.FillPath(bg, pp);
                    DrawCenteredString(g, text, f, fg, pill.X + pill.Width / 2f, pill.Y + pill.Height / 2f);
                }
            }
        }

        private static void DrawQuickSwitchDock(Graphics g, AppSettings settings, int hoveredDot, HudHitLayout hitLayout)
        {
            const float dockW = 216f;
            const float dockH = 23f;
            float x = (BaseWidth - dockW) / 2f;
            float y = settings.ShowStatsHUD ? 202f : 220f;
            RectangleF dockRect = new RectangleF(x, y, dockW, dockH);
            hitLayout.DockBounds = dockRect;

            using (GraphicsPath dp = CreateRoundedRect(dockRect, dockH / 2f))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(182, 18, 20, 26)))
            using (Pen border = new Pen(Color.FromArgb(60, 255, 255, 255), 1.0f))
            {
                g.FillPath(bg, dp);
                g.DrawPath(border, dp);
            }

            // 6 Breed Swatch Dots
            float curX = x + 11f;
            float dotY = y + (dockH - 14f) / 2f;
            for (int i = 0; i < CatCatalog.All.Length; i++)
            {
                CatBreedInfo info = CatCatalog.All[i];
                bool selected = (settings.SelectedBreed == info.Id);
                bool hovered = (hoveredDot == i);
                float size = (selected || hovered) ? 15f : 13.5f;
                float dy = y + (dockH - size) / 2f;
                RectangleF dotRect = new RectangleF(curX, dy, size, size);
                hitLayout.BreedDotRects[i] = new RectangleF(curX - 2f, y, 18f, dockH);

                using (SolidBrush sw = new SolidBrush(info.Palette.SwatchColor))
                {
                    g.FillEllipse(sw, dotRect);
                }

                if (info.Id == CatBreedId.Calico || info.Id == CatBreedId.TuxedoCow)
                {
                    using (SolidBrush mk = new SolidBrush(info.Palette.MarkingColor))
                    {
                        g.FillPie(mk, dotRect.X + 0.5f, dotRect.Y + 0.5f, dotRect.Width - 1f, dotRect.Height - 1f, -35f, 155f);
                    }
                }

                using (Pen ring = new Pen(selected ? Color.White : Color.FromArgb(90, 0, 0, 0), selected ? 2.0f : 1.0f))
                {
                    g.DrawEllipse(ring, dotRect);
                }

                curX += 19.5f;
            }

            // Divider
            using (Pen div = new Pen(Color.FromArgb(85, 255, 255, 255), 1f))
            {
                g.DrawLine(div, curX + 2f, y + 5f, curX + 2f, y + dockH - 5f);
            }

            // Mode toggle chip
            RectangleF modeRect = new RectangleF(curX + 7f, y + 3.5f, 44f, dockH - 7f);
            hitLayout.ModeButtonRect = modeRect;
            using (GraphicsPath mp = CreateRoundedRect(modeRect, 8f))
            using (SolidBrush mb = new SolidBrush(Color.FromArgb(52, 255, 255, 255)))
            using (Font mf = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (SolidBrush tf = new SolidBrush(Color.White))
            {
                g.FillPath(mb, mp);
                DrawCenteredString(g, DeskModeHelper.GetShortName(settings.DeskMode), mf, tf, modeRect.X + modeRect.Width / 2f, modeRect.Y + modeRect.Height / 2f);
            }

            // Settings gear button
            RectangleF setRect = new RectangleF(modeRect.Right + 5f, y + 3.5f, 24f, dockH - 7f);
            hitLayout.SettingsButtonRect = setRect;
            using (GraphicsPath sp = CreateRoundedRect(setRect, 8f))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
            using (Font sf = new Font("Segoe UI Symbol", 11f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush tf = new SolidBrush(Color.White))
            {
                g.FillPath(sb, sp);
                DrawCenteredString(g, "\u2699", sf, tf, setRect.X + setRect.Width / 2f, setRect.Y + setRect.Height / 2f);
            }
        }

        private static void DrawStatsPill(Graphics g, AppSettings settings, AnimationEngine engine)
        {
            string label = string.Format("KEY {0}", settings.TotalKeystrokes);
            if (engine.LiveWPM > 0 || engine.ComboCount > 0)
            {
                string badge = engine.FeverLevel >= 2 ? " [HOT]" : (engine.FeverLevel == 1 ? " [FAST]" : "");
                label = string.Format("KEY {0}  |  {1} WPM{2}", settings.TotalKeystrokes, engine.LiveWPM, badge);
            }

            using (Font f = new Font("Consolas", 10f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                SizeF sz = g.MeasureString(label, f);
                float w = sz.Width + 18f;
                const float h = 18f;
                RectangleF pill = new RectangleF((BaseWidth - w) / 2f, 228f, w, h);

                using (GraphicsPath pp = CreateRoundedRect(pill, h / 2f))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(148, 15, 17, 22)))
                using (Pen border = new Pen(Color.FromArgb(50, 255, 255, 255), 0.9f))
                using (SolidBrush fg = new SolidBrush(engine.FeverLevel >= 2 ? Color.FromArgb(255, 255, 214, 76) : Color.FromArgb(245, 255, 255, 255)))
                {
                    g.FillPath(bg, pp);
                    g.DrawPath(border, pp);
                    DrawCenteredString(g, label, f, fg, pill.X + pill.Width / 2f, pill.Y + pill.Height / 2f);
                }
            }
        }

        // MARK: - Mini Cat Portrait (for Settings Gallery & System Tray Icon)

        public static void DrawMiniPortrait(Graphics g, CatBreedInfo breed, RectangleF bounds)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            CatPalette p = breed.Palette;
            float scale = Math.Min(bounds.Width / 120f, bounds.Height / 100f);

            GraphicsState st = g.Save();
            g.TranslateTransform(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f + 8f * scale);
            g.ScaleTransform(scale, scale);

            for (int e = 0; e < 2; e++)
            {
                bool isRight = (e == 1);
                float dir = isRight ? 1f : -1f;
                using (GraphicsPath ear = new GraphicsPath())
                {
                    AddQuadCurve(ear, 16f * dir, -14f, 16f * dir, -36f, 34f * dir, -44f);
                    AddQuadCurve(ear, 34f * dir, -44f, 42f * dir, -26f, 38f * dir, -6f);
                    ear.CloseFigure();

                    Color earCol = p.BaseFur;
                    if (breed.Id == CatBreedId.Calico) earCol = isRight ? p.SecondaryMarking : p.MarkingColor;
                    else if (breed.Id == CatBreedId.Ragdoll || breed.Id == CatBreedId.TuxedoCow) earCol = p.MarkingColor;

                    using (SolidBrush eb = new SolidBrush(earCol))
                    using (Pen ep = new Pen(p.Outline, 2.8f))
                    {
                        ep.LineJoin = LineJoin.Round;
                        g.FillPath(eb, ear);
                        g.DrawPath(ep, ear);
                    }
                }
            }

            using (GraphicsPath head = new GraphicsPath())
            {
                head.AddEllipse(-40f, -30f, 80f, 64f);
                using (SolidBrush hb = new SolidBrush(p.BaseFur))
                {
                    g.FillPath(hb, head);
                }

                GraphicsState cs = g.Save();
                g.SetClip(head, CombineMode.Intersect);
                if (breed.Pattern == CatPattern.OrangeTabby)
                {
                    using (Pen sp = new Pen(p.MarkingColor, 4.5f))
                    {
                        sp.StartCap = LineCap.Round;
                        sp.EndCap = LineCap.Round;
                        g.DrawLine(sp, -10f, -30f, -10f, -15f);
                        g.DrawLine(sp, 0f, -30f, 0f, -15f);
                        g.DrawLine(sp, 10f, -30f, 10f, -15f);
                    }
                }
                else if (breed.Pattern == CatPattern.Calico)
                {
                    using (SolidBrush b1 = new SolidBrush(p.MarkingColor))
                    using (SolidBrush b2 = new SolidBrush(p.SecondaryMarking))
                    {
                        g.FillEllipse(b1, -44f, -34f, 42f, 34f);
                        g.FillEllipse(b2, 8f, -32f, 38f, 34f);
                    }
                }
                else if (breed.Pattern == CatPattern.Ragdoll)
                {
                    using (SolidBrush b1 = new SolidBrush(Color.FromArgb(215, p.MarkingColor)))
                    {
                        g.FillEllipse(b1, -30f, -12f, 26f, 24f);
                        g.FillEllipse(b1, 4f, -12f, 26f, 24f);
                    }
                }
                else if (breed.Pattern == CatPattern.TuxedoCow)
                {
                    using (SolidBrush b1 = new SolidBrush(p.MarkingColor))
                    {
                        g.FillEllipse(b1, -42f, -34f, 46f, 38f);
                    }
                }
                g.Restore(cs);

                using (Pen hp = new Pen(p.Outline, 3.0f))
                {
                    g.DrawPath(hp, head);
                }
            }

            using (SolidBrush eb = new SolidBrush(p.EyeColor))
            using (SolidBrush wb = new SolidBrush(Color.White))
            using (SolidBrush bb = new SolidBrush(Color.FromArgb(140, p.BlushColor)))
            {
                g.FillEllipse(eb, -20.5f, -6f, 11f, 11f);
                g.FillEllipse(eb, 9.5f, -6f, 11f, 11f);
                g.FillEllipse(wb, -18.5f, -4.2f, 3.4f, 3.4f);
                g.FillEllipse(wb, 11.5f, -4.2f, 3.4f, 3.4f);
                g.FillEllipse(bb, -29f, 5f, 11f, 6f);
                g.FillEllipse(bb, 18f, 5f, 11f, 6f);
            }

            Color mc = (breed.Id == CatBreedId.MidnightBlack) ? Color.FromArgb(210, 255, 255, 255) : p.Outline;
            using (GraphicsPath m = new GraphicsPath())
            using (Pen mp = new Pen(mc, 2.2f))
            {
                mp.StartCap = LineCap.Round;
                mp.EndCap = LineCap.Round;
                AddQuadCurve(m, -7f, 8f, -3.5f, 13f, 0f, 8f);
                AddQuadCurve(m, 0f, 8f, 3.5f, 13f, 7f, 8f);
                g.DrawPath(mp, m);
            }

            g.Restore(st);
        }

        public static Icon CreateAppIcon(CatBreedId breedId)
        {
            using (Bitmap bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath bg = CreateRoundedRect(new RectangleF(1f, 1f, 30f, 30f), 8f))
                    using (LinearGradientBrush gb = new LinearGradientBrush(
                        new PointF(0f, 0f),
                        new PointF(32f, 32f),
                        Color.FromArgb(255, 255, 200, 214),
                        Color.FromArgb(255, 252, 226, 184)))
                    {
                        g.FillPath(gb, bg);
                    }
                    DrawMiniPortrait(g, CatCatalog.Get(breedId), new RectangleF(1f, 2f, 30f, 28f));
                }
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)tmp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        // MARK: - Geometry & Drawing Helpers

        private static void AddQuadCurve(GraphicsPath path, float x0, float y0, float cx, float cy, float x1, float y1)
        {
            // Convert quadratic Bezier (P0, C, P1) to exact cubic Bezier (P0, CP1, CP2, P1)
            float cp1x = x0 + (2f / 3f) * (cx - x0);
            float cp1y = y0 + (2f / 3f) * (cy - y0);
            float cp2x = x1 + (2f / 3f) * (cx - x1);
            float cp2y = y1 + (2f / 3f) * (cy - y1);
            path.AddBezier(x0, y0, cp1x, cp1y, cp2x, cp2y, x1, y1);
        }

        public static GraphicsPath CreateRoundedRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.1f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180f, 90f);
            path.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            path.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        private static PointF[] CreateFourPointStar(float radius)
        {
            PointF[] pts = new PointF[8];
            float inner = radius * 0.36f;
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4.0;
                float dist = (i % 2 == 0) ? radius : inner;
                pts[i] = new PointF((float)(Math.Cos(angle) * dist), (float)(Math.Sin(angle) * dist));
            }
            return pts;
        }

        private static void DrawCenteredString(Graphics g, string text, Font font, Brush brush, float cx, float cy)
        {
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, font, brush, cx, cy, sf);
            }
        }

        private static int ClampByte(double val)
        {
            if (val < 0.0) return 0;
            if (val > 255.0) return 255;
            return (int)val;
        }
    }
}
