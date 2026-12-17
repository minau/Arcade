#import <UIKit/UIKit.h>

// Called on Unity's main thread from an explicit tap, never from the audio thread.
extern "C" void ArcadePlayHaptic(int machine)
{
    if (@available(iOS 10.0, *))
    {
        if (machine)
        {
            static UIImpactFeedbackGenerator *impact =
                [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
            [impact impactOccurred];
        }
        else
        {
            static UISelectionFeedbackGenerator *selection = [[UISelectionFeedbackGenerator alloc] init];
            [selection selectionChanged];
        }
    }
}
