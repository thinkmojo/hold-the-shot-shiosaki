import UIKit
import WebKit

@main final class Harness: UIResponder, UIApplicationDelegate {
    func application(_ application:UIApplication, configurationForConnecting session:UISceneSession, options:UIScene.ConnectionOptions)->UISceneConfiguration {
        let config=UISceneConfiguration(name:"Field harness",sessionRole:session.role)
        config.delegateClass=HarnessScene.self
        return config
    }
}
final class HarnessScene:UIResponder,UIWindowSceneDelegate {
    var window:UIWindow?
    func scene(_ scene:UIScene,willConnectTo session:UISceneSession,options connectionOptions:UIScene.ConnectionOptions){
        guard let screen=scene as? UIWindowScene else{return}
        let args=ProcessInfo.processInfo.arguments
        let root:UIViewController
        if let i=args.firstIndex(of:"--field-web"),i+1<args.count,let url=URL(string:args[i+1]) {root=BrowserField(url)}
        else {root=UIViewController()}
        let w=UIWindow(windowScene:screen);w.rootViewController=root;w.makeKeyAndVisible();window=w
    }
}

// The QA host lets XCTest exercise the published game in iOS WebKit with real touch events.
// This label only mirrors the read-only status already exposed by the public web player.
final class BrowserField: UIViewController, WKNavigationDelegate, WKUIDelegate, WKDownloadDelegate {
    let url: URL
    let status=UILabel()
    var browser:WKWebView!
    var timer:Timer?
    var downloads:[String]=[]
    var destinations:[ObjectIdentifier:URL]=[:]
    init(_ url:URL){self.url=url;super.init(nibName:nil,bundle:nil)}
    required init?(coder:NSCoder){fatalError("Create the field harness with a URL")}
    override var prefersStatusBarHidden:Bool {true}
    override var supportedInterfaceOrientations:UIInterfaceOrientationMask {.landscape}
    override func viewDidLoad(){
        super.viewDidLoad()
        let config=WKWebViewConfiguration()
        config.allowsInlineMediaPlayback=true
        let v=WKWebView(frame:view.bounds,configuration:config);browser=v
        v.autoresizingMask=[.flexibleWidth,.flexibleHeight];v.navigationDelegate=self;v.uiDelegate=self
        v.scrollView.contentInsetAdjustmentBehavior = .never
        view.addSubview(v)
        status.frame=CGRect(x:0,y:0,width:2,height:2);status.text=" ";status.isAccessibilityElement=true
        status.accessibilityLabel="Web field camera";status.accessibilityIdentifier="web-state"
        view.addSubview(status);v.load(URLRequest(url:url))
        timer=Timer.scheduledTimer(withTimeInterval:0.35,repeats:true){[weak self] _ in self?.poll()}
    }
    func poll(){
        let observation="""
        (()=>{
            if(window.shiosakiState)return JSON.stringify(window.shiosakiState);
            const state={stage:document.getElementById('stage')?.textContent||'loading',
                darkroom:document.getElementById('left-label')?.textContent,
                survey:document.getElementById('survey-count')?.textContent};
            for(const [key,selector] of Object.entries({depth:'[data-mode=stereo-depth]',recovered:'[data-mode=prediction]',combine:'[data-return=all]'})){
                const el=document.querySelector(selector);if(!el)continue;
                const rect=el.getBoundingClientRect();
                state[key]=[(rect.x+rect.width*.5)/innerWidth,(rect.y+rect.height*.5)/innerHeight];
            }
            return JSON.stringify(state);
        })()
        """
        browser.evaluateJavaScript(observation){[weak self] value,error in
            guard let self=self,let raw=(value as? String)?.data(using:.utf8),var state=(try? JSONSerialization.jsonObject(with:raw)) as? [String:Any] else{return}
            state["downloads"]=self.downloads
            if let data=try? JSONSerialization.data(withJSONObject:state){self.status.accessibilityValue=String(data:data,encoding:.utf8)}
        }
    }
    func webView(_ webView: WKWebView, didFailProvisionalNavigation navigation: WKNavigation!, withError error: any Error){
        status.accessibilityValue="Navigation failed: "+error.localizedDescription
    }
    func webView(_ webView:WKWebView,decidePolicyFor action:WKNavigationAction,decisionHandler:@escaping (WKNavigationActionPolicy)->Void){
        decisionHandler(action.shouldPerformDownload ? .download : .allow)
    }
    func webView(_ webView:WKWebView,navigationAction:WKNavigationAction,didBecome download:WKDownload){download.delegate=self}
    func webView(_ webView:WKWebView,navigationResponse:WKNavigationResponse,didBecome download:WKDownload){download.delegate=self}
    func download(_ download:WKDownload,decideDestinationUsing response:URLResponse,suggestedFilename:String,completionHandler:@escaping (URL?)->Void){
        do{
            let folder=FileManager.default.temporaryDirectory.appendingPathComponent("Shiosaki downloads",isDirectory:true)
            try FileManager.default.createDirectory(at:folder,withIntermediateDirectories:true)
            let file=folder.appendingPathComponent(UUID().uuidString+"-"+(suggestedFilename as NSString).lastPathComponent)
            destinations[ObjectIdentifier(download)]=file;completionHandler(file)
        }catch{completionHandler(nil)}
    }
    func downloadDidFinish(_ download:WKDownload){
        if let url=destinations.removeValue(forKey:ObjectIdentifier(download)){downloads.append(url.lastPathComponent)}
    }
    deinit {timer?.invalidate()}
}
