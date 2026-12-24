using System.Drawing;

namespace WoWHelper
{
    // Stub -- decodes ROGUE_CLASS_BOOL_ONE/TWO_FIELDS (RogueFunctions.lua).
    public class WowRogueClassState : WowClassState
    {
        public bool CanThrowAtTarget { get; private set; }

        public override void UpdateFromBitmap(Bitmap bmp)
        {
            Initialized = true;

            PixelRowBits one = WowPixelRows.ReadBits(bmp, PixelRow.ClassBoolOne);

            CanThrowAtTarget = one[1];
        }
    }
}
