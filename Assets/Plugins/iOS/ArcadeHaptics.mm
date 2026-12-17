#import <UIKit/UIKit.h>

// Called on Unity's main thread from an explicit tap, never from the audio thread.
extern "C" void ArcadePlayHaptic(int machine, float strength)
{
    if (@available(iOS 10.0, *))
    {
        if (machine)
        {
            static UIImpactFeedbackGenerator *impact =
                [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
            if (@available(iOS 13.0, *)) [impact impactOccurredWithIntensity:strength];
            else [impact impactOccurred];
        }
        else
        {
            static UISelectionFeedbackGenerator *selection = [[UISelectionFeedbackGenerator alloc] init];
            [selection selectionChanged];
        }
    }
}
