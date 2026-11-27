import AppKit
import SwiftUI
import Combine

@MainActor
final class FloatingPetWindowController: NSObject, NSWindowDelegate {
    let window: NSPanel
    private let settings = AppSettings.shared
    private let engine = AnimationEngine.shared
    private var cancellables = Set<AnyCancellable>()
    private var onOpenSettings: () -> Void

    private static let baseSize = CGSize(width: 320, height: 248)

    init(onOpenSettings: @escaping () -> Void) {
        self.onOpenSettings = onOpenSettings

        let initialSize = CGSize(
            width: Self.baseSize.width * settings.scale,
            height: Self.baseSize.height * settings.scale
        )
        let origin = Self.resolveInitialOrigin(size: initialSize, saved: settings.savedWindowOrigin())

        let panel = PetPanel(
            contentRect: NSRect(origin: origin, size: initialSize),
            styleMask: [.borderless, .nonactivatingPanel],
            backing: .buffered,
            defer: false
        )
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.hasShadow = false
        panel.isMovableByWindowBackground = false
        panel.hidesOnDeactivate = false
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary]
        panel.level = settings.alwaysOnTop ? .floating : .normal
        panel.ignoresMouseEvents = settings.clickThrough

        self.window = panel
        super.init()

        panel.delegate = self

        let rootView = BongoCatRootView(onOpenSettings: onOpenSettings)
        let hostingView = PetHostingView(rootView: rootView)
        hostingView.onBuildContextMenu = { [weak self] in
            self?.buildContextMenu()
        }
        hostingView.onSingleClickCat = { [weak self] in
            self?.engine.petCat()
        }
        hostingView.onDoubleClickCat = { [weak self] in
            self?.engine.cycleNextBreed()
        }
        hostingView.onDragFinished = { [weak self] origin in
            self?.settings.saveWindowOrigin(origin)
        }
        hostingView.frame = NSRect(origin: .zero, size: initialSize)
        hostingView.autoresizingMask = [.width, .height]
        panel.contentView = hostingView

        bindSettings()
    }

    func show() {
        window.orderFrontRegardless()
    }

    func resetPositionToBottomRight() {
        guard let screen = NSScreen.main ?? NSScreen.screens.first else { return }
        let visible = screen.visibleFrame
        let size = window.frame.size
        let origin = CGPoint(
            x: visible.maxX - size.width - 28,
            y: visible.minY + 24
        )
        window.setFrameOrigin(origin)
        settings.saveWindowOrigin(origin)
    }

    private func bindSettings() {
        settings.$alwaysOnTop
            .sink { [weak self] onTop in
                self?.window.level = onTop ? .floating : .normal
            }
            .store(in: &cancellables)

        settings.$clickThrough
            .sink { [weak self] passThrough in
                self?.window.ignoresMouseEvents = passThrough
            }
            .store(in: &cancellables)

        settings.$scale
            .sink { [weak self] newScale in
                self?.updateWindowSize(scale: newScale)
            }
            .store(in: &cancellables)
    }

    private func updateWindowSize(scale: Double) {
        let oldFrame = window.frame
        let newSize = CGSize(
            width: Self.baseSize.width * scale,
            height: Self.baseSize.height * scale
        )
        // Anchor around bottom-center so cat stays grounded on desktop
        let newOrigin = CGPoint(
            x: oldFrame.midX - newSize.width / 2,
            y: oldFrame.minY
        )
        window.setFrame(NSRect(origin: newOrigin, size: newSize), display: true, animate: false)
    }

    func windowDidMove(_ notification: Notification) {
        settings.saveWindowOrigin(window.frame.origin)
    }

    private static func resolveInitialOrigin(size: CGSize, saved: CGPoint?) -> CGPoint {
        if let saved = saved {
            let candidate = NSRect(origin: saved, size: size)
            if NSScreen.screens.contains(where: { $0.visibleFrame.intersects(candidate) }) {
                return saved
            }
        }
        if let screen = NSScreen.main ?? NSScreen.screens.first {
            let visible = screen.visibleFrame
            return CGPoint(
                x: visible.maxX - size.width - 28,
                y: visible.minY + 24
            )
        }
        return CGPoint(x: 900, y: 80)
    }

    // MARK: - Right-Click Context Menu

    private func buildContextMenu() -> NSMenu {
        let menu = NSMenu()

        // Switch Cat Breed submenu
        let breedRoot = NSMenuItem(title: "切换猫咪品种", action: nil, keyEquivalent: "")
        let breedSub = NSMenu()
        for breed in CatBreed.allCases {
            let item = NSMenuItem(title: "\(breed.emoji) \(breed.displayName)", action: #selector(selectBreed(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = breed.rawValue
            item.state = (settings.selectedBreed == breed) ? .on : .off
            breedSub.addItem(item)
        }
        breedRoot.submenu = breedSub
        menu.addItem(breedRoot)

        let nextBreed = NSMenuItem(title: "✨ 切换到下一只猫咪", action: #selector(nextBreedAction), keyEquivalent: "")
        nextBreed.target = self
        menu.addItem(nextBreed)

        menu.addItem(.separator())

        // Desk Modes
        let modeRoot = NSMenuItem(title: "切换外设模式", action: nil, keyEquivalent: "")
        let modeSub = NSMenu()
        for mode in DeskMode.allCases {
            let item = NSMenuItem(title: mode.displayName, action: #selector(selectMode(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = mode.rawValue
            item.state = (settings.deskMode == mode) ? .on : .off
            modeSub.addItem(item)
        }
        modeRoot.submenu = modeSub
        menu.addItem(modeRoot)

        let petItem = NSMenuItem(title: "💕 摸摸头", action: #selector(petCatAction), keyEquivalent: "")
        petItem.target = self
        menu.addItem(petItem)

        let demoItem = NSMenuItem(title: settings.demoMode ? "停止自动打字演示" : "🎬 自动打字演示模式", action: #selector(toggleDemoMode), keyEquivalent: "")
        demoItem.target = self
        menu.addItem(demoItem)

        menu.addItem(.separator())

        let mirrorItem = NSMenuItem(title: "水平镜像翻转", action: #selector(toggleMirror), keyEquivalent: "")
        mirrorItem.target = self
        mirrorItem.state = settings.mirrored ? .on : .off
        menu.addItem(mirrorItem)

        let hudItem = NSMenuItem(title: "显示敲击统计 HUD", action: #selector(toggleHUD), keyEquivalent: "")
        hudItem.target = self
        hudItem.state = settings.showStatsHUD ? .on : .off
        menu.addItem(hudItem)

        let clickThroughItem = NSMenuItem(title: "开启鼠标穿透（可在顶部菜单栏关闭）", action: #selector(enableClickThrough), keyEquivalent: "")
        clickThroughItem.target = self
        menu.addItem(clickThroughItem)

        menu.addItem(.separator())

        let settingsItem = NSMenuItem(title: "打开设置与猫咪图鉴...", action: #selector(openSettingsAction), keyEquivalent: "")
        settingsItem.target = self
        menu.addItem(settingsItem)

        let quitItem = NSMenuItem(title: "退出桌面打字猫", action: #selector(quitAction), keyEquivalent: "")
        quitItem.target = self
        menu.addItem(quitItem)

        return menu
    }

    @objc private func selectBreed(_ sender: NSMenuItem) {
        if let raw = sender.representedObject as? String, let breed = CatBreed(rawValue: raw) {
            engine.switchBreed(to: breed)
        }
    }

    @objc private func nextBreedAction() { engine.cycleNextBreed() }

    @objc private func selectMode(_ sender: NSMenuItem) {
        if let raw = sender.representedObject as? String, let mode = DeskMode(rawValue: raw) {
            settings.deskMode = mode
        }
    }

    @objc private func petCatAction() { engine.petCat() }
    @objc private func toggleDemoMode() { settings.demoMode.toggle() }
    @objc private func toggleMirror() { settings.mirrored.toggle() }
    @objc private func toggleHUD() { settings.showStatsHUD.toggle() }
    @objc private func enableClickThrough() { settings.clickThrough = true }
    @objc private func openSettingsAction() { onOpenSettings() }
    @objc private func quitAction() { NSApp.terminate(nil) }
}

private final class PetPanel: NSPanel {
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

private final class PetHostingView<Content: View>: NSHostingView<Content> {
    var onBuildContextMenu: (() -> NSMenu?)?
    var onSingleClickCat: (() -> Void)?
    var onDoubleClickCat: (() -> Void)?
    var onDragFinished: ((CGPoint) -> Void)?

    private var isTrackingCatInteraction = false
    private var didDrag = false
    private var dragStartMouse: CGPoint = .zero
    private var dragStartOrigin: CGPoint = .zero
    private var pendingSingleClickWork: DispatchWorkItem?

    override func menu(for event: NSEvent) -> NSMenu? {
        return onBuildContextMenu?()
    }

    override func mouseDown(with event: NSEvent) {
        let local = convert(event.locationInWindow, from: nil)
        let hudReservedHeight = 56.0 * AppSettings.shared.scale

        // Bottom strip hosts quick-switch buttons & stats pill -> let SwiftUI handle clicks
        if local.y <= hudReservedHeight {
            isTrackingCatInteraction = false
            super.mouseDown(with: event)
            return
        }

        isTrackingCatInteraction = true
        didDrag = false
        dragStartMouse = NSEvent.mouseLocation
        dragStartOrigin = window?.frame.origin ?? .zero
    }

    override func mouseDragged(with event: NSEvent) {
        guard isTrackingCatInteraction, let window else {
            super.mouseDragged(with: event)
            return
        }
        let current = NSEvent.mouseLocation
        let dx = current.x - dragStartMouse.x
        let dy = current.y - dragStartMouse.y
        if hypot(dx, dy) > 3.5 {
            didDrag = true
            pendingSingleClickWork?.cancel()
            window.setFrameOrigin(CGPoint(x: dragStartOrigin.x + dx, y: dragStartOrigin.y + dy))
        }
    }

    override func mouseUp(with event: NSEvent) {
        guard isTrackingCatInteraction else {
            super.mouseUp(with: event)
            return
        }
        isTrackingCatInteraction = false

        if didDrag {
            if let origin = window?.frame.origin {
                onDragFinished?(origin)
            }
            return
        }

        if event.clickCount >= 2 {
            pendingSingleClickWork?.cancel()
            onDoubleClickCat?()
        } else {
            pendingSingleClickWork?.cancel()
            let work = DispatchWorkItem { [weak self] in
                self?.onSingleClickCat?()
            }
            pendingSingleClickWork = work
            DispatchQueue.main.asyncAfter(deadline: .now() + 0.22, execute: work)
        }
    }
}
