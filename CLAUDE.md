# CLAUDE.md: 다음 작업자(AI)를 위한 인수인계

이 파일은 다른 PC에서 이 프로젝트를 이어받는 AI가 지금까지의 작업 방식을 그대로 따라 할 수 있게 남긴 기록이다.
게임 소개와 조작, 메뉴 설명은 `README.md`에 있다. 사람과 AI가 일을 주고받는 흐름과 EP.1 진행표는 `docs/AI_WORKFLOW.md`에 있다. 여기에는 **일하는 방식**과 **디자인을 코드로 넣는 방법**을 적는다.

---

## 1. 사용자와 대화 규칙 (가장 먼저 지킬 것)

- **답변은 한국어로 한다.**
- **em 대시(U+2014)와 en 대시(U+2013)를 절대 쓰지 않는다.** 답변, 게임 대사, 주석, 문서, 커밋 메시지 모두 해당한다. 사용자는 이 문자를 "AI가 쓴 티"로 본다. 쉼표, 마침표, 콜론, 괄호로 대신한다. 범위는 `10-20`처럼 하이픈을 쓴다.
- 커밋과 푸시는 **사용자가 요청할 때만** 한다. 브랜치는 `main` 하나로 작업해 왔다. 저장소: https://github.com/seo337dc/Civilization (작성 시점에 공개 저장소였다. 비공개 전환을 권한 상태다.)
- 커밋 작성자는 `seo337dc` / `seo337dc@users.noreply.github.com`. 사용자의 실제 이메일은 외부로 보내지 않는다.
- 사용자는 EP.0부터 직접 플레이하면서 **스크린샷과 번호 매긴 목록**으로 고칠 점을 보낸다. 항목마다 빠짐없이 처리하고, 답변도 같은 번호 순서로 정리한다.
- 사용자가 "테스트는 안 해도 된다"고 한 적이 있다. 그래도 **컴파일 확인과 자동 테스트는 직접 돌리고** 결과를 짧게 보고한다. 시각 변화가 큰 작업은 캡처를 찍어 직접 눈으로 확인한 뒤 보고했다.
- 작업을 마치면 항상 **"에디터에서 Civilization → Build EP0 Scene을 실행해야 적용된다"**고 알려 준다. (예전에 "전혀 적용이 안 된다"는 피드백의 원인이 이것이었다.)
- 기존 게임(예: 바이오하자드)의 연출을 "참고"하라는 요청은 **분위기와 방식만** 빌려 오고, 화면 배치, 에셋, 이름을 베끼지 않는다. 게임 자체는 쇼츠 채널 @civilization_bk의 '문명'에서 영감을 받은 오리지널이고, 나중에 그 유튜버에게 소개할 목적이다.

## 2. 이 프로젝트의 핵심 구조: 모든 것은 코드로 만든다

- Unity 6000.7.0f1, URP, Input System(새 입력 시스템, `Keyboard.current`). 외부 에셋 없음.
- **씬, 메시, 텍스처, 재질은 저장소에 없다.** 에디터 스크립트(`Assets/Scripts/Editor/`)가 전부 절차적으로 만든다. 생성물은 `Assets/Generated*`와 `Assets/Scenes/*.unity`에 생기고 `.gitignore`로 제외된다.
- 그래서 디자인을 바꾸는 일 = **빌더 코드를 고치는 일**이다. 씬 파일을 손으로 편집하지 않는다. 고친 뒤 빌드 메뉴를 다시 돌리면 씬이 처음부터 새로 만들어진다.
- 빌더는 전부 `CivEditor.EP1SceneBuilder`라는 **하나의 partial static class**로 묶여 있다. 파일별 역할:

| 파일 | 내용 |
| --- | --- |
| `BuilderCore.cs` | **공용 도구.** 난수(`R`, `Chance`), 기본 도형(`Box`, `Cyl`), 빈 지점 `Node()`, 조명 `AddLight()`, 3D 글자 `Lettering()`, 메시 저장 `Bank()`, `MeshObj()`, `MergeGroup()` |
| `MaterialKit.cs`, `TextureKit.cs` | **공용 도구.** 재질 함수 전부 / 노이즈, 픽셀마다 색을 정하는 `PaintTex()`, 알베도와 노멀을 함께 저장하는 `SaveSurface()` |
| `LightingBuilder.cs` | 에피소드별 해, 하늘, 안개, 후처리(`Grade`)와 공용 조명 함수 |
| `StreetBuilder.cs` | `BuildStreet()`: EP.0, EP.1, 환경 시험 씬이 함께 쓰는 거리(건물 배치, 스카이라인, 소품, 식물, 빈터, 투명 벽) |
| `EP1SceneBuilder.cs` | 진입점 `Build()`, `BeginBuild()`(폴더와 카운터 초기화), 공통 재질 `CreateMaterials()`, EP.1 모닥불과 재료, 플레이어/카메라/시스템 생성 |
| `EP0SceneBuilder.cs` | EP.0 씬 조립, 아침 조명, 조사 지점(나무 뚫린 차, 버스 정류장, 시계), 배낭 소품 |
| `EP0MartBuilder.cs` | 대형마트 (외관, 계산대, 진열대, 스토리 지점, 구멍 난 천장 조명) |
| `InteriorBuilder.cs` | 가게(행복슈퍼) 전체, `Storefront()` 외관 생성기, 잔해 `Rubble()`, 쓰레기 `Litter()`, 박스 `Carton()`, 실내 텍스처 |
| `ItemStageBuilder.cs` | 아이템 획득 카드용 숨은 무대(y=-500)와 아이템 모델 |
| `PaperCutBuilder.cs` | EP.0 칼 블리스터 포장, 전단지 상자, 종이 자르기 클로즈업 소품 |
| `SnackBuilder.cs` | EP.0 과자 봉지(감자칩) 모델(아이템 카드와 공용)과 떨어지는 부스러기 |
| `CityBuilder.cs` | 거리 건물 `Facade()`, `Window()`, 발코니, 비상계단, 벽을 타는 담쟁이 `IvyColumn()`, 벽돌/회반죽/석재/담쟁이 텍스처 |
| `RoadBuilder.cs` | 아스팔트, 보도, 바닥 데칼, 고가도로 |
| `PropsBuilder.cs` | 자동차, 나무, 덤불, 풀 |
| `MannequinBuilder.cs`, `MeshGen.cs` | 주인공 마네킹 모델, Loft/Taper/RoundedBox/Ellipsoid 메시 도구 |
| `EnvTestBuilder.cs`, `CharacterTestBuilder.cs` | 빠른 환경 시험용 씬 (약 10초), 캐릭터 시험용 씬 |
| `Preview/CaptureScenes.cs`, `CaptureShop.cs`, `CaptureItems.cs` | 확인용 스크린샷 (아래 5장). 새 캡처는 `OpenForCapture()`로 열고 `ShotAt()`으로 찍는다 |

- `Build()`는 `Assets/Generated`를 지우고 EP.1 → 캐릭터 테스트 → EP.0 순서로 다 만든다. 메뉴 "Build EP0 Scene"도 내부적으로 `Build()`를 부른다.
- 난수는 `rng = new System.Random(시드)` 하나를 순서대로 쓴다. **빌더 앞부분에 난수 호출을 추가하면 뒤에 오는 모든 배치가 바뀐다.** 큰 문제는 아니지만, 사용자에게 "잔디나 잔해 위치가 조금 달라졌다"고 알려 준다.

## 3. 게임 디자인을 코드로 넣는 방법 (아트 방향)

사용자는 "네모 상자 느낌"을 싫어한다. 실제로 받은 피드백: 흰 구체 표시 제거, 건물이 그냥 상자 같다, 초록 상자 덩굴, 박스와 쓰레기가 성의 없다. 그래서 아래 원칙으로 만든다.

### 3-1. 표면은 절차적 텍스처로
- 텍스처는 C#에서 픽셀 단위로 그린다. 노이즈 함수: `Hash`, `VNoise(u,v,period,seed)`, `Fbm(u,v,basePeriod,octaves,seed)`, `VNoise2`(가로세로 주기가 다름). 모두 타일링된다.
- 새 텍스처는 반복문을 직접 쓰지 말고 `PaintTex(NewTex(w, h), (x, y, u, v) => 색)`으로 만든다. 가장자리에서 끊기는 것(데칼, 포스터)은 `NewDecal()`을 쓴다.
- 높이 배열을 같이 만들어 `NormalFromHeight()`로 노멀맵을 뽑는다. `SaveTex()`로 에셋 저장.
- 재질 함수:
  - `Mat(name, color, smooth, metal, emission)`: 단색 URP Lit. 이름이 에셋 경로가 되므로 **이름은 겹치면 안 된다.**
  - `TexMat(...)`: 텍스처 + 노멀 + **월드 UV 타일 크기**(`worldUV`에 등록). `MergeGroup()`을 거쳐야 월드 좌표 UV가 입혀진다. 합치지 않은 큐브에 쓰면 면마다 텍스처가 한 장씩 늘어난다.
  - `MeshTexMat(...)`: 메시 자체 UV를 쓰는 텍스처 재질 (박스, 캔 라벨, 잔해 덩어리).
  - `CutoutMat`: 잎, 담쟁이, 포스터처럼 알파로 오려 내는 양면 재질.
  - `TransparentMat`: 바닥 데칼, 유리.
- 이미 있는 텍스처: 벽돌 `mBrickT[3]`, 회반죽 `mPlasterT[3]`, 석재 트림 `mStoneT`, 콘크리트 `mConcreteT`, 담쟁이 `mIvy`(덩어리)/`mIvyHang`(늘어진), 흘러내린 얼룩 `mStreak`, 가게 타일 `mShopFloor`, 마트 타일 `mMartFloorT`, 벗겨진 페인트 벽 `mShopWall`/`mMartWallT`, 천장 텍스 `mCeilingTileT`, 골판지 `mCardboard`, 캔 라벨 `mCanLabel[4]`, 종이 `mPaper`, 포스터 `mPosterA/B`.
- 벗겨진 벽 텍스처는 처음에 얼룩이 너무 크고 대비가 강해 **군복 위장무늬**처럼 보였다. 큰 덩어리 노이즈(period 4)는 피하고, 벗겨진 부분은 작게, 색 차이는 약하게 한다.

### 3-2. 건물 외관
- 거리는 z축 방향이고, 건물 정면은 **x = side × 10.5** 평면에 있다 (`side` -1 = 왼쪽, +1 = 오른쪽). `Out(d)`는 벽에서 거리 쪽으로 d만큼 나온 x.
- `Facade()`(거리 건물)와 `Storefront()`(들어갈 수 있는 가게/마트)가 같은 언어를 쓴다: 받침돌(plinth), 기둥(pilaster), 창틀과 남은 유리 조각, 간판 띠 + `WorldText` 한글 간판, 1층 코니스, 위층 `Window()`, 지붕 코니스와 까치발, 담쟁이(정사각형 쿼드를 쌓아 올림), 늘어진 담쟁이, 밑동 덤불.
- 벽은 **바깥 재질(벽돌/회반죽) 상자 + 안쪽 얇은 라이닝(실내 페인트)** 두 겹으로 만든다. 한 상자에는 재질이 하나뿐이라서다.
- `WorldText`(TextMesh 기반)는 -z 쪽에서 읽힌다. 오른쪽 건물은 `Euler(0, 90, z)`, 왼쪽 건물은 `Euler(0, -90, -z)`.

### 3-3. 실내
- 타일 바닥, 페인트 벗겨진 벽, 하단 띠 + 몰딩, 콘크리트 또는 텍스 천장, 매달린 형광등(하나쯤은 떨어져 덜렁), 포스터, 담쟁이 쿼드, 바닥 데칼(이끼/얼룩/금).
- 진열대 물건은 "종류별로 한 줄"로 놓고 중간중간 빈칸을 둔다(약탈당한 느낌).
- 천장 구멍 아래에는 이끼, 풀, 떨어진 천장재, 잔해를 모은다.

### 3-4. 잔해, 박스, 쓰레기, 충돌
- 잔해는 `ChunkMesh()`로 만든 깨진 콘크리트 덩어리 8종(은행에 저장)을 돌려 쓴다. 큰 덩어리에는 휜 철근.
- **충돌 규칙**: 박스는 전부 충돌, 잔해는 크기 0.25 초과면 convex `MeshCollider`. 자갈과 쓰레기는 충돌 없음. (예전에 "캐릭터가 물체를 통과한다"는 피드백이 있었다.)
- 진열대처럼 여러 조각인 물체는 루트에 `BoxCollider` 하나를 붙이고 조각에는 충돌을 끈다.

### 3-5. 반드시 지킬 기술 규칙
- **`MeshGen` 등으로 새로 만든 메시는 `Bank(mesh)`로 에셋에 저장하거나 `MergeGroup()`을 거쳐야 한다.** 둘 다 안 하면 씬 저장 후 메시가 사라진다.
- `MergeGroup(root)`은 재질별로 렌더러를 합치고 충돌체는 남긴다. 대신 **렌더러만 있는 오브젝트는 삭제**한다. 디렉터가 참조하는 것(마트 빛기둥 `refs.beams`, 조명, 파티클, 상호작용 시 숨기고 보이는 오브젝트, `WorldText`)이 들어 있는 그룹은 합치지 않는다. 그래서 가게와 마트는 `Shell`(벽, 바닥, 천장)과 `Storefront`만 합친다.
- 투명 데칼 쿼드는 그림자를 받지 않아서, 그늘진 아스팔트 위에서는 **밝은 사각형**으로 보인다. 그늘진 곳에 큰 데칼을 깔지 않는다.
- 레이어 31은 아이템 무대 전용이다. 메인 카메라는 런타임에 이 레이어를 빼고 그린다.
- `Glint()`는 보이지 않는 기준점만 만든다(예전의 흰 구체는 없앴다).

## 4. UI 디자인 언어

HUD는 `HUD.cs`와 `HUD.*.cs`(창마다 파일 하나)가 실행 중에 uGUI로 모두 만든다 (Screen Space Overlay, 기준 해상도 1920×1080, 헬퍼 `MakeRect`, `MakeText`, `MakeImage`, `Hidden`, `Place`, `Pin`, `Stretch`, `KeyPill`). 전체 화면 창은 `MakeWindow()` + `WindowWanted()` + `FadeWindow()`로 만든다(가방, 기록이 이 방식). 폰트는 OS 한글 폰트(`GameFont`).

- **상호작용 표시 (사용자가 고른 C안)**: 가까운 물체 위에 작은 링, 겨냥한 물체에는 링 + 세로선 + 이름 + [E 키캡] + 동작. 길게 누르기는 키캡 둘레 링이 차오른다. 쓸 수 없으면 회색, 키캡 숨김. 단순 조사/대화는 즉시 뜬다. 물체는 `IMarked`(`Label`, `MarkerPoint`)를 구현한다.
- **B안 키캡 알약(`KeyPill`)**: 밝은 키캡 + 단어. 가방 창과 획득 카드의 안내, 화면 오른쪽 아래 "I 가방"에 쓴다.
- **길 안내 `Waypoint`**: 이야기상 가야 할 곳(가게 입구, 대형마트) 위에 링 + 이름 + 거리. 오브젝트를 켜고 끄면 나타나고 사라진다.
- **가방 창 (I 키)**: 배낭을 주운 뒤(`Inventory.HasBag`)부터 열린다. 5×3 칸, 절차적으로 그린 아이콘, 오른쪽에 이름/개수/설명. I나 Esc로 닫는다.
- **아이템 획득 카드 (`ItemShowcase`)**: 어떤 아이템이든 처음 얻으면 화면을 어둡게 하고 3D 모델을 돌려 보여 준다. 드래그나 A/D로 돌리고 E/Space/Enter/Esc로 닫는다. 바이오하자드 4의 획득 화면 느낌을 참고했다.
  - 새 아이템을 추가할 때 할 일: ① `ItemIds`에 상수, `DisplayName`, `Describe` 추가 ② `HUD.IconPixel`에 가방 아이콘 ③ `ItemStageBuilder`에 `StageXxx()` 모델 추가. 모델 이름이 아이템 id와 같아야 카드가 뜬다.
  - **아이템 장면은 카드가 먼저다.** 디렉터가 아이템을 줄 때는 `yield return OpenItem(id)`(입력 잠금, `DeferRecord`, `OpenHeld`)로 카드를 먼저 띄워 붙잡아 두고, 장면 대사를 `CardLine()`(= `hud.CardSay()`)으로 카드 안에서 보여 준 뒤, 가방에 넣을 물건이면 `Inventory.Add`(카드가 이미 떴으니 두 번 뜨지 않는다), `yield return CloseItem(id)`(`Release`, `RecordNow`) 순서로 쓴다. 배낭, 과자 봉지, 통조림, 소금, 주방칼이 모두 이 방식이다. 줍기처럼 디렉터 밖에서 얻는 물건의 한마디는 `ItemShowcase.SayInCard(id, text)`로 넘기면 그 카드 안에서 나온다(EP.1 재료). 카드가 떠 있는 동안 일반 자막은 멈춰서 기다린다.
- **클로즈업 장면 + 기록 (`HUD.Scene.cs`, `HUD.Journal.cs`, `Journal.cs`)**: 스토리 지점을 조사하면 화면이 위아래 검은 띠가 있는 클로즈업으로 바뀌고, 대사는 아래 자막 대신 오른쪽 열에 한 줄씩 쌓인다(이전 줄은 흐리게). 대상은 화면 왼쪽에 두고 오른쪽을 대사 자리로 비운다. 장면 중 `Snapshot()`으로 대상을 정면에 놓고 찍은 그림과 대사를 `Journal.Add()`로 기록에 남기면 "J 기록에 남겼다" 알림이 뜬다. J 키로 기록 창(왼쪽 목록, 오른쪽 그림과 대사)을 연다. 기록은 `persistentDataPath/Records`에 `records.json`과 장면별 PNG로도 저장된다.
  - 아이템도 처음 얻을 때마다 기록 한 장이 된다. 그림은 획득 카드의 모델을 찍은 것, 대사는 HUD가 모아 둔 "장면이 시작된 뒤 나온 대사"(`hud.BeginTranscript()` 이후)와 아이템 설명이다. 디렉터의 스토리 장면은 시작할 때 `BeginTranscript()`를 부른다.
  - 가방에 넣지 않고 보기만 하는 물건(썩은 통조림 `ItemIds.Can`, 빈 과자 봉지 `ItemIds.Snack`)도 같은 방식으로 카드를 띄운다. 카드 머리말과 기록의 장소는 `ItemIds.Header(id)`("살펴본 물건" / "새로 얻은 물건"). 모델은 `ItemStageBuilder`의 `Stage*`에 추가한다. 대사는 설명 자리에 나오고, 끝나면 설명과 "E 확인"이 나온다. 선택지는 `hud.CardPrompt()`.
  - 대사 표시 시간은 스크립트에 적힌 초에 `HUD.TextPace`(기본 0.6)를 곱한다. 전체 속도는 이 값 하나로 조절한다. 스페이스바를 누르면 지금 대사를 바로 넘긴다(창이 열려 있을 때와 카드를 닫은 그 입력은 무시).
  - EP.0 마지막에는 에피소드 제목 대신 시리즈 제목 「문명」과 부제 "남유기 / 생존을 위해 남쪽을 떠나는 여행"을 장면 위에 띄운다(`hud.ShowSeriesTitle()`, 카메라는 `Crane()`으로 뒤로 물러난다). 화면이 검게 바뀌어도 제목은 페이드 위에 남는다.
  - 기록 창은 대사가 9줄을 넘으면 그림을 줄여 모든 줄이 들어가게 한다(`LayoutJournalPage`).
  - 새 장면을 만들 때: 빌더에 카메라 위치(`CloseCam`)와 소품 동작 컴포넌트를 만들고, 디렉터에서 `BeginCloseUp()` → `hud.SceneSay()` 여러 줄 → `Snapshot()` → `Journal.Add()` → `EndCloseUp()` 순서로 쓴다. 지금은 이 방식을 쓰는 장면이 없다(과자 봉지는 아이템 카드로 바뀌었다). 도구만 남겨 두었다.
- 전체 화면 창을 열고 닫을 때는 `UIState.SetModal(bool)`을 부른다. 열려 있는 동안 이동, 상호작용, 마우스 시점이 멈추고 커서가 보인다. 닫은 프레임(`ClosedFrame`)도 기록해 같은 Esc 입력으로 커서가 풀리지 않게 한다.

## 5. 검증 방법

### 5-1. 에디터가 열려 있으면 같은 프로젝트로 배치 모드를 돌릴 수 없다
사용자는 보통 Unity 에디터로 이 프로젝트를 열어 둔다. 그래서 **프로젝트 사본(미러)**을 만들어 거기서 빌드와 테스트를 돌렸다. 스크립트만 복사하면 된다.

```powershell
$src = "<원본 프로젝트 경로>"
$dst = "<미러 경로>"      # 처음 한 번은 원본 폴더 전체를 복사해 둔다 (Library 포함하면 첫 임포트가 빨라진다)
$U   = "C:\Program Files\Unity\Hub\Editor\6000.7.0f1-x86_64\Editor\Unity.exe"   # 같은 버전의 다른 폴더는 설치가 깨져 있었다
robocopy "$src\Assets\Scripts" "$dst\Assets\Scripts" /MIR /R:0 /W:0 /NFL /NDL /NJH /NJS /NP

# 씬 생성 (컴파일 오류 확인 겸용)
Start-Process $U -ArgumentList "-batchmode","-quit","-projectPath",$dst,"-executeMethod","CivEditor.EP1SceneBuilder.Build","-logFile","$dst\Build.log" -Wait
Select-String "$dst\Build.log" -Pattern "error CS|\[Civ\]|Exception:"

# Windows 실행 파일
Start-Process $U -ArgumentList "-batchmode","-quit","-projectPath",$dst,"-executeMethod","CivEditor.EP1SceneBuilder.BuildWindows","-logFile","$dst\BuildWindows.log" -Wait
```

- 미러 경로가 길면 패키지 압축 해제가 깨진다. `subst Q: <미러 경로>`로 짧게 붙여 쓰고 끝나면 `subst Q: /D`.
- 이 명령을 .ps1로 저장할 때는 UTF-8 BOM을 붙인다. 없으면 한글 경로가 깨져 복사가 조용히 실패하고 옛 코드로 빌드된다.
- 미러에서 새로 생긴 `.cs.meta`는 원본으로 복사해 온다.

정상이면 로그에 `[Civ] EP1 scene built`, `[Civ] EP0 scene built`, `[Civ] BUILD RESULT: Succeeded`가 찍힌다. `FindObjectsSortMode` 관련 경고(CS0618)는 원래 있던 것이라 무시해도 된다.

### 5-2. 자동 테스트
```powershell
& "$dst\Builds\Windows\FirstFire.exe" -civ-autotest -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile ep0.log
& "$dst\Builds\Windows\FirstFire.exe" -civ-autotest -civ-ep1 -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile ep1.log
```
- 로그에서 `[AUTOTEST] PASS|FAIL`과 `Exception`을 찾는다. 4배속으로 에피소드를 끝까지 진행한다.
- 진행 중 스크린샷이 `Builds/Screens/game_*.png`로 저장된다 (마커, 배낭 카드, 가방 창, 마트 등). 새 기능을 넣으면 `AutoTest.cs`에 확인 단계와 `Snap("이름")`을 추가해 왔다.
- 종이 자르기도 `PaperCut.Auto = true`로 혼자 잘린다.
- 자동 테스트 중에는 `ItemShowcase.AutoClose = true`라서 카드가 혼자 닫힌다.

### 5-3. 눈으로 확인하는 캡처
- `CivEditor.CaptureShop.Run`: 가게/마트 외관과 실내, 거리 잔해 → `Builds/Screens/shop_*`, `mart_*`
- `CivEditor.CaptureItems.Run`: 획득 카드 모델 → `Builds/Screens/item_*`
- 그 밖에 `CaptureCity`, `CaptureEnvTest`, `CaptureEP0`, `CaptureGetUp` 등이 `Preview/CaptureScenes.cs`에 있다(`CivEditor.EP1SceneBuilder.CaptureCity`처럼 부른다).
- 배치 모드로 `-executeMethod`에 넘겨 실행하고, 생성된 PNG를 직접 열어 본다. 사용자에게 보여 줄 때는 PNG 절대 경로를 이미지로 첨부했다.
- Python이 없는 환경이었다. 이미지 합치기가 필요하면 PowerShell `System.Drawing`을 썼다.

## 6. 텍스트 규칙

- 대사, 나레이션, UI 문구, 문서, 커밋 메시지는 `.claude/agents/korean-humanizer.md` 에이전트 규칙을 따른다. 새 대사를 쓰면 이 에이전트로 한 번 검토한다.
- 요점: 주인공은 짧은 반말 혼잣말, 나레이션은 현재형으로 보이는 것만, 교훈조 마무리와 설명조 금지, 한 줄 약 35자 이내, 대사 배열 줄 수 유지(연출 타이밍), 대시 문자 금지.
- 아이템 설명 예시 톤: "마트 수납장에서 찾았다. 습기만 피하면 썩지 않는다."

## 7. 런타임 코드 지도 (namespace `Civ`)

| 파일 | 역할 |
| --- | --- |
| `Core.cs` | `IInteractable`, `IMarked`, `Interactables`, `ItemIds`(이름, 설명), `UIState`, `Rich`(나레이션 색), `Arrows`(WASD와 방향키), `GameFont` |
| `Interactor.cs` | 가장 알맞은 상호작용 대상 선택, E 입력과 길게 누르기 |
| `Inventory.cs` | 아이템 개수, 얻은 순서, `HasBag`, `Changed` 이벤트, `AddQuiet`(카드 없이 조용히 넣기) |
| `CarryOver.cs` | EP.1 시작 때 EP.0에서 넘어오는 것을 채운다: 가방(`HasBag`), 소금과 칼, 기록 페이지. EP.1을 단독으로 시작하면 지난번 저장된 기록(records.json)에서 EP.0 페이지를 사진째 읽어 오고, 없으면 글만 있는 페이지로 채운다. 그래서 에디터에서 EP.1만 바로 플레이해도 EP.0을 마친 상태와 같다 |
| `PlayerController.cs`, `ThirdPersonCamera.cs` | 이동, 일어나기 연출, 카메라와 커서 잠금 |
| `HUD.cs` | 자막, 목표, 체온, 페이드, 타이틀, 공용 UI 헬퍼 |
| `HUD.Markers.cs`, `HUD.Bag.cs`, `HUD.Card.cs`, `HUD.Sprites.cs` | 마커와 길 안내 / 가방 창 / 획득 카드 / 코드로 그린 스프라이트와 아이템 아이콘 |
| `EpisodeDirector.cs` | 에피소드 디렉터의 부모. 플레이어, 카메라, HUD 참조, `SetInputs()`, 카메라 컷 `CutTo()`/`EndShot()`, 하늘 복사, 끝 화면 키. 새 에피소드 디렉터는 이걸 상속한다 |
| `EP0Director.cs` | EP.0 진행(깨어남 → 가게 배낭 → 마트 → 해 질 녘 탈출). 아이템 장면은 `OpenItem()` → `CardLine()` → `CloseItem()`, `hud.SetObjective()`로 목표 |
| `GameDirector.cs`, `QuestManager.cs`, `FirePit.cs`, `Warmth.cs` | EP.1 진행, 체온. 불 피우기 단계: 바람 피할 곳 찾기(Shelter) → 재료 모으기 → 모닥불 자리(Built) → 칼로 밑판에 홈 파기(Carved) → 길게 밀다 실패(`Learned`) → 박자 문지르기 → 밑판에 불씨(Ember) → 마른 풀로 옮겨 불기(Nest) → 풀에 불꽃(Flame, 그냥 두면 `flameSeconds` 뒤 사그라들어 `Smouldering` 상태로 다시 불어야 함) → 가는 가지(Kindled) → 굵은 가지(Lit). 단계마다 불의 모양이 작업하는 자리에서 따로 바뀐다: 홈 끝에 쌓이는 검은 가루와 실연기(`wisp`, `emberDust`) → 숨 쉬듯 깜박이는 불씨(`emberGlow`, `emberLight`) → 불기 초반엔 풀에서 연기만(`nestSmoke`) → 0.45부터 붉은 빛이 번지고 풀이 그을림(`nestGlow`, `nestLight`, 풀 색은 MaterialPropertyBlock) → 0.85부터 불꽃 혀(`nestFlame`) → 불붙은 풀을 장작 밑으로 옮겨 작은 불꽃과 많은 연기(`SetGrassFlame`, `TuckNest`) → 가지부터 본 불(`fire`). 엔딩은 불 앞에 앉은 뒤 비가 내리기 시작하며 끝난다(`GameDirector.rain`, `ProceduralAudio.rainVolume`, `FirePit.Douse`). 에피소드 제목 화면은 없다 |
| `ShelterSpot.cs` | 1단계 "바람 피할 곳 찾기"의 후보 자리. 세 곳(도로 한복판: 바람, 배수구 옆: 젖은 땅, 무너진 벽 뒤 빈터: 정답)에 "쉴 곳?" 표시가 뜨고, 들어서면 대사가 나온다. 자리마다 `coldScale`로 체온이 떨어지는 속도가 달라진다(바람 2.5배, 벽 뒤 0.35배). 체온은 60%에서 입김과 한마디, 30% 아래부터 걸음이 느려지고(0일 때 절반, 죽지는 않음), 10% 아래면 화면이 뿌옇고 시야가 흔들린다(`ThirdPersonCamera.sway`, HUD Haze) |
| `FireTask.cs` | 불 앞 작업의 공통 부분(`Crouch`, `StandUp`). 조작을 막고 그 자리에 쪼그려 앉힌 뒤 `FireBench` 확대 화면으로 넘긴다. `FireRub`, `FireBlow`가 물려받는다 |
| `FireBench.cs` | 불 피우기 확대 화면(작업 화면). 짧게 암전한 뒤 눈높이 시점으로 끊어 넘어가고, 몸은 숨기고 확대 전용 팔 두 개(`MannequinBuilder.CloseUpArm`, 마네킹과 같은 메시)를 보여 준다. 손은 도구에 붙은 쥘 자리(`GripL`, `GripR`, forward가 쥐는 축)를 매 프레임 따라가서 막대가 움직이면 손도 같이 움직인다(`Hold`). 어깨 위치는 눈 아래 양옆으로 잡는다. 들어가 있는 동안만 보조광(`fill`)을 켠다 |
| `FireBlow.cs`, `HUD.Blow.cs` | 숨 불기 미니게임. Space를 누르고 있으면 숨이 줄며 불씨가 커지고, 숨이 바닥난 채 계속 누르면 오히려 꺼져 간다. 놓으면 숨이 차오르고 불씨는 조금 식는다. AutoTest는 `FireBlow.Auto` |
| `FireRub.cs`, `HUD.Rub.cs` | 박자 문지르기 미니게임. A, D를 번갈아 짧고 일정하게 누르면 열이 오르고, 같은 쪽 두 번, 느린 밀기, 멈춤은 열을 깎는다. Esc로 그만둔다. AutoTest는 `FireRub.Auto` |
| `Examine.cs`, `Pickup.cs`, `BackpackPickup.cs` | 조사 지점, 줍는 아이템, 배낭 |
| `PaperCut.cs` | EP.0 종이 자르기 미니게임 (마우스 왼쪽 누르고 아래로 끌기, 좌우로 선 맞추기). 디렉터가 카메라와 위치를 잡고 `Run()`을 기다린다 |
| `SnackBagScene.cs` | EP.0 과자 봉지 소품 동작 (부스러기 쏟기, 바닥에 떨어뜨리기) |
| `Journal.cs`, `HUD.Scene.cs`, `HUD.Journal.cs` | 기록 데이터(그림 + 대사, 파일 저장), 클로즈업 대사 열, J 기록 창 |
| `ItemShowcase.cs`, `Waypoint.cs` | 획득 카드 무대, 길 안내 지점 |
| `AutoTest.cs` | `-civ-autotest` 자동 진행 테스트 |

## 8. 현재 상태와 남은 것 (2026-12-24 기준)

- EP.1 불 피우기를 쇼츠 장면 하나에 미션 하나씩 다시 맞추는 중이다. 진행표는 `docs/AI_WORKFLOW.md` 4장. 1단계 자리 찾기는 끝났고, 다음은 확대 화면(`FireBench`) 위에서 홈 파기를 칼질로 다시 만드는 것이다.
- 불 피우기 작업은 모두 확대 화면에서 한다. 지금은 문지르기와 숨 불기만 들어가 있고, 단계마다 들어갔다 나온다. 다 옮기면 한 번 들어가서 끝까지 이어지게 묶을 계획이다.
- 확인 못 한 것: 풀 불꽃 단계에서 바깥 화면으로 돌아왔을 때 장작 꼭대기에 보이는 밝은 점의 원인. 재로 사그라든 뒤 다시 불 때는 확대 화면에 손이 없다.

아래는 2026-12-15 기록이다.


- 최근 반영: 흰 구체 제거와 길 안내, 가게(행복슈퍼)와 대형마트 외관/실내 재작업, 잔해와 박스 충돌, 거리 쓰레기, I 가방 창, 아이템 획득 카드.
- 자동 테스트 EP.0, EP.1 모두 PASS.
- 확인이 덜 된 것: 돌 아이템 모델 재질을 `mStone`으로 바꾼 뒤 게임 화면으로는 못 봤다.
- 사용자는 EP.0을 처음부터 하나씩 해 보며 다음 수정 목록을 보낼 예정이다. 같은 방식(번호별 처리 → 미러에서 빌드/테스트/캡처 → 한국어 보고 → 요청 시 커밋/푸시)으로 이어 가면 된다.
