# First Fire

세상이 멸망하고 50년이 지났다. 덩굴에 잠긴 도시 한복판에서 얼굴 없는 검은 생존자 하나가 깨어난다.
지팡이와 낡은 배낭을 들고 먹을 것을 찾고, 해가 지기 전에 첫 번째 불을 피운다.

유튜브 쇼츠 채널 [@civilization_bk](https://www.youtube.com/@civilization_bk)의 '문명' 시리즈에서 영감을 받아 만든 3인칭 생존 게임이다.
캐릭터, 대사, 모델, 텍스처는 모두 직접 만들었고, 영상의 장면이나 대사를 그대로 옮기지 않았다.

## 에피소드

| 에피소드 | 내용 |
| --- | --- |
| EP.0 깨어남 | 길 위에서 눈을 뜬다. 주변을 둘러보고, 가게에서 배낭을 줍고, 대형마트를 뒤진다. 부푼 통조림은 버리고 소금과 주방칼을 챙긴다. 해가 지기 시작하면 마트를 빠져나온다. |
| EP.1 첫 번째 불 | 해가 지자 바람이 차가워진다. 먼저 바람 피할 곳을 찾아 길을 둘러본다. 도로 한복판은 바람이 세고 배수구 옆은 바닥이 젖어 있어, 무너진 벽 뒤 빈터가 답이다. 그다음 나뭇가지, 마른 풀, 돌을 모은다. 빈터에 모닥불 자리를 만들고 칼로 밑판에 홈을 판다. 길게 밀어 봐야 연기만 나다 말고, 짧고 빠르게 박자를 맞춰 밀어야 불씨가 생긴다. 불씨를 마른 풀에 옮겨 길게 불어 살리고, 가는 가지부터 굵은 가지 순서로 올려 불을 키운다. 추우면 손끝이 저리고 걸음이 느려지다 눈앞까지 흐려지니 서둘러야 하고, 불 앞에 앉아 숨을 돌릴 즈음 비가 떨어지기 시작한다. |

## 조작

| 키 | 동작 |
| --- | --- |
| WASD | 이동 |
| 마우스 | 시점 |
| Shift | 달리기 |
| Space | 점프, 대사 바로 넘기기, 불씨에 숨 불어 넣기(길게) |
| E | 살펴보기, 줍기 (길게 누르면 홈 파기, 나무 비비기, 불씨 옮기기, 가지 올리기) |
| A, D | 나무 비비기에서 번갈아 눌러 막대 밀기 |
| I | 가방 열기 (배낭을 주운 뒤) |
| J | 기록 열기 (기록이 생긴 뒤) |
| F | 열어 보기 (통조림 장면) |
| Esc | 커서 해제 |

## 개발 환경

- Unity 6000.7.0f1, URP 17, Input System
- 대상 플랫폼: Windows PC

## 처음 열었을 때

씬과 텍스처, 메시는 저장소에 넣지 않았다. 전부 에디터 스크립트가 코드로 만들기 때문에, 처음 연 뒤에 한 번 만들어 주면 된다.

1. Unity Hub에서 이 폴더를 연다. `Library/`를 새로 만드느라 처음엔 몇 분 걸린다.
2. 메뉴 **Civilization → Build EP0 Scene**을 누른다. EP.0, EP.1, 캐릭터 테스트 씬이 함께 만들어지고 EP.0 씬이 열린다.
3. Play를 누른다.

| 메뉴 | 하는 일 |
| --- | --- |
| Civilization → Build EP0 Scene | 게임 씬 전체를 만들고 EP.0을 연다 |
| Civilization → Build EP1 Scene | 게임 씬 전체를 만들고 EP.1을 연다 |
| Civilization → Build Environment Test Scene (Ctrl+Shift+E) | 건물, 도로, 자동차, 나무만 있는 시험용 씬. 10초 정도면 만들어진다 |
| Civilization → Build Character Test Scene | 캐릭터 동작만 확인하는 씬 |
| Civilization → Build Windows Player | `Builds/Windows/FirstFire.exe`로 빌드한다 |

환경 테스트 씬에서는 F로 자유 비행, T로 시간대 변경, G로 안개 끄기/켜기를 할 수 있다.

## 폴더 구성

```
Assets/
  Scripts/
    Runtime/   게임 코드 (플레이어, 카메라, 에피소드 진행, HUD, 퀘스트)
    Editor/    씬 빌더
      EP0SceneBuilder.cs, EP0MartBuilder.cs   EP.0 거리, 가게, 대형마트
      InteriorBuilder.cs                      가게 외관과 실내, 잔해, 박스, 쓰레기
      ItemStageBuilder.cs                     아이템 획득 카드에 쓰는 모델
      SnackBuilder.cs                         EP.0 과자 봉지 모델과 부스러기
      PaperCutBuilder.cs                      EP.0 칼 포장과 종이 자르기 소품
      EP1SceneBuilder.cs                      공통 재질, EP.1 씬, 빌드 메뉴
      BuilderCore.cs, MaterialKit.cs, TextureKit.cs   모든 빌더가 쓰는 도형, 재질, 텍스처 도구
      StreetBuilder.cs                        모든 야외 씬이 함께 쓰는 거리
      LightingBuilder.cs                      에피소드별 해, 하늘, 안개, 후처리
      Preview/                                확인용 스크린샷
      CityBuilder.cs                          폐건물 (벽돌, 회반죽, 창문, 비상계단, 담쟁이)
      RoadBuilder.cs                          아스팔트, 보도, 연석, 무너진 고가도로
      PropsBuilder.cs                         버려진 자동차, 나무, 덤불, 잡초
      MannequinBuilder.cs, MeshGen.cs         생존자 모델과 메시 도구
  Shaders/     월드 텍스트 셰이더
  Settings/    URP 설정
```

## 자동 테스트

빌드한 실행 파일에 인자를 붙이면 에피소드를 처음부터 끝까지 자동으로 진행하고, 로그에 `[AUTOTEST] PASS` 또는 `FAIL`을 남긴다.

```
FirstFire.exe -civ-autotest -logFile ep0.log
FirstFire.exe -civ-autotest -civ-ep1 -batchmode -nographics -logFile ep1.log
```

EP.0 테스트는 일어나는 동작 중에 몸이 땅에 박히는지도 같이 검사한다.

## 대사 작성 규칙

게임 대사와 문서는 `.claude/agents/korean-humanizer.md` 에이전트로 검토한다. AI가 쓴 티가 나는 문장(교훈조 마무리, 설명조, 말줄임표 남발, 번역투 등)을 찾아 고치는 규칙이 들어 있다.
새 대사를 쓰거나 고친 뒤에는 Claude Code에서 `korean-humanizer` 에이전트를 불러 한 번 검토한다.
