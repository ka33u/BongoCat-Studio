import AppKit
import Combine

@MainActor
final class StatusBarController: NSObject, NSMenuDelegate {
    private let statusItem: NSStatusItem
    private let menu = NSMenu()
    private let settings = AppSettings.shared
    private let engine = AnimationEngine.shared
    private let inputMonitor = InputMonitor.shared

    private let onOpenSettings: () -> Void
    private let onResetPosition: () -> Void
    private let onToggleWindowVisibility: () -> Void
    private let isWindowVisible: () -> Bool

    init(
        onOpenSettings: @escaping () -> Void,
        onResetPosition: @escaping () -> Void,
        onToggleWindowVisibility: @escaping () -> Void,
        isWindowVisible: @escaping () -> Bool
    ) {
        self.onOpenSettings = onOpenSettings
        self.onResetPosition = onResetPosition
        self.onToggleWindowVisibility = onToggleWindowVisibility
        self.isWindowVisible = isWindowVisible
        self.statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        super.init()

        if let button = statusItem.button {
            if let img = NSImage(systemSymbolName: "cat.fill", accessibilityDescription: "BongoCat")
                ?? NSImage(systemSymbolName: "pawprint.fill", accessibilityDescription: "BongoCat") {
                img.isTemplate = true
                button.image = img
            } else {
                button.title = "🐱"
            }
            button.toolTip = "桌面打字猫 BongoCat"
        }

        menu.delegate = self
        statusItem.menu = menu
    }

    func menuNeedsUpdate(_ menu: NSMenu) {
        rebuildMenu()
    }

    private func rebuildMenu() {
        menu.removeAllItems()

        // Status Header
        let header = NSMenuItem(
            title: "🐱 \(settings.selectedBreed.displayName) · 敲击 \(settings.totalKeystrokes) 次",
            action: nil,
            keyEquivalent: ""
        )
        header.isEnabled = false
        menu.addItem(header)

        // Accessibility permission reminder
        inputMonitor.refreshPermissionStatus()
        if inputMonitor.hasAccessibilityPermission {
            let okItem = NSMenuItem(title: "✅ 全局键鼠监听已启用", action: nil, keyEquivalent: "")
            okItem.isEnabled = false
            menu.addItem(okItem)
        } else {
            let permItem = NSMenuItem(title: "⚠️ 开启全局打字监听权限...", action: #selector(requestPermission), keyEquivalent: "")
            permItem.target = self
            menu.addItem(permItem)
        }

        menu.addItem(.separator())

        // Cat Breed Selector (direct quick submenu + cycle)
        let breedMenu = NSMenu()
        for breed in CatBreed.allCases {
            let item = NSMenuItem(title: "\(breed.emoji) \(breed.displayName) — \(breed.englishName)", action: #selector(selectBreed(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = breed.rawValue
            item.state = (settings.selectedBreed == breed) ? .on : .off
            breedMenu.addItem(item)
        }
        let breedRoot = NSMenuItem(title: "切换猫咪品种", action: nil, keyEquivalent: "")
        breedRoot.submenu = breedMenu
        menu.addItem(breedRoot)

        let nextBreed = NSMenuItem(title: "✨ 变身下一只猫咪", action: #selector(cycleBreed), keyEquivalent: "")
        nextBreed.target = self
        menu.addItem(nextBreed)

        // Desk Mode Selector
        let modeMenu = NSMenu()
        for mode in DeskMode.allCases {
            let item = NSMenuItem(title: mode.displayName, action: #selector(selectMode(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = mode.rawValue
            item.state = (settings.deskMode == mode) ? .on : .off
            modeMenu.addItem(item)
        }
        let modeRoot = NSMenuItem(title: "外设模式（\(settings.deskMode.shortName)）", action: nil, keyEquivalent: "")
        modeRoot.submenu = modeMenu
        menu.addItem(modeRoot)

        menu.addItem(.separator())

        // Interactive Actions
        let petItem = NSMenuItem(title: "💕 摸摸头", action: #selector(petCat), keyEquivalent: "")
        petItem.target = self
        menu.addItem(petItem)

        let demoItem = NSMenuItem(title: "🎬 自动打字演示模式", action: #selector(toggleDemo), keyEquivalent: "")
        demoItem.target = self
        demoItem.state = settings.demoMode ? .on : .off
        menu.addItem(demoItem)

        let soundItem = NSMenuItem(title: "🔊 按键 / 手鼓音效", action: #selector(toggleSound), keyEquivalent: "")
        soundItem.target = self
        soundItem.state = settings.enableSound ? .on : .off
        menu.addItem(soundItem)

        menu.addItem(.separator())

        // Window Controls
        let visibleItem = NSMenuItem(title: isWindowVisible() ? "隐藏桌面猫咪" : "显示桌面猫咪", action: #selector(toggleVisibility), keyEquivalent: "")
        visibleItem.target = self
        menu.addItem(visibleItem)

        let onTopItem = NSMenuItem(title: "始终置顶", action: #selector(toggleOnTop), keyEquivalent: "")
        onTopItem.target = self
        onTopItem.state = settings.alwaysOnTop ? .on : .off
        menu.addItem(onTopItem)

        let clickThroughTitle = settings.clickThrough ? "🔓 关闭鼠标穿透（恢复拖动）" : "鼠标穿透模式"
        let passThroughItem = NSMenuItem(title: clickThroughTitle, action: #selector(toggleClickThrough), keyEquivalent: "")
        passThroughItem.target = self
        passThroughItem.state = settings.clickThrough ? .on : .off
        menu.addItem(passThroughItem)

        let mirrorItem = NSMenuItem(title: "水平镜像翻转", action: #selector(toggleMirror), keyEquivalent: "")
        mirrorItem.target = self
        mirrorItem.state = settings.mirrored ? .on : .off
        menu.addItem(mirrorItem)

        let hudItem = NSMenuItem(title: "显示敲击与速度 HUD", action: #selector(toggleHUD), keyEquivalent: "")
        hudItem.target = self
        hudItem.state = settings.showStatsHUD ? .on : .off
        menu.addItem(hudItem)

        // Size presets submenu
        let sizeMenu = NSMenu()
        for (label, value) in [("迷你 (75%)", 0.75), ("标准 (100%)", 1.0), ("大号 (125%)", 1.25), ("超大 (150%)", 1.5)] {
            let item = NSMenuItem(title: label, action: #selector(selectScale(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = value
            item.state = abs(settings.scale - value) < 0.05 ? .on : .off
            sizeMenu.addItem(item)
        }
        let sizeRoot = NSMenuItem(title: "窗口大小（\(Int(settings.scale * 100))%）", action: nil, keyEquivalent: "")
        sizeRoot.submenu = sizeMenu
        menu.addItem(sizeRoot)

        let resetPosItem = NSMenuItem(title: "重置位置到右下角", action: #selector(resetPosition), keyEquivalent: "")
        resetPosItem.target = self
        menu.addItem(resetPosItem)

        menu.addItem(.separator())

        let settingsItem = NSMenuItem(title: "打开设置与猫咪图鉴...", action: #selector(openSettings), keyEquivalent: ",")
        settingsItem.target = self
        menu.addItem(settingsItem)

        let quitItem = NSMenuItem(title: "退出 BongoCat", action: #selector(quitApp), keyEquivalent: "q")
        quitItem.target = self
        menu.addItem(quitItem)
    }

    @objc private func requestPermission() {
        inputMonitor.requestAccessibilityPermission()
        inputMonitor.openAccessibilitySettings()
    }

    @objc private func selectBreed(_ sender: NSMenuItem) {
        if let raw = sender.representedObject as? String, let breed = CatBreed(rawValue: raw) {
            engine.switchBreed(to: breed)
        }
    }

    @objc private func cycleBreed() { engine.cycleNextBreed() }

    @objc private func selectMode(_ sender: NSMenuItem) {
        if let raw = sender.representedObject as? String, let mode = DeskMode(rawValue: raw) {
            settings.deskMode = mode
        }
    }

    @objc private func petCat() { engine.petCat() }
    @objc private func toggleDemo() { settings.demoMode.toggle() }
    @objc private func toggleSound() { settings.enableSound.toggle() }
    @objc private func toggleVisibility() { onToggleWindowVisibility() }
    @objc private func toggleOnTop() { settings.alwaysOnTop.toggle() }
    @objc private func toggleClickThrough() { settings.clickThrough.toggle() }
    @objc private func toggleMirror() { settings.mirrored.toggle() }
    @objc private func toggleHUD() { settings.showStatsHUD.toggle() }

    @objc private func selectScale(_ sender: NSMenuItem) {
        if let val = sender.representedObject as? Double {
            settings.scale = val
        }
    }

    @objc private func resetPosition() { onResetPosition() }
    @objc private func openSettings() { onOpenSettings() }
    @objc private func quitApp() { NSApp.terminate(nil) }
}
