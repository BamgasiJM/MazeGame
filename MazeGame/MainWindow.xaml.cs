using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace MazeGame;

public partial class MainWindow : Window
{
    private readonly GameController _controller = new();
    private readonly DrawingVisual  _visual      = new();

    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // DrawingVisual을 Canvas에 등록
        var host = new VisualHost(_visual);
        GameCanvas.Children.Add(host);

        // 렌더 루프 연결
        _controller.RenderRequested += RenderFrame;

        GameCanvas.Focus();
    }

    private void RenderFrame()
    {
        var renderer = _controller.Renderer;
        if (renderer == null)
        {
            // 시작 화면은 임시 renderer 없이도 그린다
            using var dc0 = _visual.RenderOpen();
            var tmpRenderer = new GameRenderer(_controller.State.Player1 ?? new(0,0,Colors.White),
                                               _controller.State.Player2 ?? new(11,11,Colors.White));
            tmpRenderer.Render(dc0, _controller.State);
            return;
        }

        using var dc = _visual.RenderOpen();
        renderer.Render(dc, _controller.State);
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        _controller.HandleKey(e.Key);
        e.Handled = true;
    }
}

/// <summary>DrawingVisual을 Canvas에 올리기 위한 FrameworkElement 래퍼</summary>
internal class VisualHost : FrameworkElement
{
    private readonly DrawingVisual _visual;
    public VisualHost(DrawingVisual visual)
    {
        _visual = visual;
        AddVisualChild(visual);
        AddLogicalChild(visual);
    }
    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _visual;
}
