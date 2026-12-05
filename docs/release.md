# 설치·배포·버전

## 이 PC에 설치

```powershell
pwsh tools/Build.ps1 -Install
```

`out/ElinDevTools.dll`과 `package/`의 파일을 `<게임>\Package\ElinDevTools`에 복사합니다.

- **게임이 켜져 있으면** DLL이 메모리에 매핑돼 덮어쓸 수 없습니다. `Install.ps1`은 쓰이던 DLL을 `%LOCALAPPDATA%\ElinDevTools\backup\ElinDevTools-loaded-<시각>.dll`로 옮기고 새 DLL을 넣습니다. 실행 중인 게임은 옛 것을 계속 쓰고, **게임을 다시 켜야** 새 빌드가 적용됩니다.
- `reserved-keys.txt`는 이 PC에서 다른 용도로 쓰는 키 목록입니다. 이미 있으면 덮어쓰지 않습니다.
- 설치가 됐는지는 게임 로그 `<게임>\BepInEx\LogOutput.log`에서 확인합니다.

```
[Info   :   BepInEx] Loading [Elin Kit 2.0.0]
[Info   :  Elin Kit] READY  pages=38  commands=148  catalogs=48  built-for=EA 23.362 Patch 1
[Info   :  Elin Kit] 실제 단축키  BackQuote
```

게임은 Steam으로 켭니다(`steam://rungameid/2135150`). 이 PC의 Steam 실행 옵션에는 `-dev`가 있어 F키를 게임의 디버그 입력이 쓰고, 그래서 단축키가 백틱으로 잡힙니다.

## 다른 사람에게 주기

```powershell
pwsh tools/Pack.ps1
```

`dist/ElinDevTools/`와 `dist/ElinDevTools-<모드 버전>-for-<게임 버전>.zip`이 생깁니다. 받는 사람은 `ElinDevTools` 폴더를 자기 엘린 설치 폴더의 `Package` 안에 넣습니다.

- `reserved-keys.txt`는 넣지 않습니다. 받는 쪽에서 비어 있는 F키를 스스로 찾습니다.
- 함께 알릴 것: 기준 게임 버전, Windows 전용에 가깝다는 점, 게임 언어 자동 적용, 세이브를 바꾸는 도구라는 점.
- 게임 버전이 다르면 받는 사람의 게임 안에 경고가 뜹니다. 그 사람에게는 새 버전용 zip을 다시 줘야 합니다.

## Steam 창작마당에 올리기

아직 올린 적은 없습니다. 아래는 게임 코드(`Steam.CreateUserContent`, `LayerMod`, `BaseModPackage`)에서 확인한 동작입니다.

**올리는 방법.** 엘린은 게임 안에 업로더가 있습니다. 타이틀의 모드 목록에서 `Package` 폴더에 있는 로컬 모드를 누르면 메뉴에 **공개(Publish)** 가 나옵니다. 처음에는 이용 약관 동의 창이 뜨고, 제목·ID·작성자를 확인하는 창을 거쳐 올라갑니다. 오프라인이거나 체험판이면 메뉴가 나오지 않습니다.

**올라가는 것.** 모드 폴더 **전체**, `package.xml`의 `title`·`description`·`tags`·`visibility`, 그리고 폴더 안의 `preview.jpg`입니다. `id`는 창작마당 항목에 꼬리표로 저장됩니다. 같은 Steam 계정으로 같은 `id`를 다시 공개하면 새 항목이 아니라 **기존 항목이 갱신**됩니다.

**지금 상태에서 출시 전에 고쳐야 할 것**

| 항목 | 지금 | 고칠 방향 |
|---|---|---|
| 미리보기 | `preview.png`만 있음 | 업로더는 `preview.jpg`를 찾습니다. JPG로 따로 넣어야 합니다 |
| `<id>` | `local.elin.devtools` | 겹치지 않는 고유 ID로. 출시 뒤에 바꾸면 다른 항목이 되고 구독자의 설정 파일도 끊깁니다. `src/Lab.cs`의 BepInEx GUID, Harmony ID와 함께 정합니다 |
| `<author>` | `Local` | 실제 표시할 이름 |
| `<version>` | `2.0.0` | 엘린의 관례는 **대상 게임 버전**(예: `0.23.362`)입니다. 게임은 이 값이 자체 최소 모드 버전보다 낮으면 그 모드를 건너뜁니다("made for game …"). `2.0.0`은 항상 통과해 버려서 이 안전장치가 작동하지 않습니다. 모드 자체의 버전은 BepInEx 플러그인 버전과 설명문에 적습니다 |
| `<tags>`, `<visibility>` | 없음 | 태그는 쉼표로 구분. 공개 범위는 `Unlisted`, `FriendsOnly`, `Private`, 없으면 공개. 처음에는 `Unlisted`로 올려 다른 PC에서 구독해 보는 것을 권합니다 |
| 폴더 내용 | 창작마당에는 모드 폴더 전체가 올라감 | 로컬 키 설정 파일 `reserved-keys.txt`를 제외하고, 문서의 경로는 저장소나 게임 설치 폴더 기준으로 적습니다 |
| 설명 | 한 줄 | 기준 게임 버전, Windows 글꼴 의존, 게임 언어 자동 적용, 세이브를 바꾸는 도구라는 점과 원본 보호 방식을 적습니다 |

위 표의 `<version>` 관례 때문에, 아래 "버전 표기"의 "두 곳에 같은 값" 규칙은 창작마당에 올리는 시점부터 바뀝니다. 그때 이 문서와 `docs/game-update.md` 6단계를 함께 고치세요.

**올린 뒤.** 게임이 업데이트될 때마다 `docs/game-update.md` 절차로 다시 맞추고, 같은 `id`로 다시 공개해 갱신합니다. 엘린은 업데이트가 잦으므로 이 유지 비용이 출시의 실제 부담입니다.

**창작마당 없이 내기.** `tools/Pack.ps1`이 만든 zip을 GitHub 릴리스 같은 곳에 올리고 수동 설치를 안내하는 방법도 있습니다. 준비할 것이 적지만 자동 갱신이 없습니다.

## 버전 표기

모드 버전은 두 곳에 같은 값으로 적습니다.

- `src/Lab.cs`의 `[BepInPlugin("local.elin.devtools", "Elin Kit", "2.0.0")]`
- `package/package.xml`의 `<version>`

올리는 기준:

| 바뀐 것 | 예 |
|---|---|
| 게임 버전 대응, 버그 수정 | 2.0.0 → 2.0.1 |
| 기능·화면 추가 | 2.0.1 → 2.1.0 |
| 화면이나 명령 체계를 갈아엎음 | 2.x → 3.0.0 |

빌드가 어느 게임 버전 기준인지는 `Build.ps1`이 `out/BuildInfo.g.cs`로 넣어 줍니다(게임 버전 문자열, `Elin.dll` MVID, 빌드 시각). 손으로 적지 않습니다. 게임 안에서는 **설정·모드 → 게임 버전과 자가 진단**에 보입니다.

## 릴리스 전에

1. `pwsh tools/Build.ps1` — 경고 없음
2. `pwsh tools/ApiCheck.ps1` — 문제 없음
3. `pwsh qa/Verify.ps1` — PASS
4. `pwsh qa/UiShots.ps1 -Script qa/scripts/update-smoke.txt -Keep` — 자가 진단 문제 없음, 캡처 확인
5. `package/USAGE.md`가 지금 동작과 맞는지, `package/VERIFICATION.md`에 이번에 무엇을 돌렸는지
6. 화면이 바뀌었으면 `package/preview.png` 교체(캡처 중 대표 한 장)
7. 설치 후 실제 게임에서 `docs/game-update.md` 7단계의 체크리스트

## 되돌리기

- 1.0.0(입력 폼 화면) DLL: `%LOCALAPPDATA%\ElinDevTools\backup\ElinDevTools-1.0.0.dll`
- 설치 때 옮겨진 DLL들: 같은 폴더의 `ElinDevTools-loaded-*.dll`, `ElinDevTools-2.0.0-loaded-*.dll`
- 모드 제거: `<게임>\Package\ElinDevTools` 폴더 삭제. 실험 복제본 세이브(`[실험]` 슬롯)와 `ElinDevTools/sandboxes`는 사용자 데이터 폴더에 따로 남습니다.
