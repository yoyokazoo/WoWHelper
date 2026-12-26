using System.Drawing;

namespace WoWHelper
{
    // Decodes PALADIN_CLASS_BOOL_ONE_FIELDS (PaladinFunctions.lua). ClassBoolTwo is still empty.
    public class WowPaladinClassState : WowClassState
    {
        public bool ShouldCastDevotionAura { get; private set; }

        public override void UpdateFromBitmap(Bitmap bmp)
        {
            Initialized = true;

            PixelRowBits one = WowPixelRows.ReadBits(bmp, PixelRow.ClassBoolOne);

            ShouldCastDevotionAura = one[1];
        }
    }
}
