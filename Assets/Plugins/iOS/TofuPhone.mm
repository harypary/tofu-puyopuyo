// iPhone・iPad だけの窓口：トラッキングの確認、TestFlight かどうか、App Store の国、「送る」画面
#import <UIKit/UIKit.h>
#import <StoreKit/StoreKit.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>
#include <string.h>

extern UIViewController *UnityGetGLViewController(void);
static BOOL tofuAsked = NO;   // 答えが出た（または聞けなかった）
static int tofuRetry = 0;

static void TofuLater(double sec, dispatch_block_t b) { dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(sec * NSEC_PER_SEC)), dispatch_get_main_queue(), b); }

// 前面にいない時に聞くと画面が出ないまま「未回答」で返るので、前面になるまで待って聞き直す
static void TofuAsk(void)
{
    if (UIApplication.sharedApplication.applicationState != UIApplicationStateActive) { TofuLater(.5, ^{ TofuAsk(); }); return; }
    [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus s) {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (s == ATTrackingManagerAuthorizationStatusNotDetermined && ++tofuRetry < 6) TofuLater(1, ^{ TofuAsk(); });
            else tofuAsked = YES;
        });
    }];
}
extern "C" void TofuTrackStart(void)
{
    if (ATTrackingManager.trackingAuthorizationStatus != ATTrackingManagerAuthorizationStatusNotDetermined) { tofuAsked = YES; return; }
    TofuLater(.6, ^{ TofuAsk(); });
}
extern "C" bool TofuTrackAnswered(void) { return tofuAsked; }

// TestFlight から入れた版は、レシートの名前が sandboxReceipt になる
extern "C" bool TofuFromTestFlight(void) { return [NSBundle.mainBundle.appStoreReceiptURL.lastPathComponent isEqualToString:@"sandboxReceipt"]; }

// App Store の国（JPN など）。まだ分からなければ端末の地域（JP など）
extern "C" const char *TofuCountry(void)
{
    NSString *c = SKPaymentQueue.defaultQueue.storefront.countryCode;
    if (c.length == 0) c = [NSLocale.currentLocale objectForKey:NSLocaleCountryCode];
    return strdup((c ?: @"").UTF8String);   // 受け取った側（IL2CPP）が解放する
}

extern "C" void TofuSend(const char *text)
{
    UIViewController *top = UnityGetGLViewController();
    if (top == nil || top.presentedViewController != nil) return;
    UIActivityViewController *a = [[UIActivityViewController alloc] initWithActivityItems:@[[NSString stringWithUTF8String:text]] applicationActivities:nil];
    CGRect b = top.view.bounds;
    a.popoverPresentationController.sourceView = top.view;   // iPad は出す場所が無いと落ちる
    a.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(b), CGRectGetMidY(b), 1, 1);
    [top presentViewController:a animated:YES completion:nil];
}
