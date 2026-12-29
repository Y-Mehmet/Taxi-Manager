#import <UIKit/UIKit.h>

extern "C" void RushImpact(int kind) {
    dispatch_async(dispatch_get_main_queue(), ^{
        static UIImpactFeedbackGenerator *light, *medium;
        if (!light) {
            light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
            medium = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
        }
        UIImpactFeedbackGenerator *pulse = kind == 3 ? medium : light;
        if (@available(iOS 13.0, *)) {
            [pulse impactOccurredWithIntensity:(kind == 3 ? 0.68 : kind == 2 ? 0.36 : kind == 1 ? 0.18 : 0.26)];
        } else {
            [pulse impactOccurred];
        }
    });
}