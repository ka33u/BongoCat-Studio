import Foundation

enum DeskMode: String, CaseIterable, Identifiable, Codable, Sendable {
    case standard
    case keyboard
    case bongo

    var id: String { rawValue }

    var displayName: String {
        switch self {
        case .standard: return "标准键鼠模式"
        case .keyboard: return "纯键盘双爪模式"
        case .bongo:    return "经典手鼓模式"
        }
    }

    var shortName: String {
        switch self {
        case .standard: return "键鼠"
        case .keyboard: return "键盘"
        case .bongo:    return "手鼓"
        }
    }

    var iconName: String {
        switch self {
        case .standard: return "computermouse"
        case .keyboard: return "keyboard"
        case .bongo:    return "music.note"
        }
    }

    var description: String {
        switch self {
        case .standard: return "左爪敲机械键盘，右爪实时同步鼠标移动与点击"
        case .keyboard: return "全尺寸机械键盘，左右双爪高速交替敲击"
        case .bongo:    return "经典双面手鼓，敲击触发音符与声波震动特效"
        }
    }

    func next() -> DeskMode {
        let all = DeskMode.allCases
        guard let idx = all.firstIndex(of: self) else { return .standard }
        return all[(idx + 1) % all.count]
    }
}
