using System.Collections.Generic;
using System.Windows.Media;

namespace MazeGame;

public enum Screen { Start, Playing, GameOver }

public class Player
{
    public int X { get; set; }
    public int Y { get; set; }
    public Color Color { get; }
    public HashSet<(int x, int y)> Trail { get; } = new();
    public int Score { get; set; }

    public Player(int x, int y, Color color)
    {
        X = x; Y = y; Color = color;
        Trail.Add((x, y));
        Score = 0;
    }

    /// <summary>
    /// 새 칸으로 이동. 새 칸이면 true 반환(점수 증가 대상).
    /// </summary>
    public bool MoveTo(int nx, int ny)
    {
        X = nx; Y = ny;
        bool isNew = Trail.Add((nx, ny));
        if (isNew) Score++;
        return isNew;
    }
}

public class GameState
{
    public Screen Screen { get; set; } = Screen.Start;
    public bool[,] WallsH { get; set; } = new bool[0, 0]; // [row 0..GS, col 0..GS-1]
    public bool[,] WallsV { get; set; } = new bool[0, 0]; // [row 0..GS-1, col 0..GS+1]
    public Player Player1 { get; set; } = null!;
    public Player Player2 { get; set; } = null!;
    public int TimeLeft { get; set; } = GameConstants.TIME_LIMIT;
    public string? WinnerText { get; set; }
}
