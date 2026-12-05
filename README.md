# Elin Kit — 엘린 인게임 개발도구

게임 중 **Esc → Elin Kit**로 여는 인게임 개발도구입니다. 화면은 엘린에서 선택한 언어를 따릅니다.

- **에셋 브라우저**: 아이템·인물·바닥·벽·오브젝트·주문·상태·효과·소리를 그림으로 고릅니다. 더블클릭하면 바로 만들고, 지도 클릭이나 끌어다 놓기로 배치합니다.
- **인스펙터**: 지도에서 클릭한 인물·물건·칸을 바로 편집합니다. 값은 막대 끌기, 라벨 끌기, 버튼, 그림 붙은 목록으로 바꿉니다.
- **지도 도구**: 선택, 배치, 칠하기, 지우기, 우클릭 빠른 메뉴.
- **세이브 보호**: 세이브를 바꾸는 작업은 복제본에서 하거나, 원본 수정을 직접 허용해야 실행됩니다. 체크포인트 저장·복원을 지원합니다.
- 도구 페이지 38개에서 제작, 전투, 날씨·시간, 거점, 퀘스트, 렌더링 미리보기 등 148개 작업을 실행하고 시나리오로 기록·재생합니다.

![미리보기](scripts/docs/preview.png)

## 지원 범위

| 항목 | 값 |
|---|---|
| 게임 | EA 23.362 Patch 1 (0.23.362.1) 기준 |
| 운영체제 | Windows (아이콘은 Segoe MDL2 Assets 글꼴. 없으면 글자 버튼으로 대체) |
| 언어 | 영어, 일본어, 중국어 간체·번체, 한국어, 독일어, 스페인어, 프랑스어, 브라질 포르투갈어, 러시아어, 튀르키예어, 베트남어 |
| 단축키 | 게임 설정 → 입력 → 메뉴 → Elin Kit에서 지정. Delete로 해제, Esc로 취소 |

다른 게임 버전에서는 일부 기능이 깨질 수 있고, 그때는 게임 안에 경고가 뜹니다. 대응 방법은 [`scripts/docs/game-update.md`](scripts/docs/game-update.md)에 있습니다.

## 설치해서 쓰기

`ElinDevTools` 폴더를 엘린 설치 폴더의 `Package` 안에 넣고 게임을 켭니다. 사용법은 [`package/USAGE.md`](package/USAGE.md).

## 개발

PowerShell 7과 .NET SDK가 필요합니다.

```powershell
pwsh scripts/Build.ps1 -Install     # 빌드해서 게임에 설치
pwsh scripts/ApiCheck.ps1           # 지금 게임과 맞는지 검사
pwsh scripts/qa/Verify.ps1                # 격리 플레이어에서 통합 검사
pwsh scripts/Pack.ps1               # 새 빌드로 창작마당용 폴더와 수동 설치용 ZIP 생성
```

모드 코드와 내장 리소스는 `src/`, 배포할 원본 파일은 `package/`, 개발 도구와 문서는 `scripts/`에 있습니다. 창작마당 자동화에서 사용할 콘텐츠 폴더는 `dist/ElinDevTools/`입니다. 수동 설치용 ZIP은 `scripts/out/`에 생성됩니다. 개발 규칙은 [AGENTS.md](AGENTS.md)를 보세요.

| 문서 | 내용 |
|---|---|
| [`scripts/docs/game-update.md`](scripts/docs/game-update.md) | 게임 버전이 올랐을 때 대응 절차 |
| [`scripts/docs/architecture.md`](scripts/docs/architecture.md) | 소스 구조 |
| [`scripts/docs/ui-guidelines.md`](scripts/docs/ui-guidelines.md) | 화면 원칙과 위젯 |
| [`scripts/docs/qa.md`](scripts/docs/qa.md) | 검사 방법과 한계 |
| [`scripts/docs/release.md`](scripts/docs/release.md) | 설치·배포·버전 표기 |
| [`scripts/docs/VERIFICATION.md`](scripts/docs/VERIFICATION.md) | 버전별 검증 기록 |
