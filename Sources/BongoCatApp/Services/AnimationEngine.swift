import SwiftUI
import Combine

enum SleepState: Equatable {
    case awake
    case drowsy
    case sleeping
}

enum ParticleKind {
    case spark
    case note(String)
    case heart
    case zzz
    case puff
    case star
    case shockwave
}

struct FloatingParticle: Identifiable {
    let id = UUID()
    var kind: ParticleKind
    var x: CGFloat
    var y: CGFloat
    var vx: CGFloat
    var vy: CGFloat
    var age: Double = 0
    var lifetime: Double
    var size: CGFloat
    var rotation: Double = 0
    var rotationSpeed: Double = 0
    var color: Color
}

@MainActor
final class AnimationEngine: ObservableObject {
    static let shared = AnimationEngine()

    private let settings = AppSettings.shared

    // Displayed breed (swaps mid-transformation puff!)
    @Published private(set) var displayedBreed: CatBreed
    private var pendingBreed: CatBreed?
    private var hasSwappedDuringTransition = false

    // Breed switch transition animation (0 = idle, 0..1 = animating)
    @Published private(set) var isTransitioning: Bool = false
    @Published private(set) var transitionProgress: Double = 0
    @Published private(set) var switchBannerText: String?
    @Published private(set) var switchBannerAlpha: Double = 0

    // Paw & keyboard state
    @Published private(set) var leftPawDown: CGFloat = 0
    @Published private(set) var rightPawDown: CGFloat = 0
    @Published private(set) var leftPawColumn: CGFloat = 0.25   // 0..1 across keyboard
    @Published private(set) var rightPawColumn: CGFloat = 0.75  // 0..1 across keyboard
    @Published private(set) var activeKeyIndices: [Int: Double] = [:] // keyIndex -> remaining glow time

    // Bongo drum bounce
    @Published private(set) var leftDrumImpact: CGFloat = 0
    @Published private(set) var rightDrumImpact: CGFloat = 0

    // Mouse tracking (normalized 0..1)
    @Published private(set) var mouseNormalized: CGPoint = CGPoint(x: 0.5, y: 0.5)
    @Published private(set) var smoothedMouse: CGPoint = CGPoint(x: 0.5, y: 0.5)
    @Published private(set) var isLeftMouseDown: Bool = false
    @Published private(set) var isRightMouseDown: Bool = false
    @Published private(set) var mouseClickImpact: CGFloat = 0

    // Expressive body & face dynamics
    @Published private(set) var time: Double = 0
    @Published private(set) var headBob: CGFloat = 0
    @Published private(set) var headTilt: CGFloat = 0
    @Published private(set) var blinkProgress: CGFloat = 0
    @Published private(set) var leftEarTwitch: CGFloat = 0
    @Published private(set) var rightEarTwitch: CGFloat = 0
    @Published private(set) var sleepState: SleepState = .awake
    @Published private(set) var wakeStartleTimer: Double = 0
    @Published private(set) var petHappyTimer: Double = 0
    @Published private(set) var yawnProgress: Double = 0

    // Typing speed / Combo / Fever
    @Published private(set) var liveWPM: Int = 0
    @Published private(set) var comboCount: Int = 0
    @Published private(set) var feverLevel: Int = 0 // 0 normal, 1 energetic, 2 blazing

    // Particles
    @Published private(set) var particles: [FloatingParticle] = []

    // Internal timers & state
    private var frameTimer: Timer?
    private var lastFrameDate = Date()
    private var lastActivityDate = Date()
    private var leftPawHoldUntil: Double = 0
    private var rightPawHoldUntil: Double = 0
    private var isLeftKeyPhysicallyDown = false
    private var isRightKeyPhysicallyDown = false
    private var nextBlinkTime: Double = 2.8
    private var isBlinking = false
    private var blinkElapsed: Double = 0
    private var nextEarTwitchTime: Double = 4.2
    private var nextZzzTime: Double = 0
    private var nextYawnTime: Double = 8.0
    private var keystrokeTimestamps: [Date] = []
    private var bannerHoldTimer: Double = 0
    private var alternatePawToggle = false

    private init() {
        self.displayedBreed = AppSettings.shared.selectedBreed
        startLoop()
    }

    func startLoop() {
        frameTimer?.invalidate()
        lastFrameDate = Date()
        let timer = Timer(timeInterval: 1.0 / 60.0, repeats: true) { [weak self] _ in
            Task { @MainActor in
                self?.tick()
            }
        }
        RunLoop.main.add(timer, forMode: .common)
        frameTimer = timer
    }

    func stopLoop() {
        frameTimer?.invalidate()
        frameTimer = nil
    }

    // MARK: - Breed Switch Transformation

    func switchBreed(to newBreed: CatBreed) {
        if newBreed == settings.selectedBreed && !isTransitioning && displayedBreed == newBreed {
            // Even if same breed clicked, give a joyful bounce!
            petCat()
            return
        }

        settings.selectedBreed = newBreed
        pendingBreed = newBreed
        hasSwappedDuringTransition = false
        isTransitioning = true
        transitionProgress = 0
        switchBannerText = "\(newBreed.emoji) \(newBreed.displayName)"
        switchBannerAlpha = 1.0
        bannerHoldTimer = 2.0

        wakeUpIfNeeded(startle: false)
        SoundSynth.shared.playSwitchChime()
    }

    func cycleNextBreed() {
        switchBreed(to: settings.selectedBreed.next())
    }

    func cyclePreviousBreed() {
        switchBreed(to: settings.selectedBreed.previous())
    }

    // MARK: - User Interactions

    func petCat() {
        wakeUpIfNeeded(startle: false)
        lastActivityDate = Date()
        petHappyTimer = 1.6
        headBob = min(headBob + 0.55, 1.0)
        leftEarTwitch = 1.0
        rightEarTwitch = 1.0

        for i in 0..<5 {
            let spread = CGFloat(i - 2) * 16 + CGFloat.random(in: -6...6)
            particles.append(FloatingParticle(
                kind: .heart,
                x: 160 + spread,
                y: 88 + CGFloat.random(in: -10...10),
                vx: CGFloat.random(in: -18...18),
                vy: CGFloat.random(in: -68 ... -42),
                lifetime: Double.random(in: 0.9...1.35),
                size: CGFloat.random(in: 12...17),
                rotation: Double.random(in: -0.25...0.25),
                rotationSpeed: Double.random(in: -0.6...0.6),
                color: Color(red: 1.0, green: 0.42, blue: 0.62)
            ))
        }
    }

    func triggerKeyPress(isRightSide: Bool, isDoublePaw: Bool = false, keyColumn: CGFloat? = nil, keyIndex: Int? = nil) {
        let now = Date()
        wakeUpIfNeeded(startle: true)
        lastActivityDate = now
        keystrokeTimestamps.append(now)
        settings.totalKeystrokes += 1
        comboCount += 1

        let mode = settings.deskMode
        let useLeft: Bool
        let useRight: Bool

        if mode == .standard {
            // In standard mode, right paw holds the mouse, left paw slams the keyboard!
            useLeft = true
            useRight = false
        } else if isDoublePaw {
            useLeft = true
            useRight = true
        } else {
            useLeft = !isRightSide
            useRight = isRightSide
        }

        if useLeft {
            isLeftKeyPhysicallyDown = true
            leftPawHoldUntil = time + 0.085
            leftPawDown = 1.0
            if let col = keyColumn {
                leftPawColumn = min(max(col, 0.08), 0.48)
            } else {
                leftPawColumn = CGFloat.random(in: 0.14...0.42)
            }
            if mode == .bongo {
                leftDrumImpact = 1.0
                spawnBongoFX(isRight: false)
                SoundSynth.shared.playBongo(isRight: false)
            } else {
                spawnKeyImpactFX(x: 92 + leftPawColumn * 95, y: 174)
                SoundSynth.shared.playKeyThock()
            }
        }

        if useRight {
            isRightKeyPhysicallyDown = true
            rightPawHoldUntil = time + 0.085
            rightPawDown = 1.0
            if let col = keyColumn {
                rightPawColumn = min(max(col, 0.52), 0.92)
            } else {
                rightPawColumn = CGFloat.random(in: 0.58...0.86)
            }
            if mode == .bongo {
                rightDrumImpact = 1.0
                spawnBongoFX(isRight: true)
                SoundSynth.shared.playBongo(isRight: true)
            } else {
                spawnKeyImpactFX(x: 118 + rightPawColumn * 115, y: 172)
                SoundSynth.shared.playKeyThock()
            }
        }

        if let idx = keyIndex {
            activeKeyIndices[idx] = 0.16
        } else {
            let randomIdx = useRight ? Int.random(in: 12...23) : Int.random(in: 0...11)
            activeKeyIndices[randomIdx] = 0.16
        }

        // Lively head bob & tilt toward active paw
        headBob = min(headBob + 0.42, 1.0)
        headTilt = useLeft && !useRight ? -0.055 : (useRight && !useLeft ? 0.055 : CGFloat.random(in: -0.04...0.04))

        if feverLevel >= 2 && Double.random(in: 0...1) < 0.45 {
            spawnFeverSpark()
        }
    }

    func triggerKeyRelease(isRightSide: Bool) {
        if settings.deskMode == .standard {
            isLeftKeyPhysicallyDown = false
        } else if isRightSide {
            isRightKeyPhysicallyDown = false
        } else {
            isLeftKeyPhysicallyDown = false
        }
    }

    func triggerDemoBeat() {
        alternatePawToggle.toggle()
        let col: CGFloat = alternatePawToggle ? CGFloat.random(in: 0.56...0.88) : CGFloat.random(in: 0.12...0.44)
        triggerKeyPress(isRightSide: alternatePawToggle, isDoublePaw: false, keyColumn: col)
        if settings.deskMode == .standard {
            let t = time * 1.4
            let nx = 0.5 + 0.32 * sin(t)
            let ny = 0.5 + 0.25 * cos(t * 1.3)
            updateMousePosition(normalized: CGPoint(x: nx, y: ny))
        }
    }

    func updateMousePosition(normalized: CGPoint) {
        let clamped = CGPoint(
            x: min(max(normalized.x, 0), 1),
            y: min(max(normalized.y, 0), 1)
        )
        let dx = abs(clamped.x - mouseNormalized.x)
        let dy = abs(clamped.y - mouseNormalized.y)
        mouseNormalized = clamped
        if dx + dy > 0.03 {
            lastActivityDate = Date()
            if sleepState == .sleeping {
                wakeUpIfNeeded(startle: false)
            }
        }
    }

    func triggerMouseClick(isRight: Bool, isDown: Bool) {
        if isRight {
            isRightMouseDown = isDown
        } else {
            isLeftMouseDown = isDown
        }

        if isDown {
            wakeUpIfNeeded(startle: false)
            lastActivityDate = Date()
            settings.totalMouseClicks += 1
            mouseClickImpact = 1.0
            headBob = min(headBob + 0.22, 1.0)

            if settings.deskMode == .standard {
                let mx = 224 + (smoothedMouse.x - 0.5) * 44
                let my = 166 + (smoothedMouse.y - 0.5) * 20
                particles.append(FloatingParticle(
                    kind: .shockwave,
                    x: mx,
                    y: my,
                    vx: 0,
                    vy: 0,
                    lifetime: 0.28,
                    size: 16,
                    color: displayedBreed.palette.accentColor
                ))
            }
        }
    }

    // MARK: - 60fps Tick

    private func tick() {
        let now = Date()
        let dt = min(now.timeIntervalSince(lastFrameDate), 0.05)
        lastFrameDate = now
        time += dt

        // 1. Smooth mouse tracking
        let mouseLerp = CGFloat(min(1.0, dt * 22.0))
        smoothedMouse.x += (mouseNormalized.x - smoothedMouse.x) * mouseLerp
        smoothedMouse.y += (mouseNormalized.y - smoothedMouse.y) * mouseLerp

        // 2. Paw spring decay
        let decay = CGFloat(dt * 14.0)
        if !isLeftKeyPhysicallyDown && time >= leftPawHoldUntil {
            leftPawDown = max(0, leftPawDown - decay)
        }
        if !isRightKeyPhysicallyDown && time >= rightPawHoldUntil {
            rightPawDown = max(0, rightPawDown - decay)
        }

        // 3. Impacts & head physics decay
        leftDrumImpact = max(0, leftDrumImpact - CGFloat(dt * 5.8))
        rightDrumImpact = max(0, rightDrumImpact - CGFloat(dt * 5.8))
        mouseClickImpact = max(0, mouseClickImpact - CGFloat(dt * 7.5))
        headBob = max(0, headBob - CGFloat(dt * 5.0))
        headTilt += (0 - headTilt) * CGFloat(min(1.0, dt * 8.5))
        leftEarTwitch = max(0, leftEarTwitch - CGFloat(dt * 4.5))
        rightEarTwitch = max(0, rightEarTwitch - CGFloat(dt * 4.5))

        if wakeStartleTimer > 0 { wakeStartleTimer = max(0, wakeStartleTimer - dt) }
        if petHappyTimer > 0 { petHappyTimer = max(0, petHappyTimer - dt) }

        // 4. Active keyboard key glows
        if !activeKeyIndices.isEmpty {
            var nextMap: [Int: Double] = [:]
            for (k, remaining) in activeKeyIndices {
                let updated = remaining - dt
                if updated > 0 { nextMap[k] = updated }
            }
            activeKeyIndices = nextMap
        }

        // 5. WPM & Fever calculation (5-second sliding window)
        let cutoff = now.addingTimeInterval(-5.0)
        keystrokeTimestamps.removeAll { $0 < cutoff }
        let charsPerMin = Double(keystrokeTimestamps.count) * 12.0
        liveWPM = Int((charsPerMin / 5.0).rounded())

        let idleSeconds = now.timeIntervalSince(lastActivityDate)
        if idleSeconds > 2.2 {
            comboCount = 0
        }

        if liveWPM >= 75 || comboCount >= 35 {
            feverLevel = 2
        } else if liveWPM >= 38 || comboCount >= 14 {
            feverLevel = 1
        } else {
            feverLevel = 0
        }

        // 6. Idle sleep / drowsy / yawn state machine
        if settings.enableAutoSleep && !settings.demoMode {
            if idleSeconds > 32 {
                sleepState = .sleeping
                yawnProgress = 0
                if time >= nextZzzTime {
                    nextZzzTime = time + 1.25
                    particles.append(FloatingParticle(
                        kind: .zzz,
                        x: 214 + CGFloat.random(in: -4...6),
                        y: 66,
                        vx: CGFloat.random(in: 8...18),
                        vy: CGFloat.random(in: -26 ... -18),
                        lifetime: 2.1,
                        size: CGFloat.random(in: 12...17),
                        color: Color(red: 0.48, green: 0.65, blue: 0.98)
                    ))
                }
            } else if idleSeconds > 14 {
                sleepState = .drowsy
                if time >= nextYawnTime && yawnProgress <= 0 {
                    yawnProgress = 0.01
                    nextYawnTime = time + Double.random(in: 7...11)
                }
            } else {
                sleepState = .awake
                yawnProgress = 0
            }
        } else {
            sleepState = .awake
            yawnProgress = 0
        }

        if yawnProgress > 0 {
            yawnProgress += dt * 0.72
            if yawnProgress >= 1.0 { yawnProgress = 0 }
        }

        // 7. Natural blinking & ear twitches
        if sleepState == .awake && petHappyTimer <= 0 && !isTransitioning {
            if isBlinking {
                blinkElapsed += dt
                let blinkDuration = 0.16
                if blinkElapsed >= blinkDuration {
                    isBlinking = false
                    blinkProgress = 0
                    nextBlinkTime = time + Double.random(in: 2.2...5.2)
                } else {
                    let norm = blinkElapsed / blinkDuration
                    blinkProgress = CGFloat(sin(norm * Double.pi))
                }
            } else if time >= nextBlinkTime {
                isBlinking = true
                blinkElapsed = 0
            }

            if time >= nextEarTwitchTime {
                nextEarTwitchTime = time + Double.random(in: 3.5...8.0)
                if Bool.random() {
                    leftEarTwitch = 0.85
                } else {
                    rightEarTwitch = 0.85
                }
            }
        } else {
            blinkProgress = 0
            isBlinking = false
        }

        // 8. Breed Switch Transformation Choreography
        if isTransitioning {
            transitionProgress += dt / 0.58
            if transitionProgress >= 0.36 && !hasSwappedDuringTransition {
                hasSwappedDuringTransition = true
                if let next = pendingBreed {
                    displayedBreed = next
                }
                spawnBreedSwitchBurst(accent: displayedBreed.palette.accentColor)
            }
            if transitionProgress >= 1.0 {
                isTransitioning = false
                transitionProgress = 0
                pendingBreed = nil
            }
        }

        // 9. Switch toast banner fade
        if bannerHoldTimer > 0 {
            bannerHoldTimer -= dt
            if bannerHoldTimer <= 0.45 {
                switchBannerAlpha = max(0, bannerHoldTimer / 0.45)
            }
            if bannerHoldTimer <= 0 {
                switchBannerText = nil
                switchBannerAlpha = 0
            }
        }

        // 10. Update particles
        if !particles.isEmpty {
            particles = particles.compactMap { p in
                var updated = p
                updated.age += dt
                guard updated.age < updated.lifetime else { return nil }
                updated.x += updated.vx * CGFloat(dt)
                updated.y += updated.vy * CGFloat(dt)
                updated.rotation += updated.rotationSpeed * dt

                switch updated.kind {
                case .spark, .star:
                    updated.vy += 120 * CGFloat(dt) // gentle gravity
                case .puff:
                    updated.vx *= 0.94
                    updated.vy *= 0.94
                default:
                    break
                }
                return updated
            }
        }
    }

    // MARK: - Helpers & FX Spawners

    private func wakeUpIfNeeded(startle: Bool) {
        if sleepState == .sleeping {
            sleepState = .awake
            if startle {
                wakeStartleTimer = 0.65
                headBob = 0.9
                leftEarTwitch = 1.0
                rightEarTwitch = 1.0
            }
        } else if sleepState == .drowsy {
            sleepState = .awake
        }
    }

    private func spawnKeyImpactFX(x: CGFloat, y: CGFloat) {
        let accent = displayedBreed.palette.accentColor
        let count = feverLevel >= 2 ? 3 : 2
        for _ in 0..<count {
            let angle = Double.random(in: -Double.pi * 0.9 ... -Double.pi * 0.1)
            let speed = Double.random(in: 35...82)
            particles.append(FloatingParticle(
                kind: .spark,
                x: x + CGFloat.random(in: -8...8),
                y: y,
                vx: CGFloat(cos(angle) * speed),
                vy: CGFloat(sin(angle) * speed),
                lifetime: Double.random(in: 0.22...0.38),
                size: CGFloat.random(in: 3.5...6.0),
                color: feverLevel >= 2 ? Color(red: 1.0, green: 0.72, blue: 0.18) : accent
            ))
        }
    }

    private func spawnBongoFX(isRight: Bool) {
        let cx: CGFloat = isRight ? 215 : 105
        let cy: CGFloat = 172
        let accent = displayedBreed.palette.accentColor

        particles.append(FloatingParticle(
            kind: .shockwave,
            x: cx,
            y: cy,
            vx: 0,
            vy: 0,
            lifetime: 0.34,
            size: 28,
            color: accent
        ))

        let notes = ["♪", "♫", "♬", "♩"]
        let noteColor = isRight ? Color(red: 1.0, green: 0.52, blue: 0.35) : Color(red: 0.35, green: 0.72, blue: 1.0)
        particles.append(FloatingParticle(
            kind: .note(notes.randomElement() ?? "♪"),
            x: cx + CGFloat.random(in: -14...14),
            y: cy - 16,
            vx: CGFloat.random(in: -24...24),
            vy: CGFloat.random(in: -72 ... -46),
            lifetime: Double.random(in: 0.75...1.05),
            size: CGFloat.random(in: 15...20),
            rotation: Double.random(in: -0.25...0.25),
            rotationSpeed: Double.random(in: -0.9...0.9),
            color: noteColor
        ))
    }

    private func spawnFeverSpark() {
        particles.append(FloatingParticle(
            kind: .star,
            x: 160 + CGFloat.random(in: -65...65),
            y: 100 + CGFloat.random(in: -25...15),
            vx: CGFloat.random(in: -35...35),
            vy: CGFloat.random(in: -80 ... -40),
            lifetime: Double.random(in: 0.55...0.85),
            size: CGFloat.random(in: 7...11),
            rotation: Double.random(in: 0...3.14),
            rotationSpeed: Double.random(in: -4...4),
            color: Color(red: 1.0, green: 0.80, blue: 0.22)
        ))
    }

    private func spawnBreedSwitchBurst(accent: Color) {
        let cx: CGFloat = 160
        let cy: CGFloat = 115

        // Expanding magic ring
        particles.append(FloatingParticle(
            kind: .shockwave,
            x: cx,
            y: cy,
            vx: 0,
            vy: 0,
            lifetime: 0.45,
            size: 56,
            color: accent
        ))

        // Fluffy cartoon transformation clouds
        for i in 0..<10 {
            let angle = (Double(i) / 10.0) * Double.pi * 2.0 + Double.random(in: -0.2...0.2)
            let speed = Double.random(in: 55...110)
            particles.append(FloatingParticle(
                kind: .puff,
                x: cx + CGFloat(cos(angle) * 18),
                y: cy + CGFloat(sin(angle) * 14),
                vx: CGFloat(cos(angle) * speed),
                vy: CGFloat(sin(angle) * speed),
                lifetime: Double.random(in: 0.42...0.62),
                size: CGFloat.random(in: 22...36),
                color: .white
            ))
        }

        // Star confetti burst
        let starColors: [Color] = [
            accent,
            Color(red: 1.0, green: 0.82, blue: 0.24),
            Color(red: 1.0, green: 0.55, blue: 0.72),
            Color(red: 0.42, green: 0.78, blue: 1.0)
        ]
        for i in 0..<12 {
            let angle = (Double(i) / 12.0) * Double.pi * 2.0 + Double.random(in: -0.15...0.15)
            let speed = Double.random(in: 75...155)
            particles.append(FloatingParticle(
                kind: .star,
                x: cx,
                y: cy,
                vx: CGFloat(cos(angle) * speed),
                vy: CGFloat(sin(angle) * speed) - 25,
                lifetime: Double.random(in: 0.55...0.85),
                size: CGFloat.random(in: 8...14),
                rotation: Double.random(in: 0...6.28),
                rotationSpeed: Double.random(in: -6...6),
                color: starColors[i % starColors.count]
            ))
        }
    }
}
