using Annex.Core.Data;
using Annex.Core.Graphics;
using Annex.Core.Graphics.Windows;
using Annex.Core.Input.InputEvents;

namespace Annex.Core.Scenes.Elements;

public sealed record ListItemEventArgs(object? SelectedListItem);

public class ListView : Image
{
    private readonly List<ListViewItem> _children = new();

    public int ItemHeight { get; set; } = 25;

    private int _topVisibleIndex;
    private int _bottomVisibleIndex => _topVisibleIndex + _maxVisibleItemsCount - 1;
    private int _maxVisibleItemsCount => Math.Min((int)(Size.Y / ItemHeight), _children.Count);

    public IUISurface? ItemHoverSurface { get; set; }
    public IUISurface? ItemSelectionSurface { get; set; }

    public event EventHandler<ListItemEventArgs>? OnSelectedItemChanged;

    public object? SelectedItem
    {
        get => field;
        set
        {
            if (field == value)
                return;
            field = value;
            OnSelectedItemChanged?.Invoke(this, new ListItemEventArgs(field));
            RefreshVisibleItemBounds();
        }
    }

    private int _selectedIndex = -1;
    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SelectIndex(value);
    }
    public string? Font { get; set; } = "default.ttf";
    public uint FontSize { get; set; } = 14;
    public RGBA FontColor { get; set; } = KnownColor.Black;
    public RGBA? FontHoverColor { get; set; }
    public RGBA? FontSelectedColor { get; set; }

    private SolidRectangleUISurface _gripper;
    private bool _gripping;

    public RGBA GripperColor
    {
        get => _gripper.FillColor;
        set => _gripper.FillColor.Set(value);
    }

    public ListView(UIElementCreationArgs? args) : base(args)
    {
        var gripperSize = new Vector2f(20, 0);
        _gripper = new SolidRectangleUISurface(new RGBA(255, 255, 255, 150), new Vector2f(Position.X + Size.X - gripperSize.X, 0), gripperSize);
    }

    protected override void DrawInternal(IWindow window, long timeDelta)
    {
        base.DrawInternal(window, timeDelta);

        ForEachVisible((child, i) =>
        {
            if (child.IsSelected && ItemSelectionSurface is { } selectionSurface)
            {
                selectionSurface.Size.Set(child.Size);
                selectionSurface.Position.Set(child.Position);
                selectionSurface.DrawOn(window, timeDelta);

            }
            else if (child.IsHovered && ItemHoverSurface is { } hoverSurface)
            {
                hoverSurface.Size.Set(child.Size);
                hoverSurface.Position.Set(child.Position);
                hoverSurface.DrawOn(window, timeDelta);
            }
            child.UpdateDimensions(Position.X, Position.Y + ItemHeight * (i - _topVisibleIndex), Size.X - _gripper.Size.X, ItemHeight);
            child.DrawOn(window, timeDelta);
        });

        _gripper.Position.Set(_gripper.Position.X, Position.Y + (_topVisibleIndex / ((float)_children.Count - _maxVisibleItemsCount)) * (Size.Y - _gripper.Size.Y));
        _gripper.DrawOn(window, timeDelta);
    }

    public int IndexOf(object? item) => _children.FindIndex(child => child.Item.Equals(item));

    public void AddItem(object item, IUIElement visualElement)
    {
        var child = new ListViewItem(item, visualElement);
        _children.Add(child);
        RefreshVisibleItemBounds();
    }

    public void RemoveItem(object item)
    {
        int indexToRemove = _children.FindIndex(child => child.Item == item);
        if (indexToRemove < 0)
            return;

        _children.RemoveAt(indexToRemove);
        RefreshVisibleItemBounds();
    }

    public void Clear()
    {
        for (int i = 0; i < _children.Count; i++)
        {
            _children[i].Dispose();
        }
        _children.Clear();
        SelectedIndex = -1;
        _topVisibleIndex = 0;
    }

    public override void OnMouseMoved(MouseMovedEvent mouseMovedEvent)
    {
        base.OnMouseMoved(mouseMovedEvent);
        ForEachVisible((child, index) => child.OnMouseMoved(mouseMovedEvent));
        TryAndGrip(mouseMovedEvent.WindowY);
    }

    private void ForEachVisible(Action<ListViewItem, int> action)
    {
        for (int i = _topVisibleIndex; i <= _bottomVisibleIndex && i < _children.Count; i++)
        {
            action(_children[i], i);
        }
    }

    public override void OnMouseLeft(MouseMovedEvent mouseMovedEvent)
    {
        base.OnMouseLeft(mouseMovedEvent);
        ForEachVisible((child, index) => child.OnMouseLeft(mouseMovedEvent));

        _gripping = false;
        TryAndGrip(mouseMovedEvent.WindowY);
    }

    public override void OnMouseButtonPressed(MouseButtonPressedEvent mouseButtonPressedEvent)
    {
        base.OnMouseButtonPressed(mouseButtonPressedEvent);
        ForEachVisible((child, index) =>
        {
            child.OnMouseButtonPressed(mouseButtonPressedEvent);
            if (child.IsSelected)
            {
                SelectedIndex = index;
            }
        });

        if (mouseButtonPressedEvent.Button == Input.MouseButton.Left && mouseButtonPressedEvent.WindowX > _gripper.Position.X)
        {
            _gripping = true;
            TryAndGrip(mouseButtonPressedEvent.WindowY);
        }
    }

    public override void OnMouseButtonReleased(MouseButtonReleasedEvent mouseButtonReleasedEvent)
    {
        base.OnMouseButtonReleased(mouseButtonReleasedEvent);

        if (_gripping && mouseButtonReleasedEvent.Button == Input.MouseButton.Left)
        {
            _gripping = false;
        }
    }

    private void TryAndGrip(float windowY)
    {
        if (!_gripping)
            return;
        float percentage = (windowY - Position.Y) / Size.Y;
        _topVisibleIndex = Math.Clamp((int)(percentage * _children.Count), 0, _children.Count - _maxVisibleItemsCount);
    }

    public override void OnMouseScrollWheelMoved(MouseScrollWheelMovedEvent mouseScrollWheelMovedEvent)
    {
        base.OnMouseScrollWheelMoved(mouseScrollWheelMovedEvent);

        mouseScrollWheelMovedEvent.Handled = true;

        int indexDelta = -Math.Sign(mouseScrollWheelMovedEvent.Delta);
        _topVisibleIndex = Math.Clamp(_topVisibleIndex + indexDelta, 0, _children.Count - _maxVisibleItemsCount);
    }

    public override void OnKeyboardKeyPressed(KeyboardKeyPressedEvent keyboardKeyPressedEvent)
    {
        base.OnKeyboardKeyPressed(keyboardKeyPressedEvent);

        if (SelectedIndex < 0 || SelectedIndex >= _children.Count)
            return;

        int offset = keyboardKeyPressedEvent.Key switch
        {
            Input.KeyboardKey.Up => -1,
            _ => 1
        };

        SelectIndex(Math.Clamp(SelectedIndex + offset, 0, _children.Count - 1));
    }

    private void SelectIndex(int index)
    {
        if (_selectedIndex == index)
            return;

        if (_selectedIndex >= 0 && _selectedIndex < _children.Count)
            _children[_selectedIndex].VisuallyUnselect();

        _selectedIndex = index;
        if (_selectedIndex >= 0 && _selectedIndex < _children.Count)
        {
            var child = _children[_selectedIndex];
            child.VisuallySelect();
            SelectedItem = child.Item;
        }
        else
        {
            SelectedItem = null;
        }
    }

    private void RefreshVisibleItemBounds()
    {
        if (SelectedIndex > _bottomVisibleIndex)
        {
            _topVisibleIndex = SelectedIndex - (_maxVisibleItemsCount - 1);
        }
        if (SelectedIndex < _topVisibleIndex && SelectedIndex >= 0)
        {
            _topVisibleIndex = SelectedIndex;
        }

        _gripper.Size.Set(_gripper.Size.X, Math.Max(5, Size.Y * _maxVisibleItemsCount / _children.Count));
    }
}

internal class ListViewItem : IDrawable
{
    private readonly IUIElement _element;
    public object Item { get; private set; }
    public bool IsHovered { get; private set; }
    public bool IsSelected { get; private set; }

    public IVector2<float> Size => _element.Size;
    public IVector2<float> Position => _element.Position;

    public ListViewItem(object item, IUIElement element)
    {
        Item = item;
        _element = element;
    }

    public void UpdateDimensions(float x, float y, float width, float height)
    {
        _element.Position.Set(x, y);
        _element.Size.Set(width, height);
    }

    public bool IsInBounds(float x, float y) => _element.IsInBounds(x, y);

    public void DrawOn(IWindow window, long timeDelta)
    {
        _element.DrawOn(window, timeDelta);
    }

    public void Dispose()
    {
        _element.Dispose();
    }

    public void OnMouseButtonPressed(MouseButtonPressedEvent mouseButtonPressedEvent)
    {
        if (_element.IsInBounds(mouseButtonPressedEvent.WindowX, mouseButtonPressedEvent.WindowY))
        {
            VisuallySelect();
            _element.OnMouseButtonPressed(mouseButtonPressedEvent);
        }
    }

    public void OnMouseMoved(MouseMovedEvent mouseMovedEvent)
    {
        bool wasHovered = IsHovered;
        IsHovered = _element.IsInBounds(mouseMovedEvent.WindowX, mouseMovedEvent.WindowY);
        if (!wasHovered && IsHovered)
        {
            _element.OnMouseEntered(mouseMovedEvent);
        }
        else if (wasHovered && !IsHovered)
        {
            _element.OnMouseLeft(mouseMovedEvent);
        }
        {
            _element.OnMouseMoved(mouseMovedEvent);
        }
    }

    public void OnMouseLeft(MouseMovedEvent mouseMovedEvent)
    {
        _element.OnMouseLeft(mouseMovedEvent);
        IsHovered = _element.IsInBounds(mouseMovedEvent.WindowX, mouseMovedEvent.WindowY);
    }

    public void VisuallyUnselect()
    {
        IsSelected = false;
        _element.OnLostFocus();
    }

    public void VisuallySelect()
    {
        IsSelected = true;
        _element.OnGainedFocus();
    }
}