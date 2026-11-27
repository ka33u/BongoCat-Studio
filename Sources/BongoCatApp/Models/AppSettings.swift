import SwiftUI
import Combine

@MainActor
final class AppSettings: ObservableObject {
    static let shared = AppSettings()

    private let defaults = UserDefaults.standard

    @Published var selectedBreed: CatBreed {
        didSet { defaults.set(selectedBreed.rawValue, forKey: Keys.breed) }
    }

    @Published var deskMode: DeskMode {
        didSet { defaults.set(deskMode.rawValue, forKey: Keys.mode) }
    }

    @Published var scale: Double {
        didSet { defaults.set(scale, forKey: Keys.scale) }
    }

    @Published var opacity: Double {
        didSet { defaults.set(opacity, forKey: Keys.opacity) }
    }

    @Published var alwaysOnTop: Bool {
        didSet { defaults.set(alwaysOnTop, forKey: Keys.alwaysOnTop) }
    }

    @Published var clickThrough: Bool {
        didSet { defaults.set(clickThrough, forKey: Keys.clickThrough) }
    }

    @Published var mirrored: Bool {
        didSet { defaults.set(mirrored, forKey: Keys.mirrored) }
    }

    @Published var showStatsHUD: Bool {
        didSet { defaults.set(showStatsHUD, forKey: Keys.showStatsHUD) }
    }

    @Published var enableSound: Bool {
        didSet { defaults.set(enableSound, forKey: Keys.enableSound) }
    }

    @Published var enableAutoSleep: Bool {
        didSet { defaults.set(enableAutoSleep, forKey: Keys.enableAutoSleep) }
    }

    @Published var demoMode: Bool {
        didSet { defaults.set(demoMode, forKey: Keys.demoMode) }
    }

    @Published var totalKeystrokes: Int {
        didSet { defaults.set(totalKeystrokes, forKey: Keys.totalKeystrokes) }
    }

    @Published var totalMouseClicks: Int {
        didSet { defaults.set(totalMouseClicks, forKey: Keys.totalMouseClicks) }
    }

    private enum Keys {
        static let breed = "bongocat.breed"
        static let mode = "bongocat.mode"
        static let scale = "bongocat.scale"
        static let opacity = "bongocat.opacity"
        static let alwaysOnTop = "bongocat.alwaysOnTop"
        static let clickThrough = "bongocat.clickThrough"
        static let mirrored = "bongocat.mirrored"
        static let showStatsHUD = "bongocat.showStatsHUD"
        static let enableSound = "bongocat.enableSound"
        static let enableAutoSleep = "bongocat.enableAutoSleep"
        static let demoMode = "bongocat.demoMode"
        static let totalKeystrokes = "bongocat.totalKeystrokes"
        static let totalMouseClicks = "bongocat.totalMouseClicks"
        static let windowX = "bongocat.windowX"
        static let windowY = "bongocat.windowY"
    }

    private init() {
        if let rawBreed = defaults.string(forKey: Keys.breed),
           let breed = CatBreed(rawValue: rawBreed) {
            self.selectedBreed = breed
        } else {
            self.selectedBreed = .classicWhite
        }

        if let rawMode = defaults.string(forKey: Keys.mode),
           let mode = DeskMode(rawValue: rawMode) {
            self.deskMode = mode
        } else {
            self.deskMode = .standard
        }

        let storedScale = defaults.double(forKey: Keys.scale)
        self.scale = storedScale > 0 ? min(max(storedScale, 0.55), 1.8) : 1.0

        let storedOpacity = defaults.object(forKey: Keys.opacity) as? Double
        self.opacity = storedOpacity != nil ? min(max(storedOpacity!, 0.35), 1.0) : 1.0

        self.alwaysOnTop = defaults.object(forKey: Keys.alwaysOnTop) as? Bool ?? true
        self.clickThrough = defaults.object(forKey: Keys.clickThrough) as? Bool ?? false
        self.mirrored = defaults.object(forKey: Keys.mirrored) as? Bool ?? false
        self.showStatsHUD = defaults.object(forKey: Keys.showStatsHUD) as? Bool ?? true
        self.enableSound = defaults.object(forKey: Keys.enableSound) as? Bool ?? false
        self.enableAutoSleep = defaults.object(forKey: Keys.enableAutoSleep) as? Bool ?? true
        self.demoMode = false
        self.totalKeystrokes = defaults.integer(forKey: Keys.totalKeystrokes)
        self.totalMouseClicks = defaults.integer(forKey: Keys.totalMouseClicks)
    }

    func savedWindowOrigin() -> CGPoint? {
        guard defaults.object(forKey: Keys.windowX) != nil,
              defaults.object(forKey: Keys.windowY) != nil else {
            return nil
        }
        return CGPoint(
            x: defaults.double(forKey: Keys.windowX),
            y: defaults.double(forKey: Keys.windowY)
        )
    }

    func saveWindowOrigin(_ origin: CGPoint) {
        defaults.set(origin.x, forKey: Keys.windowX)
        defaults.set(origin.y, forKey: Keys.windowY)
    }

    func resetCounters() {
        totalKeystrokes = 0
        totalMouseClicks = 0
    }
}
