import SwiftUI
import AppKit

@MainActor
final class SettingsWindowController {
    private var window: NSWindow?
    private let onResetPosition: () -> Void

    init(onResetPosition: @escaping () -> Void) {
        self.onResetPosition = onResetPosition
    }

    func show() {
        if let existing = window {
            existing.makeKeyAndOrderFront(nil)
            NSApp.activate(ignoringOtherApps: true)
            return
        }

        let view = SettingsDashboardView(onResetPosition: onResetPosition)
        let hosting = NSHostingController(rootView: view)
        let win = NSWindow(contentViewController: hosting)
        win.title = "桌面打字猫 · 猫咪图鉴与设置"
        win.styleMask = [.titled, .closable, .miniaturizable]
        win.setContentSize(NSSize(width: 600, height: 560))
        win.center()
        win.isReleasedWhenClosed = false
        win.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
        self.window = win
    }
}

struct SettingsDashboardView: View {
    @ObservedObject var settings = AppSettings.shared
    @ObservedObject var engine = AnimationEngine.shared
    @ObservedObject var inputMonitor = InputMonitor.shared

    let onResetPosition: () -> Void

    @State private var selectedTab: Int = 0

    var body: some View {
        VStack(spacing: 0) {
            // Top Header Banner
            HStack(spacing: 14) {
                CatBreedPortraitView(breed: settings.selectedBreed)
                    .frame(width: 54, height: 48)
                    .background(
                        RoundedRectangle(cornerRadius: 12)
                            .fill(settings.selectedBreed.palette.accentColor.opacity(0.14))
                    )

                VStack(alignment: .leading, spacing: 3) {
                    Text("桌面打字猫 BongoCat Studio")
                        .font(.system(size: 16, weight: .bold, design: .rounded))
                    Text("当前陪伴：\(settings.selectedBreed.displayName) · \(settings.deskMode.displayName)")
                        .font(.system(size: 12))
                        .foregroundColor(.secondary)
                }

                Spacer()

                HStack(spacing: 8) {
                    Button(action: { engine.petCat() }) {
                        Label("摸摸头", systemImage: "heart.fill")
                    }
                    .buttonStyle(.bordered)
                    .tint(.pink)

                    Button(action: { engine.cycleNextBreed() }) {
                        Label("变身切换", systemImage: "sparkles")
                    }
                    .buttonStyle(.borderedProminent)
                    .tint(settings.selectedBreed.palette.accentColor)
                }
            }
            .padding(.horizontal, 20)
            .padding(.vertical, 14)
            .background(Color(NSColor.windowBackgroundColor))

            Divider()

            // Tabs
            Picker("", selection: $selectedTab) {
                Text("🐱 猫咪图鉴与变身").tag(0)
                Text("⌨️ 模式与动画").tag(1)
                Text("⚙️ 窗口与权限").tag(2)
            }
            .pickerStyle(.segmented)
            .padding(.horizontal, 20)
            .padding(.vertical, 12)

            ScrollView {
                Group {
                    switch selectedTab {
                    case 0:
                        catGallerySection
                    case 1:
                        modeAndAnimationSection
                    default:
                        windowAndPermissionSection
                    }
                }
                .padding(.horizontal, 20)
                .padding(.bottom, 20)
            }
        }
        .frame(width: 600, height: 560)
    }

    // MARK: - Tab 1: Cat Gallery

    private var catGallerySection: some View {
        VStack(alignment: .leading, spacing: 14) {
            Text("点击任意猫咪卡片即可在桌面触发变身动画切换品种，也可以双击桌面猫咪快速轮换。")
                .font(.system(size: 12))
                .foregroundColor(.secondary)

            LazyVGrid(columns: [GridItem(.flexible(), spacing: 12), GridItem(.flexible(), spacing: 12)], spacing: 12) {
                ForEach(CatBreed.allCases) { breed in
                    let isSelected = settings.selectedBreed == breed
                    Button(action: {
                        engine.switchBreed(to: breed)
                    }) {
                        HStack(spacing: 12) {
                            CatBreedPortraitView(breed: breed)
                                .frame(width: 68, height: 58)
                                .background(
                                    RoundedRectangle(cornerRadius: 10)
                                        .fill(breed.palette.accentColor.opacity(0.12))
                                )

                            VStack(alignment: .leading, spacing: 4) {
                                HStack(spacing: 5) {
                                    Text(breed.displayName)
                                        .font(.system(size: 14, weight: .bold))
                                        .foregroundColor(.primary)
                                    if isSelected {
                                        Text("使用中")
                                            .font(.system(size: 10, weight: .bold))
                                            .foregroundColor(.white)
                                            .padding(.horizontal, 6)
                                            .padding(.vertical, 2)
                                            .background(Capsule().fill(breed.palette.accentColor))
                                    }
                                }
                                Text(breed.englishName)
                                    .font(.system(size: 11, weight: .medium))
                                    .foregroundColor(.secondary)
                                Text(breed.tagline)
                                    .font(.system(size: 11))
                                    .foregroundColor(.secondary)
                                    .lineLimit(2)
                                    .multilineTextAlignment(.leading)
                            }
                            Spacer(minLength: 0)
                        }
                        .padding(10)
                        .background(
                            RoundedRectangle(cornerRadius: 12)
                                .fill(Color(NSColor.controlBackgroundColor))
                                .overlay(
                                    RoundedRectangle(cornerRadius: 12)
                                        .stroke(
                                            isSelected ? breed.palette.accentColor : Color.gray.opacity(0.22),
                                            lineWidth: isSelected ? 2.2 : 1.0
                                        )
                                )
                        )
                    }
                    .buttonStyle(.plain)
                }
            }
        }
    }

    // MARK: - Tab 2: Desk Modes & Animation Features

    private var modeAndAnimationSection: some View {
        VStack(alignment: .leading, spacing: 16) {
            Text("外设模式")
                .font(.system(size: 13, weight: .bold))

            HStack(spacing: 10) {
                ForEach(DeskMode.allCases) { mode in
                    let active = settings.deskMode == mode
                    Button(action: {
                        settings.deskMode = mode
                    }) {
                        VStack(alignment: .leading, spacing: 6) {
                            Image(systemName: mode.iconName)
                                .font(.system(size: 20, weight: .semibold))
                                .foregroundColor(active ? settings.selectedBreed.palette.accentColor : .secondary)
                            Text(mode.displayName)
                                .font(.system(size: 13, weight: .bold))
                                .foregroundColor(.primary)
                            Text(mode.description)
                                .font(.system(size: 11))
                                .foregroundColor(.secondary)
                                .fixedSize(horizontal: false, vertical: true)
                        }
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .padding(12)
                        .background(
                            RoundedRectangle(cornerRadius: 12)
                                .fill(Color(NSColor.controlBackgroundColor))
                                .overlay(
                                    RoundedRectangle(cornerRadius: 12)
                                        .stroke(
                                            active ? settings.selectedBreed.palette.accentColor : Color.gray.opacity(0.2),
                                            lineWidth: active ? 2 : 1
                                        )
                                )
                        )
                    }
                    .buttonStyle(.plain)
                }
            }

            Divider()

            Text("动画与互动特性")
                .font(.system(size: 13, weight: .bold))

            VStack(spacing: 10) {
                Toggle(isOn: $settings.demoMode) {
                    VStack(alignment: .leading, spacing: 2) {
                        Text("自动打字演示模式")
                            .font(.system(size: 13, weight: .medium))
                        Text("自动模拟高节奏敲击与鼠标移动，方便预览连击特效、手鼓音符与各品种动画")
                            .font(.system(size: 11))
                            .foregroundColor(.secondary)
                    }
                }

                Toggle(isOn: $settings.enableSound) {
                    VStack(alignment: .leading, spacing: 2) {
                        Text("内置合成音效（机械按键 / 手鼓 / 变身铃音）")
                            .font(.system(size: 13, weight: .medium))
                        Text("手鼓模式播放双音高木鼓声，键盘模式播放轻柔键帽声")
                            .font(.system(size: 11))
                            .foregroundColor(.secondary)
                    }
                }

                Toggle(isOn: $settings.enableAutoSleep) {
                    VStack(alignment: .leading, spacing: 2) {
                        Text("待机犯困与打盹动画")
                            .font(.system(size: 13, weight: .medium))
                        Text("无操作 15 秒后开始打哈欠犯困，32 秒后趴桌呼呼大睡（飘出 Zzz），敲键惊醒")
                            .font(.system(size: 11))
                            .foregroundColor(.secondary)
                    }
                }

                Toggle(isOn: $settings.showStatsHUD) {
                    VStack(alignment: .leading, spacing: 2) {
                        Text("显示实时敲击计数与打字速度（WPM）")
                            .font(.system(size: 13, weight: .medium))
                        Text("高速打字时自动触发 ⚡️ 兴奋态与 🔥 暴走光环特效")
                            .font(.system(size: 11))
                            .foregroundColor(.secondary)
                    }
                }
            }
            .padding(14)
            .background(RoundedRectangle(cornerRadius: 12).fill(Color(NSColor.controlBackgroundColor)))

            HStack {
                Text("累计统计：敲击键盘 \(settings.totalKeystrokes) 次 · 鼠标点击 \(settings.totalMouseClicks) 次")
                    .font(.system(size: 12))
                    .foregroundColor(.secondary)
                Spacer()
                Button("清零计数") {
                    settings.resetCounters()
                }
                .controlSize(.small)
            }
        }
    }

    // MARK: - Tab 3: Window & macOS Accessibility Permission

    private var windowAndPermissionSection: some View {
        VStack(alignment: .leading, spacing: 16) {
            // Accessibility permission card
            VStack(alignment: .leading, spacing: 8) {
                HStack {
                    Image(systemName: inputMonitor.hasAccessibilityPermission ? "checkmark.shield.fill" : "exclamationmark.triangle.fill")
                        .foregroundColor(inputMonitor.hasAccessibilityPermission ? .green : .orange)
                        .font(.system(size: 16))
                    Text(inputMonitor.hasAccessibilityPermission ? "全局键鼠监听已就绪" : "需要 macOS 辅助功能权限以监听其他应用的按键")
                        .font(.system(size: 13, weight: .bold))
                    Spacer()
                }

                Text(inputMonitor.hasAccessibilityPermission
                     ? "应用已获授权，无论你在写代码、聊天还是玩游戏，桌面的小猫都会实时同步你的键盘敲击与鼠标动作（纯本地离线运行，不记录任何文本内容）。"
                     : "受 macOS 隐私机制限制，鼠标移动可直接使用，但在其他应用打字时需要为 BongoCat 开启「辅助功能」权限。授权后会自动生效，无需重启应用。")
                    .font(.system(size: 11.5))
                    .foregroundColor(.secondary)

                if !inputMonitor.hasAccessibilityPermission {
                    HStack(spacing: 10) {
                        Button("请求授权弹窗") {
                            inputMonitor.requestAccessibilityPermission()
                        }
                        .buttonStyle(.borderedProminent)

                        Button("打开系统设置 -> 辅助功能") {
                            inputMonitor.openAccessibilitySettings()
                        }
                        .buttonStyle(.bordered)

                        Button("刷新状态") {
                            inputMonitor.refreshPermissionStatus()
                        }
                        .buttonStyle(.bordered)
                    }
                    .padding(.top, 2)
                }
            }
            .padding(14)
            .background(
                RoundedRectangle(cornerRadius: 12)
                    .fill(inputMonitor.hasAccessibilityPermission ? Color.green.opacity(0.08) : Color.orange.opacity(0.10))
                    .overlay(
                        RoundedRectangle(cornerRadius: 12)
                            .stroke(inputMonitor.hasAccessibilityPermission ? Color.green.opacity(0.28) : Color.orange.opacity(0.35), lineWidth: 1)
                    )
            )

            // Window Appearance sliders
            VStack(alignment: .leading, spacing: 12) {
                VStack(alignment: .leading, spacing: 4) {
                    HStack {
                        Text("缩放比例")
                            .font(.system(size: 13, weight: .medium))
                        Spacer()
                        Text("\(Int(settings.scale * 100))%")
                            .font(.system(size: 12, design: .monospaced))
                            .foregroundColor(.secondary)
                    }
                    Slider(value: $settings.scale, in: 0.55...1.80, step: 0.05)
                }

                VStack(alignment: .leading, spacing: 4) {
                    HStack {
                        Text("窗口不透明度")
                            .font(.system(size: 13, weight: .medium))
                        Spacer()
                        Text("\(Int(settings.opacity * 100))%")
                            .font(.system(size: 12, design: .monospaced))
                            .foregroundColor(.secondary)
                    }
                    Slider(value: $settings.opacity, in: 0.35...1.0, step: 0.05)
                }

                Divider()

                Toggle("始终置顶（覆盖在所有全屏与普通窗口之上）", isOn: $settings.alwaysOnTop)
                Toggle("鼠标穿透模式（开启后点击穿透猫咪，可在顶部菜单栏取消）", isOn: $settings.clickThrough)
                Toggle("水平镜像翻转（改变小猫朝向）", isOn: $settings.mirrored)

                HStack {
                    Button("重置猫咪到屏幕右下角") {
                        onResetPosition()
                    }
                    Spacer()
                    Button("恢复默认大小与透明度") {
                        settings.scale = 1.0
                        settings.opacity = 1.0
                    }
                }
                .padding(.top, 4)
            }
            .padding(14)
            .background(RoundedRectangle(cornerRadius: 12).fill(Color(NSColor.controlBackgroundColor)))
        }
    }
}
