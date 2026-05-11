using System;
using System.Windows.Threading;

namespace MazeGame;

public class GameController
{
    private readonly GameState _state = new();
    private readonly DispatcherTimer _renderTimer;
    private readonly DispatcherTimer _gameTimer;
    private GameRenderer? _renderer;

    public GameState State => _state;
    public event Action? RenderRequested;

    public GameController()
    {
        _renderTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _renderTimer.Tick += (_, _) => RenderRequested?.Invoke();
        _renderTimer.Start();

        _gameTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _gameTimer.Tick += OnGameTimerTick;
    }

    public void InitRenderer() =>
        _renderer = new GameRenderer(_state.Player1, _state.Player2);

    public GameRenderer? Renderer => _renderer;

    public void StartGame()
    {
        _gameTimer.Stop();

        var (wallsH, wallsV) = MazeGenerator.Generate();
        _state.WallsH = wallsH;
        _state.WallsV = wallsV;
        _state.Player1 = new(0, 0, System.Windows.Media.Color.FromArgb(150, 255, 60, 60));
        _state.Player2 = new(GameConstants.GRID_SIZE - 1, GameConstants.GRID_SIZE - 1,
                             System.Windows.Media.Color.FromArgb(150, 60, 255, 60));
        _state.TimeLeft  = GameConstants.TIME_LIMIT;
        _state.WinnerText = null;
        _state.Screen    = Screen.Playing;

        InitRenderer();
        _gameTimer.Start();
    }

    private void OnGameTimerTick(object? sender, EventArgs e)
    {
        if (_state.Screen != Screen.Playing) return;
        _state.TimeLeft--;
        if (_state.TimeLeft <= 0) { _gameTimer.Stop(); EndGame(); }
    }

    private void EndGame()
    {
        int s1 = _state.Player1.Score, s2 = _state.Player2.Score;
        _state.WinnerText = s1 > s2 ? $"P1 Wins!  ({s1} vs {s2})"
                          : s2 > s1 ? $"P2 Wins!  ({s2} vs {s1})"
                          : $"Draw!  ({s1})";
        _state.Screen = Screen.GameOver;
    }

    public void HandleKey(System.Windows.Input.Key key)
    {
        switch (_state.Screen)
        {
            case Screen.Start:
            case Screen.GameOver:
                if (key == System.Windows.Input.Key.Space) StartGame();
                break;

            case Screen.Playing:
                switch (key)
                {
                    case System.Windows.Input.Key.W:     MovePlayer(_state.Player1, _state.Player2,  0, -1); break;
                    case System.Windows.Input.Key.S:     MovePlayer(_state.Player1, _state.Player2,  0,  1); break;
                    case System.Windows.Input.Key.A:     MovePlayer(_state.Player1, _state.Player2, -1,  0); break;
                    case System.Windows.Input.Key.D:     MovePlayer(_state.Player1, _state.Player2,  1,  0); break;
                    case System.Windows.Input.Key.Up:    MovePlayer(_state.Player2, _state.Player1,  0, -1); break;
                    case System.Windows.Input.Key.Down:  MovePlayer(_state.Player2, _state.Player1,  0,  1); break;
                    case System.Windows.Input.Key.Left:  MovePlayer(_state.Player2, _state.Player1, -1,  0); break;
                    case System.Windows.Input.Key.Right: MovePlayer(_state.Player2, _state.Player1,  1,  0); break;
                }
                break;
        }
    }

    private void MovePlayer(Player mover, Player opponent, int dx, int dy)
    {
        int nx = mover.X + dx, ny = mover.Y + dy;

        if (nx < 0 || nx >= GameConstants.GRID_SIZE ||
            ny < 0 || ny >= GameConstants.GRID_SIZE) return;

        if (!CanMove(mover.X, mover.Y, dx, dy)) return;

        bool onOpponentTrail = opponent.Trail.Contains((nx, ny));

        if (onOpponentTrail)
        {
            // 상대 작물 제거 → 내 작물로 대체
            opponent.Trail.Remove((nx, ny));
            opponent.Score = Math.Max(0, opponent.Score - 1); // 상대 점수 -1 (심었던 작물 빼앗김)
        }

        mover.MoveTo(nx, ny); // 새 칸이면 +1

        if (onOpponentTrail)
            mover.Score += 1; // 추가 +1 → 합계 +2
    }

    private bool CanMove(int x, int y, int dx, int dy)
    {
        var H = _state.WallsH;
        var V = _state.WallsV;
        if (dy == -1) return !H[y,     x];
        if (dy ==  1) return !H[y + 1, x];
        if (dx == -1) return !V[y, x    ];
        if (dx ==  1) return !V[y, x + 1];
        return false;
    }
}
