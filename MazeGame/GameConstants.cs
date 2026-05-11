namespace MazeGame;

public static class GameConstants
{
    public const int    GRID_SIZE       = 12;
    public const double MAZE_PIXEL      = 1080;
    public const double CELL_SIZE       = MAZE_PIXEL / GRID_SIZE;   // 90
    public const double WALL_THICKNESS  = 6;
    public const double SCORE_WIDTH     = 150;
    public const double CANVAS_WIDTH    = SCORE_WIDTH * 2 + MAZE_PIXEL; // 1380
    public const double CANVAS_HEIGHT   = MAZE_PIXEL;
    public const int    TIMER_CX        = GRID_SIZE / 2;  // 6
    public const int    TIMER_CY        = GRID_SIZE / 2;  // 6
    public const int    TIME_LIMIT      = 45;
}
