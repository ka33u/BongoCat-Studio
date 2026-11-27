import AppKit

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private var petWindowController: FloatingPetWindowController!
    private var statusBarController: StatusBarController!
    private var settingsWindowController: SettingsWindowController!

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)

        settingsWindowController = SettingsWindowController(onResetPosition: { [weak self] in
            self?.petWindowController.resetPositionToBottomRight()
        })

        petWindowController = FloatingPetWindowController(onOpenSettings: { [weak self] in
            self?.settingsWindowController.show()
        })

        statusBarController = StatusBarController(
            onOpenSettings: { [weak self] in
                self?.settingsWindowController.show()
            },
            onResetPosition: { [weak self] in
                self?.petWindowController.resetPositionToBottomRight()
            },
            onToggleWindowVisibility: { [weak self] in
                guard let self else { return }
                if self.petWindowController.window.isVisible {
                    self.petWindowController.window.orderOut(nil)
                } else {
                    self.petWindowController.show()
                }
            },
            isWindowVisible: { [weak self] in
                self?.petWindowController.window.isVisible ?? false
            }
        )

        InputMonitor.shared.start()
        petWindowController.show()
    }

    func applicationWillTerminate(_ notification: Notification) {
        InputMonitor.shared.stop()
        AnimationEngine.shared.stopLoop()
    }
}
