using Annex.Core.Data;
using Annex.Core.Graphics;
using Annex.Core.Graphics.Contexts;
using Annex.Core.Graphics.Windows;
using Annex.Core.Input;
using Annex.Core.Input.InputEvents;
using System.Runtime.CompilerServices;

namespace Annex.Core.Scenes.Elements;

public sealed record ListItemEventArgs(object? SelectedListItem);

public class ListView : Image, IParentElement
{
    public IEnumerable<IUIElement> Children => _children;
    private readonly List<ListViewItem> _children = new();

    private readonly TextureContext _selectionTexture;
    private readonly TextureContext _hoverItemTexture;
    private IVector2<float> _renderOffset = new Vector2f();

    private int _topVisibleIndex;
    private bool _isHoveringAnItem;

    public int LineHeight { get; set; } = 25;
    public uint FontSize { get; set; } = 11;
    public string Font { get; set; } = "default.ttf";
    public RGBA? SelectedFontColor { get; set; }
    public RGBA? FontColor { get; set; } = KnownColor.Black;
    public bool IsSelectable { get; set; } = true;
    public bool ShowIndexPrefix { get; set; }
    private int _selectedIndex;
    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SelectItem(_selectedIndex = value);

    }
    public object? SelectedItem
    {
        get => SelectedIndex >= 0 && SelectedIndex < _children.Count ? _children[SelectedIndex].Item : null;
        set => SelectedIndex = _children.FindIndex(listItem => listItem.Item == value);
    }

    public string? SelectedItemTextureId
    {
        get => _selectionTexture.TextureId;
        set => _selectionTexture.TextureId = value ?? string.Empty;
    }

    public string HoverItemTextureId
    {
        get => _hoverItemTexture.TextureId;
        set => _hoverItemTexture.TextureId = value;
    }

    private int _bottomVisibleIndex => _topVisibleIndex + _maxVisibleItemsCount - 1;
    private int _maxVisibleItemsCount => Math.Min((int)(Size.Y / LineHeight), _children.Count);

    public bool HasItemSelected => SelectedIndex >= 0 && SelectedIndex < _children.Count;

    public event EventHandler<ListItemEventArgs>? OnSelectedItemChanged;

    public ListView(UIElementCreationArgs? args) : base(args)
    {
        _selectionTexture = new TextureContext(string.Empty)
        {
            RenderSize = new Vector2f(),
            Camera = KnownCamera.UI
        };
        _hoverItemTexture = new TextureContext(string.Empty)
        {
            RenderSize = new Vector2f(),
            Camera = KnownCamera.UI
        };
    }

    public T GetElement<T>([CallerMemberName] string elementId = "") where T : class, IUIElement
    {
        return GetElementById<T>(elementId) ?? throw new UIElementNotFoundException(elementId);
    }

    public IUIElement? GetElementById(string id)
    {
        if (ElementID == id)
        {
            return this;
        }

        for (int i = 0; i < _children.Count; i++)
        {
            var child = _children[i];
            if (child.ElementID == id)
            {
                return child;
            }

            if (child is IParentElement childParent)
            {
                var foundElement = childParent.GetElementById(id);
                if (foundElement != null)
                {
                    return foundElement;
                }
            }
        }

        return null;
    }

    public IUIElement? GetFirstVisibleElement(float x, float y)
    {
        if (!IsInBounds(x, y))
            return null;

        for (int i = _children.Count - 1; i >= 0; i--)
        {
            var child = _children[i];

            if (!child.Visible)
            {
                continue;
            }

            // Do we hit a sub-child element?
            if (child is IParentElement childParent)
            {
                if (childParent.GetFirstVisibleElement(x, y) is IUIElement hitChild)
                {
                    return hitChild;
                }
            }
            else
            {
                if (child.IsInBounds(x, y))
                {
                    return child;
                }
            }
        }

        // Otherwise, return oursevles.
        return this;
    }

    public T? GetElementById<T>(string id) where T : class, IUIElement
    {
        return GetElementById(id) as T;
    }

    protected override void DrawInternal(IWindow window, long timeDelta)
    {
        base.DrawInternal(window, timeDelta);

        Debug.Assert(LineHeight != 0, "LineHeight for listview is zero");

        if (HasItemSelected)
        {
            window.Draw(_selectionTexture);
        }

        if (_isHoveringAnItem && IsSelectable)
        {
            window.Draw(_hoverItemTexture);
        }

        for (int i = _topVisibleIndex; i <= _bottomVisibleIndex; i++)
        {
            var child = _children[i];
            child.DrawOn(window, timeDelta);
        }
    }

    public override void OnKeyboardKeyPressed(KeyboardKeyPressedEvent keyboardKeyPressedEvent)
    {
        base.OnKeyboardKeyPressed(keyboardKeyPressedEvent);
        OnKeyPressed(keyboardKeyPressedEvent.Key);
    }

    private void OnItemHovered(MouseMovedEvent mouseMovedEvent)
    {
        float y = mouseMovedEvent.WindowY - Position.Y;
        int hoveredIndex = _topVisibleIndex + (int)(y / LineHeight);

        if (hoveredIndex >= 0 && hoveredIndex < _children.Count)
        {
            _isHoveringAnItem = true;
            _hoverItemTexture.Position.Set(Position.X, Position.Y + hoveredIndex * LineHeight);
            _hoverItemTexture.RenderSize!.Set(Size.X, LineHeight);
        }
    }

    public override void OnMouseMoved(MouseMovedEvent mouseMovedEvent)
    {
        base.OnMouseMoved(mouseMovedEvent);

        // If this UI element is hovered, then we're not hovering an item.
        _isHoveringAnItem = false;
    }

    public override void OnMouseLeft(MouseMovedEvent mouseMovedEvent)
    {
        base.OnMouseLeft(mouseMovedEvent);
        _isHoveringAnItem = false;
    }

    public void AddItem(object item)
    {
        var listItem = CreateItem(item);
        _children.Add(listItem);
    }

    public object GetItem(int index) => _children[index].Item;

    public void Clear()
    {
        _children.Clear();
    }

    private ListViewItem CreateItem(object item)
    {
        var listItem = new ListViewItem(item, this, new Vector2f(Size.X, LineHeight))
        {
            TrySelectItem = OnItemRequestedTrySelectItem,
            KeyPressed = OnKeyPressed,
            OnScroll = OnScroll,
        };
        listItem.SetIndex(_children.Count);
        return listItem;
    }

    private void OnScroll(double delta)
    {
        int indexDelta = Math.Sign(delta);

        _topVisibleIndex = Math.Clamp(_topVisibleIndex + indexDelta, 0, _children.Count - _maxVisibleItemsCount);
        _renderOffset.Set(0, -_topVisibleIndex * LineHeight);
    }

    private void OnKeyPressed(KeyboardKey key)
    {
        int offset = key switch
        {
            KeyboardKey.Up => -1,
            KeyboardKey.Down => 1,
            _ => 0
        };

        if (offset != 0)
        {
            SelectItem(SelectedIndex + offset);
        }
    }

    private void OnItemRequestedTrySelectItem(int requestedSelectionIndex)
    {
        if (IsSelectable)
        {
            SelectItem(requestedSelectionIndex);
        }
    }

    public void RemoveItem(object item)
    {
        int indexToRemove = _children.FindIndex(listItem => listItem.Item == item);
        if (indexToRemove < 0)
            return;

        _children.RemoveAt(indexToRemove);
        RefreshView();
    }

    private void SelectItem(int index)
    {
        if (index < 0 || index >= _children.Count)
        {
            return;
        }

        if (!IsSelectable)
        {
            return;
        }

        // Unselect the old item
        if (SelectedIndex >= 0 && SelectedIndex < _children.Count)
        {
            _children[SelectedIndex].Unselect();
        }

        // Select the new item
        _selectedIndex = index;
        var selectedItem = _children[SelectedIndex];
        selectedItem.Select();

        // Update the selection background
        RefreshView();
        if (SelectedIndex > _bottomVisibleIndex)
        {
            _topVisibleIndex = SelectedIndex - (_maxVisibleItemsCount - 1);
        }
        if (SelectedIndex < _topVisibleIndex)
        {
            _topVisibleIndex = SelectedIndex;
        }
        _renderOffset.Set(0, -_topVisibleIndex * LineHeight);
        _selectionTexture.Position.Set(_children[index].Position);
        _selectionTexture.RenderSize!.Set(Size.X, LineHeight);

        OnSelectedItemChanged?.Invoke(this, new ListItemEventArgs(SelectedItem));
    }

    private void RefreshView()
    {
        for (int i = 0; i < _children.Count; i++)
        {
            var child = _children[i];
            child.SetIndex(i);
        }
    }

    public bool ContainsItem(object item) => _children.Any(listItem => listItem.Item == listItem);

    public void RefreshLabels()
    {
        _children.ForEach(listItem => listItem.RefreshLabel());
    }

    private class ListViewItem : Label
    {
        public int Index { get; private set; }
        public bool IsSelected { get; private set; }
        public object Item { get; set; }

        public Action<int>? TrySelectItem { get; set; }
        public Action<KeyboardKey>? KeyPressed { get; set; }
        public Action<double>? OnScroll { get; set; }
        private readonly ListView _parent;
        private readonly PrefixedString _text;

        public ListViewItem(object item, ListView parent, IVector2<float> itemSize)
            : base(
                  new(position: new OffsetVector2f(new OffsetVector2f(parent.Position, parent._renderOffset), new ScalingVector2f(itemSize, 0, 0)), size: itemSize),
                  textOffset: new ScalingVector2f(itemSize, 0, 0.5f),
                  text: ""
                )
        {
            Item = item;
            HorizontalTextAlignment = HorizontalAlignment.Left;
            VerticalTextAlignment = VerticalAlignment.Middle;
            Font = parent.Font;
            FontSize = parent.FontSize;
            _parent = parent;
            _text = new PrefixedString("", item);
            RefreshLabel();
        }

        internal void SetIndex(int index)
        {
            Index = index;
            RefreshView();
        }

        private void RefreshView()
        {
            RefreshPosition();
            FontColor = (IsSelected ? _parent.SelectedFontColor : _parent.FontColor) ?? KnownColor.Black;
            _text.Prefix = _parent.ShowIndexPrefix ? $"{Index}: " : string.Empty;
        }

        private void RefreshPosition()
        {
            // This is BAD. But unless we can set a field for the position of the class, it's impossible.
            var position = (OffsetVector2f)Position;
            var scale = (ScalingVector2f)position.OffsetVector;
            var scaleVector = (Vector2f)scale.ScaleVector;
            scaleVector.Set(0, Index);
        }

        public override void OnMouseScrollWheelMoved(MouseScrollWheelMovedEvent mouseScrollWheelMovedEvent)
        {
            base.OnMouseScrollWheelMoved(mouseScrollWheelMovedEvent);
            OnScroll?.Invoke(mouseScrollWheelMovedEvent.Delta);
        }

        public override void OnMouseButtonPressed(MouseButtonPressedEvent mouseButtonPressedEvent)
        {
            base.OnMouseButtonPressed(mouseButtonPressedEvent);
            TrySelectItem?.Invoke(Index);
        }

        public override void OnKeyboardKeyPressed(KeyboardKeyPressedEvent keyboardKeyPressedEvent)
        {
            base.OnKeyboardKeyPressed(keyboardKeyPressedEvent);
            KeyPressed?.Invoke(keyboardKeyPressedEvent.Key);
        }

        internal void Unselect()
        {
            IsSelected = false;
            RefreshView();
        }

        protected override void DrawInternal(IWindow window, long timeDelta)
        {
            Text = _text.Value;
            base.DrawInternal(window, timeDelta);
        }

        internal void Select()
        {
            IsSelected = true;
            RefreshView();
        }

        public override void OnMouseMoved(MouseMovedEvent mouseMovedEvent)
        {
            base.OnMouseMoved(mouseMovedEvent);

            _parent.OnItemHovered(mouseMovedEvent);
        }

        public void RefreshLabel()
        {
            _text.RefreshLabel();
        }
    }

    private class PrefixedString : IShared<string>
    {
        private string _text;
        public string Prefix { get; set; }

        private readonly object _item;

        public string Value
        {
            get => Prefix + _text;
            set => Set(value);
        }

        public PrefixedString(string prefix, object item)
        {
            Prefix = prefix;
            _item = item;
            RefreshLabel();
        }

        public void Set(string value)
        {
            _text = value;
        }

        public void RefreshLabel()
        {
            _text = _item.ToString()!;
        }
    }
}
