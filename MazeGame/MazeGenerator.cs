using System;
using System.Collections.Generic;

namespace MazeGame;

public static class MazeGenerator
{
    private static readonly Random _rng = new();

    public static (bool[,] wallsH, bool[,] wallsV) Generate()
    {
        int G = GameConstants.GRID_SIZE;

        // wallsH[row, col]: top-edge of cell (col, row). row: 0..G, col: 0..G-1
        var wallsH = new bool[G + 1, G];
        // wallsV[row, col]: left-edge of cell (col, row). row: 0..G-1, col: 0..G+1
        var wallsV = new bool[G, G + 1];

        // 모두 true (벽 있음) 으로 초기화
        for (int r = 0; r <= G; r++)
            for (int c = 0; c < G; c++) wallsH[r, c] = true;
        for (int r = 0; r < G; r++)
            for (int c = 0; c <= G; c++) wallsV[r, c] = true;

        // Prim-like 미로 생성
        var visited = new bool[G, G];
        // 후보 벽 목록: (wx, wy, dir)
        // dir: N=위, S=아래, W=왼쪽, E=오른쪽 — 해당 방향에서 (wx,wy)에 진입
        var candidates = new List<(int wx, int wy, char dir)>();

        void AddNeighbors(int cx, int cy)
        {
            if (cy > 0     && !visited[cy - 1, cx]) candidates.Add((cx, cy - 1, 'S'));
            if (cy < G - 1 && !visited[cy + 1, cx]) candidates.Add((cx, cy + 1, 'N'));
            if (cx > 0     && !visited[cy, cx - 1]) candidates.Add((cx - 1, cy, 'E'));
            if (cx < G - 1 && !visited[cy, cx + 1]) candidates.Add((cx + 1, cy, 'W'));
        }

        visited[0, 0] = true;
        AddNeighbors(0, 0);

        while (candidates.Count > 0)
        {
            int idx = _rng.Next(candidates.Count);
            var (wx, wy, dir) = candidates[idx];
            candidates.RemoveAt(idx);

            if (visited[wy, wx]) continue;
            visited[wy, wx] = true;

            switch (dir)
            {
                case 'N': wallsH[wy,     wx] = false; break; // (wx,wy) 위쪽 벽 제거
                case 'S': wallsH[wy + 1, wx] = false; break; // (wx,wy) 아래쪽 벽 제거
                case 'W': wallsV[wy,     wx] = false; break; // (wx,wy) 왼쪽 벽 제거
                case 'E': wallsV[wy, wx + 1] = false; break; // (wx,wy) 오른쪽 벽 제거
            }

            AddNeighbors(wx, wy);
        }

        // 중앙 4×4 영역 벽 제거 (타이머 표시 공간)
        int cx2 = GameConstants.TIMER_CX, cy2 = GameConstants.TIMER_CY;
        for (int yy = cy2 - 1; yy <= cy2 + 2; yy++)
        for (int xx = cx2 - 1; xx <= cx2 + 2; xx++)
        {
            if (yy >= 0 && yy <= G && xx >= 0 && xx < G) wallsH[yy, xx] = false;
            if (yy >= 0 && yy < G  && xx >= 0 && xx <= G) wallsV[yy, xx] = false;
        }

        return (wallsH, wallsV);
    }
}
