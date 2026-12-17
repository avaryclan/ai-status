// swift-tools-version:5.9
import PackageDescription

let package = Package(
    name: "AIStatus",
    platforms: [.macOS(.v13)],
    targets: [
        .target(name: "AIStatusKit"),
        .executableTarget(name: "AIStatus", dependencies: ["AIStatusKit"]),
        .testTarget(name: "AIStatusKitTests", dependencies: ["AIStatusKit"]),
    ]
)
