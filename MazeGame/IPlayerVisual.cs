using System.Windows;
using System.Windows.Media;

namespace MazeGame;

/// <summary>
/// 플레이어 시각 표현 인터페이스.
/// 원(Circle) 또는 PNG 이미지로 교체 가능.
/// </summary>
public interface IPlayerVisual
{
    void Draw(DrawingContext dc, Point center, double size);
}

/// <summary>기본: 반투명 원</summary>
public class CirclePlayerVisual : IPlayerVisual
{
    private readonly Brush _brush;
    public CirclePlayerVisual(Color color) =>
        _brush = new SolidColorBrush(color) { Opacity = color.A / 255.0 };

    public void Draw(DrawingContext dc, Point center, double size) =>
        dc.DrawEllipse(_brush, null, center, size, size);
}

/// <summary>
/// PNG 이미지 기반 플레이어 시각.
/// BitmapImage를 주입해서 사용.
/// 사용법:
///   var vis = new ImagePlayerVisual(new BitmapImage(new Uri("pack://application:,,,/Assets/player1.png")));
/// </summary>
public class ImagePlayerVisual : IPlayerVisual
{
    private readonly ImageSource _image;
    public ImagePlayerVisual(ImageSource image) => _image = image;

    public void Draw(DrawingContext dc, Point center, double size)
    {
        var rect = new Rect(center.X - size, center.Y - size, size * 2, size * 2);
        dc.DrawImage(_image, rect);
    }
}
