using SFML.Graphics;

namespace Annex.Sfml.Extensions
{
    public static class IntRectExtensions
    {
        public static IntRect ToSFML(this Annex.Core.Data.IntRect? rect) {
            if (rect == null)
                return new IntRect();
            return new IntRect(rect!.Value.Left, rect!.Value.Top, rect!.Value.Width, rect!.Value.Height);
        }

        public static bool DoesNotEqual(this IntRect sfmlRect, Core.Data.IntRect? annexRect, int top, int left, int width, int height) {
            if (annexRect == null) {
                if (sfmlRect.Top == top 
                    && sfmlRect.Left == left
                    && sfmlRect.Width == width
                    && sfmlRect.Height == height)
                    return false;
                return true;
            }

            return sfmlRect.Width != annexRect!.Value.Width || sfmlRect.Height != annexRect!.Value.Height
                || sfmlRect.Top != annexRect!.Value.Top || sfmlRect.Left != annexRect!.Value.Left;
        }
    }
}
