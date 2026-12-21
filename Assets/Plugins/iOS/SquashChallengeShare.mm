#import <UIKit/UIKit.h>
#import "Unity/UnityInterface.h"

// The one place that presents a share sheet (and that keeps the camera roll out of it). done, if given, hears how the sheet closed.
static int PresentShareSheet(UIViewController* presenter, NSArray* items,
                             UIActivityViewControllerCompletionWithItemsHandler done = nil) {
    UIView* source = presenter.viewIfLoaded;
    if (source.window == nil || presenter.isBeingDismissed || CGRectIsEmpty(source.bounds)) return 0;

    UIActivityViewController* sheet = [[UIActivityViewController alloc] initWithActivityItems:items
                                                                        applicationActivities:nil];
    sheet.excludedActivityTypes = @[UIActivityTypeSaveToCameraRoll];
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

    sheet.completionWithItemsHandler = done;
    [presenter presentViewController:sheet animated:YES completion:nil];
    return sheet.presentingViewController != nil;
}

// Called from Unity's UI thread. The return value tells Unity whether it needs to copy the text.
extern "C" int SquashChallengeShare(const char* text) {
    if (![NSThread isMainThread] || text == nullptr) return 0;

    UIViewController* presenter = UnityGetGLViewController();
    UIViewController* presented = presenter.presentedViewController;
    if (presented != nil) {
        return !presented.isBeingDismissed && [presented isKindOfClass:[UIActivityViewController class]];
    }

    NSString* message = [NSString stringWithUTF8String:text];
    return message.length > 0 ? PresentShareSheet(presenter, @[message]) : 0;
}

static void DrawCenteredLine(NSString* text, CGFloat y, CGFloat size, UIFontWeight weight, UIColor* color) {
    if (text.length == 0) return;

    UIFont* font = [UIFont systemFontOfSize:size weight:weight];
    NSDictionary* attributes = @{ NSFontAttributeName: font, NSForegroundColorAttributeName: color };
    const CGFloat availableWidth = 952;
    CGFloat width = [text sizeWithAttributes:attributes].width;
    if (width > availableWidth) {
        font = [UIFont systemFontOfSize:floor(size * availableWidth / width) weight:weight];
        attributes = @{ NSFontAttributeName: font, NSForegroundColorAttributeName: color };
        width = [text sizeWithAttributes:attributes].width;
    }
    [text drawAtPoint:CGPointMake((1080 - width) / 2, y) withAttributes:attributes];
}

extern "C" int SquashShareResult(const char* brand, const char* outcome, const char* score,
                                  const char* context, const char* detail, int won) {
    if (![NSThread isMainThread] || brand == nullptr || outcome == nullptr || score == nullptr ||
        context == nullptr || detail == nullptr) return 0;

    UIViewController* presenter = UnityGetGLViewController();
    UIViewController* presented = presenter.presentedViewController;
    if (presented != nil) {
        return !presented.isBeingDismissed && [presented isKindOfClass:[UIActivityViewController class]];
    }
    if (presenter.viewIfLoaded.window == nil) return 0;

    NSString* titleText = [NSString stringWithUTF8String:brand];
    NSString* outcomeText = [NSString stringWithUTF8String:outcome];
    NSString* scoreText = [NSString stringWithUTF8String:score];
    NSString* contextText = [NSString stringWithUTF8String:context];
    NSString* detailText = [NSString stringWithUTF8String:detail];
    UIColor* paper = [UIColor colorWithRed:1 green:0.95 blue:0.86 alpha:1];
    UIColor* ink = [UIColor colorWithRed:0.13 green:0.11 blue:0.15 alpha:1];
    UIColor* courtLine = [UIColor colorWithRed:0.76 green:0.24 blue:0.18 alpha:1];
    UIColor* accent = won ? [UIColor colorWithRed:0.82 green:0.89 blue:0.26 alpha:1] : paper;

    UIGraphicsImageRendererFormat* format = [UIGraphicsImageRendererFormat preferredFormat];
    format.scale = 1;
    format.opaque = YES;
    CGSize size = CGSizeMake(1080, 720);
    UIGraphicsImageRenderer* renderer = [[UIGraphicsImageRenderer alloc] initWithSize:size format:format];
    UIImage* card = [renderer imageWithActions:^(UIGraphicsImageRendererContext* drawing) {
        [paper setFill];
        [drawing fillRect:CGRectMake(0, 0, size.width, size.height)];
        [ink setFill];
        [drawing fillRect:CGRectMake(32, 32, 1016, 656)];
        [courtLine setFill];
        [drawing fillRect:CGRectMake(32, 177, 1016, 6)];
        [drawing fillRect:CGRectMake(32, 641, 1016, 6)];

        DrawCenteredLine(titleText, 84, 54, UIFontWeightHeavy, paper);
        DrawCenteredLine(outcomeText, 222, 48, UIFontWeightBold, accent);
        DrawCenteredLine(scoreText, 275, 154, UIFontWeightBlack, paper);
        DrawCenteredLine(contextText, detailText.length ? 488 : 527, 35, UIFontWeightMedium, paper);
        DrawCenteredLine(detailText, 552, 32, UIFontWeightRegular, paper);
    }];
#if !__has_feature(objc_arc)
    [renderer release];
#endif
    return card == nil ? 0 : PresentShareSheet(presenter, @[card]);
}

// RAL-212: the share sheet with the vertical video of the best point, and nothing else. Unity asks for the state; there is no call back.
// 0 none, 1 open, 2 completed, 3 dismissed, 4 error. UIKit calls the handler on the main thread, the one Unity reads from.
static int clipShareState = 0;

extern "C" int SquashClipShare(const char* path) {
    if (![NSThread isMainThread] || path == nullptr) return 0;

    UIViewController* presenter = UnityGetGLViewController();
    if (presenter.presentedViewController != nil || presenter.viewIfLoaded.window == nil) return 0;

    NSString* file = [NSString stringWithUTF8String:path];
    if (file.length == 0 || ![[NSFileManager defaultManager] fileExistsAtPath:file]) return 0;

    clipShareState = 1;
    int shown = PresentShareSheet(presenter, @[[NSURL fileURLWithPath:file]],
        ^(UIActivityType activity, BOOL completed, NSArray* items, NSError* error) {
            clipShareState = error != nil ? 4 : completed ? 2 : 3;
        });
    if (!shown) clipShareState = 0;
    return shown;
}

extern "C" int SquashClipShareState(void) {
    return clipShareState;
}
