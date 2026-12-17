using System.Diagnostics;

namespace Annex.Core.Data;

[DebuggerDisplay("Top:{Top.Value} Left:{Left.Value} Width:{Width.Value} Height:{Height.Value}")]
public record struct IntRect
{
    public int Left { get; set; }
    public int Top { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }

    public IntRect() {

    }

    public IntRect(int top, int left, int width, int height) {
        Top = top;
        Left = left;
        Width = width;
        Height = height;
    }

    public void Set(int top, int left, int width, int height) {
        Top = top;
        Left = left;
        Width = width;
        Height = height;
    }
}