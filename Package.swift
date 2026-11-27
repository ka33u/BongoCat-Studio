// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "BongoCatApp",
    platforms: [
        .macOS(.v13)
    ],
    products: [
        .executable(name: "BongoCatApp", targets: ["BongoCatApp"])
    ],
    targets: [
        .executableTarget(
            name: "BongoCatApp",
            path: "Sources/BongoCatApp",
            linkerSettings: [
                .linkedFramework("AppKit"),
                .linkedFramework("SwiftUI"),
                .linkedFramework("ApplicationServices"),
                .linkedFramework("AVFoundation"),
                .linkedFramework("QuartzCore")
            ]
        )
    ]
)
