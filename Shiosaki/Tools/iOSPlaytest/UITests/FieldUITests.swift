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
    func testTabletShiftAndSuspension() throws {
        XCUIDevice.shared.orientation = .landscapeLeft
        game.launch()
        XCTAssertTrue(sees("HOLD THE SHOT", timeout: 20))
        let width = max(game.frame.width, game.frame.height)
        let height = min(game.frame.width, game.frame.height)
        try XCTSkipIf(width / height > 1.85, "The tablet layout check requires an iPad.")
        let scale = min(width / 1200, height / 720)
        let deskWidth = width / scale, deskHeight = height / scale
        let left: CGFloat = 36, right = deskWidth - 36, mid = (deskHeight - 720) * 0.47
        func at(_ x:CGFloat, _ y:CGFloat) { tap(x / deskWidth, y / deskHeight) }
        at(left + 140, 627 + mid); XCTAssertTrue(sees("ASSIGNMENT BOOK"))
        frame("tablet-book")
        at(left + 150, 475); at(right - 144, deskHeight - 66)
        XCTAssertTrue(sees("BRIEF")); at(left + 218, 32)
        XCTAssertTrue(sees("TRANSMISSION PAUSED")); XCTAssertTrue(sees("adult")); frame("tablet-science-brief")
        at(deskWidth / 2, deskHeight / 2 + 1); XCTAssertTrue(sees("MARK SHOT"))
        for _ in 0..<4 { Thread.sleep(forTimeInterval: 2); at(right - 100, deskHeight - 61) }
        XCUIDevice.shared.press(.home); Thread.sleep(forTimeInterval: 2); game.activate()
        XCTAssertTrue(sees("TRANSMISSION PAUSED")); frame("tablet-after-background")
        at(deskWidth/2,deskHeight/2+1); XCTAssertTrue(sees("MARK SHOT"))
        Thread.sleep(forTimeInterval: 48)
        XCTAssertTrue(sees("CONTACT SHEET", timeout: 80)); frame("tablet-edition")
        at(right - 315,deskHeight - 64); XCTAssertTrue(sees("HOLD THE SHOT"))
        at(left + 142,627+mid); XCTAssertTrue(sees("BEST DISPATCH"))
        at(left + 145,475); frame("tablet-best")
    }
    func testPublishedWebCameraOnPhone() throws {
        XCUIDevice.shared.orientation = .landscapeLeft
        let web=XCUIApplication(bundleIdentifier:"studio.shiosaki.testhost")
        web.launchArguments=["--field-web","https://thinkmojo.github.io/hold-the-shot-shiosaki/play/?camera=1976"]
        web.launch()
        let marker=web.descendants(matching:.any).matching(identifier:"web-state").firstMatch
        func read()->[String:Any]{
            guard marker.exists,let value=marker.value as? String,let bytes=value.data(using:.utf8) else{return [:]}
            return ((try? JSONSerialization.jsonObject(with:bytes)) as? [String:Any]) ?? [:]
        }
        func wait(_ limit:Double,_ predicate:([String:Any])->Bool)->[String:Any]{
            let end=Date().addingTimeInterval(limit);var last:[String:Any]=[:]
            while Date()<end {last=read();if predicate(last){return last};Thread.sleep(forTimeInterval:0.45)}
            return last
        }
        func at(_ x:CGFloat,_ y:CGFloat){web.coordinate(withNormalizedOffset:CGVector(dx:x,dy:y)).tap()}
        let desk=wait(100){$0["room"] as? String=="Desk"}
        guard desk["era"] as? Int==1976 else{XCTFail("Web desk failed to load: "+String(describing:desk));return}
        frame("webkit-station")
        at(0.115,0.791)
        let first=wait(10){$0["room"] as? String=="Field"}
        guard let wide=first["fov"] as? Double else{XCTFail("Web field did not start: "+String(describing:first));return}
        web.pinch(withScale:1.20,velocity:0.7)
        let zoomed=wait(8){($0["fov"] as? Double ?? 30)<wide*0.92}
        XCTAssertLessThan(zoomed["fov"] as? Double ?? 30,wide*0.92);frame("webkit-after-pinch")
        let from=web.coordinate(withNormalizedOffset:CGVector(dx:0.50,dy:0.45))
        let to=web.coordinate(withNormalizedOffset:CGVector(dx:0.519,dy:0.46))
        from.press(forDuration:0.12,thenDragTo:to)
        at(0.951,0.044);XCTAssertEqual(wait(8){$0["paused"] as? Bool==true}["paused"] as? Bool,true);frame("webkit-paused")
        at(0.5,0.5)
        for _ in 0..<5 {Thread.sleep(forTimeInterval:1.5);at(0.9,0.906)}
        let filed=wait(95){$0["room"] as? String=="Contact"}
        XCTAssertEqual(filed["room"] as? String,"Contact");XCTAssertGreaterThan(filed["score"] as? Int ?? 0,0)
        frame("webkit-filed")
    }
    func testExistingFieldTapeIsReadable() throws {
        XCUIDevice.shared.orientation = .landscapeLeft
        game.launch();XCTAssertTrue(sees("HOLD THE SHOT", timeout:20))
        try XCTSkipUnless(sees("LAST FIELD TAPE", timeout:4),"Prime the simulator with a saved assignment.")
        let width=max(game.frame.width,game.frame.height),height=min(game.frame.width,game.frame.height)
        let scale=min(width/1200,height/720),dw=width/scale,dh=height/scale
        let left:CGFloat=width/height>1.9 ? 97:36
        tap((left+447)/dw,(dh-32)/dh)
        XCTAssertTrue(sees("CONTACT SHEET",timeout:12));XCTAssertTrue(sees("POINTS"))
        frame("restored-previous-file")
    }
    func testExtendedTabletCameraAndWeatherMatrix() throws {
        try XCTSkipUnless(ProcessInfo.processInfo.environment["SHIOSAKI_EXTENDED_QA"] == "1",
                          "Set TEST_RUNNER_SHIOSAKI_EXTENDED_QA=1 for the nine-assignment endurance test.")
        executionTimeAllowance=1800
        XCUIDevice.shared.orientation = .landscapeLeft; game.launch()
        XCTAssertTrue(sees("HOLD THE SHOT",timeout:20))
        let width=max(game.frame.width,game.frame.height),height=min(game.frame.width,game.frame.height)
        try XCTSkipIf(width/height>1.85,"Use an iPad for the nine-assignment layout check.")
        let scale=min(width/1200,height/720),dw=width/scale,dh=height/scale
        let l:CGFloat=36,r=dw-36,mid=(dh-720)*0.47
        func at(_ x:CGFloat,_ y:CGFloat){tap(x/dw,y/dh)}
        let weather=["LAST LIGHT","SEA FOG","CROSSWIND"]
        let cameras:[(String,CGFloat)]=[("1946",72),("1976",218),("1986",373)]
        for (index,kit) in cameras.enumerated() {
            for j in 0..<weather.count {
                let condition=weather[(index+j)%weather.count]
                at(l+kit.1,437+mid)
                var matched=false
                for _ in 0..<4 {
                    if sees(condition,timeout:0.35){matched=true;break}
                    at(l+180,496+mid)
                }
                XCTAssertTrue(matched,"Weather selector did not reach "+condition)
                at(l+140,570+mid);XCTAssertTrue(sees("MARK SHOT"))
                Thread.sleep(forTimeInterval:6)
                for _ in 0..<3 {at(r-102,dh-64);Thread.sleep(forTimeInterval:2)}
                if j==1 {at(r-35,32);XCTAssertTrue(sees("TRANSMISSION PAUSED"));at(dw/2,dh/2+1)}
                Thread.sleep(forTimeInterval:59)
                guard sees("CONTACT SHEET",timeout:45) else{XCTFail("No edition for "+kit.0+" "+condition);return}
                frame("matrix-"+kit.0+"-"+condition.replacingOccurrences(of:" ",with:"-"))
                at(r-311,dh-62);XCTAssertTrue(sees("HOLD THE SHOT"))
            }
        }
    }
    func testPublishedWebPrintDownloads() {
        XCUIDevice.shared.orientation = .landscapeLeft
        let host=XCUIApplication(bundleIdentifier:"studio.shiosaki.testhost")
        host.launchArguments=["--field-web","https://thinkmojo.github.io/hold-the-shot-shiosaki/play/?camera=1946"]
        host.launch()
        let marker=host.descendants(matching:.any).matching(identifier:"web-state").firstMatch
        func state()->[String:Any]{
            guard marker.exists,let text=marker.value as? String,let b=text.data(using:.utf8) else{return [:]}
            return ((try? JSONSerialization.jsonObject(with:b)) as? [String:Any]) ?? [:]
        }
        func wait(_ limit:Double,_ check:([String:Any])->Bool)->Bool{
            let until=Date().addingTimeInterval(limit);while Date()<until{if check(state()){return true};Thread.sleep(forTimeInterval:0.5)};return false
        }
        guard wait(75,{$0["room"] as? String=="Desk"}) else{XCTFail("Web camera did not open");return}
        let w=max(host.frame.width,host.frame.height),h=min(host.frame.width,host.frame.height),scale=min(w/1200,h/720),dw=w/scale,dh=h/scale
        let l:CGFloat=36,r=dw-36,tx=l+min((r-l)*0.52,560)+38,slot=min(145,(r-tx-16)/3)
        func at(_ x:CGFloat,_ y:CGFloat){host.coordinate(withNormalizedOffset:CGVector(dx:x/dw,dy:y/dh)).tap()}
        func downloaded(_ ext:String)->Bool{wait(40,{($0["downloads"] as? [String] ?? []).contains(where:{$0.hasSuffix(ext)})})}
        at(l+246,dh-33);guard wait(12,{$0["room"] as? String=="Negatives"}) else{XCTFail("Negative file did not open");return}
        at(l+134,dh-54);guard wait(12,{$0["room"] as? String=="Field"}) else{XCTFail("Print did not open");return}
        for _ in 0..<3 {at(r-100,dh-63);Thread.sleep(forTimeInterval:1)}
        guard wait(24,{$0["room"] as? String=="Contact" && ($0["marks"] as? Int ?? 0)>0}) else{XCTFail("The historical take contained no printable frame");return}
        at(tx+slot*0.5,555);guard wait(10,{$0["room"] as? String=="Survey"}) else{XCTFail("Survey did not open");return}
        at(r-253,40);XCTAssertTrue(downloaded(".ply"));frame("webkit-survey-export")
        at(r-87,41);XCTAssertTrue(wait(8,{$0["room"] as? String=="Contact"}))
        at(tx+slot*1.5+8,555);XCTAssertTrue(downloaded(".jpg"))
        at(tx+slot*2.5+16,555);XCTAssertTrue(downloaded(".png"));frame("webkit-moving-print")
    }
    func testPublishedDarkroomAndSurvey() {
        XCUIDevice.shared.orientation = .landscapeLeft
        let host = XCUIApplication(bundleIdentifier:"studio.shiosaki.testhost")
        func browserState(_ key:String, includes value:String, timeout:TimeInterval=35)->Bool {
            let marker=host.descendants(matching:.any).matching(identifier:"web-state").firstMatch
            let until=Date().addingTimeInterval(timeout)
            while Date()<until {
                if marker.exists,let raw=marker.value as? String,let bytes=raw.data(using:.utf8),
                    let state=(try? JSONSerialization.jsonObject(with:bytes)) as? [String:Any],
                    let label=state[key] as? String,label.contains(value){return true}
                Thread.sleep(forTimeInterval:0.35)
            }
            return false
        }
        func tapControl(_ key:String)->Bool {
            let marker=host.descendants(matching:.any).matching(identifier:"web-state").firstMatch
            for _ in 0..<12 {
                guard let text=marker.value as? String,let bytes=text.data(using:.utf8),
                      let state=(try? JSONSerialization.jsonObject(with:bytes)) as? [String:Any],
                      let pos=state[key] as? [Double],pos.count==2 else{Thread.sleep(forTimeInterval:0.35);continue}
                if pos[1] > 0.08 && pos[1] < 0.94 {
                    host.coordinate(withNormalizedOffset:CGVector(dx:pos[0],dy:pos[1])).tap()
                    return true
                }
                let from=host.coordinate(withNormalizedOffset:CGVector(dx:0.9,dy:pos[1]>0.94 ? 0.75:0.30))
                let to=host.coordinate(withNormalizedOffset:CGVector(dx:0.9,dy:pos[1]>0.94 ? 0.30:0.75))
                from.press(forDuration:0.12,thenDragTo:to);Thread.sleep(forTimeInterval:0.4)
            }
            return false
        }
        let base="https://hold-the-shot-shiosaki.seblhomme.chatgpt.site/"
        host.launchArguments=["--field-web",base+"darkroom/"];host.launch()
        guard browserState("darkroom",includes:"RECOVERED") else{XCTFail("The recovered view did not open");return}
        guard tapControl("depth") else{XCTFail("Depth control did not scroll into view");return}
        XCTAssertTrue(browserState("darkroom",includes:"STEREO DEPTH"));frame("webkit-darkroom-depth")
        XCTAssertTrue(tapControl("recovered"))
        XCTAssertTrue(browserState("darkroom",includes:"RECOVERED"))
        host.terminate();host.launchArguments=["--field-web",base+"#survey-instrument"];host.launch()
        guard browserState("survey",includes:"3,060") else{XCTFail("The WebKit point viewer did not initialize");return}
        guard tapControl("combine") else{XCTFail("Combine control did not scroll into view");return}
        XCTAssertTrue(browserState("survey",includes:"9,599"));frame("webkit-station-survey")
    }

}
