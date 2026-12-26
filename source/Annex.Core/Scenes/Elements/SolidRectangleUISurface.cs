using Annex.Core.Data;
using Annex.Core.Graphics;
using Annex.Core.Graphics.Contexts;
using Annex.Core.Graphics.Windows;

namespace Annex.Core.Scenes.Elements;

public class SolidRectangleUISurface : IUISurface
{
    private readonly SolidRectangleContext _solidRectangleContext;

    public RGBA FillColor
    {
        get => _solidRectangleContext.FillColor;
        set => _solidRectangleContext.FillColor.Set(value);
    }

    public RGBA BorderColor
    {
        get => _solidRectangleContext.BorderColor!;
        set => _solidRectangleContext.BorderColor!.Set(value);
    }

    public float BorderThickness
    {
        get => _solidRectangleContext.BorderThickness ?? 0;
        set => _solidRectangleContext.BorderThickness = value;
    }

    public IVector2<float> Size => _solidRectangleContext.Size;
    public IVector2<float> Position => _solidRectangleContext.Position;

    public SolidRectangleUISurface(RGBA color, RGBA borderColor, float borderThickness, IVector2<float> position, IVector2<float> size)
    {
        _solidRectangleContext = new SolidRectangleContext(color, position, size)
        {
            Camera = KnownCamera.UI,
            BorderColor = borderColor,
            BorderThickness = borderThickness
        };
    }

    public SolidRectangleUISurface(RGBA color, IVector2<float> position, IVector2<float> size) : this(color, KnownColor.Transparent, 0, position, size)
    {
    }

    public SolidRectangleUISurface(RGBA color, IUIElement parent) : this(color, parent.Position, parent.Size)
    {
    }

    public SolidRectangleUISurface(RGBA color, RGBA borderColor, float borderThickness, IUIElement parent) : this(color, borderColor, borderThickness, parent.Position, parent.Size)
    {
    }

    public void Dispose()
    {
        _solidRectangleContext.Dispose();
    }

    public void DrawOn(IWindow window, long timeDelta)
    {
        window.Draw(_solidRectangleContext);
    }

    public IUISurface CopyFor(IUIElement parent) => new SolidRectangleUISurface(FillColor, BorderColor, BorderThickness, parent);
}