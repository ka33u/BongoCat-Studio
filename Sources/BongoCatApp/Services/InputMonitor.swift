import AppKit
import ApplicationServices
import Combine

@MainActor
final class InputMonitor: ObservableObject {
    static let shared = InputMonitor()

    @Published private(set) var hasAccessibilityPermission: Bool = false

    private let engine = AnimationEngine.shared
    private let settings = AppSettings.shared

    private var globalKeyMonitor: Any?
    private var localKeyMonitor: Any?
    private var globalMouseMonitor: Any?
    private var localMouseMonitor: Any?
    private var permissionPollTimer: Timer?
    private var demoTimer: Timer?
    private var cancellables = Set<AnyCancellable>()

    // macOS hardware keyCode -> (isRightSide, normalizedColumn 0..1, visualKeyIndex 0..23)
    private static let keyMapping: [UInt16: (Bool, CGFloat, Int)] = [
        // Left hand top/home/bottom rows
        12: (false, 0.08, 0),  // Q
        13: (false, 0.16, 1),  // W
        14: (false, 0.24, 2),  // E
        15: (false, 0.32, 3),  // R
        17: (false, 0.40, 4),  // T
        0:  (false, 0.10, 6),  // A
        1:  (false, 0.18, 7),  // S
        2:  (false, 0.26, 8),  // D
        3:  (false, 0.34, 9),  // F
        5:  (false, 0.42, 10), // G
        6:  (false, 0.14, 12), // Z
        7:  (false, 0.22, 13), // X
        8:  (false, 0.30, 14), // C
        9:  (false, 0.38, 15), // V
        11: (false, 0.46, 16), // B
        18: (false, 0.08, 0),  // 1
        19: (false, 0.16, 1),  // 2
        20: (false, 0.24, 2),  // 3
        21: (false, 0.32, 3),  // 4
        23: (false, 0.40, 4),  // 5
        48: (false, 0.06, 0),  // Tab
        53: (false, 0.06, 0),  // Esc

        // Right hand top/home/bottom rows
        16: (true, 0.56, 5),   // Y
        32: (true, 0.64, 18),  // U
        34: (true, 0.72, 19),  // I
        31: (true, 0.80, 20),  // O
        35: (true, 0.88, 21),  // P
        4:  (true, 0.56, 11),  // H
        38: (true, 0.64, 18),  // J
        40: (true, 0.72, 19),  // K
        37: (true, 0.80, 20),  // L
        41: (true, 0.88, 21),  // ;
        45: (true, 0.58, 17),  // N
        46: (true, 0.66, 22),  // M
        43: (true, 0.74, 22),  // ,
        47: (true, 0.82, 23),  // .
        44: (true, 0.90, 23),  // /
        22: (true, 0.56, 5),   // 6
        26: (true, 0.64, 18),  // 7
        28: (true, 0.72, 19),  // 8
        25: (true, 0.80, 20),  // 9
        29: (true, 0.88, 21),  // 0
        51: (true, 0.92, 21),  // Delete
        36: (true, 0.88, 23),  // Return
        123: (true, 0.78, 22), // Left arrow
        124: (true, 0.92, 23), // Right arrow
        125: (true, 0.85, 22), // Down arrow
        126: (true, 0.85, 21), // Up arrow
    ]

    private init() {
        refreshPermissionStatus()
        bindDemoMode()
    }

    func start() {
        installLocalMonitors()
        installGlobalMouseMonitor()
        refreshPermissionStatus()
        if hasAccessibilityPermission {
            installGlobalKeyMonitor()
        }
        startPermissionPolling()
    }

    func stop() {
        if let m = globalKeyMonitor { NSEvent.removeMonitor(m); globalKeyMonitor = nil }
        if let m = localKeyMonitor { NSEvent.removeMonitor(m); localKeyMonitor = nil }
        if let m = globalMouseMonitor { NSEvent.removeMonitor(m); globalMouseMonitor = nil }
        if let m = localMouseMonitor { NSEvent.removeMonitor(m); localMouseMonitor = nil }
        permissionPollTimer?.invalidate()
        permissionPollTimer = nil
        demoTimer?.invalidate()
        demoTimer = nil
    }

    func refreshPermissionStatus() {
        let trusted = AXIsProcessTrusted()
        if trusted != hasAccessibilityPermission {
            hasAccessibilityPermission = trusted
        }
        if trusted && globalKeyMonitor == nil {
            installGlobalKeyMonitor()
        }
    }

    func requestAccessibilityPermission() {
        let options = [kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: true] as CFDictionary
        _ = AXIsProcessTrustedWithOptions(options)
        refreshPermissionStatus()
    }

    func openAccessibilitySettings() {
        if let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility") {
            NSWorkspace.shared.open(url)
        }
    }

    // MARK: - Event Monitors

    private func installGlobalKeyMonitor() {
        if let existing = globalKeyMonitor {
            NSEvent.removeMonitor(existing)
            globalKeyMonitor = nil
        }

        globalKeyMonitor = NSEvent.addGlobalMonitorForEvents(matching: [.keyDown, .keyUp, .flagsChanged]) { [weak self] event in
            Task { @MainActor in
                self?.handleKeyEvent(event)
            }
        }
    }

    private func installGlobalMouseMonitor() {
        if let existing = globalMouseMonitor {
            NSEvent.removeMonitor(existing)
            globalMouseMonitor = nil
        }

        globalMouseMonitor = NSEvent.addGlobalMonitorForEvents(
            matching: [.mouseMoved, .leftMouseDragged, .rightMouseDragged, .leftMouseDown, .leftMouseUp, .rightMouseDown, .rightMouseUp]
        ) { [weak self] event in
            Task { @MainActor in
                self?.handleMouseEvent(event)
            }
        }
    }

    private func installLocalMonitors() {
        if let existing = localKeyMonitor {
            NSEvent.removeMonitor(existing)
            localKeyMonitor = nil
        }
        if let existing = localMouseMonitor {
            NSEvent.removeMonitor(existing)
            localMouseMonitor = nil
        }

        localKeyMonitor = NSEvent.addLocalMonitorForEvents(matching: [.keyDown, .keyUp, .flagsChanged]) { [weak self] event in
            Task { @MainActor in
                self?.handleKeyEvent(event)
            }
            return event
        }

        localMouseMonitor = NSEvent.addLocalMonitorForEvents(
            matching: [.mouseMoved, .leftMouseDragged, .rightMouseDragged, .leftMouseDown, .leftMouseUp, .rightMouseDown, .rightMouseUp]
        ) { [weak self] event in
            Task { @MainActor in
                self?.handleMouseEvent(event)
            }
            return event
        }
    }

    private func startPermissionPolling() {
        permissionPollTimer?.invalidate()
        let timer = Timer(timeInterval: 2.0, repeats: true) { [weak self] _ in
            Task { @MainActor in
                self?.refreshPermissionStatus()
            }
        }
        RunLoop.main.add(timer, forMode: .common)
        permissionPollTimer = timer
    }

    private func bindDemoMode() {
        settings.$demoMode
            .sink { [weak self] enabled in
                self?.updateDemoTimer(enabled: enabled)
            }
            .store(in: &cancellables)
    }

    private func updateDemoTimer(enabled: Bool) {
        demoTimer?.invalidate()
        demoTimer = nil
        guard enabled else { return }

        let timer = Timer(timeInterval: 0.16, repeats: true) { [weak self] _ in
            Task { @MainActor in
                self?.engine.triggerDemoBeat()
            }
        }
        RunLoop.main.add(timer, forMode: .common)
        demoTimer = timer
    }

    // MARK: - Event Handling

    private func handleKeyEvent(_ event: NSEvent) {
        let code = event.keyCode
        let isSpace = (code == 49)

        switch event.type {
        case .keyDown:
            if let mapped = Self.keyMapping[code] {
                engine.triggerKeyPress(isRightSide: mapped.0, isDoublePaw: false, keyColumn: mapped.1, keyIndex: mapped.2)
            } else if isSpace {
                engine.triggerKeyPress(isRightSide: Bool.random(), isDoublePaw: true, keyColumn: 0.5, keyIndex: 14)
            } else {
                let right = (code % 2 == 1)
                engine.triggerKeyPress(isRightSide: right, isDoublePaw: false)
            }

        case .keyUp:
            if let mapped = Self.keyMapping[code] {
                engine.triggerKeyRelease(isRightSide: mapped.0)
            } else if isSpace {
                engine.triggerKeyRelease(isRightSide: false)
                engine.triggerKeyRelease(isRightSide: true)
            } else {
                engine.triggerKeyRelease(isRightSide: code % 2 == 1)
            }

        case .flagsChanged:
            let rightModifiers: Set<UInt16> = [54, 60, 61, 62]
            let isRight = rightModifiers.contains(code)
            if !event.modifierFlags.intersection([.shift, .control, .option, .command]).isEmpty {
                engine.triggerKeyPress(isRightSide: isRight, isDoublePaw: false, keyColumn: isRight ? 0.85 : 0.12)
            } else {
                engine.triggerKeyRelease(isRightSide: isRight)
            }

        default:
            break
        }
    }

    private func handleMouseEvent(_ event: NSEvent) {
        let screenPoint = NSEvent.mouseLocation
        let normalized = normalizeMousePoint(screenPoint)
        engine.updateMousePosition(normalized: normalized)

        switch event.type {
        case .leftMouseDown:
            engine.triggerMouseClick(isRight: false, isDown: true)
        case .leftMouseUp:
            engine.triggerMouseClick(isRight: false, isDown: false)
        case .rightMouseDown:
            engine.triggerMouseClick(isRight: true, isDown: true)
        case .rightMouseUp:
            engine.triggerMouseClick(isRight: true, isDown: false)
        default:
            break
        }
    }

    private func normalizeMousePoint(_ point: CGPoint) -> CGPoint {
        let screens = NSScreen.screens
        let activeScreen = screens.first(where: { $0.frame.contains(point) }) ?? NSScreen.main
        guard let frame = activeScreen?.frame, frame.width > 0, frame.height > 0 else {
            return CGPoint(x: 0.5, y: 0.5)
        }
        let nx = (point.x - frame.minX) / frame.width
        // Flip Y so 0 is top of screen and 1 is bottom of screen
        let ny = 1.0 - (point.y - frame.minY) / frame.height
        return CGPoint(x: min(max(nx, 0), 1), y: min(max(ny, 0), 1))
    }
}
