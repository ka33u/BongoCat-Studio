import SwiftUI

struct BongoCatRootView: View {
    @ObservedObject var engine = AnimationEngine.shared
    @ObservedObject var settings = AppSettings.shared
    @ObservedObject var inputMonitor = InputMonitor.shared

    var onOpenSettings: () -> Void

    @State private var isHovering = false

    var body: some View {
        let baseWidth: CGFloat = 320
        let baseHeight: CGFloat = 248

        ZStack(alignment: .bottom) {
            // Main vector cat + desk + particles canvas
            BongoCatSceneCanvas(
                breed: engine.displayedBreed,
                mode: settings.deskMode,
                engine: engine,
                mirrored: settings.mirrored
            )
            .frame(width: baseWidth, height: baseHeight)

            // Breed switch floating toast banner
            if let toast = engine.switchBannerText, engine.switchBannerAlpha > 0.01 {
                Text(toast)
                    .font(.system(size: 12, weight: .bold, design: .rounded))
                    .foregroundColor(.white)
                    .padding(.horizontal, 12)
                    .padding(.vertical, 5)
                    .background(
                        Capsule()
                            .fill(
                                LinearGradient(
                                    colors: [
                                        engine.displayedBreed.palette.accentColor.opacity(0.95),
                                        engine.displayedBreed.palette.accentColor.opacity(0.78)
                                    ],
                                    startPoint: .leading,
                                    endPoint: .trailing
                                )
                            )
                            .shadow(color: .black.opacity(0.22), radius: 5, y: 2)
                    )
                    .offset(y: -214 - CGFloat(1.0 - engine.switchBannerAlpha) * 8)
                    .opacity(engine.switchBannerAlpha)
                    .allowsHitTesting(false)
            }

            // Bottom HUD / Hover Quick-Control Dock
            VStack(spacing: 4) {
                if isHovering && !settings.clickThrough {
                    quickSwitchBar
                        .transition(.opacity.combined(with: .move(edge: .bottom)))
                }

                if settings.showStatsHUD {
                    statsPill
                }
            }
            .padding(.bottom, 4)
        }
        .frame(width: baseWidth, height: baseHeight)
        .scaleEffect(settings.scale)
        .frame(width: baseWidth * settings.scale, height: baseHeight * settings.scale)
        .opacity(settings.opacity)
        .onHover { hovering in
            withAnimation(.easeInOut(duration: 0.18)) {
                isHovering = hovering
            }
        }
    }

    private var statsPill: some View {
        HStack(spacing: 8) {
            HStack(spacing: 3) {
                Image(systemName: "keyboard")
                    .font(.system(size: 9, weight: .semibold))
                Text("\(settings.totalKeystrokes)")
                    .font(.system(size: 10, weight: .bold, design: .monospaced))
            }

            if engine.liveWPM > 0 || engine.comboCount > 0 {
                Divider()
                    .frame(height: 9)
                    .background(Color.white.opacity(0.35))

                HStack(spacing: 2) {
                    Text(engine.feverLevel >= 2 ? "🔥" : (engine.feverLevel == 1 ? "⚡️" : "✨"))
                        .font(.system(size: 9))
                    Text("\(engine.liveWPM) WPM")
                        .font(.system(size: 10, weight: .bold, design: .rounded))
                        .foregroundColor(engine.feverLevel >= 2 ? Color(red: 1.0, green: 0.84, blue: 0.30) : .white)
                }
            }

            if !inputMonitor.hasAccessibilityPermission && !settings.demoMode {
                Divider()
                    .frame(height: 9)
                    .background(Color.white.opacity(0.35))

                Button(action: {
                    inputMonitor.requestAccessibilityPermission()
                }) {
                    Text("开启全局监听")
                        .font(.system(size: 9, weight: .semibold))
                        .foregroundColor(Color(red: 1.0, green: 0.86, blue: 0.42))
                }
                .buttonStyle(.plain)
                .help("授予 macOS 辅助功能权限以在任意应用中实时响应打字")
            }
        }
        .foregroundColor(.white.opacity(0.95))
        .padding(.horizontal, 10)
        .padding(.vertical, 3.5)
        .background(
            Capsule()
                .fill(Color.black.opacity(0.56))
                .overlay(
                    Capsule()
                        .stroke(Color.white.opacity(0.18), lineWidth: 0.8)
                )
        )
    }

    private var quickSwitchBar: some View {
        HStack(spacing: 6) {
            ForEach(CatBreed.allCases) { breed in
                Button(action: {
                    engine.switchBreed(to: breed)
                }) {
                    ZStack {
                        Circle()
                            .fill(breedSwatchColor(breed))
                            .frame(width: 15, height: 15)
                            .overlay(
                                Circle()
                                    .stroke(
                                        settings.selectedBreed == breed ? Color.white : Color.black.opacity(0.28),
                                        lineWidth: settings.selectedBreed == breed ? 2.0 : 1.0
                                    )
                            )
                        if breed == .calico || breed == .tuxedoCow {
                            Circle()
                                .trim(from: 0, to: 0.45)
                                .fill(breed.palette.markingColor)
                                .frame(width: 13, height: 13)
                        }
                    }
                    .scaleEffect(settings.selectedBreed == breed ? 1.15 : 1.0)
                }
                .buttonStyle(.plain)
                .help("切换：\(breed.displayName)")
            }

            Divider()
                .frame(height: 12)
                .background(Color.white.opacity(0.35))

            Button(action: {
                settings.deskMode = settings.deskMode.next()
            }) {
                HStack(spacing: 3) {
                    Image(systemName: settings.deskMode.iconName)
                        .font(.system(size: 9, weight: .bold))
                    Text(settings.deskMode.shortName)
                        .font(.system(size: 9, weight: .bold))
                }
                .foregroundColor(.white)
                .padding(.horizontal, 6)
                .padding(.vertical, 2.5)
                .background(Capsule().fill(Color.white.opacity(0.18)))
            }
            .buttonStyle(.plain)
            .help("切换外设模式（当前：\(settings.deskMode.displayName)）")

            Button(action: onOpenSettings) {
                Image(systemName: "slider.horizontal.3")
                    .font(.system(size: 10, weight: .semibold))
                    .foregroundColor(.white.opacity(0.92))
                    .padding(3)
            }
            .buttonStyle(.plain)
            .help("打开设置与猫咪图鉴")
        }
        .padding(.horizontal, 9)
        .padding(.vertical, 4.5)
        .background(
            Capsule()
                .fill(Color.black.opacity(0.68))
                .overlay(
                    Capsule()
                        .stroke(Color.white.opacity(0.22), lineWidth: 0.9)
                )
                .shadow(color: .black.opacity(0.25), radius: 6, y: 2)
        )
    }

    private func breedSwatchColor(_ breed: CatBreed) -> Color {
        switch breed {
        case .classicWhite:  return .white
        case .orangeTabby:   return Color(red: 0.98, green: 0.68, blue: 0.30)
        case .calico:        return Color(red: 0.99, green: 0.95, blue: 0.87)
        case .midnightBlack: return Color(red: 0.16, green: 0.17, blue: 0.22)
        case .ragdoll:       return Color(red: 0.72, green: 0.83, blue: 0.98)
        case .tuxedoCow:     return Color(red: 0.96, green: 0.96, blue: 0.98)
        }
    }
}

// MARK: - Vector Scene Canvas

struct BongoCatSceneCanvas: View {
    let breed: CatBreed
    let mode: DeskMode
    @ObservedObject var engine: AnimationEngine
    let mirrored: Bool

    var body: some View {
        Canvas { context, size in
            var ctx = context
            if mirrored {
                ctx.translateBy(x: size.width, y: 0)
                ctx.scaleBy(x: -1, y: 1)
            }

            let palette = breed.palette
            let breath = CGFloat(sin(engine.time * (engine.sleepState == .sleeping ? 1.6 : 3.0)))
            let bounceY = -engine.headBob * 5.5 + breath * 1.6
            let trans = computeTransitionTransform(progress: engine.transitionProgress, active: engine.isTransitioning)

            // 1. Fever aura glow behind cat
            if engine.feverLevel >= 1 && engine.sleepState == .awake {
                drawFeverAura(in: &ctx, level: engine.feverLevel, time: engine.time, accent: palette.accentColor)
            }

            // 2. Tail (swaying behind body)
            drawTail(in: &ctx, breed: breed, time: engine.time, fever: engine.feverLevel, sleeping: engine.sleepState == .sleeping, transform: trans)

            // 3. Cat Body + Head + Ears + Markings + Face + Accessory
            var catCtx = ctx
            let pivot = CGPoint(x: 160, y: 158)
            catCtx.translateBy(x: pivot.x, y: pivot.y + trans.offsetY)
            catCtx.rotate(by: .radians(Double(engine.headTilt + trans.rotation)))
            catCtx.scaleBy(x: trans.scaleX * breed.chubbiness, y: trans.scaleY)
            catCtx.translateBy(x: -pivot.x, y: -pivot.y + bounceY)

            drawCatBodyAndHead(in: &catCtx, breed: breed, engine: engine)
            drawCatEars(in: &catCtx, breed: breed, engine: engine)
            drawCatFace(in: &catCtx, breed: breed, engine: engine)
            drawCatAccessory(in: &catCtx, breed: breed, engine: engine)

            // 4. Desk surface & props (Keyboard / Mouse / Bongo Drums)
            drawDeskSurface(in: &ctx, palette: palette)

            switch mode {
            case .standard:
                drawCompactKeyboard(in: &ctx, activeKeys: engine.activeKeyIndices, accent: palette.accentColor)
                let mousePos = drawMouseAndPad(in: &ctx, engine: engine, accent: palette.accentColor)
                drawKeyboardPaw(
                    in: &ctx,
                    isRight: false,
                    column: engine.leftPawColumn,
                    downAmount: engine.leftPawDown,
                    breed: breed,
                    isCompactDesk: true,
                    transform: trans
                )
                drawMousePaw(
                    in: &ctx,
                    mouseCenter: mousePos,
                    clickDown: engine.isLeftMouseDown || engine.isRightMouseDown ? 1.0 : 0.0,
                    breed: breed,
                    transform: trans
                )

            case .keyboard:
                drawWideKeyboard(in: &ctx, activeKeys: engine.activeKeyIndices, accent: palette.accentColor)
                drawKeyboardPaw(
                    in: &ctx,
                    isRight: false,
                    column: engine.leftPawColumn,
                    downAmount: engine.leftPawDown,
                    breed: breed,
                    isCompactDesk: false,
                    transform: trans
                )
                drawKeyboardPaw(
                    in: &ctx,
                    isRight: true,
                    column: engine.rightPawColumn,
                    downAmount: engine.rightPawDown,
                    breed: breed,
                    isCompactDesk: false,
                    transform: trans
                )

            case .bongo:
                drawBongoDrums(in: &ctx, leftImpact: engine.leftDrumImpact, rightImpact: engine.rightDrumImpact)
                drawBongoPaw(in: &ctx, isRight: false, downAmount: engine.leftPawDown, breed: breed, transform: trans)
                drawBongoPaw(in: &ctx, isRight: true, downAmount: engine.rightPawDown, breed: breed, transform: trans)
            }

            // 5. Wake-up exclamation mark
            if engine.wakeStartleTimer > 0 {
                let alpha = min(1.0, engine.wakeStartleTimer * 2.5)
                var textCtx = ctx
                textCtx.opacity = alpha
                let mark = Text("!")
                    .font(.system(size: 22, weight: .black, design: .rounded))
                    .foregroundColor(Color(red: 1.0, green: 0.36, blue: 0.38))
                textCtx.draw(mark, at: CGPoint(x: 222, y: 54 - CGFloat((0.65 - engine.wakeStartleTimer) * 14)))
            }

            // 6. Particles (sparks, music notes, hearts, Zzz, magic switch clouds & stars!)
            drawParticles(in: &ctx, particles: engine.particles)
        }
    }

    // MARK: - Transition Kinematics

    private struct TransitionTransform {
        var scaleX: CGFloat = 1
        var scaleY: CGFloat = 1
        var offsetY: CGFloat = 0
        var rotation: CGFloat = 0
    }

    private func computeTransitionTransform(progress p: Double, active: Bool) -> TransitionTransform {
        guard active else { return TransitionTransform() }
        if p < 0.22 {
            // Anticipation squash
            let t = CGFloat(p / 0.22)
            return TransitionTransform(
                scaleX: 1.0 + 0.16 * t,
                scaleY: 1.0 - 0.24 * t,
                offsetY: 8 * t,
                rotation: -0.05 * t
            )
        } else if p < 0.36 {
            // Zip shrink into magic puff
            let t = CGFloat((p - 0.22) / 0.14)
            return TransitionTransform(
                scaleX: 1.16 - 0.82 * t,
                scaleY: 0.76 - 0.42 * t,
                offsetY: 8 - 22 * t,
                rotation: -0.05 + 0.28 * t
            )
        } else {
            // Elastic spring pop-in of new breed!
            let t = (p - 0.36) / 0.64
            let spring = 1.0 - exp(-6.5 * t) * cos(11.0 * t)
            let s = CGFloat(0.34 + 0.66 * spring)
            let overshootY = CGFloat(exp(-6.0 * t) * sin(9.5 * t) * -14.0)
            let stretch = CGFloat(exp(-7.0 * t) * cos(10.0 * t) * 0.12)
            return TransitionTransform(
                scaleX: max(0.25, s - stretch),
                scaleY: max(0.25, s + stretch),
                offsetY: overshootY,
                rotation: CGFloat(exp(-7.5 * t) * sin(10.0 * t) * 0.08)
            )
        }
    }

    // MARK: - Fever Aura

    private func drawFeverAura(in ctx: inout GraphicsContext, level: Int, time: Double, accent: Color) {
        let pulse = CGFloat(0.92 + 0.08 * sin(time * (level == 2 ? 14.0 : 8.0)))
        let auraColor = level >= 2 ? Color(red: 1.0, green: 0.74, blue: 0.20) : accent
        let rect = CGRect(x: 78, y: 42, width: 164, height: 132)
            .insetBy(dx: -8 * pulse, dy: -8 * pulse)
        ctx.drawLayer { layer in
            layer.addFilter(.blur(radius: level >= 2 ? 14 : 10))
            layer.fill(
                Path(ellipseIn: rect),
                with: .color(auraColor.opacity(level >= 2 ? 0.34 : 0.20))
            )
        }
    }

    // MARK: - Tail

    private func drawTail(
        in ctx: inout GraphicsContext,
        breed: CatBreed,
        time: Double,
        fever: Int,
        sleeping: Bool,
        transform: TransitionTransform
    ) {
        let speed: Double = sleeping ? 1.3 : (fever >= 2 ? 9.5 : (fever == 1 ? 6.0 : 2.8))
        let amp: CGFloat = sleeping ? 6 : (fever >= 2 ? 16 : 10)
        let sway = CGFloat(sin(time * speed)) * amp

        var tailPath = Path()
        tailPath.move(to: CGPoint(x: 224, y: 150))
        tailPath.addCurve(
            to: CGPoint(x: 266 + sway * 0.4, y: 112 + sway * 0.5),
            control1: CGPoint(x: 256, y: 152),
            control2: CGPoint(x: 274 + sway * 0.2, y: 134)
        )

        let palette = breed.palette
        let strokeColor: Color = (breed == .calico || breed == .tuxedoCow) ? palette.markingColor : palette.baseFur

        var tCtx = ctx
        tCtx.translateBy(x: 224, y: 150)
        tCtx.scaleBy(x: transform.scaleX, y: transform.scaleY)
        tCtx.translateBy(x: -224, y: -150)

        // Outer border
        tCtx.stroke(
            tailPath,
            with: .color(palette.outline),
            style: StrokeStyle(lineWidth: 16, lineCap: .round)
        )
        // Inner fur
        tCtx.stroke(
            tailPath,
            with: .color(strokeColor),
            style: StrokeStyle(lineWidth: 10.5, lineCap: .round)
        )

        // Cute tail stripes for tabby or white tip for ragdoll/tuxedo
        if breed == .orangeTabby {
            tCtx.stroke(
                tailPath.trimmedPath(from: 0.35, to: 0.55),
                with: .color(palette.markingColor),
                style: StrokeStyle(lineWidth: 9.5, lineCap: .butt)
            )
            tCtx.stroke(
                tailPath.trimmedPath(from: 0.72, to: 0.92),
                with: .color(palette.markingColor),
                style: StrokeStyle(lineWidth: 9.5, lineCap: .round)
            )
        } else if breed == .ragdoll {
            tCtx.stroke(
                tailPath.trimmedPath(from: 0.55, to: 1.0),
                with: .color(palette.markingColor),
                style: StrokeStyle(lineWidth: 10.0, lineCap: .round)
            )
        }
    }

    // MARK: - Body, Head & Breed Coat Markings

    private func catSilhouettePath(hasCheekFluff: Bool) -> Path {
        var path = Path()
        // Rounded classic BongoCat bean body + head sitting behind desk (y ~ 166)
        path.move(to: CGPoint(x: 86, y: 170))
        // Left side going up to left cheek
        path.addCurve(
            to: CGPoint(x: 94, y: 104),
            control1: CGPoint(x: 82, y: 142),
            control2: CGPoint(x: 84, y: 118)
        )
        // Top of head across forehead
        path.addCurve(
            to: CGPoint(x: 226, y: 104),
            control1: CGPoint(x: 110, y: 54),
            control2: CGPoint(x: 210, y: 54)
        )
        // Right cheek down to desk
        path.addCurve(
            to: CGPoint(x: 234, y: 170),
            control1: CGPoint(x: 236, y: 118),
            control2: CGPoint(x: 238, y: 142)
        )
        path.closeSubpath()

        if hasCheekFluff {
            // Subtle fluffy cheek tufts on left & right
            var fluff = path
            fluff.addEllipse(in: CGRect(x: 82, y: 106, width: 20, height: 18))
            fluff.addEllipse(in: CGRect(x: 218, y: 106, width: 20, height: 18))
            return fluff
        }
        return path
    }

    private func drawCatBodyAndHead(in ctx: inout GraphicsContext, breed: CatBreed, engine: AnimationEngine) {
        let palette = breed.palette
        let silhouette = catSilhouettePath(hasCheekFluff: breed.hasCheekFluff)

        // Base fur fill
        ctx.fill(silhouette, with: .color(palette.baseFur))

        // Clipped coat markings per breed
        ctx.drawLayer { layer in
            layer.clip(to: silhouette)

            // Soft belly / lower body depth shading
            let bellyRect = CGRect(x: 112, y: 132, width: 96, height: 48)
            layer.fill(Path(ellipseIn: bellyRect), with: .color(palette.secondaryFur.opacity(0.65)))

            switch breed.pattern {
            case .solidWhite:
                // Soft warm shadow along bottom rim
                let shade = CGRect(x: 78, y: 152, width: 164, height: 28)
                layer.fill(Path(ellipseIn: shade), with: .color(Color(red: 0.90, green: 0.91, blue: 0.96).opacity(0.45)))

            case .orangeTabby:
                // Creamy muzzle & chest
                layer.fill(Path(ellipseIn: CGRect(x: 130, y: 116, width: 60, height: 34)), with: .color(palette.secondaryFur))
                layer.fill(Path(ellipseIn: CGRect(x: 116, y: 142, width: 88, height: 42)), with: .color(palette.secondaryFur))

                // Iconic Forehead Tabby Stripes ("M" stripes)
                for (dx, len, tilt) in [(-12.0, 18.0, -0.18), (0.0, 22.0, 0.0), (12.0, 18.0, 0.18)] {
                    var stripe = Path()
                    let x = 160 + CGFloat(dx)
                    stripe.move(to: CGPoint(x: x, y: 66))
                    stripe.addQuadCurve(
                        to: CGPoint(x: x + CGFloat(tilt * 14), y: 66 + CGFloat(len)),
                        control: CGPoint(x: x + CGFloat(tilt * 6), y: 66 + CGFloat(len * 0.5))
                    )
                    layer.stroke(stripe, with: .color(palette.markingColor), style: StrokeStyle(lineWidth: 5.5, lineCap: .round))
                }

                // Side cheek tabby stripes
                for yOff in [104.0, 115.0] {
                    var leftS = Path()
                    leftS.move(to: CGPoint(x: 84, y: CGFloat(yOff)))
                    leftS.addLine(to: CGPoint(x: 105, y: CGFloat(yOff + 3)))
                    layer.stroke(leftS, with: .color(palette.markingColor), style: StrokeStyle(lineWidth: 4.5, lineCap: .round))

                    var rightS = Path()
                    rightS.move(to: CGPoint(x: 236, y: CGFloat(yOff)))
                    rightS.addLine(to: CGPoint(x: 215, y: CGFloat(yOff + 3)))
                    layer.stroke(rightS, with: .color(palette.markingColor), style: StrokeStyle(lineWidth: 4.5, lineCap: .round))
                }

            case .calico:
                // Warm orange patch on upper-left head
                layer.fill(Path(ellipseIn: CGRect(x: 78, y: 58, width: 78, height: 64)), with: .color(palette.markingColor))
                // Charcoal black patch on upper-right forehead/cheek
                layer.fill(Path(ellipseIn: CGRect(x: 178, y: 62, width: 68, height: 62)), with: .color(palette.secondaryMarking))
                // Small orange spot on right shoulder
                layer.fill(Path(ellipseIn: CGRect(x: 204, y: 136, width: 38, height: 34)), with: .color(palette.markingColor.opacity(0.92)))
                // Small dark spot on lower-left body
                layer.fill(Path(ellipseIn: CGRect(x: 82, y: 138, width: 32, height: 30)), with: .color(palette.secondaryMarking.opacity(0.9)))

            case .midnightBlack:
                // Subtle cool moonlit top highlight so silhouette pops on dark desktops!
                var rim = Path()
                rim.addArc(center: CGPoint(x: 160, y: 112), radius: 52, startAngle: .degrees(215), endAngle: .degrees(325), clockwise: false)
                layer.stroke(rim, with: .color(Color.white.opacity(0.14)), style: StrokeStyle(lineWidth: 6, lineCap: .round))

            case .ragdoll:
                // Signature seal-point butterfly mask around eyes
                layer.fill(Path(ellipseIn: CGRect(x: 104, y: 84, width: 52, height: 42)), with: .color(palette.markingColor.opacity(0.84)))
                layer.fill(Path(ellipseIn: CGRect(x: 164, y: 84, width: 52, height: 42)), with: .color(palette.markingColor.opacity(0.84)))
                // Classic Ragdoll inverted white "V" blaze on forehead/muzzle
                var blaze = Path()
                blaze.move(to: CGPoint(x: 160, y: 84))
                blaze.addLine(to: CGPoint(x: 138, y: 136))
                blaze.addLine(to: CGPoint(x: 182, y: 136))
                blaze.closeSubpath()
                layer.fill(blaze, with: .color(palette.baseFur))
                // Soft warm shoulder tint
                layer.fill(Path(ellipseIn: CGRect(x: 86, y: 140, width: 148, height: 42)), with: .color(palette.secondaryMarking.opacity(0.22)))

            case .tuxedoCow:
                // Asymmetric cow-cat black mask sweeping over left ear/eye
                layer.fill(Path(ellipseIn: CGRect(x: 80, y: 56, width: 84, height: 68)), with: .color(palette.markingColor))
                // Smaller black ear-cap on right top
                layer.fill(Path(ellipseIn: CGRect(x: 184, y: 56, width: 52, height: 44)), with: .color(palette.markingColor))
                // Cute black cow spot on right side body
                layer.fill(Path(ellipseIn: CGRect(x: 202, y: 132, width: 38, height: 36)), with: .color(palette.markingColor))
            }
        }

        // Crisp dark outline around silhouette (for midnight black, add ultra-thin subtle outer rim so it's readable on black screens)
        if breed == .midnightBlack {
            ctx.stroke(silhouette, with: .color(Color.white.opacity(0.22)), style: StrokeStyle(lineWidth: 5.5, lineJoin: .round))
        }
        ctx.stroke(silhouette, with: .color(palette.outline), style: StrokeStyle(lineWidth: 3.4, lineJoin: .round))
    }

    // MARK: - Animated Ears

    private func drawCatEars(in ctx: inout GraphicsContext, breed: CatBreed, engine: AnimationEngine) {
        let palette = breed.palette
        let sleepDroop: Double = engine.sleepState == .sleeping ? 0.16 : (engine.sleepState == .drowsy ? 0.08 : 0)

        let leftEarFill: Color = {
            switch breed {
            case .calico, .ragdoll, .tuxedoCow: return palette.markingColor
            default: return palette.baseFur
            }
        }()
        let rightEarFill: Color = {
            switch breed {
            case .calico: return palette.secondaryMarking
            case .ragdoll, .tuxedoCow: return palette.markingColor
            default: return palette.baseFur
            }
        }()

        // Left ear
        drawSingleEar(
            in: &ctx,
            base: CGPoint(x: 112, y: 78),
            isRight: false,
            angle: -0.18 - Double(engine.leftEarTwitch) * 0.24 - sleepDroop,
            outerFill: leftEarFill,
            innerFill: palette.innerEar,
            outline: palette.outline,
            isBlackCat: breed == .midnightBlack
        )

        // Right ear
        drawSingleEar(
            in: &ctx,
            base: CGPoint(x: 208, y: 78),
            isRight: true,
            angle: 0.18 + Double(engine.rightEarTwitch) * 0.24 + sleepDroop,
            outerFill: rightEarFill,
            innerFill: palette.innerEar,
            outline: palette.outline,
            isBlackCat: breed == .midnightBlack
        )
    }

    private func drawSingleEar(
        in ctx: inout GraphicsContext,
        base: CGPoint,
        isRight: Bool,
        angle: Double,
        outerFill: Color,
        innerFill: Color,
        outline: Color,
        isBlackCat: Bool
    ) {
        var earCtx = ctx
        earCtx.translateBy(x: base.x, y: base.y)
        earCtx.rotate(by: .radians(angle))

        let dir: CGFloat = isRight ? 1 : -1
        var outer = Path()
        outer.move(to: CGPoint(x: -16 * dir, y: 6))
        outer.addQuadCurve(to: CGPoint(x: 4 * dir, y: -32), control: CGPoint(x: -12 * dir, y: -22))
        outer.addQuadCurve(to: CGPoint(x: 18 * dir, y: 6), control: CGPoint(x: 18 * dir, y: -18))
        outer.closeSubpath()

        var inner = Path()
        inner.move(to: CGPoint(x: -9 * dir, y: 2))
        inner.addQuadCurve(to: CGPoint(x: 3 * dir, y: -21), control: CGPoint(x: -6 * dir, y: -14))
        inner.addQuadCurve(to: CGPoint(x: 11 * dir, y: 2), control: CGPoint(x: 11 * dir, y: -12))
        inner.closeSubpath()

        if isBlackCat {
            earCtx.stroke(outer, with: .color(Color.white.opacity(0.20)), style: StrokeStyle(lineWidth: 5.0, lineJoin: .round))
        }
        earCtx.fill(outer, with: .color(outerFill))
        earCtx.fill(inner, with: .color(innerFill))
        earCtx.stroke(outer, with: .color(outline), style: StrokeStyle(lineWidth: 3.3, lineJoin: .round))
    }

    // MARK: - Expressive Cat Face

    private func drawCatFace(in ctx: inout GraphicsContext, breed: CatBreed, engine: AnimationEngine) {
        let palette = breed.palette

        // Subtle pupil gaze tracking cursor
        let gazeX = (engine.smoothedMouse.x - 0.5) * 4.2
        let gazeY = (engine.smoothedMouse.y - 0.5) * 2.6

        let leftEyeCenter = CGPoint(x: 133, y: 108)
        let rightEyeCenter = CGPoint(x: 187, y: 108)

        let isHappyEyes = engine.petHappyTimer > 0 || engine.feverLevel >= 2 || (engine.leftDrumImpact + engine.rightDrumImpact > 0.85)
        let isSleeping = engine.sleepState == .sleeping
        let isDrowsy = engine.sleepState == .drowsy

        // Rosy blush ovals
        let blushOpacity: Double = (engine.petHappyTimer > 0 || engine.feverLevel >= 1) ? 0.65 : 0.38
        ctx.fill(Path(ellipseIn: CGRect(x: 108, y: 117, width: 19, height: 10)), with: .color(palette.blushColor.opacity(blushOpacity)))
        ctx.fill(Path(ellipseIn: CGRect(x: 193, y: 117, width: 19, height: 10)), with: .color(palette.blushColor.opacity(blushOpacity)))

        // Eyes
        for (idx, center) in [leftEyeCenter, rightEyeCenter].enumerated() {
            if isSleeping {
                // Peaceful curved closed eyes
                var arc = Path()
                arc.move(to: CGPoint(x: center.x - 9, y: center.y))
                arc.addQuadCurve(to: CGPoint(x: center.x + 9, y: center.y), control: CGPoint(x: center.x, y: center.y + 7))
                let lineColor = breed == .midnightBlack ? palette.eyeColor : palette.outline
                ctx.stroke(arc, with: .color(lineColor), style: StrokeStyle(lineWidth: 3.0, lineCap: .round))
            } else if isHappyEyes {
                // Joyful ^ ^ happy eyes
                var arc = Path()
                arc.move(to: CGPoint(x: center.x - 9, y: center.y + 3))
                arc.addQuadCurve(to: CGPoint(x: center.x + 9, y: center.y + 3), control: CGPoint(x: center.x, y: center.y - 9))
                let lineColor = breed == .midnightBlack ? palette.eyeColor : palette.outline
                ctx.stroke(arc, with: .color(lineColor), style: StrokeStyle(lineWidth: 3.2, lineCap: .round))
            } else if engine.blinkProgress > 0.65 {
                // Mid-blink closed horizontal line
                var line = Path()
                line.move(to: CGPoint(x: center.x - 8, y: center.y + 1))
                line.addLine(to: CGPoint(x: center.x + 8, y: center.y + 1))
                let lineColor = breed == .midnightBlack ? palette.eyeColor : palette.outline
                ctx.stroke(line, with: .color(lineColor), style: StrokeStyle(lineWidth: 3.0, lineCap: .round))
            } else {
                // Open expressive eyes!
                let eyeH: CGFloat = isDrowsy ? 8.5 : max(3.0, 14.5 * (1.0 - engine.blinkProgress * 0.85))
                let eyeW: CGFloat = (breed == .ragdoll || breed == .midnightBlack) ? 14.5 : 13.0
                let eyeRect = CGRect(
                    x: center.x - eyeW / 2 + gazeX * 0.4,
                    y: center.y - eyeH / 2 + gazeY * 0.4,
                    width: eyeW,
                    height: eyeH
                )

                // Colored iris / main eye fill
                ctx.fill(Path(ellipseIn: eyeRect), with: .color(palette.eyeColor))

                // Pupil for colored-eye breeds (black cat, ragdoll, calico, tuxedo)
                if breed == .midnightBlack || breed == .ragdoll || breed == .calico || breed == .tuxedoCow {
                    let pupilW: CGFloat = breed == .midnightBlack ? 4.8 : 7.0
                    let pupilH: CGFloat = min(eyeH * 0.72, 9.2)
                    let pupilRect = CGRect(
                        x: eyeRect.midX - pupilW / 2 + gazeX * 0.35,
                        y: eyeRect.midY - pupilH / 2 + gazeY * 0.35,
                        width: pupilW,
                        height: pupilH
                    )
                    ctx.fill(Path(ellipseIn: pupilRect), with: .color(Color(red: 0.08, green: 0.08, blue: 0.12)))
                }

                // Crisp sparkling catchlights!
                if eyeH > 6 {
                    let glint1 = CGRect(x: eyeRect.minX + 3.0, y: eyeRect.minY + 2.2, width: 4.0, height: 4.0)
                    ctx.fill(Path(ellipseIn: glint1), with: .color(.white))
                    if breed == .ragdoll || engine.feverLevel >= 1 {
                        let glint2 = CGRect(x: eyeRect.maxX - 5.2, y: eyeRect.maxY - 5.2, width: 2.3, height: 2.3)
                        ctx.fill(Path(ellipseIn: glint2), with: .color(.white.opacity(0.9)))
                    }
                }

                // Drowsy upper eyelid
                if isDrowsy {
                    var lid = Path()
                    lid.move(to: CGPoint(x: center.x - 9, y: center.y - 2))
                    lid.addLine(to: CGPoint(x: center.x + 9, y: center.y - 2))
                    let lidColor = breed == .midnightBlack ? palette.eyeColor : palette.outline
                    ctx.stroke(lid, with: .color(lidColor), style: StrokeStyle(lineWidth: 2.6, lineCap: .round))
                }
            }
            _ = idx
        }

        // Cute small triangle nose
        var nose = Path()
        nose.move(to: CGPoint(x: 156.5, y: 114.5))
        nose.addLine(to: CGPoint(x: 163.5, y: 114.5))
        nose.addLine(to: CGPoint(x: 160, y: 118.5))
        nose.closeSubpath()
        ctx.fill(nose, with: .color(palette.noseColor))

        // Expressive mouth (ω / excited open / sleepy yawn)
        let mouthLineColor = breed == .midnightBlack ? Color(red: 0.78, green: 0.76, blue: 0.84) : palette.outline
        if engine.yawnProgress > 0 {
            let open = CGFloat(sin(engine.yawnProgress * Double.pi))
            let yawnRect = CGRect(x: 154, y: 120, width: 12, height: 4 + open * 11)
            ctx.fill(Path(ellipseIn: yawnRect), with: .color(Color(red: 0.94, green: 0.45, blue: 0.54)))
            ctx.stroke(Path(ellipseIn: yawnRect), with: .color(mouthLineColor), style: StrokeStyle(lineWidth: 2.2))
        } else if engine.feverLevel >= 1 || engine.petHappyTimer > 0 {
            // Open happy :D cat mouth
            var wMouth = Path()
            wMouth.move(to: CGPoint(x: 150, y: 120))
            wMouth.addQuadCurve(to: CGPoint(x: 160, y: 121), control: CGPoint(x: 155, y: 125))
            wMouth.addQuadCurve(to: CGPoint(x: 170, y: 120), control: CGPoint(x: 165, y: 125))

            var openBag = Path()
            openBag.move(to: CGPoint(x: 153, y: 122))
            openBag.addQuadCurve(to: CGPoint(x: 167, y: 122), control: CGPoint(x: 160, y: 135))
            openBag.closeSubpath()
            ctx.fill(openBag, with: .color(Color(red: 0.96, green: 0.46, blue: 0.56)))
            ctx.stroke(openBag, with: .color(mouthLineColor), style: StrokeStyle(lineWidth: 2.0, lineJoin: .round))
            ctx.stroke(wMouth, with: .color(mouthLineColor), style: StrokeStyle(lineWidth: 2.4, lineCap: .round))
        } else {
            // Classic BongoCat "w" mouth
            var mouth = Path()
            mouth.move(to: CGPoint(x: 150, y: 120))
            mouth.addQuadCurve(to: CGPoint(x: 160, y: 120), control: CGPoint(x: 155, y: 127))
            mouth.addQuadCurve(to: CGPoint(x: 170, y: 120), control: CGPoint(x: 165, y: 127))
            ctx.stroke(mouth, with: .color(mouthLineColor), style: StrokeStyle(lineWidth: 2.5, lineCap: .round, lineJoin: .round))
        }

        // Whiskers
        let whiskerColor = breed == .midnightBlack ? Color.white.opacity(0.32) : palette.outline.opacity(0.55)
        for (y1, y2) in [(112.0, 109.0), (119.0, 121.0)] {
            var lw = Path()
            lw.move(to: CGPoint(x: 102, y: CGFloat(y1)))
            lw.addLine(to: CGPoint(x: 84, y: CGFloat(y2)))
            ctx.stroke(lw, with: .color(whiskerColor), style: StrokeStyle(lineWidth: 1.8, lineCap: .round))

            var rw = Path()
            rw.move(to: CGPoint(x: 218, y: CGFloat(y1)))
            rw.addLine(to: CGPoint(x: 236, y: CGFloat(y2)))
            ctx.stroke(rw, with: .color(whiskerColor), style: StrokeStyle(lineWidth: 1.8, lineCap: .round))
        }
    }

    // MARK: - Breed Accessories (Collar, Gold Bell, Ribbon, Fish Charm, Scarf)

    private func drawCatAccessory(in ctx: inout GraphicsContext, breed: CatBreed, engine: AnimationEngine) {
        let palette = breed.palette
        let swing = CGFloat(sin(engine.time * 6.0)) * engine.headBob * 3.5

        switch breed.accessory {
        case .none:
            return

        case .goldBellCollar:
            var collar = Path()
            collar.move(to: CGPoint(x: 112, y: 142))
            collar.addQuadCurve(to: CGPoint(x: 208, y: 142), control: CGPoint(x: 160, y: 156))
            ctx.stroke(collar, with: .color(palette.collarColor), style: StrokeStyle(lineWidth: 6.5, lineCap: .round))

            // Gleaming gold bell
            let bellCenter = CGPoint(x: 160 + swing, y: 151)
            let bellRect = CGRect(x: bellCenter.x - 7, y: bellCenter.y - 7, width: 14, height: 14)
            ctx.fill(Path(ellipseIn: bellRect), with: .color(Color(red: 1.0, green: 0.82, blue: 0.24)))
            ctx.stroke(Path(ellipseIn: bellRect), with: .color(palette.outline), style: StrokeStyle(lineWidth: 1.8))
            ctx.fill(Path(ellipseIn: CGRect(x: bellCenter.x - 2, y: bellCenter.y + 1, width: 4, height: 4)), with: .color(palette.outline))

        case .fishCharm:
            var collar = Path()
            collar.move(to: CGPoint(x: 114, y: 144))
            collar.addQuadCurve(to: CGPoint(x: 206, y: 144), control: CGPoint(x: 160, y: 156))
            ctx.stroke(collar, with: .color(palette.collarColor), style: StrokeStyle(lineWidth: 5.5, lineCap: .round))

            let fx = 160 + swing
            let fy: CGFloat = 152
            let fishBody = Path(ellipseIn: CGRect(x: fx - 7, y: fy - 4, width: 12, height: 8))
            var fishTail = Path()
            fishTail.move(to: CGPoint(x: fx + 4, y: fy))
            fishTail.addLine(to: CGPoint(x: fx + 10, y: fy - 4))
            fishTail.addLine(to: CGPoint(x: fx + 10, y: fy + 4))
            fishTail.closeSubpath()
            ctx.fill(fishBody, with: .color(Color(red: 1.0, green: 0.85, blue: 0.35)))
            ctx.fill(fishTail, with: .color(Color(red: 1.0, green: 0.85, blue: 0.35)))
            ctx.stroke(fishBody, with: .color(palette.outline), style: StrokeStyle(lineWidth: 1.4))

        case .pastelRibbon:
            let cx: CGFloat = 160
            let cy: CGFloat = 148
            var leftBow = Path()
            leftBow.move(to: CGPoint(x: cx, y: cy))
            leftBow.addLine(to: CGPoint(x: cx - 15, y: cy - 7))
            leftBow.addLine(to: CGPoint(x: cx - 15, y: cy + 7))
            leftBow.closeSubpath()

            var rightBow = Path()
            rightBow.move(to: CGPoint(x: cx, y: cy))
            rightBow.addLine(to: CGPoint(x: cx + 15, y: cy - 7))
            rightBow.addLine(to: CGPoint(x: cx + 15, y: cy + 7))
            rightBow.closeSubpath()

            ctx.fill(leftBow, with: .color(palette.collarColor))
            ctx.fill(rightBow, with: .color(palette.collarColor))
            ctx.stroke(leftBow, with: .color(palette.outline), style: StrokeStyle(lineWidth: 1.8, lineJoin: .round))
            ctx.stroke(rightBow, with: .color(palette.outline), style: StrokeStyle(lineWidth: 1.8, lineJoin: .round))
            ctx.fill(Path(ellipseIn: CGRect(x: cx - 4, y: cy - 4, width: 8, height: 8)), with: .color(palette.accentColor))

        case .scarf:
            var scarf = Path()
            scarf.move(to: CGPoint(x: 112, y: 144))
            scarf.addQuadCurve(to: CGPoint(x: 208, y: 144), control: CGPoint(x: 160, y: 158))
            ctx.stroke(scarf, with: .color(palette.collarColor), style: StrokeStyle(lineWidth: 7.5, lineCap: .round))

            var knot = Path()
            knot.move(to: CGPoint(x: 154, y: 150))
            knot.addLine(to: CGPoint(x: 166, y: 150))
            knot.addLine(to: CGPoint(x: 162, y: 161))
            knot.closeSubpath()
            ctx.fill(knot, with: .color(palette.collarColor))
        }
    }

    // MARK: - Desk Surface & Peripherals

    private func drawDeskSurface(in ctx: inout GraphicsContext, palette: CatPalette) {
        let deskRect = CGRect(x: 22, y: 154, width: 276, height: 54)
        let deskPath = Path(roundedRect: deskRect, cornerRadius: 16)

        // Subtle floating drop shadow under desk
        ctx.drawLayer { layer in
            layer.addFilter(.shadow(color: .black.opacity(0.24), radius: 7, x: 0, y: 4))
            layer.fill(
                deskPath,
                with: .linearGradient(
                    Gradient(colors: [
                        Color(red: 0.99, green: 0.98, blue: 0.96),
                        Color(red: 0.93, green: 0.92, blue: 0.95)
                    ]),
                    startPoint: CGPoint(x: 160, y: 154),
                    endPoint: CGPoint(x: 160, y: 208)
                )
            )
        }

        // Desk rim stroke
        ctx.stroke(deskPath, with: .color(palette.outline), style: StrokeStyle(lineWidth: 3.2))

        // Subtle top bevel line
        var bevel = Path()
        bevel.move(to: CGPoint(x: 38, y: 159))
        bevel.addLine(to: CGPoint(x: 282, y: 159))
        ctx.stroke(bevel, with: .color(Color.white.opacity(0.75)), style: StrokeStyle(lineWidth: 2, lineCap: .round))
    }

    private func drawCompactKeyboard(in ctx: inout GraphicsContext, activeKeys: [Int: Double], accent: Color) {
        let kbRect = CGRect(x: 42, y: 163, width: 124, height: 36)
        let kbPath = Path(roundedRect: kbRect, cornerRadius: 7)
        ctx.fill(kbPath, with: .color(Color(red: 0.22, green: 0.24, blue: 0.29)))
        ctx.stroke(kbPath, with: .color(Color(red: 0.12, green: 0.13, blue: 0.17)), style: StrokeStyle(lineWidth: 2.0))

        // 3 rows x 6 keycaps
        let cols = 6
        let rows = 3
        let padX: CGFloat = 6
        let padY: CGFloat = 5
        let gap: CGFloat = 3
        let keyW = (kbRect.width - padX * 2 - gap * CGFloat(cols - 1)) / CGFloat(cols)
        let keyH = (kbRect.height - padY * 2 - gap * CGFloat(rows - 1)) / CGFloat(rows)

        for r in 0..<rows {
            for c in 0..<cols {
                let idx = r * cols + c
                let pressed = (activeKeys[idx] ?? 0) > 0 || (activeKeys[idx % 12] ?? 0) > 0 && r == 1
                let x = kbRect.minX + padX + CGFloat(c) * (keyW + gap)
                let y = kbRect.minY + padY + CGFloat(r) * (keyH + gap) + (pressed ? 1.2 : 0)
                let keyRect = CGRect(x: x, y: y, width: keyW, height: keyH)
                let keyColor = pressed ? accent : Color(red: 0.92, green: 0.93, blue: 0.96)
                ctx.fill(Path(roundedRect: keyRect, cornerRadius: 2.5), with: .color(keyColor))
            }
        }
    }

    private func drawWideKeyboard(in ctx: inout GraphicsContext, activeKeys: [Int: Double], accent: Color) {
        let kbRect = CGRect(x: 56, y: 162, width: 208, height: 38)
        let kbPath = Path(roundedRect: kbRect, cornerRadius: 8)
        ctx.fill(kbPath, with: .color(Color(red: 0.20, green: 0.22, blue: 0.28)))
        ctx.stroke(kbPath, with: .color(Color(red: 0.11, green: 0.12, blue: 0.16)), style: StrokeStyle(lineWidth: 2.2))

        // 3 rows x 8 keycaps = 24 keys!
        let cols = 8
        let rows = 3
        let padX: CGFloat = 8
        let padY: CGFloat = 5.5
        let gap: CGFloat = 3.5
        let keyW = (kbRect.width - padX * 2 - gap * CGFloat(cols - 1)) / CGFloat(cols)
        let keyH = (kbRect.height - padY * 2 - gap * CGFloat(rows - 1)) / CGFloat(rows)

        for r in 0..<rows {
            for c in 0..<cols {
                let idx = r * cols + c
                let pressed = (activeKeys[idx] ?? 0) > 0
                let x = kbRect.minX + padX + CGFloat(c) * (keyW + gap)
                let y = kbRect.minY + padY + CGFloat(r) * (keyH + gap) + (pressed ? 1.4 : 0)
                let keyRect = CGRect(x: x, y: y, width: keyW, height: keyH)
                let keyColor = pressed ? accent : Color(red: 0.94, green: 0.95, blue: 0.97)
                ctx.fill(Path(roundedRect: keyRect, cornerRadius: 2.8), with: .color(keyColor))
            }
        }
    }

    private func drawMouseAndPad(in ctx: inout GraphicsContext, engine: AnimationEngine, accent: Color) -> CGPoint {
        // Mousepad
        let padRect = CGRect(x: 184, y: 161, width: 92, height: 40)
        let padPath = Path(roundedRect: padRect, cornerRadius: 10)
        ctx.fill(padPath, with: .color(Color(red: 0.24, green: 0.26, blue: 0.32)))
        ctx.stroke(padPath, with: .color(Color(red: 0.14, green: 0.15, blue: 0.19)), style: StrokeStyle(lineWidth: 1.8))

        // Mouse tracks real cursor inside mousepad bounds!
        let mx = padRect.minX + 18 + engine.smoothedMouse.x * (padRect.width - 36)
        let my = padRect.minY + 12 + engine.smoothedMouse.y * (padRect.height - 24)
        let mouseCenter = CGPoint(x: mx, y: my)

        let mouseRect = CGRect(x: mx - 13, y: my - 9, width: 26, height: 18)
        let mousePath = Path(roundedRect: mouseRect, cornerRadius: 8)
        ctx.fill(mousePath, with: .color(Color(red: 0.96, green: 0.97, blue: 0.99)))

        // Left / right mouse button press highlight
        if engine.isLeftMouseDown {
            let leftBtn = CGRect(x: mouseRect.minX + 1, y: mouseRect.minY + 1, width: mouseRect.width / 2 - 1, height: 8)
            ctx.fill(Path(roundedRect: leftBtn, cornerRadius: 4), with: .color(accent))
        }
        if engine.isRightMouseDown {
            let rightBtn = CGRect(x: mouseRect.midX, y: mouseRect.minY + 1, width: mouseRect.width / 2 - 1, height: 8)
            ctx.fill(Path(roundedRect: rightBtn, cornerRadius: 4), with: .color(accent))
        }

        ctx.stroke(mousePath, with: .color(Color(red: 0.16, green: 0.17, blue: 0.21)), style: StrokeStyle(lineWidth: 2.0))

        // Scroll wheel line
        var wheel = Path()
        wheel.move(to: CGPoint(x: mx, y: mouseRect.minY + 2))
        wheel.addLine(to: CGPoint(x: mx, y: mouseRect.minY + 7))
        ctx.stroke(wheel, with: .color(Color(red: 0.32, green: 0.34, blue: 0.40)), style: StrokeStyle(lineWidth: 1.8, lineCap: .round))

        return mouseCenter
    }

    private func drawBongoDrums(in ctx: inout GraphicsContext, leftImpact: CGFloat, rightImpact: CGFloat) {
        drawSingleBongo(in: &ctx, center: CGPoint(x: 108, y: 176), radiusX: 34, radiusY: 14, bodyHeight: 24, impact: leftImpact)
        drawSingleBongo(in: &ctx, center: CGPoint(x: 212, y: 176), radiusX: 30, radiusY: 13, bodyHeight: 22, impact: rightImpact)
    }

    private func drawSingleBongo(
        in ctx: inout GraphicsContext,
        center: CGPoint,
        radiusX: CGFloat,
        radiusY: CGFloat,
        bodyHeight: CGFloat,
        impact: CGFloat
    ) {
        let squashX = 1.0 + impact * 0.08
        let squashY = 1.0 - impact * 0.14
        let rx = radiusX * squashX
        let ry = radiusY * squashY
        let cy = center.y + impact * 2.5

        // Wooden drum shell
        var shell = Path()
        shell.move(to: CGPoint(x: center.x - rx, y: cy))
        shell.addLine(to: CGPoint(x: center.x - rx * 0.80, y: cy + bodyHeight))
        shell.addQuadCurve(
            to: CGPoint(x: center.x + rx * 0.80, y: cy + bodyHeight),
            control: CGPoint(x: center.x, y: cy + bodyHeight + 10)
        )
        shell.addLine(to: CGPoint(x: center.x + rx, y: cy))
        shell.closeSubpath()

        ctx.fill(
            shell,
            with: .linearGradient(
                Gradient(colors: [
                    Color(red: 0.78, green: 0.44, blue: 0.22),
                    Color(red: 0.56, green: 0.28, blue: 0.13)
                ]),
                startPoint: CGPoint(x: center.x - rx, y: cy),
                endPoint: CGPoint(x: center.x + rx, y: cy)
            )
        )
        ctx.stroke(shell, with: .color(Color(red: 0.26, green: 0.14, blue: 0.08)), style: StrokeStyle(lineWidth: 2.5, lineJoin: .round))

        // Metallic hoop stripe
        var hoop = Path()
        hoop.move(to: CGPoint(x: center.x - rx * 0.94, y: cy + 8))
        hoop.addQuadCurve(to: CGPoint(x: center.x + rx * 0.94, y: cy + 8), control: CGPoint(x: center.x, y: cy + 16))
        ctx.stroke(hoop, with: .color(Color(red: 0.94, green: 0.78, blue: 0.42)), style: StrokeStyle(lineWidth: 3.0, lineCap: .round))

        // Parchment drumhead
        let headRect = CGRect(x: center.x - rx, y: cy - ry, width: rx * 2, height: ry * 2)
        ctx.fill(Path(ellipseIn: headRect), with: .color(Color(red: 0.99, green: 0.94, blue: 0.84)))
        ctx.stroke(Path(ellipseIn: headRect), with: .color(Color(red: 0.34, green: 0.19, blue: 0.10)), style: StrokeStyle(lineWidth: 2.8))

        // Impact ring on drumhead
        if impact > 0.08 {
            let ripple = headRect.insetBy(dx: rx * (1 - impact) * 0.4, dy: ry * (1 - impact) * 0.4)
            ctx.stroke(
                Path(ellipseIn: ripple),
                with: .color(Color(red: 0.96, green: 0.55, blue: 0.24).opacity(Double(impact) * 0.7)),
                style: StrokeStyle(lineWidth: 2.0)
            )
        }
    }

    // MARK: - Animated Paws

    private func drawKeyboardPaw(
        in ctx: inout GraphicsContext,
        isRight: Bool,
        column: CGFloat,
        downAmount: CGFloat,
        breed: CatBreed,
        isCompactDesk: Bool,
        transform: TransitionTransform
    ) {
        let palette = breed.palette

        let targetX: CGFloat
        if isCompactDesk {
            targetX = 58 + (column / 0.5) * 90
        } else {
            targetX = 68 + column * 184
        }

        let restX: CGFloat = isRight ? 222 : 98
        let pawX = restX + (targetX - restX) * (0.35 + downAmount * 0.65)
        let raisedY: CGFloat = 136
        let slammedY: CGFloat = 171
        let pawY = raisedY + (slammedY - raisedY) * downAmount

        drawPawSprite(
            in: &ctx,
            center: CGPoint(x: pawX, y: pawY),
            isRight: isRight,
            downAmount: downAmount,
            breed: breed,
            transform: transform
        )

        // Crisp speed/impact lines when slamming down!
        if downAmount > 0.65 {
            var lines = Path()
            let lx = pawX + (isRight ? 18 : -18)
            lines.move(to: CGPoint(x: lx, y: pawY - 12))
            lines.addLine(to: CGPoint(x: lx + (isRight ? 7 : -7), y: pawY - 18))
            lines.move(to: CGPoint(x: lx + (isRight ? 3 : -3), y: pawY - 4))
            lines.addLine(to: CGPoint(x: lx + (isRight ? 11 : -11), y: pawY - 6))
            ctx.stroke(lines, with: .color(palette.accentColor.opacity(Double(downAmount) * 0.85)), style: StrokeStyle(lineWidth: 2.2, lineCap: .round))
        }
    }

    private func drawBongoPaw(
        in ctx: inout GraphicsContext,
        isRight: Bool,
        downAmount: CGFloat,
        breed: CatBreed,
        transform: TransitionTransform
    ) {
        let pawX: CGFloat = isRight ? 210 : 110
        let raisedY: CGFloat = 130
        let slammedY: CGFloat = 169
        let pawY = raisedY + (slammedY - raisedY) * downAmount

        drawPawSprite(
            in: &ctx,
            center: CGPoint(x: pawX, y: pawY),
            isRight: isRight,
            downAmount: downAmount,
            breed: breed,
            transform: transform
        )
    }

    private func drawMousePaw(
        in ctx: inout GraphicsContext,
        mouseCenter: CGPoint,
        clickDown: CGFloat,
        breed: CatBreed,
        transform: TransitionTransform
    ) {
        let palette = breed.palette
        let shoulder = CGPoint(x: 220, y: 146)
        let pawTip = CGPoint(x: mouseCenter.x + 2, y: mouseCenter.y - 3 + clickDown * 2.0)

        var armCtx = ctx
        armCtx.translateBy(x: shoulder.x, y: shoulder.y)
        armCtx.scaleBy(x: transform.scaleX, y: transform.scaleY)
        armCtx.translateBy(x: -shoulder.x, y: -shoulder.y)

        // Smooth cute curved arm from cat's right shoulder to mouse
        var arm = Path()
        arm.move(to: shoulder)
        arm.addQuadCurve(to: pawTip, control: CGPoint(x: (shoulder.x + pawTip.x) / 2 + 12, y: shoulder.y + 8))

        let furColor = (breed == .ragdoll) ? palette.markingColor : palette.baseFur
        if breed == .midnightBlack {
            armCtx.stroke(arm, with: .color(Color.white.opacity(0.20)), style: StrokeStyle(lineWidth: 24, lineCap: .round))
        }
        armCtx.stroke(arm, with: .color(palette.outline), style: StrokeStyle(lineWidth: 21, lineCap: .round))
        armCtx.stroke(arm, with: .color(furColor), style: StrokeStyle(lineWidth: 15, lineCap: .round))

        // Rounded paw tip resting on the mouse
        let tipRect = CGRect(x: pawTip.x - 11, y: pawTip.y - 8, width: 22, height: 16)
        armCtx.fill(Path(ellipseIn: tipRect), with: .color(furColor))
        armCtx.stroke(Path(ellipseIn: tipRect), with: .color(palette.outline), style: StrokeStyle(lineWidth: 2.8))
    }

    private func drawPawSprite(
        in ctx: inout GraphicsContext,
        center: CGPoint,
        isRight: Bool,
        downAmount: CGFloat,
        breed: CatBreed,
        transform: TransitionTransform
    ) {
        let palette = breed.palette
        let furColor: Color = {
            switch breed {
            case .ragdoll: return palette.markingColor
            case .calico:  return isRight ? palette.baseFur : palette.markingColor
            default:       return palette.baseFur
            }
        }()

        var pCtx = ctx
        pCtx.translateBy(x: center.x, y: center.y)
        let angle = (isRight ? 1.0 : -1.0) * Double(1.0 - downAmount) * 0.34
        pCtx.rotate(by: .radians(angle))
        let squashX = (1.0 + downAmount * 0.16) * transform.scaleX
        let squashY = (1.0 - downAmount * 0.14) * transform.scaleY
        pCtx.scaleBy(x: squashX, y: squashY)

        let pawRect = CGRect(x: -14, y: -11, width: 28, height: 22)
        let pawPath = Path(ellipseIn: pawRect)

        if breed == .midnightBlack {
            pCtx.stroke(pawPath, with: .color(Color.white.opacity(0.20)), style: StrokeStyle(lineWidth: 5.0))
        }
        pCtx.fill(pawPath, with: .color(furColor))
        pCtx.stroke(pawPath, with: .color(palette.outline), style: StrokeStyle(lineWidth: 3.0))

        // Show adorable pink paw pads when paw is raised in the air!
        if downAmount < 0.45 {
            let padAlpha = Double(1.0 - downAmount / 0.45)
            pCtx.fill(Path(ellipseIn: CGRect(x: -5.5, y: 0, width: 11, height: 7.5)), with: .color(palette.pawPadColor.opacity(padAlpha)))
            for dx in [-6.5, 0.0, 6.5] {
                pCtx.fill(
                    Path(ellipseIn: CGRect(x: CGFloat(dx) - 2.3, y: -5.5, width: 4.6, height: 4.6)),
                    with: .color(palette.pawPadColor.opacity(padAlpha))
                )
            }
        }
    }

    // MARK: - Particle Renderer

    private func drawParticles(in ctx: inout GraphicsContext, particles: [FloatingParticle]) {
        for p in particles {
            let progress = p.age / p.lifetime
            let alpha = max(0, 1.0 - progress)

            var pCtx = ctx
            pCtx.opacity = alpha

            switch p.kind {
            case .spark:
                let r = p.size * CGFloat(1.0 - progress * 0.5)
                let rect = CGRect(x: p.x - r / 2, y: p.y - r / 2, width: r, height: r)
                pCtx.fill(Path(ellipseIn: rect), with: .color(p.color))

            case .note(let glyph):
                let txt = Text(glyph)
                    .font(.system(size: p.size, weight: .bold))
                    .foregroundColor(p.color)
                pCtx.translateBy(x: p.x, y: p.y)
                pCtx.rotate(by: .radians(p.rotation))
                pCtx.draw(txt, at: .zero)

            case .heart:
                let txt = Text("♥")
                    .font(.system(size: p.size, weight: .bold))
                    .foregroundColor(p.color)
                pCtx.translateBy(x: p.x, y: p.y)
                pCtx.rotate(by: .radians(p.rotation))
                pCtx.draw(txt, at: .zero)

            case .zzz:
                let scale = CGFloat(0.75 + progress * 0.45)
                let txt = Text("Z")
                    .font(.system(size: p.size * scale, weight: .heavy, design: .rounded))
                    .foregroundColor(p.color)
                pCtx.draw(txt, at: CGPoint(x: p.x, y: p.y))

            case .puff:
                let scale = CGFloat(0.65 + progress * 0.75)
                let r = p.size * scale
                let rect = CGRect(x: p.x - r / 2, y: p.y - r / 2, width: r, height: r)
                pCtx.fill(Path(ellipseIn: rect), with: .color(p.color.opacity(0.88)))
                pCtx.stroke(Path(ellipseIn: rect), with: .color(Color.black.opacity(0.08)), style: StrokeStyle(lineWidth: 1.2))

            case .star:
                pCtx.translateBy(x: p.x, y: p.y)
                pCtx.rotate(by: .radians(p.rotation))
                let starPath = makeFourPointStar(radius: p.size * CGFloat(1.0 - progress * 0.3))
                pCtx.fill(starPath, with: .color(p.color))

            case .shockwave:
                let radius = p.size * CGFloat(0.45 + progress * 1.45)
                let rect = CGRect(x: p.x - radius, y: p.y - radius * 0.65, width: radius * 2, height: radius * 1.3)
                pCtx.stroke(Path(ellipseIn: rect), with: .color(p.color.opacity(0.85)), style: StrokeStyle(lineWidth: max(1.0, 3.2 * CGFloat(1 - progress))))
            }
        }
    }

    private func makeFourPointStar(radius r: CGFloat) -> Path {
        var path = Path()
        let inner = r * 0.36
        for i in 0..<8 {
            let angle = Double(i) * Double.pi / 4.0
            let dist = (i % 2 == 0) ? r : inner
            let pt = CGPoint(x: CGFloat(cos(angle)) * dist, y: CGFloat(sin(angle)) * dist)
            if i == 0 { path.move(to: pt) } else { path.addLine(to: pt) }
        }
        path.closeSubpath()
        return path
    }
}

// MARK: - Mini Portrait View for Settings Cat Gallery

struct CatBreedPortraitView: View {
    let breed: CatBreed

    var body: some View {
        Canvas { ctx, size in
            let palette = breed.palette
            let scale = min(size.width / 120, size.height / 100)
            var c = ctx
            c.translateBy(x: size.width / 2, y: size.height / 2 + 8 * scale)
            c.scaleBy(x: scale, y: scale)

            // Ears
            for isRight in [false, true] {
                let dir: CGFloat = isRight ? 1 : -1
                var ear = Path()
                ear.move(to: CGPoint(x: 16 * dir, y: -14))
                ear.addQuadCurve(to: CGPoint(x: 34 * dir, y: -44), control: CGPoint(x: 16 * dir, y: -36))
                ear.addQuadCurve(to: CGPoint(x: 38 * dir, y: -6), control: CGPoint(x: 42 * dir, y: -26))
                ear.closeSubpath()

                let earColor: Color = {
                    switch breed {
                    case .calico: return isRight ? palette.secondaryMarking : palette.markingColor
                    case .ragdoll, .tuxedoCow: return palette.markingColor
                    default: return palette.baseFur
                    }
                }()
                c.fill(ear, with: .color(earColor))
                c.stroke(ear, with: .color(palette.outline), style: StrokeStyle(lineWidth: 2.8, lineJoin: .round))
            }

            // Head circle
            let head = Path(ellipseIn: CGRect(x: -40, y: -30, width: 80, height: 64))
            c.fill(head, with: .color(palette.baseFur))

            c.drawLayer { layer in
                layer.clip(to: head)
                switch breed.pattern {
                case .orangeTabby:
                    for dx in [-10.0, 0.0, 10.0] {
                        var s = Path()
                        s.move(to: CGPoint(x: CGFloat(dx), y: -30))
                        s.addLine(to: CGPoint(x: CGFloat(dx), y: -15))
                        layer.stroke(s, with: .color(palette.markingColor), style: StrokeStyle(lineWidth: 4.5, lineCap: .round))
                    }
                case .calico:
                    layer.fill(Path(ellipseIn: CGRect(x: -44, y: -34, width: 42, height: 34)), with: .color(palette.markingColor))
                    layer.fill(Path(ellipseIn: CGRect(x: 8, y: -32, width: 38, height: 34)), with: .color(palette.secondaryMarking))
                case .ragdoll:
                    layer.fill(Path(ellipseIn: CGRect(x: -30, y: -12, width: 26, height: 24)), with: .color(palette.markingColor.opacity(0.85)))
                    layer.fill(Path(ellipseIn: CGRect(x: 4, y: -12, width: 26, height: 24)), with: .color(palette.markingColor.opacity(0.85)))
                case .tuxedoCow:
                    layer.fill(Path(ellipseIn: CGRect(x: -42, y: -34, width: 46, height: 38)), with: .color(palette.markingColor))
                default:
                    break
                }
            }

            c.stroke(head, with: .color(palette.outline), style: StrokeStyle(lineWidth: 3.0))

            // Eyes
            for dx in [-15.0, 15.0] {
                let er = CGRect(x: CGFloat(dx) - 5.5, y: -6, width: 11, height: 11)
                c.fill(Path(ellipseIn: er), with: .color(palette.eyeColor))
                c.fill(Path(ellipseIn: CGRect(x: CGFloat(dx) - 3.5, y: -4.2, width: 3.4, height: 3.4)), with: .color(.white))
            }

            // Blush & w mouth
            c.fill(Path(ellipseIn: CGRect(x: -29, y: 5, width: 11, height: 6)), with: .color(palette.blushColor.opacity(0.55)))
            c.fill(Path(ellipseIn: CGRect(x: 18, y: 5, width: 11, height: 6)), with: .color(palette.blushColor.opacity(0.55)))

            var m = Path()
            m.move(to: CGPoint(x: -7, y: 8))
            m.addQuadCurve(to: CGPoint(x: 0, y: 8), control: CGPoint(x: -3.5, y: 13))
            m.addQuadCurve(to: CGPoint(x: 7, y: 8), control: CGPoint(x: 3.5, y: 13))
            let mColor = breed == .midnightBlack ? Color.white.opacity(0.8) : palette.outline
            c.stroke(m, with: .color(mColor), style: StrokeStyle(lineWidth: 2.2, lineCap: .round))
        }
    }
}
