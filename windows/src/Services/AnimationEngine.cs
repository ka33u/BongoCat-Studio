using System;
using System.Collections.Generic;
using System.Drawing;

namespace BongoCatWin
{
    public enum SleepState
    {
        Awake,
        Drowsy,
        Sleeping
    }

    public enum ParticleKind
    {
        Spark,
        Note,
        Heart,
        Zzz,
        Puff,
        Star,
        Shockwave
    }

    public sealed class FloatingParticle
    {
        public ParticleKind Kind;
        public string Glyph;
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public double Age;
        public double Lifetime;
        public float Size;
        public double Rotation;
        public double RotationSpeed;
        public Color Color;
    }

    public sealed class AnimationEngine
    {
        public static readonly AnimationEngine Shared = new AnimationEngine();

        private readonly AppSettings _settings = AppSettings.Shared;
        private readonly Random _rng = new Random();

        // Displayed breed (swaps at peak of magic cloud puff!)
        public CatBreedId DisplayedBreed;
        private CatBreedId _pendingBreed;
        private bool _hasPendingBreed;
        private bool _hasSwappedDuringTransition;

        // Breed switch transition state
        public bool IsTransitioning;
        public double TransitionProgress;
        public string SwitchBannerText;
        public double SwitchBannerAlpha;

        // Paw & keyboard state
        public float LeftPawDown;
        public float RightPawDown;
        public float LeftPawColumn = 0.25f;
        public float RightPawColumn = 0.75f;
        public readonly Dictionary<int, double> ActiveKeyIndices = new Dictionary<int, double>();

        // Bongo drum impacts
        public float LeftDrumImpact;
        public float RightDrumImpact;

        // Mouse tracking (normalized 0..1)
        public PointF MouseNormalized = new PointF(0.5f, 0.5f);
        public PointF SmoothedMouse = new PointF(0.5f, 0.5f);
        public bool IsLeftMouseDown;
        public bool IsRightMouseDown;
        public float MouseClickImpact;

        // Body & face dynamics
        public double Time;
        public float HeadBob;
        public float HeadTilt;
        public float BlinkProgress;
        public float LeftEarTwitch;
        public float RightEarTwitch;
        public SleepState SleepState = SleepState.Awake;
        public double WakeStartleTimer;
        public double PetHappyTimer;
        public double YawnProgress;

        // Typing speed / Combo / Fever
        public int LiveWPM;
        public int ComboCount;
        public int FeverLevel;

        // Particles
        public readonly List<FloatingParticle> Particles = new List<FloatingParticle>();

        // Internal bookkeeping
        private DateTime _lastTickUtc = DateTime.UtcNow;
        private DateTime _lastActivityUtc = DateTime.UtcNow;
        private double _leftPawHoldUntil;
        private double _rightPawHoldUntil;
        private bool _isLeftKeyPhysicallyDown;
        private bool _isRightKeyPhysicallyDown;
        private double _nextBlinkTime = 2.6;
        private bool _isBlinking;
        private double _blinkElapsed;
        private double _nextEarTwitchTime = 4.0;
        private double _nextZzzTime;
        private double _nextYawnTime = 8.0;
        private readonly List<DateTime> _keystrokeTimestamps = new List<DateTime>();
        private double _bannerHoldTimer;
        private bool _alternatePawToggle;

        private static readonly string[] NoteGlyphs = new string[] { "\u266A", "\u266B", "\u266C", "\u2669" };

        private AnimationEngine()
        {
            DisplayedBreed = _settings.SelectedBreed;
        }

        public void SwitchBreed(CatBreedId newBreed)
        {
            if (newBreed == _settings.SelectedBreed && !IsTransitioning && DisplayedBreed == newBreed)
            {
                PetCat();
                return;
            }

            _settings.SelectedBreed = newBreed;
            _pendingBreed = newBreed;
            _hasPendingBreed = true;
            _hasSwappedDuringTransition = false;
            IsTransitioning = true;
            TransitionProgress = 0.0;

            CatBreedInfo info = CatCatalog.Get(newBreed);
            SwitchBannerText = string.Format("\u2728 {0} \u00B7 {1}", info.DisplayName, info.EnglishName);
            SwitchBannerAlpha = 1.0;
            _bannerHoldTimer = 2.1;

            WakeUpIfNeeded(false);
            SoundSynth.Shared.PlaySwitchChime();
        }

        public void CycleNextBreed()
        {
            SwitchBreed(CatCatalog.Next(_settings.SelectedBreed));
        }

        public void CyclePreviousBreed()
        {
            SwitchBreed(CatCatalog.Previous(_settings.SelectedBreed));
        }

        public void PetCat()
        {
            WakeUpIfNeeded(false);
            _lastActivityUtc = DateTime.UtcNow;
            PetHappyTimer = 1.6;
            HeadBob = Math.Min(HeadBob + 0.55f, 1.0f);
            LeftEarTwitch = 1.0f;
            RightEarTwitch = 1.0f;

            for (int i = 0; i < 5; i++)
            {
                float spread = (i - 2) * 16f + RandFloat(-6f, 6f);
                Particles.Add(new FloatingParticle
                {
                    Kind = ParticleKind.Heart,
                    Glyph = "\u2665",
                    X = 160f + spread,
                    Y = 88f + RandFloat(-10f, 10f),
                    Vx = RandFloat(-18f, 18f),
                    Vy = RandFloat(-68f, -42f),
                    Lifetime = RandDouble(0.9, 1.35),
                    Size = RandFloat(12f, 17f),
                    Rotation = RandDouble(-0.25, 0.25),
                    RotationSpeed = RandDouble(-0.6, 0.6),
                    Color = Color.FromArgb(255, 255, 107, 158)
                });
            }
        }

        public void TriggerKeyPress(bool isRightSide, bool isDoublePaw, float? keyColumn, int? keyIndex)
        {
            DateTime now = DateTime.UtcNow;
            WakeUpIfNeeded(true);
            _lastActivityUtc = now;
            _keystrokeTimestamps.Add(now);
            _settings.TotalKeystrokes = _settings.TotalKeystrokes + 1;
            ComboCount++;

            DeskMode mode = _settings.DeskMode;
            bool useLeft;
            bool useRight;

            if (mode == DeskMode.Standard)
            {
                useLeft = true;
                useRight = false;
            }
            else if (isDoublePaw)
            {
                useLeft = true;
                useRight = true;
            }
            else
            {
                useLeft = !isRightSide;
                useRight = isRightSide;
            }

            if (useLeft)
            {
                _isLeftKeyPhysicallyDown = true;
                _leftPawHoldUntil = Time + 0.085;
                LeftPawDown = 1.0f;
                LeftPawColumn = keyColumn.HasValue
                    ? Clamp(keyColumn.Value, 0.08f, 0.48f)
                    : RandFloat(0.14f, 0.42f);

                if (mode == DeskMode.Bongo)
                {
                    LeftDrumImpact = 1.0f;
                    SpawnBongoFX(false);
                    SoundSynth.Shared.PlayBongo(false);
                }
                else
                {
                    SpawnKeyImpactFX(92f + LeftPawColumn * 95f, 174f);
                    SoundSynth.Shared.PlayKeyThock();
                }
            }

            if (useRight)
            {
                _isRightKeyPhysicallyDown = true;
                _rightPawHoldUntil = Time + 0.085;
                RightPawDown = 1.0f;
                RightPawColumn = keyColumn.HasValue
                    ? Clamp(keyColumn.Value, 0.52f, 0.92f)
                    : RandFloat(0.58f, 0.86f);

                if (mode == DeskMode.Bongo)
                {
                    RightDrumImpact = 1.0f;
                    SpawnBongoFX(true);
                    SoundSynth.Shared.PlayBongo(true);
                }
                else
                {
                    SpawnKeyImpactFX(118f + RightPawColumn * 115f, 172f);
                    SoundSynth.Shared.PlayKeyThock();
                }
            }

            int idx = keyIndex.HasValue ? keyIndex.Value : (useRight ? _rng.Next(12, 24) : _rng.Next(0, 12));
            ActiveKeyIndices[idx] = 0.16;

            HeadBob = Math.Min(HeadBob + 0.42f, 1.0f);
            if (useLeft && !useRight) HeadTilt = -0.055f;
            else if (useRight && !useLeft) HeadTilt = 0.055f;
            else HeadTilt = RandFloat(-0.04f, 0.04f);

            if (FeverLevel >= 2 && _rng.NextDouble() < 0.45)
            {
                SpawnFeverSpark();
            }
        }

        public void TriggerKeyRelease(bool isRightSide)
        {
            if (_settings.DeskMode == DeskMode.Standard)
            {
                _isLeftKeyPhysicallyDown = false;
            }
            else if (isRightSide)
            {
                _isRightKeyPhysicallyDown = false;
            }
            else
            {
                _isLeftKeyPhysicallyDown = false;
            }
        }

        public void TriggerDemoBeat()
        {
            _alternatePawToggle = !_alternatePawToggle;
            float col = _alternatePawToggle ? RandFloat(0.56f, 0.88f) : RandFloat(0.12f, 0.44f);
            TriggerKeyPress(_alternatePawToggle, false, col, null);

            if (_settings.DeskMode == DeskMode.Standard)
            {
                double t = Time * 1.4;
                float nx = 0.5f + 0.32f * (float)Math.Sin(t);
                float ny = 0.5f + 0.25f * (float)Math.Cos(t * 1.3);
                UpdateMousePosition(nx, ny);
            }
        }

        public void UpdateMousePosition(float nx, float ny)
        {
            float cx = Clamp(nx, 0f, 1f);
            float cy = Clamp(ny, 0f, 1f);
            float delta = Math.Abs(cx - MouseNormalized.X) + Math.Abs(cy - MouseNormalized.Y);
            MouseNormalized = new PointF(cx, cy);
            if (delta > 0.03f)
            {
                _lastActivityUtc = DateTime.UtcNow;
                if (SleepState == SleepState.Sleeping)
                {
                    WakeUpIfNeeded(false);
                }
            }
        }

        public void TriggerMouseClick(bool isRight, bool isDown)
        {
            if (isRight) IsRightMouseDown = isDown;
            else IsLeftMouseDown = isDown;

            if (isDown)
            {
                WakeUpIfNeeded(false);
                _lastActivityUtc = DateTime.UtcNow;
                _settings.TotalMouseClicks = _settings.TotalMouseClicks + 1;
                MouseClickImpact = 1.0f;
                HeadBob = Math.Min(HeadBob + 0.22f, 1.0f);

                if (_settings.DeskMode == DeskMode.Standard)
                {
                    float mx = 224f + (SmoothedMouse.X - 0.5f) * 44f;
                    float my = 166f + (SmoothedMouse.Y - 0.5f) * 20f;
                    Particles.Add(new FloatingParticle
                    {
                        Kind = ParticleKind.Shockwave,
                        X = mx,
                        Y = my,
                        Lifetime = 0.28,
                        Size = 16f,
                        Color = CatCatalog.Get(DisplayedBreed).Palette.AccentColor
                    });
                }
            }
        }

        public void Tick()
        {
            DateTime now = DateTime.UtcNow;
            double dt = Math.Min((now - _lastTickUtc).TotalSeconds, 0.05);
            if (dt < 0.001) dt = 0.016;
            _lastTickUtc = now;
            Time += dt;

            // 1. Smooth mouse lerp
            float mouseLerp = (float)Math.Min(1.0, dt * 22.0);
            SmoothedMouse = new PointF(
                SmoothedMouse.X + (MouseNormalized.X - SmoothedMouse.X) * mouseLerp,
                SmoothedMouse.Y + (MouseNormalized.Y - SmoothedMouse.Y) * mouseLerp
            );

            // 2. Paw spring decay
            float decay = (float)(dt * 14.0);
            if (!_isLeftKeyPhysicallyDown && Time >= _leftPawHoldUntil)
                LeftPawDown = Math.Max(0f, LeftPawDown - decay);
            if (!_isRightKeyPhysicallyDown && Time >= _rightPawHoldUntil)
                RightPawDown = Math.Max(0f, RightPawDown - decay);

            // 3. Impacts & head physics decay
            LeftDrumImpact = Math.Max(0f, LeftDrumImpact - (float)(dt * 5.8));
            RightDrumImpact = Math.Max(0f, RightDrumImpact - (float)(dt * 5.8));
            MouseClickImpact = Math.Max(0f, MouseClickImpact - (float)(dt * 7.5));
            HeadBob = Math.Max(0f, HeadBob - (float)(dt * 5.0));
            HeadTilt += (0f - HeadTilt) * (float)Math.Min(1.0, dt * 8.5);
            LeftEarTwitch = Math.Max(0f, LeftEarTwitch - (float)(dt * 4.5));
            RightEarTwitch = Math.Max(0f, RightEarTwitch - (float)(dt * 4.5));

            if (WakeStartleTimer > 0) WakeStartleTimer = Math.Max(0.0, WakeStartleTimer - dt);
            if (PetHappyTimer > 0) PetHappyTimer = Math.Max(0.0, PetHappyTimer - dt);

            // 4. Keycap glow decay
            if (ActiveKeyIndices.Count > 0)
            {
                List<int> keys = new List<int>(ActiveKeyIndices.Keys);
                for (int i = 0; i < keys.Count; i++)
                {
                    int k = keys[i];
                    double rem = ActiveKeyIndices[k] - dt;
                    if (rem <= 0) ActiveKeyIndices.Remove(k);
                    else ActiveKeyIndices[k] = rem;
                }
            }

            // 5. WPM & Fever calculation
            DateTime cutoff = now.AddSeconds(-5.0);
            while (_keystrokeTimestamps.Count > 0 && _keystrokeTimestamps[0] < cutoff)
            {
                _keystrokeTimestamps.RemoveAt(0);
            }
            double cpm = _keystrokeTimestamps.Count * 12.0;
            LiveWPM = (int)Math.Round(cpm / 5.0);

            double idleSeconds = (now - _lastActivityUtc).TotalSeconds;
            if (idleSeconds > 2.2) ComboCount = 0;

            if (LiveWPM >= 75 || ComboCount >= 35) FeverLevel = 2;
            else if (LiveWPM >= 38 || ComboCount >= 14) FeverLevel = 1;
            else FeverLevel = 0;

            // 6. Idle sleep / drowsy / yawn state machine
            if (_settings.EnableAutoSleep && !_settings.DemoMode)
            {
                if (idleSeconds > 32.0)
                {
                    SleepState = SleepState.Sleeping;
                    YawnProgress = 0.0;
                    if (Time >= _nextZzzTime)
                    {
                        _nextZzzTime = Time + 1.25;
                        Particles.Add(new FloatingParticle
                        {
                            Kind = ParticleKind.Zzz,
                            Glyph = "Z",
                            X = 214f + RandFloat(-4f, 6f),
                            Y = 66f,
                            Vx = RandFloat(8f, 18f),
                            Vy = RandFloat(-26f, -18f),
                            Lifetime = 2.1,
                            Size = RandFloat(12f, 17f),
                            Color = Color.FromArgb(255, 122, 166, 250)
                        });
                    }
                }
                else if (idleSeconds > 14.0)
                {
                    SleepState = SleepState.Drowsy;
                    if (Time >= _nextYawnTime && YawnProgress <= 0.0)
                    {
                        YawnProgress = 0.01;
                        _nextYawnTime = Time + RandDouble(7.0, 11.0);
                    }
                }
                else
                {
                    SleepState = SleepState.Awake;
                    YawnProgress = 0.0;
                }
            }
            else
            {
                SleepState = SleepState.Awake;
                YawnProgress = 0.0;
            }

            if (YawnProgress > 0.0)
            {
                YawnProgress += dt * 0.72;
                if (YawnProgress >= 1.0) YawnProgress = 0.0;
            }

            // 7. Natural blinking & ear twitches
            if (SleepState == SleepState.Awake && PetHappyTimer <= 0.0 && !IsTransitioning)
            {
                if (_isBlinking)
                {
                    _blinkElapsed += dt;
                    const double blinkDuration = 0.16;
                    if (_blinkElapsed >= blinkDuration)
                    {
                        _isBlinking = false;
                        BlinkProgress = 0f;
                        _nextBlinkTime = Time + RandDouble(2.2, 5.2);
                    }
                    else
                    {
                        BlinkProgress = (float)Math.Sin((_blinkElapsed / blinkDuration) * Math.PI);
                    }
                }
                else if (Time >= _nextBlinkTime)
                {
                    _isBlinking = true;
                    _blinkElapsed = 0.0;
                }

                if (Time >= _nextEarTwitchTime)
                {
                    _nextEarTwitchTime = Time + RandDouble(3.5, 8.0);
                    if (_rng.Next(2) == 0) LeftEarTwitch = 0.85f;
                    else RightEarTwitch = 0.85f;
                }
            }
            else
            {
                BlinkProgress = 0f;
                _isBlinking = false;
            }

            // 8. Breed Switch Transformation Choreography
            if (IsTransitioning)
            {
                TransitionProgress += dt / 0.58;
                if (TransitionProgress >= 0.36 && !_hasSwappedDuringTransition)
                {
                    _hasSwappedDuringTransition = true;
                    if (_hasPendingBreed)
                    {
                        DisplayedBreed = _pendingBreed;
                    }
                    SpawnBreedSwitchBurst(CatCatalog.Get(DisplayedBreed).Palette.AccentColor);
                }
                if (TransitionProgress >= 1.0)
                {
                    IsTransitioning = false;
                    TransitionProgress = 0.0;
                    _hasPendingBreed = false;
                }
            }

            // 9. Switch toast banner fade
            if (_bannerHoldTimer > 0.0)
            {
                _bannerHoldTimer -= dt;
                if (_bannerHoldTimer <= 0.45)
                {
                    SwitchBannerAlpha = Math.Max(0.0, _bannerHoldTimer / 0.45);
                }
                if (_bannerHoldTimer <= 0.0)
                {
                    SwitchBannerText = null;
                    SwitchBannerAlpha = 0.0;
                }
            }

            // 10. Update particles
            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                FloatingParticle p = Particles[i];
                p.Age += dt;
                if (p.Age >= p.Lifetime)
                {
                    Particles.RemoveAt(i);
                    continue;
                }

                p.X += p.Vx * (float)dt;
                p.Y += p.Vy * (float)dt;
                p.Rotation += p.RotationSpeed * dt;

                if (p.Kind == ParticleKind.Spark || p.Kind == ParticleKind.Star)
                {
                    p.Vy += 120f * (float)dt;
                }
                else if (p.Kind == ParticleKind.Puff)
                {
                    p.Vx *= 0.94f;
                    p.Vy *= 0.94f;
                }
            }
        }

        private void WakeUpIfNeeded(bool startle)
        {
            if (SleepState == SleepState.Sleeping)
            {
                SleepState = SleepState.Awake;
                if (startle)
                {
                    WakeStartleTimer = 0.65;
                    HeadBob = 0.9f;
                    LeftEarTwitch = 1.0f;
                    RightEarTwitch = 1.0f;
                }
            }
            else if (SleepState == SleepState.Drowsy)
            {
                SleepState = SleepState.Awake;
            }
        }

        private void SpawnKeyImpactFX(float x, float y)
        {
            Color accent = CatCatalog.Get(DisplayedBreed).Palette.AccentColor;
            int count = FeverLevel >= 2 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                double angle = RandDouble(-Math.PI * 0.9, -Math.PI * 0.1);
                double speed = RandDouble(35.0, 82.0);
                Particles.Add(new FloatingParticle
                {
                    Kind = ParticleKind.Spark,
                    X = x + RandFloat(-8f, 8f),
                    Y = y,
                    Vx = (float)(Math.Cos(angle) * speed),
                    Vy = (float)(Math.Sin(angle) * speed),
                    Lifetime = RandDouble(0.22, 0.38),
                    Size = RandFloat(3.5f, 6.0f),
                    Color = FeverLevel >= 2 ? Color.FromArgb(255, 255, 184, 46) : accent
                });
            }
        }

        private void SpawnBongoFX(bool isRight)
        {
            float cx = isRight ? 215f : 105f;
            float cy = 172f;
            Color accent = CatCatalog.Get(DisplayedBreed).Palette.AccentColor;

            Particles.Add(new FloatingParticle
            {
                Kind = ParticleKind.Shockwave,
                X = cx,
                Y = cy,
                Lifetime = 0.34,
                Size = 28f,
                Color = accent
            });

            Color noteColor = isRight
                ? Color.FromArgb(255, 255, 133, 89)
                : Color.FromArgb(255, 89, 184, 255);

            Particles.Add(new FloatingParticle
            {
                Kind = ParticleKind.Note,
                Glyph = NoteGlyphs[_rng.Next(NoteGlyphs.Length)],
                X = cx + RandFloat(-14f, 14f),
                Y = cy - 16f,
                Vx = RandFloat(-24f, 24f),
                Vy = RandFloat(-72f, -46f),
                Lifetime = RandDouble(0.75, 1.05),
                Size = RandFloat(15f, 20f),
                Rotation = RandDouble(-0.25, 0.25),
                RotationSpeed = RandDouble(-0.9, 0.9),
                Color = noteColor
            });
        }

        private void SpawnFeverSpark()
        {
            Particles.Add(new FloatingParticle
            {
                Kind = ParticleKind.Star,
                X = 160f + RandFloat(-65f, 65f),
                Y = 100f + RandFloat(-25f, 15f),
                Vx = RandFloat(-35f, 35f),
                Vy = RandFloat(-80f, -40f),
                Lifetime = RandDouble(0.55, 0.85),
                Size = RandFloat(7f, 11f),
                Rotation = RandDouble(0.0, 3.14),
                RotationSpeed = RandDouble(-4.0, 4.0),
                Color = Color.FromArgb(255, 255, 204, 56)
            });
        }

        private void SpawnBreedSwitchBurst(Color accent)
        {
            const float cx = 160f;
            const float cy = 115f;

            Particles.Add(new FloatingParticle
            {
                Kind = ParticleKind.Shockwave,
                X = cx,
                Y = cy,
                Lifetime = 0.45,
                Size = 56f,
                Color = accent
            });

            for (int i = 0; i < 10; i++)
            {
                double angle = (i / 10.0) * Math.PI * 2.0 + RandDouble(-0.2, 0.2);
                double speed = RandDouble(55.0, 110.0);
                Particles.Add(new FloatingParticle
                {
                    Kind = ParticleKind.Puff,
                    X = cx + (float)(Math.Cos(angle) * 18.0),
                    Y = cy + (float)(Math.Sin(angle) * 14.0),
                    Vx = (float)(Math.Cos(angle) * speed),
                    Vy = (float)(Math.Sin(angle) * speed),
                    Lifetime = RandDouble(0.42, 0.62),
                    Size = RandFloat(22f, 36f),
                    Color = Color.White
                });
            }

            Color[] starColors = new Color[]
            {
                accent,
                Color.FromArgb(255, 255, 209, 61),
                Color.FromArgb(255, 255, 140, 184),
                Color.FromArgb(255, 107, 199, 255)
            };

            for (int i = 0; i < 12; i++)
            {
                double angle = (i / 12.0) * Math.PI * 2.0 + RandDouble(-0.15, 0.15);
                double speed = RandDouble(75.0, 155.0);
                Particles.Add(new FloatingParticle
                {
                    Kind = ParticleKind.Star,
                    X = cx,
                    Y = cy,
                    Vx = (float)(Math.Cos(angle) * speed),
                    Vy = (float)(Math.Sin(angle) * speed) - 25f,
                    Lifetime = RandDouble(0.55, 0.85),
                    Size = RandFloat(8f, 14f),
                    Rotation = RandDouble(0.0, 6.28),
                    RotationSpeed = RandDouble(-6.0, 6.0),
                    Color = starColors[i % starColors.Length]
                });
            }
        }

        private float RandFloat(float min, float max)
        {
            return min + (float)_rng.NextDouble() * (max - min);
        }

        private double RandDouble(double min, double max)
        {
            return min + _rng.NextDouble() * (max - min);
        }

        private static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
