# Farm Maze Battle — 코드 구조 및 학습 자료

## 목차
1. [게임 개요](#1-게임-개요)
2. [프로젝트 구조](#2-프로젝트-구조)
3. [기술 스택](#3-기술-스택)
4. [파일별 상세 설명](#4-파일별-상세-설명)
5. [게임 로직 흐름](#5-게임-로직-흐름)
6. [렌더링 파이프라인](#6-렌더링-파이프라인)
7. [미로 생성 알고리즘](#7-미로-생성-알고리즘)
8. [점수 시스템](#8-점수-시스템)
9. [이미지 교체 시스템 (IPlayerVisual)](#9-이미지-교체-시스템-iplayervisual)
10. [핵심 C# / WPF 개념 정리](#10-핵심-c--wpf-개념-정리)

---

## 1. 게임 개요

**Farm Maze Battle**은 p5.js로 만들어진 2인 대전 미로 게임을 **C# WPF**로 이식한 프로젝트입니다.

### 게임 규칙
| 항목 | 내용 |
|---|---|
| 플레이어 수 | 2명 (같은 키보드, 로컬 멀티플레이) |
| P1 조작 | W / A / S / D |
| P2 조작 | 방향키 (↑ ↓ ← →) |
| 시작 위치 | P1 = 좌상단 (0,0), P2 = 우하단 (11,11) |
| 목표 | 제한 시간 45초 안에 더 많은 칸에 작물을 심으면 승리 |
| 점수 획득 | 새 칸 이동 시 +1 (내 작물 심기) |
| 빼앗기 | 상대 작물 칸에 이동 시 +2, 상대 -1 (작물 교체) |
| 게임 시작/재시작 | Space Bar |

---

## 2. 프로젝트 구조

```
MazeGame/
│
├── Assets/                    # 이미지 리소스 (PNG)
│   ├── title.png              # 타이틀 화면 이미지 (1380×1080)
│   ├── player1.png            # P1 농부 캐릭터 (128×128, 투명배경)
│   ├── player2.png            # P2 농부 캐릭터 (128×128, 투명배경)
│   ├── crop1.png              # P1 작물 아이콘 - 당근/토마토 (64×64)
│   ├── crop2.png              # P2 작물 아이콘 - 오이/상추 (64×64)
│   └── floor.png              # 흙 바닥 타일 텍스처 (90×90)
│
├── GameConstants.cs           # 전역 상수 정의
├── GameState.cs               # 데이터 모델 (Player, Screen enum)
├── MazeGenerator.cs           # Prim 알고리즘 미로 생성
├── IPlayerVisual.cs           # 플레이어 시각 인터페이스 + 구현체
├── GameRenderer.cs            # 렌더링 (DrawingContext 기반)
├── GameController.cs          # 게임 로직, 타이머, 입력 처리
├── MainWindow.xaml            # WPF 윈도우 레이아웃 (XML)
├── MainWindow.xaml.cs         # 윈도우 코드비하인드 (진입점)
├── MazeGame.csproj            # 프로젝트 설정 파일
└── README.md                  # 간단 실행 안내
```

---

## 3. 기술 스택

| 항목 | 내용 |
|---|---|
| 언어 | C# 13 |
| 프레임워크 | .NET 10, WPF (Windows Presentation Foundation) |
| 렌더링 방식 | DrawingVisual + DrawingContext (즉시모드 유사 방식) |
| 게임 루프 | DispatcherTimer (약 60fps) |
| 미로 알고리즘 | Prim's Algorithm 변형 |
| 이미지 처리 | BitmapImage + Pack URI |
| 빌드 | dotnet publish (Self-Contained, win-x64) |

---

## 4. 파일별 상세 설명

---

### 4-1. `GameConstants.cs` — 전역 상수

게임 전체에서 사용하는 **숫자 상수**를 한 곳에 모아둔 파일입니다.
값을 바꾸면 게임 전체에 자동으로 반영됩니다.

```csharp
public static class GameConstants
{
    public const int    GRID_SIZE      = 12;       // 미로 격자 크기 (12×12)
    public const double MAZE_PIXEL     = 1080;     // 미로 영역 픽셀 크기
    public const double CELL_SIZE      = 90;       // 한 칸의 픽셀 크기 (1080 / 12)
    public const double WALL_THICKNESS = 6;        // 벽 선 두께
    public const double SCORE_WIDTH    = 150;      // 좌우 점수판 너비
    public const double CANVAS_WIDTH   = 1380;     // 전체 캔버스 너비 (150 + 1080 + 150)
    public const double CANVAS_HEIGHT  = 1080;     // 전체 캔버스 높이
    public const int    TIMER_CX       = 6;        // 타이머 표시 중앙 X (격자 기준)
    public const int    TIMER_CY       = 6;        // 타이머 표시 중앙 Y (격자 기준)
    public const int    TIME_LIMIT     = 45;       // 제한 시간 (초)
}
```

**학습 포인트:**
- `static class`: 인스턴스 생성 없이 사용하는 유틸리티 클래스 패턴
- `const`: 컴파일 타임 상수. 런타임에 변경 불가
- 캔버스 총 너비 = 점수판(150) + 미로(1080) + 점수판(150) = **1380**

---

### 4-2. `GameState.cs` — 데이터 모델

게임의 **상태 데이터**를 담는 파일입니다. 로직이나 렌더링 코드 없이 순수하게 데이터만 보관합니다.

#### `Screen` enum — 화면 상태

```csharp
public enum Screen { Start, Playing, GameOver }
```

게임은 항상 세 가지 상태 중 하나에 있습니다:
- `Start`: 타이틀 화면 (Space 대기)
- `Playing`: 게임 진행 중
- `GameOver`: 결과 화면 (Space로 재시작)

#### `Player` 클래스

```csharp
public class Player
{
    public int X { get; set; }                          // 현재 격자 X 위치
    public int Y { get; set; }                          // 현재 격자 Y 위치
    public Color Color { get; }                         // 플레이어 색상 (변경 불가)
    public HashSet<(int x, int y)> Trail { get; }       // 방문한 칸 집합
    public int Score { get; set; }                      // 현재 점수
}
```

**`HashSet<(int, int)>` 사용 이유:**
- 같은 칸을 중복 저장하지 않음
- `Contains()` 검색이 O(1) — 매우 빠름
- 튜플 `(int x, int y)`로 좌표를 한 쌍으로 관리

**`MoveTo()` 메서드:**
```csharp
public bool MoveTo(int nx, int ny)
{
    X = nx; Y = ny;
    bool isNew = Trail.Add((nx, ny));  // 새 칸이면 true, 이미 있으면 false
    if (isNew) Score++;
    return isNew;
}
```
HashSet의 `Add()`는 실제로 추가됐을 때만 `true`를 반환합니다.
이 성질을 이용해 **새 칸에만 점수를 주는 로직**을 단 한 줄로 처리합니다.

#### `GameState` 클래스

```csharp
public class GameState
{
    public Screen  Screen    { get; set; } = Screen.Start;
    public bool[,] WallsH   { get; set; }  // 수평 벽 배열
    public bool[,] WallsV   { get; set; }  // 수직 벽 배열
    public Player  Player1  { get; set; }
    public Player  Player2  { get; set; }
    public int     TimeLeft { get; set; }
    public string? WinnerText { get; set; }
}
```

`WallsH`와 `WallsV`는 2차원 bool 배열로 벽의 유무를 저장합니다:
- `WallsH[row, col]` = true → (col, row) 칸의 **위쪽** 수평 벽 존재
- `WallsV[row, col]` = true → (col, row) 칸의 **왼쪽** 수직 벽 존재

---

### 4-3. `MazeGenerator.cs` — 미로 생성

**Prim's Algorithm** 변형을 사용해 완전 연결 미로를 생성합니다.

#### 핵심 개념: 완전 미로 (Perfect Maze)
- 모든 칸에서 다른 모든 칸으로 이동할 수 있음
- 루프(순환 경로)가 없음
- 막다른 길이 있음

#### 알고리즘 단계

```
1. 모든 벽을 true(있음)로 초기화
2. 시작 칸 (0,0)을 visited로 표시
3. (0,0)의 인접 칸을 후보 목록(candidates)에 추가
4. 반복:
   a. candidates에서 무작위로 하나 선택
   b. 이미 visited면 건너뜀
   c. visited가 아니면:
      - 현재 칸을 visited로 표시
      - 현재 칸과 기존 미로 사이 벽을 제거
      - 현재 칸의 새 인접 칸을 candidates에 추가
5. 중앙 4×4 영역 벽 제거 (타이머 표시 공간 확보)
```

#### 방향 인코딩

```csharp
// dir 문자로 "어느 방향에서 이 칸에 진입했는가"를 기록
// N = 북쪽(위)에서 진입 → 이 칸의 윗 벽 제거
// S = 남쪽(아래)에서 진입 → 이 칸의 아랫 벽 제거
// W = 서쪽(왼쪽)에서 진입 → 이 칸의 왼쪽 벽 제거
// E = 동쪽(오른쪽)에서 진입 → 이 칸의 오른쪽 벽 제거
candidates.Add((cx, cy - 1, 'S')); // 위 칸 추가 (아래에서 진입)
candidates.Add((cx, cy + 1, 'N')); // 아래 칸 추가 (위에서 진입)
```

#### 벽 배열 인덱싱 구조

```
WallsH (수평 벽): [row 0..G, col 0..G-1]
  row=0 → 맨 위 테두리
  row=G → 맨 아래 테두리
  H[row, col] = true → col번 칸 row번째 수평선에 벽 있음

WallsV (수직 벽): [row 0..G-1, col 0..G+1]  
  col=0 → 맨 왼쪽 테두리
  col=G → 맨 오른쪽 테두리
  V[row, col] = true → row번 칸 col번째 수직선에 벽 있음
```

---

### 4-4. `IPlayerVisual.cs` — 시각 표현 인터페이스

**인터페이스 패턴**을 사용해 플레이어/작물의 시각 표현을 런타임에 교체 가능하게 만든 파일입니다.

#### 인터페이스 정의

```csharp
public interface IPlayerVisual
{
    void Draw(DrawingContext dc, Point center, double size);
}
```

이 인터페이스를 구현하면 어떤 시각 표현도 플레이어/작물로 사용할 수 있습니다.

#### 구현체 1: `CirclePlayerVisual` — 원 그리기 (기본값)

```csharp
public class CirclePlayerVisual : IPlayerVisual
{
    private readonly Brush _brush;
    public CirclePlayerVisual(Color color) => _brush = new SolidColorBrush(color);
    public void Draw(DrawingContext dc, Point center, double size) =>
        dc.DrawEllipse(_brush, null, center, size, size);
}
```
이미지가 없을 때의 **폴백(fallback)** 역할도 합니다.

#### 구현체 2: `ImagePlayerVisual` — PNG 이미지 그리기

```csharp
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
```

**학습 포인트: 인터페이스의 장점**
```csharp
// GameRenderer는 IPlayerVisual만 알면 됨
// Circle인지 Image인지 신경 쓰지 않음
public IPlayerVisual P1Visual { get; set; }

// 런타임에 자유롭게 교체 가능
renderer.P1Visual = new CirclePlayerVisual(Colors.Red);   // 원으로 표시
renderer.P1Visual = new ImagePlayerVisual(bitmap);         // 이미지로 표시
```
이 패턴을 **전략 패턴(Strategy Pattern)** 이라고 합니다.

---

### 4-5. `GameRenderer.cs` — 렌더링

매 프레임마다 화면 전체를 다시 그리는 **렌더링 전담** 파일입니다.
게임 상태(`GameState`)를 읽어서 시각적으로 표현하지만, 상태를 직접 변경하지는 않습니다.

#### 렌더링 순서 (Drawing Order)

```
1. 전체 배경 (어두운 색)
2. 분기: Start / Playing / GameOver
   [Playing 기준]
   3. 점수판 (좌우)
   4. 좌표 변환 (TranslateTransform: 미로 영역으로 이동)
   5. 바닥 타일 (floor.png × 144칸)
   6. 트레일 (작물 이미지 - 작게)
   7. 미로 벽 (선)
   8. 플레이어 (캐릭터 이미지 - 크게)
   9. 타이머 오버레이
```

나중에 그릴수록 앞에 표시됩니다. 그래서 **플레이어가 작물 위에**, **타이머가 미로 위에** 보입니다.

#### `DrawingContext`와 `PushTransform`

```csharp
// 미로 영역으로 좌표 기준점 이동
dc.PushTransform(new TranslateTransform(SW, 0)); // X를 150픽셀 오른쪽으로 이동
  DrawFloor(dc);    // 이 안의 좌표는 모두 미로 기준 (0,0)부터 시작
  DrawMaze(dc);
dc.Pop();           // 좌표 복원
```

`PushTransform` / `Pop` 쌍은 좌표 변환의 **스코프**를 만듭니다.
미로 내부 렌더링 코드가 항상 (0,0)부터 계산할 수 있어서 코드가 단순해집니다.

#### 이미지 로드: Pack URI

```csharp
private static ImageSource? TryLoad(string relativePath)
{
    try
    {
        // pack:// URI = WPF 앱 내부 리소스를 가리키는 특수 주소 형식
        var uri = new Uri($"pack://application:,,,/{relativePath}");
        var img = new BitmapImage(uri);
        img.Freeze(); // 멀티스레드 안전 + 성능 최적화
        return img;
    }
    catch { return null; } // 파일 없으면 null 반환 (폴백 처리)
}
```

`Freeze()`를 호출하면 이미지 객체가 불변(immutable) 상태가 되어
렌더링 스레드에서 안전하게 사용할 수 있고 성능도 향상됩니다.

#### `FormattedText`로 텍스트 렌더링

```csharp
var ft = new FormattedText(
    text,
    CultureInfo.CurrentCulture,
    FlowDirection.LeftToRight,
    new Typeface("Helvetica"),
    fontSize,
    brush,
    pixelsPerDip  // DPI 스케일링 대응
);
dc.DrawText(ft, origin);
```

WPF DrawingContext에서 텍스트를 그리려면 반드시 `FormattedText`를 만들어야 합니다.
`pixelsPerDip`은 고DPI 모니터(4K 등)에서 텍스트가 흐릿하게 보이지 않도록 하는 값입니다.

---

### 4-6. `GameController.cs` — 게임 로직

게임의 **두뇌** 역할을 합니다. 입력 처리, 이동 검증, 점수 계산, 타이머 관리를 모두 담당합니다.

#### 두 개의 타이머

```csharp
// 렌더링 루프: 16ms마다 (약 60fps) 화면 갱신 요청
_renderTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
_renderTimer.Tick += (_, _) => RenderRequested?.Invoke();

// 게임 타이머: 1초마다 TimeLeft 감소
_gameTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
_gameTimer.Tick += OnGameTimerTick;
```

`DispatcherTimer`는 WPF의 UI 스레드에서 실행되므로
UI 요소에 안전하게 접근할 수 있습니다.

#### 이동 검증 — `CanMove()`

```csharp
private bool CanMove(int x, int y, int dx, int dy)
{
    if (dy == -1) return !WallsH[y,     x]; // 위로 이동: 현재 칸 위쪽 벽 확인
    if (dy ==  1) return !WallsH[y + 1, x]; // 아래로 이동: 현재 칸 아래쪽 벽 확인
    if (dx == -1) return !WallsV[y, x    ]; // 왼쪽 이동: 현재 칸 왼쪽 벽 확인
    if (dx ==  1) return !WallsV[y, x + 1]; // 오른쪽 이동: 현재 칸 오른쪽 벽 확인
    return false;
}
```

벽 배열의 true/false 값과 이동 방향을 연결하는 핵심 로직입니다.

#### 작물 빼앗기 로직 — `MovePlayer()`

```csharp
private void MovePlayer(Player mover, Player opponent, int dx, int dy)
{
    int nx = mover.X + dx, ny = mover.Y + dy;

    // 경계 체크
    if (nx < 0 || nx >= GRID_SIZE || ny < 0 || ny >= GRID_SIZE) return;

    // 벽 체크
    if (!CanMove(mover.X, mover.Y, dx, dy)) return;

    // 이동 전: 도착 칸이 상대 트레일인지 확인
    bool onOpponentTrail = opponent.Trail.Contains((nx, ny));

    if (onOpponentTrail)
    {
        opponent.Trail.Remove((nx, ny));          // 상대 작물 제거
        opponent.Score = Math.Max(0, opponent.Score - 1); // 상대 점수 -1
    }

    mover.MoveTo(nx, ny); // 이동 + 새 칸이면 +1

    if (onOpponentTrail)
        mover.Score += 1; // 빼앗기 보너스 +1 → 합계 +2
}
```

**점수 계산 정리:**
| 상황 | mover 점수 | opponent 점수 |
|---|---|---|
| 빈 칸 이동 | +1 (MoveTo 내부) | 변화 없음 |
| 내 작물 재방문 | +0 (HashSet 중복 무시) | 변화 없음 |
| 상대 작물 칸 이동 | +2 (MoveTo +1 + 보너스 +1) | -1 |

#### 이벤트로 렌더러 분리

```csharp
public event Action? RenderRequested;
// ...
_renderTimer.Tick += (_, _) => RenderRequested?.Invoke();
```

Controller가 Renderer를 직접 참조하지 않고 **이벤트**로 연결합니다.
이렇게 하면 두 클래스가 서로 독립적으로 유지됩니다 (느슨한 결합, Loose Coupling).

---

### 4-7. `MainWindow.xaml` — UI 레이아웃

```xml
<Window Width="1380" Height="1105"
        KeyDown="OnKeyDown"
        Loaded="OnLoaded">
    <Grid>
        <Canvas x:Name="GameCanvas"
                Width="1380" Height="1080"
                Focusable="True"/>
    </Grid>
</Window>
```

- `Width="1380"` = 미로(1080) + 양쪽 점수판(150×2)
- `Height="1105"` = 게임 영역(1080) + 타이틀바(약 25)
- `Focusable="True"` = 키보드 입력을 받기 위해 필수
- `KeyDown="OnKeyDown"` = 키 입력 이벤트 핸들러 연결

---

### 4-8. `MainWindow.xaml.cs` — 코드비하인드 (진입점)

WPF의 진입점. `DrawingVisual`을 Canvas에 연결하고 게임 루프를 시작합니다.

#### `DrawingVisual` + `VisualHost` 패턴

WPF Canvas는 직접 `DrawingVisual`을 자식으로 받지 않습니다.
`FrameworkElement`를 상속한 래퍼 클래스가 필요합니다:

```csharp
internal class VisualHost : FrameworkElement
{
    private readonly DrawingVisual _visual;

    public VisualHost(DrawingVisual visual)
    {
        _visual = visual;
        AddVisualChild(visual);   // 렌더링 트리에 등록
        AddLogicalChild(visual);  // 논리 트리에 등록
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _visual;
}
```

`DrawingVisual`을 직접 사용하는 이유:
- WPF의 기본 `Shape` 클래스들보다 **훨씬 빠름**
- 매 프레임 `RenderOpen()`으로 전체를 다시 그리는 방식 (p5.js의 `draw()`와 동일)
- 게임처럼 매 프레임 전체가 바뀌는 경우에 최적

```csharp
private void RenderFrame()
{
    using var dc = _visual.RenderOpen(); // DrawingContext 열기
    renderer.Render(dc, _controller.State); // 전체 프레임 그리기
    // using 블록 종료 시 자동으로 Close() 호출 → 화면에 반영
}
```

---

## 5. 게임 로직 흐름

```
프로그램 시작
    │
    ▼
MainWindow 생성
    │
    ├─ DrawingVisual 생성 + Canvas에 VisualHost 등록
    ├─ GameController 생성
    │   ├─ RenderTimer 시작 (16ms 주기)
    │   └─ GameState.Screen = Start
    │
    ▼
[Start 화면]
    │  Space 키 입력
    ▼
StartGame() 호출
    ├─ MazeGenerator.Generate() → WallsH, WallsV 생성
    ├─ Player1, Player2 초기화
    ├─ GameRenderer 생성 (이미지 로드)
    ├─ GameState.Screen = Playing
    └─ GameTimer 시작 (1초 주기)
    │
    ▼
[Playing 상태] ──────────────────────────────┐
    │                                         │
    ├─ RenderTimer Tick (16ms)                │
    │   └─ RenderFrame() → GameRenderer.Render()│
    │                                         │
    ├─ GameTimer Tick (1초)                   │
    │   └─ TimeLeft-- → 0이면 EndGame()       │
    │                                         │
    └─ KeyDown 이벤트                         │
        └─ GameController.HandleKey()         │
            └─ MovePlayer()                   │
                ├─ 경계 체크                  │
                ├─ 벽 체크 (CanMove)          │
                ├─ 작물 빼앗기 처리           │
                └─ Player.MoveTo() → 점수 갱신│
                                              │
    ◄─────────────────────────────────────────┘
    │ TimeLeft == 0
    ▼
EndGame()
    ├─ 승자 판정 (Score 비교)
    └─ GameState.Screen = GameOver
    │
    ▼
[GameOver 화면]
    │  Space 키 입력
    ▼
StartGame() → 루프 반복
```

---

## 6. 렌더링 파이프라인

```
DispatcherTimer.Tick (16ms)
    │
    ▼
RenderRequested 이벤트 발생
    │
    ▼
MainWindow.RenderFrame()
    │
    ▼
DrawingVisual.RenderOpen() → DrawingContext 획득
    │
    ▼
GameRenderer.Render(dc, state)
    │
    ├─ 배경 DrawRectangle
    │
    ├─ [Playing] PushTransform(150, 0)
    │   ├─ DrawFloor: 144칸 × DrawImage(floor.png)
    │   ├─ DrawTrails: P1/P2 Trail × IPlayerVisual.Draw (작물)
    │   ├─ DrawMaze: WallsH × DrawLine + WallsV × DrawLine
    │   ├─ DrawPlayers: P1/P2 × IPlayerVisual.Draw (농부)
    │   └─ DrawTimerOverlay: DrawRectangle + DrawText
    │   Pop()
    │
    └─ DrawScores: FormattedText × 4
    │
    ▼
DrawingContext.Close() (using 블록 종료)
    │
    ▼
WPF 컴포지션 엔진이 화면에 출력
```

---

## 7. 미로 생성 알고리즘

### Prim's Algorithm vs DFS

| | Prim's (이 프로젝트) | DFS (재귀) |
|---|---|---|
| 방식 | 무작위 후보 목록에서 선택 | 한 방향으로 끝까지 파고듦 |
| 미로 특성 | 짧은 막다른 길 많음, 균일한 분기 | 긴 직선 통로, 복잡한 구조 |
| 구현 복잡도 | 중간 | 쉬움 |
| 게임 적합성 | 탐색하기 좋은 미로 | 탐색하기 어려운 미로 |

### 시각화: 벽 배열 구조

```
격자 (4×4 예시):

     col0  col1  col2  col3
      |     |     |     |
row0 [0,0]-[1,0]-[2,0]-[3,0]
      |     |     |     |
row1 [0,1]-[1,1]-[2,1]-[3,1]
      |     |     |     |
row2 [0,2]-[1,2]-[2,2]-[3,2]

WallsH[0, 0] = 위쪽 테두리 (항상 true)
WallsH[1, 0] = [0,0]과 [0,1] 사이 수평 벽
WallsV[0, 1] = [0,0]과 [1,0] 사이 수직 벽
```

---

## 8. 점수 시스템

### 점수 계산 완전 정리

```
[빈 칸 이동]
  MoveTo(nx, ny)
    → HashSet.Add() = true (새 칸)
    → Score++ (+1)
  결과: mover +1

[내 작물 칸 재방문]
  MoveTo(nx, ny)
    → HashSet.Add() = false (이미 있음)
    → Score 변화 없음
  결과: 변화 없음

[상대 작물 칸 이동]
  opponent.Trail.Remove()      → 상대 작물 제거 (화면에서 사라짐)
  opponent.Score = Max(0, -1)  → 상대 -1
  MoveTo(nx, ny)
    → HashSet.Add() = true (처음 방문하는 칸)
    → Score++ (+1)
  mover.Score += 1             → 추가 보너스 +1
  결과: mover +2, opponent -1

[두 플레이어 충돌] (이전 버전, 현재 미적용)
  각각 -1
```

### 트레일 렌더링 우선순위

두 플레이어 트레일이 같은 칸에 그려질 수 없습니다.
(빼앗기 로직에서 `opponent.Trail.Remove()` 호출로 항상 한 명의 작물만 존재)

---

## 9. 이미지 교체 시스템 (IPlayerVisual)

### 새로운 시각 표현 추가하기

`IPlayerVisual` 인터페이스를 구현하면 어떤 시각 표현도 추가할 수 있습니다.

**예시: 깜빡이는 원**
```csharp
public class BlinkingCircleVisual : IPlayerVisual
{
    private readonly Brush _brush;
    private bool _visible = true;
    private int _frameCount = 0;

    public BlinkingCircleVisual(Color color) =>
        _brush = new SolidColorBrush(color);

    public void Draw(DrawingContext dc, Point center, double size)
    {
        _frameCount++;
        if (_frameCount % 30 == 0) _visible = !_visible; // 0.5초마다 토글
        if (_visible)
            dc.DrawEllipse(_brush, null, center, size, size);
    }
}
```

**런타임 교체:**
```csharp
// StartGame() 이후 언제든지 교체 가능
_controller.Renderer!.P1Visual = new BlinkingCircleVisual(Colors.Red);
```

### 이미지 적용 위치 정리

| 프로퍼티 | 표시 크기 | 용도 |
|---|---|---|
| `P1Visual` | `CS * 0.45 = 40.5px` | P1 농부 캐릭터 본체 |
| `P2Visual` | `CS * 0.45 = 40.5px` | P2 농부 캐릭터 본체 |
| `P1TrailVisual` | `CS * 0.35 = 31.5px` | P1 작물 (트레일) |
| `P2TrailVisual` | `CS * 0.35 = 31.5px` | P2 작물 (트레일) |

---

## 10. 핵심 C# / WPF 개념 정리

### C# 개념

| 개념 | 사용 위치 | 설명 |
|---|---|---|
| `interface` | `IPlayerVisual` | 구현을 강제하는 계약. 다형성의 핵심 |
| `HashSet<T>` | `Player.Trail` | 중복 없는 집합. Add/Contains가 O(1) |
| `enum` | `Screen` | 이름 있는 정수 상수 집합 |
| `record` / `tuple` | `(int x, int y)` | 값 타입 쌍. HashSet 키로 활용 |
| `event Action?` | `RenderRequested` | 느슨한 결합을 위한 이벤트 패턴 |
| `?.Invoke()` | 이벤트 발생 | null 안전 이벤트 호출 |
| `Math.Max(0, n)` | 점수 감소 | 음수 방지 패턴 |
| `using var` | DrawingContext | IDisposable 자동 해제 |

### WPF 개념

| 개념 | 사용 위치 | 설명 |
|---|---|---|
| `DrawingVisual` | MainWindow | 고성능 즉시모드 렌더링 |
| `DrawingContext` | GameRenderer | 실제 그리기 명령 실행 |
| `DispatcherTimer` | GameController | UI 스레드에서 안전한 타이머 |
| `TranslateTransform` | GameRenderer | 좌표 기준점 이동 |
| `BitmapImage` | GameRenderer | PNG 이미지 로드 |
| `Pack URI` | TryLoad() | WPF 앱 내부 리소스 접근 경로 |
| `Freeze()` | 브러시, 이미지 | 불변 객체화 → 성능 향상 |
| `FormattedText` | DrawText() | DrawingContext용 텍스트 |
| `KeyDown` 이벤트 | MainWindow | 키보드 입력 감지 |

### 아키텍처 패턴

| 패턴 | 적용 위치 | 설명 |
|---|---|---|
| MVC 유사 구조 | 전체 | Model(State) / View(Renderer) / Controller(Controller) |
| 전략 패턴 | IPlayerVisual | 알고리즘(시각 표현)을 런타임에 교체 |
| 이벤트 패턴 | RenderRequested | 발행-구독(Pub-Sub)으로 결합도 낮춤 |
| 폴백 패턴 | TryLoad() | 실패 시 기본값으로 안전하게 대체 |

---

*이 문서는 Farm Maze Battle v1.0 기준으로 작성되었습니다.*
