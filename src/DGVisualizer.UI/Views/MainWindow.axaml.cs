using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using DGVisualizer.UI.Localization;
using DGVisualizer.UI.ViewModels;

namespace DGVisualizer.UI.Views;

public partial class MainWindow : Window
{
    private GraphNodeViewModel? _draggedNode;
    private Point _dragStartPointerPos;
    private Point _nodeStartPos;
    private bool _isDragging;

    public MainWindow()
    {
        InitializeComponent();

        DragDrop.AddDragOverHandler(this, OnDragOver);
        DragDrop.AddDropHandler(this, OnDrop);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is MainViewModel vm)
        {
            vm.PickSlnxFileAsync = async () =>
            {
                var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = Localization.Localization.GetString(LocalizationType.FilePickerTitle),
                    AllowMultiple = false,
                    FileTypeFilter =
                    [
                        new FilePickerFileType("Solution (*.slnx *.sln)")
                        {
                            Patterns = ["*.slnx", "*.sln"]
                        }
                    ]
                });

                return files.Count > 0 ? files[0].Path.LocalPath : null;
            };
        }
    }

    private void OnNodePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control control &&
            control.DataContext is GraphNodeViewModel nodeVm &&
            e.GetCurrentPoint(control).Properties.IsLeftButtonPressed)
        {
            _draggedNode = nodeVm;
            _dragStartPointerPos = e.GetPosition(GraphCanvas);
            _nodeStartPos = new Point(nodeVm.X, nodeVm.Y);
            _isDragging = false;

            e.Pointer.Capture(control);
            e.Handled = true;
        }
    }

    private void OnNodePointerMoved(object? sender, PointerEventArgs e)
    {
        if (_draggedNode != null && sender is Control control && DataContext is MainViewModel mainVm)
        {
            var currentPos = e.GetPosition(GraphCanvas);
            var deltaX = currentPos.X - _dragStartPointerPos.X;
            var deltaY = currentPos.Y - _dragStartPointerPos.Y;

            if (!_isDragging && (Math.Abs(deltaX) > 3 || Math.Abs(deltaY) > 3))
            {
                _isDragging = true;
            }

            if (_isDragging)
            {
                mainVm.MoveNode(_draggedNode, _nodeStartPos.X + deltaX, _nodeStartPos.Y + deltaY);
                e.Handled = true;
            }
        }
    }

    private void OnNodePointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_draggedNode != null && sender is Control control && DataContext is MainViewModel mainVm)
        {
            if (!_isDragging && e.InitialPressMouseButton == MouseButton.Left)
            {
                mainVm.SelectNode(_draggedNode);
            }

            e.Pointer.Capture(null);
            _draggedNode = null;
            _isDragging = false;
            e.Handled = true;
        }
    }

    private void OnNodePointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _draggedNode = null;
        _isDragging = false;
    }

    private void OnNodePointerEntered(object? sender, PointerEventArgs e)
    {
        if (_isDragging)
            return;

        if (sender is Control { DataContext: GraphNodeViewModel nodeVm } && DataContext is MainViewModel mainVm)
        {
            mainVm.HoverNode(nodeVm);
        }
    }

    private void OnNodePointerExited(object? sender, PointerEventArgs e)
    {
        if (_isDragging)
            return;

        if (DataContext is MainViewModel mainVm)
        {
            mainVm.HoverNode(null);
        }
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        var file = e.DataTransfer.TryGetFile();
        e.DragEffects = file != null ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        try
        {
            var file = e.DataTransfer.TryGetFile();
            if (file != null && DataContext is MainViewModel vm)
            {
                await vm.LoadSolutionFileAsync(file.Path.LocalPath);
            }
        }
        catch { /* */ }
    }
}