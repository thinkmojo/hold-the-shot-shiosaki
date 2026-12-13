#import <UIKit/UIKit.h>
extern "C" UIViewController *UnityGetGLViewController(void);

extern "C" void ShiosakiSharePrint(const char *filePath) {
    NSString *path = [NSString stringWithUTF8String:filePath];
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *presenter = UnityGetGLViewController();
        while (presenter.presentedViewController) presenter = presenter.presentedViewController;
        if (!presenter || !path) return;
        UIActivityViewController *sheet = [[UIActivityViewController alloc] initWithActivityItems:@[[NSURL fileURLWithPath:path]] applicationActivities:nil];
        UIPopoverPresentationController *popover = sheet.popoverPresentationController;
        if (popover) {
            popover.sourceView = presenter.view;
            CGRect bounds = presenter.view.bounds;
            popover.sourceRect = CGRectMake(CGRectGetMidX(bounds), CGRectGetMidY(bounds), 1, 1);
            popover.permittedArrowDirections = 0;
        }
        [presenter presentViewController:sheet animated:YES completion:nil];
    });
}
