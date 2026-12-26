using Annex.Core.Data;
using Annex.Core.Graphics;

namespace Annex.Core.Scenes.Elements;

public interface IUISurface : IDrawable
{
    IUISurface CopyFor(IUIElement parent);

    IVector2<float> Size { get; }
    IVector2<float> Position { get; }
}