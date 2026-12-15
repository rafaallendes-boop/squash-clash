#import <UIKit/UIKit.h>
#import "Unity/UnityInterface.h"

// Called from Unity's UI thread. The return value tells Unity whether it needs to copy the text.
extern "C" int SquashChallengeShare(const char* text) {
    if (![NSThread isMainThread] || text == nullptr) return 0;

    UIViewController* presenter = UnityGetGLViewController();
    UIViewController* presented = presenter.presentedViewController;
    if (presented != nil) {
        return !presented.isBeingDismissed && [presented isKindOfClass:[UIActivityViewController class]];
    }

    UIView* source = presenter.viewIfLoaded;
    if (source.window == nil || presenter.isBeingDismissed || CGRectIsEmpty(source.bounds)) return 0;

    NSString* message = [NSString stringWithUTF8String:text];
    if (message.length == 0) return 0;

    UIActivityViewController* sheet = [[UIActivityViewController alloc] initWithActivityItems:@[message]
                                                                        applicationActivities:nil];
#if !__has_feature(objc_arc)
    [sheet autorelease];
#endif
    if (presenter.traitCollection.userInterfaceIdiom == UIUserInterfaceIdiomPad) {
        sheet.modalPresentationStyle = UIModalPresentationPopover;
        UIPopoverPresentationController* popover = sheet.popoverPresentationController;
        popover.sourceView = source;
        popover.sourceRect = CGRectMake(CGRectGetMidX(source.bounds), CGRectGetMidY(source.bounds), 1, 1);
        popover.permittedArrowDirections = 0;
    }

    [presenter presentViewController:sheet animated:YES completion:nil];
    return sheet.presentingViewController != nil;
}
