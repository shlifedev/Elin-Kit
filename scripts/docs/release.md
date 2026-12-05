# 설치·배포·버전

## 이 PC에 설치

```powershell
pwsh scripts/Build.ps1 -Install
```

`scripts/out/ElinDevTools.dll`과 `package/`의 파일을 `<게임>\Package\ElinDevTools`에 복사합니다.

- **게임이 켜져 있으면** DLL이 메모리에 매핑돼 덮어쓸 수 없습니다. `Install.ps1`은 쓰이던 DLL을 `%LOCALAPPDATA%\ElinDevTools\backup\ElinDevTools-loaded-<시각>.dll`로 옮기고 새 DLL을 넣습니다. 실행 중인 게임은 옛 것을 계속 쓰고, **게임을 다시 켜야** 새 빌드가 적용됩니다.
- `reserved-keys.txt`는 이 PC에서 다른 용도로 쓰는 키 목록입니다. 이미 있으면 덮어쓰지 않습니다.
- 설치가 됐는지는 게임 로그 `<게임>\BepInEx\LogOutput.log`에서 확인합니다.

```
[Info   :   BepInEx] Loading [Elin Kit 2.0.0]
[Info   :  Elin Kit] READY  pages=38  commands=148  catalogs=48  built-for=EA 23.362 Patch 1
[Info   :  Elin Kit] 실제 단축키  BackQuote
```

게임은 Steam으로 켭니다(`steam://rungameid/2135150`). 이 PC의 Steam 실행 옵션에는 `-dev`가 있어 F키를 게임의 디버그 입력이 쓰고, 그래서 단축키가 백틱으로 잡힙니다.

## 배포 폴더 만들기

저장소 루트에서 실행합니다.

```powershell
pwsh scripts/Pack.ps1
```

현재 소스를 빌드하고 게임 API 호환 검사를 통과하면 다음 두 결과물이 생깁니다.

| 용도 | 경로 |
|---|---|
| 창작마당 콘텐츠 폴더 | `dist/ElinDevTools/` |
| 수동 설치용 ZIP | `scripts/out/ElinDevTools-<패키지 버전>-for-<게임 버전>.zip` |

콘텐츠 폴더에는 `ElinDevTools.dll`, `package.xml`, `preview.jpg`, `USAGE.md`, `flag-icons-LICENSE.txt`가 들어갑니다. 번역과 국기는 DLL에 내장합니다. 배포 파일을 추가할 때는 `package/`의 원본과 `scripts/Pack.ps1`의 파일 목록을 함께 수정합니다. 기존 검증본을 다시 패키징하려면 `-Dll <경로>`로 DLL을 지정합니다. 수동 설치 시 ZIP을 풀어 나온 `ElinDevTools` 폴더를 게임의 `Package/`에 넣습니다.

## Steam 창작마당에 올리기

향후 업로드 자동화는 패키징 명령이 성공하면 `dist/ElinDevTools/`를 콘텐츠 경로로, 그 안의 `preview.jpg`를 미리보기로 사용합니다. 빌드, 설치, 패키징 명령은 로컬 파일만 준비합니다.

게임 내 업로더로 올릴 때는 완성한 패키지를 게임의 `Package/`에 배치한 뒤 타이틀의 모드 목록에서 해당 모드의 **공개(Publish)** 를 선택합니다. 업로더는 모드 폴더 전체를 사용하므로 설치본에 개인 설정 파일이 섞여 있는지 확인합니다. 현재 패키지 ID는 `ElinKit`이며, 같은 계정에서 같은 ID로 다시 공개하면 기존 항목이 갱신됩니다. 처음 게시하기 전에 `package/package.xml`의 제목, 작성자, 설명과 공개 범위를 확인합니다.

## 버전 표기

엘린은 패키지의 `<version>`을 대상 게임 버전으로 읽습니다. EA 23.362 Patch 1용 패키지에는 `0.23.362`를 씁니다. 격리 플레이어에서 `0.1.0`은 오래된 게임용 모드로 분류되어 로딩을 건너뛰었습니다.

- `src/Lab.cs`의 `[BepInPlugin("local.elin.devtools", "Elin Kit", "2.0.0")]`
- `package/package.xml`의 `<version>`은 대응하는 게임 버전이 바뀔 때 갱신합니다.

플러그인 버전은 다음 기준으로 올립니다.

| 바뀐 것 | 예 |
|---|---|
| 게임 버전 대응, 버그 수정 | 2.0.0 → 2.0.1 |
| 기능·화면 추가 | 2.0.1 → 2.1.0 |
| 화면이나 명령 체계를 갈아엎음 | 2.x → 3.0.0 |

빌드가 어느 게임 버전 기준인지는 `Build.ps1`이 `scripts/out/BuildInfo.g.cs`로 넣어 줍니다(게임 버전 문자열, `Elin.dll` MVID, 빌드 시각). 손으로 적지 않습니다. 게임 안에서는 **설정·모드 → 게임 버전과 자가 진단**에 보입니다.

## 릴리스 전에

1. `pwsh scripts/Build.ps1` — 경고 없음
2. `pwsh scripts/ApiCheck.ps1` — 문제 없음
3. `pwsh scripts/qa/Verify.ps1` — PASS
4. `pwsh scripts/qa/UiShots.ps1 -Script scripts/qa/scenarios/update-smoke.txt -Keep` — 자가 진단 문제 없음, 캡처 확인
5. `package/USAGE.md`가 지금 동작과 맞는지, `scripts/docs/VERIFICATION.md`에 이번에 무엇을 돌렸는지
6. 화면이 바뀌었으면 `scripts/docs/preview.png` 교체(캡처 중 대표 한 장)
7. 설치 후 실제 게임에서 `scripts/docs/game-update.md` 7단계의 체크리스트

## 되돌리기

- 1.0.0(입력 폼 화면) DLL: `%LOCALAPPDATA%\ElinDevTools\backup\ElinDevTools-1.0.0.dll`
- 설치 때 옮겨진 DLL들: 같은 폴더의 `ElinDevTools-loaded-*.dll`, `ElinDevTools-2.0.0-loaded-*.dll`
- 모드 제거: `<게임>\Package\ElinDevTools` 폴더 삭제. 실험 복제본 세이브(`[실험]` 슬롯)와 `ElinDevTools/sandboxes`는 사용자 데이터 폴더에 따로 남습니다.
