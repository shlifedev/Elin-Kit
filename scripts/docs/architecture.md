# 구조

모드 전체가 하나의 BepInEx 플러그인 클래스 `ElinDevTools.Lab`(`partial`)입니다. 파일은 역할별로 나눈 것이고, 모두 같은 인스턴스의 상태를 공유합니다. 화면은 Unity IMGUI(`OnGUI`)로 그립니다.

## 세 가지 등록 단위

`src/Lab.cs`에 정의돼 있고, `Awake`에서 `Register*` 함수들이 채웁니다.

```csharp
Page(group, id, title, description, render = null);          // 도구 트리의 한 페이지
Cmd(page, id, label, detail, writes, run, params Arg[] args); // 실행 가능한 작업 하나
Catalog(id, () => IEnumerable<Choice>);                       // 고를 수 있는 목록 하나
```

- **명령(`Cmd`)** 이 기능의 본체입니다. `run`은 문자열 인수 배열을 받아 결과 문자열을 돌려주고, 잘못된 입력은 한국어 메시지의 예외로 거절합니다. `writes`가 참이면 세이브를 바꾸는 작업이라 원본 보호 관문을 지납니다.
- **인수(`Arg`)** 는 `label, default, hint, source`입니다. `source`가 목록 ID면 드롭다운이 되고, 나머지는 기본값과 힌트에서 위젯 종류를 추론합니다(`src/UiFields.cs`의 `Resolve`). 추론이 틀리면 `.Int(min, max)`, `.Float(min, max)`, `.Bool()`로 못 박습니다.
- **목록(`Catalog`)** 은 `Choice(id, label, detail)`의 나열입니다. 그림은 `src/UiIcons.cs`의 `BuildThumb`가 목록 ID별로 정합니다. 새 목록에 그림을 붙이려면 거기에 `case`를 추가합니다.

명령을 실행하는 길은 하나입니다(`src/Scenarios.cs`의 `RunCommand`). 폼의 실행 버튼(`Submit`), 인스펙터·브라우저·지도 도구(`Do`), 시나리오 재생이 모두 여기를 지나므로 **쓰기 관문, 콘솔 기록, 시나리오 기록이 한곳에서** 적용됩니다.

## 파일

| 파일 | 역할 |
|---|---|
| `Lab.cs` | 플러그인 진입점, 등록 API, 로그, 게임 빌드 확인, `Update` |
| `Editor.cs` | `OnGUI`, 상단 바, 지도 하단 도구 막대, 상태 줄, 도구 트리, 인스펙터, 명령 폼 |
| `Docking.cs` | 왼쪽 두 칸의 가로·세로 분할과 하단 도크, 독립 창, 경계·탭 줄·메뉴 도킹, 포인터 이벤트 전달 |
| `Ui.cs` | 테마, 텍스처·스타일 생성, 그리기 기본 함수, 툴팁, 분할선, 검색창, 가상 목록 |
| `UiFields.cs` | 속성 줄 위젯(숫자·슬라이더·토글·세그먼트·드롭다운·선택 필드), 접이식 머리, 인수 → 위젯 추론 |
| `UiPopup.cs` | 팝업 창: 검색 선택기, 문맥 메뉴, 확인 대화상자 |
| `UiIcons.cs` | 그림: 게임 스프라이트, 재질 색, 글꼴 아이콘 |
| `Browser.cs` | 에셋 브라우저: 종류, 분류, 검색, 격자·목록, 끌기 |
| `Inspector.cs` | 에셋·인물·물건·칸 인스펙터 |
| `Hierarchy.cs` | 현재 지역의 인물·물건 트리 |
| `SceneTools.cs` | 지도 도구(선택·배치·칠하기·지우기), 우클릭 메뉴, `Do`, 빠른 조작 명령(`lab.*`) |
| `Quick.cs` | 날씨·시간, 지역 이동의 버튼 패널 |
| `Input.cs` | 입력 소유권, 단축키, Harmony 입력 훅 |
| `KitText.cs`, `src/i18n/` | 게임 언어를 읽어 DLL 내부의 번역을 선택합니다. 한국어 원문은 저장된 시나리오가 참조하므로 표시 단계에서 번역합니다. 빌드 시 키와 서식 인수를 검사합니다. |
| `Catalog.cs` | 콘솔, 게임 데이터 탭, 설정·모드 페이지, 자가 진단 |
| `Scenarios.cs` | 환경설정(`workspace.json`), `RunCommand`, 시나리오 기록·재생·비교 |
| `Sandbox.cs` | 쓰기 관문, 복제·체크포인트·복원 |
| `SandboxGuard.cs` | 복제본 사용 중의 Harmony 격리 훅 |
| `SandboxSnapshot.cs`, `SandboxFiles.cs` | 메모리의 세계를 디스크로 떠내기, 안전한 파일 복사 |
| `Content*.cs` | 아이템, 인물, 전투·주문, 제작 명령과 목록 |
| `World*.cs`, `TerrainArea.cs` | 지도, 지형, 이동, 날씨, 생활·거점, 이야기 명령 |
| `Render*.cs` | 장면 미리보기, A/B 촬영, 프레임 시간, 효과·소리. `RenderIndex.cs`는 자원 경로 정적 목록 |
| `Activities.cs` | 미니게임 |
| `Automation.cs` | 검사 하니스용 한 줄 명령(`Automate`) |

## 화면 구성

`OnGUI`(`Editor.cs`)의 순서입니다.

1. `PopupGuard` — 팝업 바깥 클릭을 먼저 처리
2. `ComputeLayout` — 툴바, 상태 줄, 세 도크, 가운데 게임 화면(`viewRect`)의 사각형 계산
3. `DrawSplitters` — 도크 경계. 도크의 컨트롤보다 먼저 이벤트를 받아야 해서 앞에 둡니다
4. 고정 도크 → 상단·상태 줄과 하단 오버레이 → 분리 창 순서로 그립니다. 포인터 입력은 눌렀던 창이 버튼을 놓을 때까지 받습니다.
5. `HandleScene` — 게임 화면 영역의 클릭을 지도 도구로
6. `DrawPopups`, 끌기 그림, 툴팁

선택 상태는 `Sel`(없음 / 페이지 / 에셋 / 개체 / 칸) 하나이고, 인스펙터 탭이 그것을 그립니다. 기본 위치는 왼쪽 도구 옆의 둘째 칸입니다. 두 칸의 폭과 분할 방향은 작업공간에 저장됩니다. 기존 작업공간의 활성 탭 키 `Upper`, `Lower`는 각각 첫째·둘째 칸에 대응합니다. 폭이 필요한 페이지(시나리오, 게임 데이터, 화면 비교, 프레임 시간)는 `Section.Wide`로 표시해 초기 배치는 하단에 둡니다. `Go`와 `Select`는 `ShowPanel`로 사용자가 도킹한 위치에서 해당 탭을 활성화합니다.

명령이 쓰는 "현재 대상"은 `TargetPoint`와 `TargetCard`입니다. 지도에서 개체나 칸을 선택하면 갱신되고, 움직이는 인물을 선택 중이면 매 프레임 따라갑니다(`SceneTick`).

## 입력 소유권

Esc는 `AM_BaseGameMode`에서 `HotItemContext.Show("system", …)`를 호출합니다. `UIContextMenuManager.Create`의 반환값이 시스템 메뉴일 때 최상위에 Elin Kit를 추가합니다. 입력 설정은 `ContentConfigInput.OnInstantiate`가 기본 목록을 만든 다음 메뉴 목록에 전용 행을 붙입니다. 이 행과 모드 설정은 같은 `Dialog.Keymap`과 BepInEx 설정을 사용합니다.

`Input.cs`의 `TickInput`이 프레임마다 정합니다.

| 상황 | 상태 | 게임이 받는 것 |
|---|---|---|
| 포인터가 도크·팝업 위, 글자 입력 중, 끌기 중 | `capFull` | 없음 (`EInput.Consume`, UI·조작 갱신 차단) |
| 포인터가 게임 화면 위, 도구가 선택·배치·칠하기·지우기 | `capMouse` | 키보드, 가운데 버튼, 휠. 좌·우 클릭은 도구가 받음 |
| 포인터가 게임 자체 창(가방 등) 위 | `gameUi` | 전부 |
| 도구가 조작(통과) | 둘 다 꺼짐 | 전부 |

게임 창 판정은 uGUI 레이캐스트로 맨 위 대상의 레이어가 5(UI)인지 봅니다(`GameUiUnder`). 한글 조합(IME)은 도구의 글자 입력 칸에 포커스가 있을 때만 켭니다.

## 세이브 보호

- `CanWrite`: 복제본이 확인됐거나, 사용자가 이번 세션에 원본 수정을 허용했을 때만 참.
- `RequestWrite`: 안 되면 실행하지 않고 선택 창(`OpenWriteGate`)을 띄웁니다. 막힌 작업은 기억하지 않습니다. 세계가 바뀌면 그 작업이 붙잡고 있던 개체·좌표가 무효이기 때문입니다.
- 복제(`CreateSandbox`): 메모리의 세계를 새 폴더에 떠내고(`SandboxSnapshot.Capture`) 검증한 뒤 `elinlab_<guid>` 슬롯으로 공개하고 그 슬롯을 엽니다. 최초 상태와 현재 체크포인트를 `ElinDevTools/sandboxes/<id>` 아래에 따로 둡니다.
- 복제본을 쓰는 동안 `SandboxGuard`가 저장 경로·임시 경로를 복제 슬롯으로 고정하고, 다른 슬롯 삭제, 클라우드 준비, 환경설정 저장, Steam 도전과제, 온라인 게시를 막습니다.
- 훅 설치가 하나라도 실패하면 격리 전체를 끄고 `InstallError`를 세웁니다. 이때 복제는 거절됩니다.

## 데이터 파일

사용자 데이터 폴더(`%USERPROFILE%\AppData\LocalLow\Lafrontier\Elin\ElinDevTools`) 아래:

- `workspace.json` — 도크 크기, 배율, 접힘 상태, 즐겨찾기, 최근 에셋, 저장된 시나리오 (`Preferences` 클래스)
- `run-*.json` — 시나리오 실행 보고서
- `captures/`, `performance/` — A/B 촬영, 프레임 CSV
- `sandboxes/` — 복제본 등록 정보와 체크포인트

단축키 선호값은 `<게임>\BepInEx\config\local.elin.devtools.cfg`.

## 새 기능을 넣을 때

1. 해당 `Content*.cs`나 `World*.cs`에 `Cmd`로 명령을 등록합니다. 고를 값이 있으면 `Catalog`도.
2. 이것만으로 도구 트리의 페이지에 폼이 생기고, 검색·즐겨찾기·시나리오에 들어갑니다.
3. 자주 쓰는 기능이면 폼에 그치지 말고 클릭 한 번으로 닿게 합니다: 인스펙터의 버튼(`ButtonRow` + `Do`), 지도 우클릭 메뉴(`OpenSceneMenu`), 페이지 위쪽의 버튼 패널(`Quick.cs`), 브라우저의 새 종류(`Browser.cs`의 `assetKinds`와 `LoadKind`).
4. 게임 코드에 이름으로 연결했다면 `scripts/touchpoints.json`에 추가합니다.
5. 검사 하니스에서 필요하면 `Automation.cs`에 동사를 추가합니다.
