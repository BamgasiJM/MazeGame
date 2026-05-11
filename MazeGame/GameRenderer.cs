using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MazeGame;

public class GameRenderer
{
    private static readonly double CS  = GameConstants.CELL_SIZE;
    private static readonly double SW  = GameConstants.SCORE_WIDTH;
    private static readonly double CW  = GameConstants.CANVAS_WIDTH;
    private static readonly double CH  = GameConstants.CANVAS_HEIGHT;
    private static readonly int    G   = GameConstants.GRID_SIZE;

    private static readonly Brush    BgBrush    = new SolidColorBrush(Color.FromRgb(0x1a, 0x1a, 0x1a));
    private static readonly Pen      WallPen    = new(Brushes.White, GameConstants.WALL_THICKNESS)
        { StartLineCap = PenLineCap.Square, EndLineCap = PenLineCap.Square };
    private static readonly Brush    WhiteBrush = Brushes.White;
    private static readonly Typeface TF         = new("Helvetica");

    static GameRenderer() { BgBrush.Freeze(); WallPen.Freeze(); }

    // ── 교체 가능한 비주얼 ────────────────────────────────────────────────
    public IPlayerVisual P1Visual      { get; set; }
    public IPlayerVisual P2Visual      { get; set; }
    public IPlayerVisual P1TrailVisual { get; set; }
    public IPlayerVisual P2TrailVisual { get; set; }

    private readonly ImageSource? _floorImage;
    private readonly ImageSource? _titleImage;

    public GameRenderer(Player p1, Player p2)
    {
        _floorImage = TryLoad("Assets/floor.png");
        _titleImage = TryLoad("Assets/title.png");

        var player1Img = TryLoad("Assets/player1.png");
        var player2Img = TryLoad("Assets/player2.png");
        var crop1Img   = TryLoad("Assets/crop1.png");
        var crop2Img   = TryLoad("Assets/crop2.png");

        P1Visual      = player1Img != null ? new ImagePlayerVisual(player1Img) : new CirclePlayerVisual(p1.Color);
        P2Visual      = player2Img != null ? new ImagePlayerVisual(player2Img) : new CirclePlayerVisual(p2.Color);
        P1TrailVisual = crop1Img   != null ? new ImagePlayerVisual(crop1Img)   : new CirclePlayerVisual(p1.Color);
        P2TrailVisual = crop2Img   != null ? new ImagePlayerVisual(crop2Img)   : new CirclePlayerVisual(p2.Color);
    }

    private static ImageSource? TryLoad(string relativePath)
    {
        try
        {
            var img = new BitmapImage(new Uri($"pack://application:,,,/{relativePath}"));
            img.Freeze();
            return img;
        }
        catch { return null; }
    }

    // ── 메인 렌더 ─────────────────────────────────────────────────────────
    public void Render(DrawingContext dc, GameState state)
    {
        dc.DrawRectangle(BgBrush, null, new Rect(0, 0, CW, CH));
        switch (state.Screen)
        {
            case Screen.Start:    DrawStartScreen(dc); break;
            case Screen.Playing:  DrawGame(dc, state); break;
            case Screen.GameOver: DrawGameOver(dc, state); break;
        }
    }

    // ── 시작 화면: 타이틀 이미지 전체 표시 ───────────────────────────────
    private void DrawStartScreen(DrawingContext dc)
    {
        if (_titleImage != null)
        {
            // 타이틀 이미지를 캔버스 전체에 꽉 채움
            dc.DrawImage(_titleImage, new Rect(0, 0, CW, CH));

            // "Press SPACE to Start" 오버레이 (이미지에 문구가 없을 경우 대비)
            // 이미지에서 직접 처리한다면 아래 두 줄 주석 처리
            var overlayBrush = new SolidColorBrush(Color.FromArgb(180, 0, 0, 0));
            dc.DrawRectangle(overlayBrush, null, new Rect(CW / 2 - 260, CH - 130, 520, 60));
            DrawTextCentered(dc, "Press SPACE to Start", WhiteBrush, 28, new Point(CW / 2, CH - 100));
        }
        else
        {
            // 타이틀 이미지 없을 때 폴백
            DrawTextCentered(dc, "Crop Clash: Maze Farmers", WhiteBrush, 36, new Point(CW / 2, CH / 2 - 60));
            DrawTextCentered(dc, "Press SPACE to Start",     WhiteBrush, 28, new Point(CW / 2, CH / 2));
            DrawTextCentered(dc, "P1: WASD  |  P2: Arrow Keys", WhiteBrush, 20, new Point(CW / 2, CH / 2 + 45));
        }
    }

    private void DrawGame(DrawingContext dc, GameState state)
    {
        DrawScores(dc, state);
        dc.PushTransform(new TranslateTransform(SW, 0));
        DrawFloor(dc);
        DrawTrails(dc, state);
        DrawMaze(dc, state);
        DrawPlayers(dc, state);
        DrawTimerOverlay(dc, state);
        dc.Pop();
    }

    private void DrawFloor(DrawingContext dc)
    {
        for (int row = 0; row < G; row++)
        for (int col = 0; col < G; col++)
        {
            var rect = new Rect(col * CS, row * CS, CS, CS);
            if (_floorImage != null)
                dc.DrawImage(_floorImage, rect);
            else
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(101, 67, 33)), null, rect);
        }
    }

    private static void DrawScores(DrawingContext dc, GameState state)
    {
        DrawText(dc, "P1",                           new SolidColorBrush(state.Player1.Color), 14, new Point(20, 20));
        DrawText(dc, state.Player1.Score.ToString(), new SolidColorBrush(state.Player1.Color), 28, new Point(20, 45));
        DrawText(dc, "P2",                           new SolidColorBrush(state.Player2.Color), 14, new Point(CW - SW + 10, 20));
        DrawText(dc, state.Player2.Score.ToString(), new SolidColorBrush(state.Player2.Color), 28, new Point(CW - SW + 10, 45));
    }

    private void DrawTrails(DrawingContext dc, GameState state)
    {
        double r = CS * 0.35;
        foreach (var (x, y) in state.Player1.Trail)
            P1TrailVisual.Draw(dc, CellCenter(x, y), r);
        foreach (var (x, y) in state.Player2.Trail)
            P2TrailVisual.Draw(dc, CellCenter(x, y), r);
    }

    private static void DrawMaze(DrawingContext dc, GameState state)
    {
        var H = state.WallsH;
        var V = state.WallsV;

        for (int row = 0; row <= G; row++)
        for (int col = 0; col < G; col++)
        {
            if (!H[row, col]) continue;
            double x0 = col * CS, y0 = row * CS;
            dc.DrawLine(WallPen, new Point(x0, y0), new Point(x0 + CS, y0));
        }
        for (int row = 0; row < G; row++)
        for (int col = 0; col <= G; col++)
        {
            if (!V[row, col]) continue;
            double x0 = col * CS, y0 = row * CS;
            dc.DrawLine(WallPen, new Point(x0, y0), new Point(x0, y0 + CS));
        }
    }

    private void DrawPlayers(DrawingContext dc, GameState state)
    {
        double r = CS * 0.45;
        P1Visual.Draw(dc, CellCenter(state.Player1.X, state.Player1.Y), r);
        P2Visual.Draw(dc, CellCenter(state.Player2.X, state.Player2.Y), r);
    }

    private static void DrawTimerOverlay(DrawingContext dc, GameState state)
    {
        double cx = (GameConstants.TIMER_CX + 0.5) * CS;
        double cy = (GameConstants.TIMER_CY + 0.5) * CS - CS * 0.5;
        dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(160, 0, 0, 0)), null,
            new Rect(cx - 35, cy - 5, 70, 55));
        DrawText(dc, state.TimeLeft.ToString(), Brushes.White, 40, new Point(cx - 20, cy));
    }

    private static void DrawGameOver(DrawingContext dc, GameState state)
    {
        DrawTextCentered(dc, state.WinnerText ?? "Game Over", WhiteBrush, 48, new Point(CW / 2, CH / 2 - 40));
        DrawTextCentered(dc, "Press SPACE to Restart",        WhiteBrush, 24, new Point(CW / 2, CH / 2 + 30));
    }

    private static Point CellCenter(int x, int y) => new(x * CS + CS / 2, y * CS + CS / 2);

    private static void DrawText(DrawingContext dc, string text, Brush brush, double size, Point origin)
    {
        var ft = new FormattedText(text, System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight, TF, size, brush,
            VisualTreeHelper.GetDpi(Application.Current.MainWindow).PixelsPerDip);
        dc.DrawText(ft, origin);
    }

    private static void DrawTextCentered(DrawingContext dc, string text, Brush brush, double size, Point center)
    {
        var ft = new FormattedText(text, System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight, TF, size, brush,
            VisualTreeHelper.GetDpi(Application.Current.MainWindow).PixelsPerDip);
        dc.DrawText(ft, new Point(center.X - ft.Width / 2, center.Y - ft.Height / 2));
    }
}
