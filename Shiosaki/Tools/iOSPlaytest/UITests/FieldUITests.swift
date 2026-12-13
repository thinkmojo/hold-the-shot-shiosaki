import XCTest
import Vision
import ImageIO

final class FieldUITests: XCTestCase {
    let game = XCUIApplication(bundleIdentifier: "studio.shiosaki.holdtheshot")
    var pageRotation: CGImagePropertyOrientation?

    func frame(_ name: String) {
        let attachment = XCTAttachment(screenshot: XCUIScreen.main.screenshot())
        attachment.name = name
        attachment.lifetime = .keepAlways
        add(attachment)
    }
    func tap(_ x: CGFloat, _ y: CGFloat) {
        game.coordinate(withNormalizedOffset: CGVector(dx: x, dy: y)).tap()
    }
    // Unity draws into a Metal view. Read the same visible labels the operator sees.
    func sees(_ wanted: String, timeout: TimeInterval = 8) -> Bool {
        let end = Date().addingTimeInterval(timeout)
        let target = wanted.uppercased().filter { $0.isLetter || $0.isNumber }
        while Date() < end {
            guard let image = XCUIScreen.main.screenshot().image.cgImage else { continue }
            for orientation in pageRotation.map({ [$0] }) ?? [.up, .left, .right, .down] {
                let request = VNRecognizeTextRequest()
                request.recognitionLevel = .accurate
                request.usesLanguageCorrection = false
                do {
                    try VNImageRequestHandler(cgImage: image, orientation: orientation).perform([request])
                    let labels = (request.results ?? []).compactMap { $0.topCandidates(1).first?.string }
                    let text = labels.joined(separator: " ").uppercased().filter { $0.isLetter || $0.isNumber }
                    if text.contains(target) { pageRotation = orientation; return true }
                } catch { continue }
            }
            Thread.sleep(forTimeInterval: 0.35)
        }
        return false
    }
    func testBroadcastTouchAndPlayback() {
        XCUIDevice.shared.orientation = .landscapeLeft
        game.launch()
        XCTAssertTrue(sees("HOLD THE SHOT", timeout: 20)); frame("01-station")
        tap(0.198, 0.606); tap(0.157, 0.781)
        XCTAssertTrue(sees("MARK SHOT")); frame("02-camera")
        // Keep the wide starting composition until the first adult clears the mole.
        for _ in 0..<6 { Thread.sleep(forTimeInterval: 1.3); tap(0.878, 0.89) }
        game.pinch(withScale: 1.14, velocity: 0.5)
        let from = game.coordinate(withNormalizedOffset: CGVector(dx: 0.50, dy: 0.45))
        let to = game.coordinate(withNormalizedOffset: CGVector(dx: 0.518, dy: 0.46))
        from.press(forDuration: 0.15, thenDragTo: to)
        frame("03-lens-after-pinch"); tap(0.912, 0.047)
        XCTAssertTrue(sees("TRANSMISSION PAUSED")); frame("04-paused")
        tap(0.50, 0.502); XCTAssertTrue(sees("MARK SHOT")); frame("05-resumed")
        // A late mark would occupy the same screen region as Another Take on the contact sheet.
        // Let the remaining footage run with no input until the newsroom has filed the film.
        Thread.sleep(forTimeInterval: 50)
        XCTAssertTrue(sees("CONTACT SHEET", timeout: 100)); frame("06-contact")
        tap(0.660, 0.908); XCTAssertTrue(sees("PLAYBACK")); frame("07-replay")
        game.terminate(); game.launch(); XCTAssertTrue(sees("HOLD THE SHOT"))
        tap(0.352, 0.954); XCTAssertTrue(sees("CONTACT SHEET")); frame("08-restored")
    }
    func testRecoveredPrintAndShare() {
        XCUIDevice.shared.orientation = .landscapeLeft
        game.launch(); XCTAssertTrue(sees("HOLD THE SHOT", timeout: 20))
        tap(0.224, 0.954); XCTAssertTrue(sees("NEGATIVE FILE")); frame("09-negative-file")
        // The first 1946 print starts in the exact archival composition.
        tap(0.150, 0.918); XCTAssertTrue(sees("MARK SHOT"))
        for _ in 0..<5 { tap(0.878, 0.89); Thread.sleep(forTimeInterval: 1.0) }
        XCTAssertTrue(sees("CONTACT SHEET", timeout: 16)); XCTAssertTrue(sees("EXPORT LOOP")); frame("10-print-in-motion")
        tap(0.538, 0.777); XCTAssertTrue(sees("DEPTH STUDY", timeout: 8)); frame("11-depth-study")
        tap(0.897, 0.055); XCTAssertTrue(sees("CONTACT SHEET"))
        tap(0.692, 0.771); XCTAssertTrue(sees("Save to Files", timeout: 16) || sees("Copy", timeout: 6) || sees("AirDrop", timeout: 6))
        frame("12-native-share")
    }
}
