using System.Drawing;

namespace WoWHelper
{
    // Stub -- decodes ROGUE_CLASS_BOOL_ONE/TWO_FIELDS (RogueFunctions.lua).
    public class WowRogueClassState : WowClassState
    {
        public bool CanThrowAtTarget { get; private set; }

        // Combo points on the current target, 0-5 (0 with no target).
        public int ComboPoints { get; private set; }

        public override void UpdateFromBitmap(Bitmap bmp)
        {
            Initialized = true;

            PixelRowBits one = WowPixelRows.ReadBits(bmp, PixelRow.ClassBoolOne);

            CanThrowAtTarget = one[1];
            ComboPoints = one.UInt(2, 3);
        }
    }
}
