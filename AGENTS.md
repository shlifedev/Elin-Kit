# Elin Kit 개발 지침

엘린(Elin)용 다국어 인게임 개발도구 모드입니다. Unity 에디터처럼 생긴 화면에서 아이템·인물·지형을 만들고 편집하고, 세이브를 복제해 안전하게 실험합니다. 이 파일은 이 저장소에서 일하는 사람과 에이전트가 지켜야 할 규칙입니다. 세부 내용은 `scripts/docs/`에 있습니다.

| 문서 | 내용 |
|---|---|
| `scripts/docs/game-update.md` | **게임 버전이 올랐을 때 대응 절차.** 업데이트 뒤에는 이것부터 |
| `scripts/docs/architecture.md` | 소스 구조, 명령·목록·페이지, 입력 소유권, 세이브 보호 |
| `scripts/docs/ui-guidelines.md` | 화면을 만들 때의 원칙과 위젯 사용법 |
| `scripts/docs/qa.md` | 격리 플레이어 검사, 단계 파일 문법, 검사의 한계 |
| `scripts/docs/release.md` | 설치, 배포, 버전 표기 |

## 폴더

```
src/       모드 C# 소스와 DLL에 내장하는 번역·국기
package/   패키지 원본 (package.xml, preview.jpg, 사용법, 라이선스)
scripts/   빌드·설치·패키징 도구, qa/ 검사, docs/ 개발 문서, touchpoints.json
dist/      창작마당용 결과물 (ElinDevTools/ 폴더, Git 제외)
work/      로컬 임시 작업물 (Git 제외)
```

로고 시안, 이미지 원본 후보, 일회성 변환 결과 같은 임시 작업물은 저장소 루트의 `work/` 아래에 작업별로 모읍니다(예: `work/workshop-logos/`). 빌드나 배포에 쓰기로 한 파일만 `src/assets/` 또는 `package/`에 옮겨 커밋합니다. 빌드·검사 스크립트는 `work/` 없이도 실행할 수 있어야 합니다.

게임 설치 폴더의 `DevTools.Source`는 이 저장소로 옮기기 전의 사본입니다. 고치지 마세요. 소스의 기준은 여기입니다.

## 자주 쓰는 명령

PowerShell 7과 .NET SDK가 필요합니다. 저장소 루트에서 실행합니다.

```powershell
pwsh scripts/Build.ps1              # src → scripts/out/ElinDevTools.dll
pwsh scripts/ApiCheck.ps1           # 빌드한 DLL이 지금 게임과 맞는지
pwsh scripts/qa/Verify.ps1                # 명령 계층 + 세이브 격리 통합 검사 (PASS로 끝나야 함)
pwsh scripts/qa/UiShots.ps1 -Script scripts/qa/scenarios/update-smoke.txt -Keep   # 자가 진단 + 화면 캡처
pwsh scripts/Build.ps1 -Install     # 빌드 후 게임의 Package/ElinDevTools에 설치
pwsh scripts/Pack.ps1               # 새 빌드 → dist/ElinDevTools/ 및 scripts/out/의 수동 설치용 ZIP
```

게임 위치는 Steam 라이브러리에서 자동으로 찾습니다. 못 찾으면 `-GameRoot`, 환경 변수 `ELIN_ROOT`, 또는 루트의 `elin.local.json`(`{"gameRoot":"..."}`)으로 지정합니다.

## 반드시 지킬 것

### 영어 기본 원칙

- 저장소 안의 **폴더·파일 이름은 영어**로 짓습니다. 한글·일본어 같은 비ASCII 문자를 경로에 넣지 않습니다. `package/`처럼 모드와 함께 배포되는 파일도 마찬가지입니다.
- 코드 식별자(클래스·메서드·변수), 명령 ID, 단계 파일·스크립트 이름, 설정 키, git 브랜치 이름도 영어로 씁니다. 커밋 메시지와 코드 주석도 영어가 기본입니다.
- 예외: 사용자에게 보이는 문자열(화면 글자, 명령 결과, 오류 메시지)과 `src/i18n/`의 번역 키는 지금처럼 한국어 원문이 기준입니다. 개발 문서(`scripts/docs/`, 이 파일)와 `package/`의 안내 문서 본문도 한국어로 둡니다.
- 이름을 바꾸면 그 이름을 가리키는 문서·스크립트를 같이 고칩니다(`grep`으로 확인).

### 세이브 안전

- 사용자의 세이브를 직접 열거나 고치는 검사를 만들지 않습니다. 검사는 `scripts/qa/`의 격리 플레이어(세이브 **사본**, 경로 재지정)에서만 합니다.
- 세이브를 바꾸는 명령은 `Cmd(..., writes: true, ...)`로 등록합니다. 그래야 원본 보호 관문(`RequestWrite`)을 지납니다. 관문을 우회하는 경로를 만들지 않습니다. 인스펙터나 지도 도구에서 무언가를 바꿀 때도 게임 API를 직접 부르지 말고 `Do("명령.id", 인수…)`로 등록된 명령을 실행합니다.
- `src/Sandbox*.cs`를 고쳤으면 `scripts/qa/Verify.ps1`이 통과해야 합니다.
- QA 폴더(`%LOCALAPPDATA%\ElinDevTools\qa-*`, `ui-*`)에는 게임 설치 폴더로 가는 정션이 걸립니다. 스크립트가 끝나면서 떼어 내지만, 중간에 죽은 실행은 남아 있을 수 있습니다. **정션이 남았는지 확인하지 않고 재귀 삭제하지 마세요.** `scripts/qa/QaCommon.ps1`의 `Clear-QaRun`을 쓰면 확인 후 지웁니다.

### 게임 코드와의 연결

- Harmony 패치 대상이나 리플렉션 이름을 추가·변경하면 `scripts/touchpoints.json`도 같이 고칩니다.
- 훅이 실패해도 모드는 떠야 합니다. 입력 훅은 `PatchInput`, 세이브 훅은 `SandboxGuard.Hook`을 거쳐 실패가 기록되게 합니다. `harmony.Patch(AccessTools.Method(...))`를 맨몸으로 부르지 않습니다.
- 디컴파일 결과(`%LOCALAPPDATA%\ElinDevTools\analysis-*`)는 참고용입니다. 저장소에 복사하지 않습니다.
- 게임 폴더에 쓰는 것은 `scripts/Install.ps1`뿐입니다. 게임이 켜져 있으면 DLL이 잠겨 있으니 스크립트가 처리하게 두세요.

### 화면

- **ID나 값을 타이핑하게 만들지 않습니다.** 그림 격자, 그림 붙은 드롭다운, 슬라이더, 라벨 끌기, 세그먼트 버튼, 지도 클릭으로 고르게 합니다. 글자 입력은 검색창과 이름 짓기에만 씁니다. 사용자가 1.0의 입력 폼을 명확히 거부했습니다.
- 줄 높이 20, 글자 12 기준의 조밀한 Unity 다크 톤을 유지합니다. 모든 치수는 `S()`로 감쌉니다(배율).
- 새 화면은 `scripts/docs/ui-guidelines.md`의 위젯으로 만듭니다. `GUILayout.TextField`로 숫자를 받는 식의 화면은 퇴행입니다.

### 명령

- 명령 ID와 인수 순서는 바꾸지 않습니다. 저장된 시나리오와 `scripts/qa/Steps`, 인스펙터가 그것에 기대고 있습니다. 인수가 더 필요하면 새 ID로 명령을 추가합니다.
- 명령의 결과 문자열은 사람이 읽는 한국어 한 줄~몇 줄로 돌려주고, 잘못된 입력은 한국어 메시지의 예외로 거절합니다.

## 작업을 마칠 때

1. `pwsh scripts/Build.ps1` — 경고 없이 빌드.
2. `pwsh scripts/ApiCheck.ps1` — 문제 없음.
3. 명령이나 세이브 코드를 건드렸으면 `pwsh scripts/qa/Verify.ps1` — PASS.
4. 화면을 건드렸으면 `scripts/qa/UiShots.ps1`로 해당 화면을 찍어 **직접 열어 봅니다.** IMGUI는 그려 보기 전에는 맞는지 알 수 없습니다.
5. 사용자에게 보이는 동작이 바뀌었으면 `package/USAGE.md`를 고칩니다.
6. 보고할 때는 **직접 돌려 본 것과 못 본 것을 구분**합니다. 격리 플레이어는 실제 포인터 위치를 만들지 못하므로, 호버·지도 클릭 판정·끌어다 놓기·한글 입력은 "실게임에서 확인 필요"로 남깁니다.

사용자는 다듬어지지 않은 빌드라도 일찍 받아 직접 눌러 보는 쪽을 선호합니다. 컴파일되고 통합 검사가 통과하면 설치해 주고, 무엇이 미확인인지 말한 뒤 검증을 이어 가세요.
