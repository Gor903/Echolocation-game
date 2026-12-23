#import <AppTrackingTransparency/AppTrackingTransparency.h>
#import <UIKit/UIKit.h>

typedef void (*EchoLocationTrackingDone)(void);

static void AskNow(EchoLocationTrackingDone done)
{
    if (@available(iOS 14, *))
    {
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
            done();
        }];
    }
    else
    {
        done();
    }
}

extern "C" void EchoLocationAskTracking(EchoLocationTrackingDone done)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (UIApplication.sharedApplication.applicationState == UIApplicationStateActive)
        {
            AskNow(done);
            return;
        }
        // iOS skips the question while the app is still starting.
        NSNotificationCenter *center = NSNotificationCenter.defaultCenter;
        __block id token = [center addObserverForName:UIApplicationDidBecomeActiveNotification object:nil queue:NSOperationQueue.mainQueue usingBlock:^(NSNotification *note) {
            [center removeObserver:token];
            token = nil;
            AskNow(done);
        }];
    });
}
