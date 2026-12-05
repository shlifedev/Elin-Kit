# 게임 버전이 올랐을 때 대응 절차

엘린이 업데이트되면 이 모드는 **다시 맞춰 봐야** 합니다. 게임 내부 함수를 직접 부르고, 이름으로 훅을 걸고, 게임 데이터의 ID와 자원 경로를 가정하기 때문입니다. 이 문서는 무엇이 깨질 수 있는지, 어떤 순서로 확인하고 고치는지를 적습니다.

## 지금 기준

| 항목 | 값 |
|---|---|
| 게임 버전 | EA 23.362 Patch 1 (`0.23.362.1`), Stable 채널, 빌드 2026-11-24 |
| `Elin.dll` MVID | `90a8fd2e-1e26-4d8b-87bf-f2a0a7c9711d` |
| Unity | 2021.3.45f2 |
| 모드 로더 | BepInEx 6.0.0-pre.1, Harmony 2.10.0 (게임 폴더의 `BepInEx/core`) |
| 모드 버전 | 2.0.0 |
| 마지막 확인 | 2026-12-04, 아래 4~5단계 전부 통과 |
| 빌드 도구 | PowerShell 7.7, .NET SDK 11.0.100, ilspycmd 9.1.0 |

게임 버전은 게임 폴더의 `version.json`에 있습니다. MVID는 `Elin.dll`이 빌드될 때마다 바뀌는 고유값입니다. 버전 숫자가 같아 보여도 MVID가 다르면 다른 빌드입니다.

## 업데이트를 알아채는 방법

- **게임 안**: 모드는 컴파일할 때의 MVID를 품고 있습니다. 실행 중인 게임의 MVID가 다르면 시작 화면과 콘솔에 "다른 빌드라서 일부 기능이 동작하지 않을 수 있습니다" 경고가 뜹니다(`src/Lab.cs`의 `CheckGameBuild`).
- **게임 밖**: `pwsh scripts/ApiCheck.ps1` 첫 줄에 지금 설치된 게임 버전과 MVID가 나옵니다. 위 표와 다르면 업데이트된 것입니다.

경고가 떴다고 반드시 깨진 것은 아닙니다. 아래 절차로 실제로 깨진 곳을 찾습니다.

## 무엇이 깨질 수 있나

| 종류 | 규모 | 깨지면 드러나는 방식 | 찾는 도구 |
|---|---|---|---|
| A. 컴파일 참조 | 게임·엔진 멤버 2,398개 | 빌드 오류. 이전 DLL은 해당 기능 실행 시 `MissingMethodException` | `scripts/ApiCheck.ps1`, 빌드 |
| B. 이름 기반 연결 | 35개 (`scripts/touchpoints.json`) | 컴파일은 되는데 실행 중 훅이 안 걸림 | `scripts/ApiCheck.ps1`, 자가 진단 |
| C. 데이터 가정 | ID·태그 몇 가지 | 엉뚱한 항목이 보이거나 명령이 거절됨 | 자가 진단, `scripts/qa/Verify.ps1` |
| D. 자원 경로·셰이더 속성 | 경로 5개, 속성 14개, 정적 목록 1개 | 그림·소리·미리보기가 비거나 무시됨 | 자가 진단, 화면 캡처 |
| E. 세이브 구조 | 저장·불러오기 전체 | 복제·복원 실패. **가장 위험** | `scripts/qa/Verify.ps1` |
| F. 엔진·로더 | Unity, BepInEx, Harmony | 모드가 아예 안 뜨거나 화면이 깨짐 | 게임 로그 |

### A. 컴파일 참조

`ThingGen.Create`, `Chara.SetLv`, `EClass._map.SetFloor`처럼 소스가 직접 부르는 게임 함수입니다. 시그니처가 바뀌면 빌드가 실패하므로 놓칠 수 없습니다. 주의할 것은 **시그니처는 같은데 의미가 바뀐 경우**입니다(예: 매개변수의 기본값, 반환값의 뜻). 이것은 도구가 못 잡으므로 5단계 검사와 실게임 확인으로 봅니다.

### B. 이름 기반 연결 (`scripts/touchpoints.json`)

Harmony 패치 대상과 리플렉션 이름입니다. 문자열이라 컴파일러가 모릅니다.

- **입력 훅 7개** (`src/Input.cs`): `ActionMode.UpdateInput`, `UI.UpdateInput`, `BaseTileSelector.OnUpdate`, `CoreDebug.UpdateAlways`, `WidgetCodex.Update`, `StandaloneInputModule.Process`, `EInput.Update`. 하나가 실패해도 모드는 로드되고, 실패 목록이 로그와 자가 진단에 남습니다. `EInput.Update`가 빠지면 도크를 클릭할 때 게임도 같이 반응합니다.
- **세이브 격리 훅 21개** (`src/SandboxGuard.cs`): `Game.Load/Kill/Save`, `GameIO.LoadGame/DeleteGame/MakeBackup/…`, `Steam.*Achievement`, `Net.Send*` 등. **하나라도 실패하면 전부 해제하고 `InstallError`를 세웁니다.** 그러면 복제본을 만들 수 없고, 변경 작업은 사용자가 원본 수정을 직접 허용해야만 실행됩니다. 조용히 원본을 건드리는 일은 없습니다.
- **매개변수 이름**: Harmony는 패치 인수를 이름으로 묶습니다. `Game.Load(id, cloud)`, `GameIO.LoadGame(id, root, cloud)`, `GameIO.MakeBackup(index)`의 매개변수 이름이 바뀌면 훅이 실패합니다. `scripts/touchpoints.json`의 `params`가 이것을 검사합니다.
- **오버로드**: 대상은 이름만으로 찾습니다. 같은 이름의 메서드가 하나 더 생기면 모호해집니다. `unique: true`가 이것을 검사합니다. 생기면 소스에서 매개변수 형식을 지정해 고르세요(`AccessTools.Method(type, name, new[]{typeof(...)})`).
- **리플렉션**: 게임 데이터 탭은 `SourceManager`의 모든 필드에서 `rows` 필드를 찾습니다.

### C. 데이터 가정

| 가정 | 위치 | 어긋나면 |
|---|---|---|
| 주요 능력치 ID는 70~79 (근력~매력, 운, 속도) | `src/Inspector.cs` `DrawCharaInspector` | 인스펙터의 능력치 구분이 틀어짐 |
| 피해 속성은 `SKILL.eleFire`~`SKILL.eleCat` 범위 | `src/ContentCombat.cs` `CtDamageType` | 피해 속성 목록이 비거나 넘침 |
| 굴착 도구는 요소 230, 낚싯대는 요소 245 보유 | `src/World.cs`, `src/WorldLife.cs` | 도구가 있어도 거절 |
| 태도 값 1/3/5/8 = 적대/중립/우호/동맹, 축복 -2~1 | `src/Content.cs`, `src/SceneTools.cs` | 태도·축복 버튼이 다른 값을 넣음 |
| 지역 ID `somewhere`, `dungeon_water`, 태그 `random`/`debug` | `src/World.cs` | 이동 거절, 네피아 종류 목록 오류 |
| 주문·기술은 `group`이 `ABILITY`/`SPELL`, 특성은 `category == "feat"` | `src/Content.cs` | 주문·특성 목록이 비거나 넘침 |
| 아이템 `torch`, `log`, `workbench`, 인물 `putty` 존재 | 예제 시나리오, `scripts/qa/` | 예제와 검사가 실패(모드 기능은 정상) |
| 재질 색 묶음: 채널당 6비트, 104025가 무색 | `src/UiIcons.cs` `TintOf` | 아이템 그림 색이 이상함 |
| 칸 강조: `passGuideFloor` 타일 7(선택), `HitResult` 값(호버) | `src/SceneTools.cs` `SceneTick` | 강조가 안 보이거나 다른 모양 |

### D. 자원 경로와 셰이더 속성

- **경로**: `Media/Graphics/Icon/Element/icon_elements`(상태·속성 아이콘), `Scene/Profile`, `Scene/Profile/Light`(장면 미리보기), `Media/Effect/General/`, `Media/Sound/`.
- **전역 셰이더 속성** (`src/RenderLab.cs`): `_SunColor`, `_FogColor`, `_SeaColor`, `_SkyColor`, `_SkyBGColor`, `_FowColor`, `_NightRate`, `_LightPower`, `_FogStrength`.
- **후처리 재질**: `_Brightness`, `_Saturation`, `_FogDensity`, 키워드 `VIGNETTE_ON`, `SHARPEN_ON`. 이름이 바뀌면 오류 없이 **조용히 무시**됩니다. 자가 진단이 앞의 두 속성을 확인합니다.
- **정적 목록** `src/RenderIndex.cs`: 소리 634개와 효과 경로를 0.23.362.1의 자산에서 뽑아 적어 둔 것입니다. Unity는 실행 중에 `Resources` 폴더의 경로를 열거할 수 없어서 이렇게 했습니다. 게임이 소리를 추가·삭제하면 목록이 어긋납니다. 실행 중 로드된 소리(`SoundManager.dictData`)와 모드 소리는 따로 합쳐지므로 **없는 경로를 고르면 재생이 거절될 뿐** 다른 영향은 없습니다. 이 목록을 다시 만드는 스크립트는 저장소에 없습니다. 필요하면 UnityPy나 AssetRipper로 `resources.assets`의 ResourceManager 컨테이너에서 `media/sound/…`, `media/effect/general/…` 경로를 뽑아 갈아 끼우세요. 자가 진단은 21개 표본만 확인합니다.

### E. 세이브 구조

복제본은 게임의 저장 함수를 그대로 써서 만듭니다(`src/SandboxSnapshot.cs`, `src/Sandbox.cs`).

- 지도마다 `Map.Save`를 부르고, 21개 레이어 파일(`blocks`, `floors`, `objs`, … `Layers` 배열)을 `IO.ReadLZ4`로 다시 읽어 크기를 검증합니다. **게임이 지도 레이어를 추가·삭제하면 이 배열을 고쳐야 합니다.** 디컴파일한 `Map.Save`와 비교하세요.
- `GameIO.WriteGame`으로 `game.txt`를 쓰고, 최상위에 `player`, `cards`, `spatials`, `world` 객체가 있는지 확인합니다(`CheckSandboxSave`).
- `GameIndex`의 `id`, `cloud`, `isBackup`, `madeBackup`, `factionName`을 고칩니다.
- 복제본 로드는 `Game.TryLoad` → `Game.Load` 경로입니다.

저장 형식이 바뀌었는데 이 코드가 옛 가정으로 돌면 복제본이 불완전하게 만들어질 수 있습니다. 그래서 복제 직후와 복원 직후에 검증을 넣어 두었고, `scripts/qa/Verify.ps1`이 복제 → 저장 → 재로드 → 지역 이동 → 체크포인트 복원을 실제로 돌립니다. **이 검사가 통과하기 전에는 새 게임 버전에서 복제 기능을 쓰지 마세요.**

### F. 엔진과 로더

- Unity가 바뀌면 `version.json`의 `unityVersion`이 달라집니다. 화면은 IMGUI로 그리므로 큰 영향은 드물지만, 글꼴·스킨 동작이 달라질 수 있어 화면 캡처로 확인합니다.
- BepInEx나 Harmony가 바뀌면 `[BepInPlugin]` 로드, `AccessTools`, 패치 방식이 달라질 수 있습니다. 게임 로그 `BepInEx/LogOutput.log`에서 `Loading [Elin Kit …]`과 `READY` 줄이 나오는지 먼저 봅니다.

## 대응 순서

게임을 **끄고** 진행합니다. 명령은 저장소 루트에서 PowerShell 7로 실행합니다.

### 1. 코드를 고치기 전에, 무엇이 깨졌는지 목록부터

```powershell
pwsh scripts/ApiCheck.ps1 -Dll "<게임 폴더>\Package\ElinDevTools\ElinDevTools.dll"
```

이전 버전에서 빌드한 DLL을 새 게임에 대조합니다. 사라지거나 바뀐 멤버와 그것을 쓰는 우리 메서드가 표로 나옵니다. "문제 없음"이면 A·B는 깨지지 않은 것이고, 3단계를 건너뛰어도 됩니다.

### 2. 새 버전을 디컴파일해서 바뀐 점을 본다

```powershell
pwsh scripts/Decompile.ps1
```

`%LOCALAPPDATA%\ElinDevTools\analysis-<새 버전>`에 생깁니다. 이전 버전 폴더(`analysis-0.23.362.1`)는 지우지 말고 비교에 씁니다.

- 어떤 어셈블리가 바뀌었는지: 두 폴더의 `assemblies.csv`에서 MVID 열을 비교합니다.
- 특정 클래스가 어떻게 바뀌었는지: `git diff --no-index <이전>/Elin/GameIO.cs <새>/Elin/GameIO.cs`
- 1단계 표에 나온 멤버의 새 시그니처와, **게임 자신이 그 함수를 어떻게 부르는지**를 확인합니다. 우리 호출을 게임의 호출 방식에 맞춥니다.
- E에 해당하는 `Map.Save`, `GameIO`, `Game.Load`는 표에 없어도 한 번 비교합니다.

디컴파일 결과는 참고용입니다. 저장소에 넣지 않습니다.

### 3. 빌드해서 컴파일 오류를 고친다

```powershell
pwsh scripts/Build.ps1
```

고칠 때의 원칙:

- 호출부만 고칩니다. 명령의 사용자 동작(인수, 결과 문구)은 유지합니다. 시나리오 파일과 검사가 명령 ID와 인수 순서에 기대고 있습니다.
- 게임에서 기능이 없어졌으면 그 명령을 지우고 `package/USAGE.md`와 `scripts/docs/VERIFICATION.md`에 적습니다. 흉내 내는 대체 구현을 만들지 않습니다.
- Harmony 대상이나 리플렉션 이름을 바꿨으면 `scripts/touchpoints.json`도 같이 고칩니다.

### 4. 이름 기반 연결을 다시 확인한다

```powershell
pwsh scripts/ApiCheck.ps1
```

"문제 없음"이 나올 때까지 3단계와 반복합니다.

### 5. 격리된 플레이어에서 검사한다

```powershell
pwsh scripts/qa/Verify.ps1                                              # 명령 계층과 세이브 격리. 마지막 줄 PASS
pwsh scripts/qa/UiShots.ps1 -Script scripts/qa/scenarios/update-smoke.txt -Keep   # 자가 진단 + 대표 화면 6장
pwsh scripts/qa/UiShots.ps1 -Script scripts/qa/scenarios/screens.txt -Keep        # 전체 화면 25장
```

- `Verify.ps1`이 실패하면 E를 의심합니다. 출력의 마지막 단계와 검사 폴더의 `player.log`, `load-error.log`를 봅니다.
- `update-smoke`의 `ui.log`에서 `do|lab.selftest` 결과가 **`문제 없음`**이어야 합니다. `[문제]` 줄은 위 B~D의 어느 항목인지 그대로 알려 줍니다.
- 캡처를 직접 열어 봅니다. 볼 것: 아이콘 글꼴, 아이템·인물·바닥 그림, 인스펙터 줄 정렬, 한글 깨짐.
- 검사 플레이어는 실제 세이브의 **사본**을 엽니다. 자세한 내용과 한계는 `scripts/docs/qa.md`.

치트 탭은 `pwsh scripts/qa/UiShots.ps1 -Script scripts/qa/scenarios/cheats.txt`로 확인합니다. 업데이트 후에는 `Cheats.cs`의 들판 인스턴스 생성·재로드·출발 위치 복귀, 흙바닥 ID 40, `World.cs`의 벽 두 축과 모서리 방향을 특히 확인하세요. 컴파일 호환 검사는 이런 게임 동작의 변화를 감지하지 못합니다.

### 6. 버전 표기를 고친다

- 이 문서의 "지금 기준" 표와 맨 아래 이력 표
- `package/USAGE.md` 첫 문단의 게임 버전
- `scripts/docs/VERIFICATION.md`에 새 절(무엇을 돌렸고 무엇을 못 봤는지)
- `package/package.xml`의 패키지 버전과 `src/Lab.cs`의 플러그인 버전을 확인하고 이번 릴리스에 맞게 갱신합니다.

### 7. 설치하고 실제 게임에서 확인한다

```powershell
pwsh scripts/Build.ps1 -Install
```

격리 검사는 실제 포인터 위치를 만들어 넣지 못합니다. 아래는 사람이 직접 봐야 합니다.

1. 게임 로그에 `Loading [Elin Kit …]`, `READY  pages=…`가 있고 시작 화면에 버전 경고가 **없다**.
2. **설정·모드 → 자가 진단 실행** → `문제 없음`.
3. 지도 위에 마우스를 올리면 칸이 강조되고, 클릭하면 그 칸의 인물·물건이 인스펙터에 뜬다.
4. 에셋에서 아이템을 더블클릭하면 가방에 들어가고, 지도로 끌어다 놓으면 그 칸에 놓인다.
5. 도크 위를 클릭·스크롤할 때 게임 캐릭터가 움직이거나 화면이 확대되지 않는다.
6. 가방 같은 게임 창 위를 클릭하면 게임이 받는다.
7. 검색창에 한글이 입력된다.
8. 복제본에서 체크포인트 저장 → 아무 변경 → 체크포인트 복원이 된다.

### 8. 배포본이 있으면 다시 만든다

```powershell
pwsh scripts/Pack.ps1
```

`scripts/out/ElinDevTools-<패키지 버전>-for-<게임 버전>.zip`이 생깁니다. 받는 사람의 게임 버전이 다르면 경고가 뜬다는 점을 함께 알립니다.

## 증상으로 찾아가기

| 증상 | 먼저 볼 곳 |
|---|---|
| 모드가 목록에 없거나 백틱이 안 먹음 | `BepInEx/LogOutput.log`에서 `Elin Kit`. `READY`가 없으면 `Awake` 예외(대개 A). 키는 `실제 단축키` 줄 |
| 열리는데 화면이 비거나 한 번 뜨고 멈춤 | 같은 로그의 `[Error : Elin Kit]`. `OnGUI` 예외는 한 번만 기록됨(`src/Editor.cs`) |
| 도크를 눌렀는데 캐릭터가 걸어감 | 자가 진단의 입력 연결. `EInput.Update`, `ActionMode.UpdateInput` (B) |
| 게임 창 클릭이 안 먹거나, 지도 클릭이 전부 게임으로 감 | `src/Input.cs` `GameUiUnder` — 게임 UI 레이어 번호 5 가정 |
| 변경 작업이 전부 "원본 보호 중" | 정상 동작일 수 있음. 복제 버튼이 꺼져 있으면 `SandboxGuard.InstallError` (B) |
| 복제는 되는데 불러오면 오류 | E. `Layers` 배열과 `Map.Save`, `CheckSandboxSave`의 최상위 키 |
| 그림 대신 빈 칸·기본 아이콘 | `src/UiIcons.cs` `RowThumb` — `RenderRow.GetSprite`, 아이콘 시트 경로 (D) |
| 아이템 색이 전부 어둡거나 이상함 | `TintOf`의 색 묶음 가정 (C) |
| 장면 미리보기 슬라이더가 반응 없음 | 셰이더 속성 이름 (D) |
| 소리·효과 일부가 "찾을 수 없습니다" | `src/RenderIndex.cs` 목록이 낡음 (D). 기능 영향은 그 항목뿐 |
| 특정 명령만 예외 | 콘솔 탭에서 그 줄을 눌러 스택 확인 → 해당 `src/Content*.cs`, `src/World*.cs`의 명령 |

## Nightly 채널

`version.json`의 `channel`이 `Nightly`면 빌드가 자주 바뀝니다. 기준은 Stable에 둡니다. Nightly를 따라가야 하면 위 절차를 그대로 쓰되, 이력 표에 채널을 적고 Stable용 ZIP을 별도로 보관하세요.

## 이력

| 날짜 | 게임 버전 | 모드 버전 | 결과 | 메모 |
|---|---|---|---|---|
| 2026-12-04 | EA 23.362 Patch 1 (0.23.362.1) | 2.0.0 | ApiCheck 문제 없음(참조 2,398 + 연결 35), Verify PASS(verified·interface), 자가 진단 문제 없음 | 이 절차와 도구를 만든 시점의 기준선. 실제 업데이트를 겪은 적은 아직 없음 |
