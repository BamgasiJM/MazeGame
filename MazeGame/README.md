# Maze Game — WPF C#

## 빌드 / 실행

```bash
dotnet run
```

또는 Visual Studio에서 `MazeGame.csproj` 열고 F5.

## 조작법

| 키 | 플레이어 |
|---|---|
| WASD | P1 (빨강) |
| 방향키 | P2 (초록) |
| SPACE | 시작 / 재시작 |

## PNG 이미지로 플레이어 교체

`GameController.cs`의 `StartGame()` 또는 `MainWindow.xaml.cs`에서:

```csharp
// Assets/player1.png 를 프로젝트에 추가하고 Build Action = Resource 로 설정
var img = new BitmapImage(new Uri("pack://application:,,,/Assets/player1.png"));
_controller.Renderer!.P1Visual = new ImagePlayerVisual(img);
// 트레일도 같은 이미지로 쓰려면:
_controller.Renderer!.P1TrailVisual = new ImagePlayerVisual(img);
```

`IPlayerVisual` 인터페이스를 구현하면 어떤 시각 표현도 추가 가능.

## 파일 구조

```
MazeGame/
├── GameConstants.cs   - 상수 (크기, 타이머 등)
├── GameState.cs       - 데이터 모델 (Player, Screen enum)
├── MazeGenerator.cs   - Prim 알고리즘 미로 생성
├── IPlayerVisual.cs   - 플레이어 시각 인터페이스 + Circle/Image 구현
├── GameRenderer.cs    - DrawingContext 기반 렌더러
├── GameController.cs  - 게임 로직, 타이머, 입력 처리
├── MainWindow.xaml    - 윈도우 + Canvas
└── MainWindow.xaml.cs - 진입점, DrawingVisual 호스팅
```
