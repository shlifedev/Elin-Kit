# 화면 지침

## 원칙

1. **타이핑시키지 않는다.** 아이템 ID, 수량, `pc`/`ground` 같은 키워드를 글자로 받는 화면은 만들지 않습니다. 고르게 하거나, 끌게 하거나, 지도에서 찍게 합니다. 글자 입력은 검색창과 이름(시나리오 이름 등)에만 씁니다.
2. **그림이 먼저.** 게임 스프라이트가 있는 것(아이템, 인물, 타일, 주문, 상태)은 그림으로 보여 주고 ID는 툴팁과 보조 글자로 둡니다.
3. **조밀하게.** 줄 높이 20, 글자 12, 여백 최소. Unity 에디터의 다크 테마 색을 씁니다(`Ui.cs`의 `k*` 색상).
4. **한 번의 클릭.** 자주 하는 일은 더블클릭, 우클릭 메뉴, 인스펙터 버튼으로 바로 됩니다. 폼을 펼쳐 실행을 누르는 길은 드문 작업용입니다.
5. **게임이 계속 보인다.** 가운데는 게임 화면입니다. 전체를 덮는 창을 만들지 않습니다. 확인이 꼭 필요할 때만 `OpenDialog`.
6. **안 되는 이유를 말한다.** 비활성 버튼에는 툴팁으로, 거절된 작업에는 상태 줄과 콘솔로 한국어 이유를 보여 줍니다.

## 치수와 그리기

- 모든 픽셀 값은 `S(값)`으로 감쌉니다. 배율(100~200%)을 GUI 행렬이 아니라 치수에 구워 넣어 글자가 선명합니다.
- `Fill`, `Outline`, `Image`, `Glyph`, `Text`는 Repaint에서만 그립니다. 직접 `GUI.DrawTexture`를 부를 때는 `Painting`을 확인하세요.
- 글자가 칸을 넘치지 않게 `Fit(text, style, width)`로 말줄임합니다.
- 긴 목록은 `VirtualList`로 보이는 줄만 그립니다. 수천 개 항목을 `GUILayout`으로 늘어놓지 않습니다.
- 클릭은 `Pressed(rect)`(누르는 순간) 또는 `GUI.Button`으로 받습니다. `Pressed`는 글자 입력 포커스도 풀어 줍니다. 포인터가 위에 있는지는 `Over(rect)`로 봅니다(팝업에 가려진 곳은 거짓).

## 인스펙터 줄 위젯 (`UiFields.cs`)

`GUILayout` 세로 흐름 안에서 한 줄씩 씁니다. 왼쪽이 라벨, 오른쪽이 컨트롤입니다.

| 위젯 | 쓰임 |
|---|---|
| `Fold(key, title, icon, open, right, badge)` | 접이식 구역 머리. 접힘 상태는 `key`로 저장 |
| `IntRow(label, value, min, max, tip, quick)` | 정수. 라벨 끌기(Shift ×10), 직접 입력, −/+, 빠른 값 버튼 |
| `FloatRow(label, value, min, max, format, tip, reset)` | 슬라이더 + 숫자. 우클릭으로 `reset` 값 복원 |
| `ToggleRow(label, value, tip)` | 체크 상자 |
| `SegmentRow(label, index, options)` | 2~5개 중 하나. 세그먼트 버튼 |
| `DropRow(label, index, options)` | 고정 목록 드롭다운 |
| `ChoiceRow(label, source, value, set, emptyLabel, allowEmpty)` | 목록(`Catalog`)에서 고르기. 그림 + 검색 팝업 |
| `ReadRow(label, value, tint, tip)` | 읽기 전용 |
| `ButtonRow((icon, label, tip, run, style, enabled), …)` | 가로로 나눈 버튼. style 0 보통, 1 주요, 2 위험 |
| `Meter(rect, value, max, color, text, editable)` | 막대. `editable`이면 클릭·끌기로 값 지정 |
| `Help(text, icon, tint)`, `Hint(text)`, `SectionLabel(text)` | 안내 상자, 흐린 설명, 구역 제목 |
| `LiveInt(key, label, current, min, max, commit)` (`Inspector.cs`) | 실제 개체의 값. 끄는 동안은 보류하고 손을 떼면 한 번만 `commit` |

살아 있는 개체의 값을 바꾸는 위젯은 변경 즉시 게임 API를 부르지 말고 `Do("명령.id", …)`를 부릅니다. 끌기처럼 연속으로 값이 바뀌는 조작은 `LiveInt`처럼 **손을 뗄 때 한 번** 실행합니다. 그래야 콘솔과 시나리오 기록이 한 줄로 남습니다.

## 팝업 (`UiPopup.cs`)

- `OpenPicker(anchor, source, current, pick)` — 검색 선택기. 바닥·벽·오브젝트는 격자, 나머지는 목록. `anchor`는 화면 좌표라서 `ToScreen(rect)`로 바꿔 넘깁니다.
- `OpenMenu(at, MenuItem…)` — 문맥 메뉴. 구분선은 `MenuItem.Line`.
- `OpenDialog(title, body, MenuItem…)` — 모달 확인. `Checked`는 주요 버튼, `Tint`가 있으면 위험 버튼.

팝업 안에서는 툴팁이 뜨지 않습니다. 선택기는 아래 정보 줄에 호버한 항목을 보여 줍니다.

## 아이콘과 그림 (`UiIcons.cs`)

- 툴바·머리 아이콘은 Windows의 Segoe MDL2 Assets 글꼴 글리프입니다(`Ui.cs`의 `Ic*` 상수). 새 글리프를 쓸 때는 코드 포인트가 실제로 그 모양인지 확인하세요. 글꼴이 없는 환경(`hasIcons == false`)에서는 아이콘이 안 그려지므로, **아이콘만 있는 버튼에는 `IconButton`의 `fallback` 글자를 반드시 줍니다.**
- 데이터 그림은 `ThumbFor(source, id)`, 살아 있는 개체는 `CardThumb(card)`, 그리기는 `DrawThumb(rect, thumb)`. 스프라이트는 1배 이상에서 0.5배 단위로 맞춰 픽셀 아트가 뭉개지지 않게 합니다.
- 새 목록에 그림을 붙이려면 `BuildThumb`의 `switch`에 추가합니다. 그림이 없으면 뜻이 통하는 글리프를 돌려줍니다.

## 화면을 고친 뒤

코드만 보고 맞다고 하지 않습니다. `scripts/qa/UiShots.ps1`로 그 화면을 찍어 직접 열어 봅니다. 100%와 125% 배율, 도크를 좁혔을 때 글자가 겹치거나 잘리지 않는지 봅니다. 방법은 `scripts/docs/qa.md`.
