import SwiftUI

enum CatPattern: String, Codable, Sendable {
    case solidWhite
    case orangeTabby
    case calico
    case midnightBlack
    case ragdoll
    case tuxedoCow
}

enum CatAccessory: String, Codable, Sendable {
    case none
    case fishCharm
    case goldBellCollar
    case pastelRibbon
    case scarf
}

struct CatPalette: Sendable {
    let baseFur: Color
    let secondaryFur: Color
    let markingColor: Color
    let secondaryMarking: Color
    let innerEar: Color
    let outline: Color
    let eyeColor: Color
    let blushColor: Color
    let noseColor: Color
    let pawPadColor: Color
    let accentColor: Color
    let collarColor: Color
}

enum CatBreed: String, CaseIterable, Identifiable, Codable, Sendable {
    case classicWhite
    case orangeTabby
    case calico
    case midnightBlack
    case ragdoll
    case tuxedoCow

    var id: String { rawValue }

    var displayName: String {
        switch self {
        case .classicWhite: return "经典白猫"
        case .orangeTabby:  return "大橘猫"
        case .calico:       return "三花猫"
        case .midnightBlack: return "午夜黑猫"
        case .ragdoll:      return "仙女布偶"
        case .tuxedoCow:    return "警长奶牛"
        }
    }

    var englishName: String {
        switch self {
        case .classicWhite: return "Classic Bongo"
        case .orangeTabby:  return "Ginger Tabby"
        case .calico:       return "Calico"
        case .midnightBlack: return "Midnight Black"
        case .ragdoll:      return "Ragdoll"
        case .tuxedoCow:    return "Tuxedo Cow"
        }
    }

    var tagline: String {
        switch self {
        case .classicWhite: return "原版经典造型，软萌百搭"
        case .orangeTabby:  return "额头虎斑 M 字，圆润贪吃"
        case .calico:       return "橘黑奶油拼接，活泼元气"
        case .midnightBlack: return "曜石黑毛金铃铛，酷炫护眼"
        case .ragdoll:      return "湛蓝大眼绒毛腮，温柔优雅"
        case .tuxedoCow:    return "黑白奶牛花纹，拆家小能手"
        }
    }

    var emoji: String {
        switch self {
        case .classicWhite: return "🤍"
        case .orangeTabby:  return "🧡"
        case .calico:       return "🎨"
        case .midnightBlack: return "🖤"
        case .ragdoll:      return "💙"
        case .tuxedoCow:    return "🐄"
        }
    }

    var pattern: CatPattern {
        switch self {
        case .classicWhite:  return .solidWhite
        case .orangeTabby:   return .orangeTabby
        case .calico:        return .calico
        case .midnightBlack: return .midnightBlack
        case .ragdoll:       return .ragdoll
        case .tuxedoCow:     return .tuxedoCow
        }
    }

    var accessory: CatAccessory {
        switch self {
        case .classicWhite:  return .none
        case .orangeTabby:   return .fishCharm
        case .calico:        return .scarf
        case .midnightBlack: return .goldBellCollar
        case .ragdoll:       return .pastelRibbon
        case .tuxedoCow:     return .none
        }
    }

    /// Subtle body plumpness factor for visual personality
    var chubbiness: CGFloat {
        switch self {
        case .orangeTabby: return 1.07
        case .ragdoll:     return 1.04
        default:           return 1.0
        }
    }

    var hasCheekFluff: Bool {
        self == .ragdoll || self == .orangeTabby
    }

    var palette: CatPalette {
        switch self {
        case .classicWhite:
            return CatPalette(
                baseFur: Color(red: 0.99, green: 0.99, blue: 0.99),
                secondaryFur: Color(red: 0.95, green: 0.95, blue: 0.97),
                markingColor: Color(red: 0.88, green: 0.88, blue: 0.92),
                secondaryMarking: Color(red: 0.82, green: 0.82, blue: 0.86),
                innerEar: Color(red: 1.0, green: 0.77, blue: 0.82),
                outline: Color(red: 0.16, green: 0.16, blue: 0.20),
                eyeColor: Color(red: 0.14, green: 0.14, blue: 0.18),
                blushColor: Color(red: 1.0, green: 0.68, blue: 0.76),
                noseColor: Color(red: 1.0, green: 0.62, blue: 0.70),
                pawPadColor: Color(red: 1.0, green: 0.73, blue: 0.79),
                accentColor: Color(red: 1.0, green: 0.45, blue: 0.58),
                collarColor: Color(red: 1.0, green: 0.42, blue: 0.52)
            )

        case .orangeTabby:
            return CatPalette(
                baseFur: Color(red: 0.98, green: 0.73, blue: 0.41),
                secondaryFur: Color(red: 1.0, green: 0.94, blue: 0.84),
                markingColor: Color(red: 0.83, green: 0.45, blue: 0.16),
                secondaryMarking: Color(red: 0.91, green: 0.56, blue: 0.24),
                innerEar: Color(red: 0.99, green: 0.78, blue: 0.76),
                outline: Color(red: 0.28, green: 0.17, blue: 0.10),
                eyeColor: Color(red: 0.22, green: 0.14, blue: 0.08),
                blushColor: Color(red: 0.99, green: 0.55, blue: 0.47),
                noseColor: Color(red: 0.92, green: 0.48, blue: 0.44),
                pawPadColor: Color(red: 0.98, green: 0.67, blue: 0.64),
                accentColor: Color(red: 0.96, green: 0.55, blue: 0.18),
                collarColor: Color(red: 0.22, green: 0.67, blue: 0.58)
            )

        case .calico:
            return CatPalette(
                baseFur: Color(red: 0.99, green: 0.97, blue: 0.93),
                secondaryFur: Color(red: 0.98, green: 0.95, blue: 0.90),
                markingColor: Color(red: 0.93, green: 0.56, blue: 0.25),
                secondaryMarking: Color(red: 0.24, green: 0.22, blue: 0.25),
                innerEar: Color(red: 1.0, green: 0.77, blue: 0.80),
                outline: Color(red: 0.18, green: 0.16, blue: 0.20),
                eyeColor: Color(red: 0.20, green: 0.36, blue: 0.22),
                blushColor: Color(red: 1.0, green: 0.66, blue: 0.70),
                noseColor: Color(red: 0.96, green: 0.58, blue: 0.62),
                pawPadColor: Color(red: 0.98, green: 0.72, blue: 0.75),
                accentColor: Color(red: 0.94, green: 0.54, blue: 0.28),
                collarColor: Color(red: 0.92, green: 0.33, blue: 0.36)
            )

        case .midnightBlack:
            return CatPalette(
                baseFur: Color(red: 0.17, green: 0.18, blue: 0.22),
                secondaryFur: Color(red: 0.24, green: 0.25, blue: 0.31),
                markingColor: Color(red: 0.27, green: 0.28, blue: 0.35),
                secondaryMarking: Color(red: 0.12, green: 0.12, blue: 0.16),
                innerEar: Color(red: 0.42, green: 0.33, blue: 0.41),
                outline: Color(red: 0.07, green: 0.07, blue: 0.10),
                eyeColor: Color(red: 0.99, green: 0.80, blue: 0.22),
                blushColor: Color(red: 0.95, green: 0.45, blue: 0.58),
                noseColor: Color(red: 0.48, green: 0.42, blue: 0.50),
                pawPadColor: Color(red: 0.42, green: 0.36, blue: 0.44),
                accentColor: Color(red: 0.99, green: 0.78, blue: 0.25),
                collarColor: Color(red: 0.86, green: 0.20, blue: 0.28)
            )

        case .ragdoll:
            return CatPalette(
                baseFur: Color(red: 0.98, green: 0.96, blue: 0.92),
                secondaryFur: Color(red: 0.95, green: 0.91, blue: 0.86),
                markingColor: Color(red: 0.47, green: 0.39, blue: 0.34),
                secondaryMarking: Color(red: 0.62, green: 0.54, blue: 0.48),
                innerEar: Color(red: 0.90, green: 0.76, blue: 0.78),
                outline: Color(red: 0.26, green: 0.21, blue: 0.19),
                eyeColor: Color(red: 0.24, green: 0.58, blue: 0.94),
                blushColor: Color(red: 1.0, green: 0.72, blue: 0.80),
                noseColor: Color(red: 0.46, green: 0.35, blue: 0.33),
                pawPadColor: Color(red: 0.88, green: 0.70, blue: 0.74),
                accentColor: Color(red: 0.38, green: 0.67, blue: 0.98),
                collarColor: Color(red: 0.65, green: 0.77, blue: 0.99)
            )

        case .tuxedoCow:
            return CatPalette(
                baseFur: Color(red: 0.98, green: 0.98, blue: 0.99),
                secondaryFur: Color(red: 0.94, green: 0.94, blue: 0.96),
                markingColor: Color(red: 0.16, green: 0.17, blue: 0.21),
                secondaryMarking: Color(red: 0.24, green: 0.25, blue: 0.30),
                innerEar: Color(red: 0.98, green: 0.76, blue: 0.80),
                outline: Color(red: 0.14, green: 0.14, blue: 0.18),
                eyeColor: Color(red: 0.24, green: 0.64, blue: 0.36),
                blushColor: Color(red: 1.0, green: 0.65, blue: 0.73),
                noseColor: Color(red: 0.98, green: 0.63, blue: 0.70),
                pawPadColor: Color(red: 0.30, green: 0.28, blue: 0.32),
                accentColor: Color(red: 0.25, green: 0.72, blue: 0.45),
                collarColor: Color(red: 0.22, green: 0.56, blue: 0.92)
            )
        }
    }

    func next() -> CatBreed {
        let all = CatBreed.allCases
        guard let idx = all.firstIndex(of: self) else { return .classicWhite }
        return all[(idx + 1) % all.count]
    }

    func previous() -> CatBreed {
        let all = CatBreed.allCases
        guard let idx = all.firstIndex(of: self) else { return .classicWhite }
        return all[(idx - 1 + all.count) % all.count]
    }
}
