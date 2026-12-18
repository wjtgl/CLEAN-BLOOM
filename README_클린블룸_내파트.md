# 클린 블룸 — 내 담당 파트 스크립트

## 넣는 법
1. zip 안의 `Assets/script/...` 폴더를 프로젝트 `D:\2024821011\CLEANBLOOM\Assets\script\` 에 그대로 덮어 넣기
2. 유니티 상단 메뉴 **CleanBloom → 씬 자동 생성 (MainMenu + Level1~4)**
   - `Assets/Scenes/MainMenu.unity`, `Level1~4.unity` 생성 (SampleScene은 안 건드림)
   - 레벨 1 온실 카페(대상 11) / 2 셀프 세탁소(13) / 3 도예 공방(15, 급수대 2) / 4 바닷가 선착장(17, 화로 2·급수대 2)
   - 머티리얼은 `Assets/Art/Materials`, 아이콘은 `Assets/Art/UI/Icons`
   - Build Settings에 MainMenu(0번), Level1~4 자동 등록
3. MainMenu 씬에서 Play → 시작 → 온실 카페

## 파일 위치
| 폴더 | 파일 | 하는 일 |
|---|---|---|
| script/manager | GameSession | 씬 이름, 레벨 이름, 씬 전환 |
| | SaveSystem | 코인·해금·꽃 도장·강화 단계 저장 (PlayerPrefs) |
| | DataManager | CSV 읽기: `Resources/Data/ShopUpgrades.csv`(가격·용량·작업 시간), `CoinRewards.csv`(맵 보상) |
| | ShopSystem | 상점: 단계·가격·구매, 현재 장비 수치(전부 DataManager 값) |
| | LevelManager | 5분 타이머, 진행도 집계, 일시정지, 5분 경과→이어하기, 클리어 보상(첫 완료 2, 재완료 1) |
| | GameInput | 새 Input System / 옛 Input 둘 다 동작 |
| script/Player | PlayerController | WASD 이동 + 마우스 1인칭 시점 |
| | PlayerEquipment | 봉투(쓰레기 ID), 걸레 오염, 물통 |
| | PlayerInteractor | 조준 + 좌클릭 한 번으로 끝까지 작업, 범위 밖이면 중단 |
| | ToolHolder | 조준 대상에 맞는 도구 자동으로 꺼내기 |
| | EquipmentVisual | **업그레이드 단계마다 오브젝트 교체** |
| script/Object | Trash / Stain / Furnace / WaterStation | 쓰레기·얼룩·화로(2초)·급수대(3초) |
| script/UI | MainMenuUI, LevelSelectUI, ShopUI, GameHUD, GameMenuUI, ConfirmDialog | 메인/종료, 레벨선택(잠금), 상점, HUD, 일시정지/5분경과/클리어 |
| script/Editor | CleanBloomSceneBuilder | 씬 자동 생성, 테스트 메뉴 |

## 게임 규칙 (기획서 그대로)
- 쓰레기를 주우면 봉투에 들어가고, **화로에 넣어야** 진행도가 오름
- 걸레가 꽉 더러워지거나 물통이 비면 → **급수대 한 번 클릭 = 세척 + 물 채우기 동시에 (3초)**
- 걸레/물은 얼룩을 다 지웠을 때만 1칸 사용. 중간에 멀어지면 닦은 양 유지
- Esc = 일시정지 (계속 / 다시 시작 / 집 — 다시 시작·집은 확인 창)
- 5분 지나면 이어하기(기본 선택) / 다시 시작 / 집. 이어해도 보상·해금 같음
- 5분 안에 끝내면 꽃 도장
- 카페 → 세탁소 → 공방 → 선착장 순서로 해금. 잠긴 카드 누르면 먼저 깨야 할 카드가 깜박임

## 오브젝트 교체(업그레이드 모양) 쓰는 법
진짜 모델이 나오면 `EquipmentVisual` 의 `Level Objects` 3칸에 기본/1단계/2단계 모델을 넣으면 끝.
상점에서 사는 순간 바로 바뀜. 상점 미리보기에 쓰려면 ShopUI 각 행의 `Preview` 에 연결.

## 글자 없는 화면 (무문자)
게임 화면에는 글자가 없고 아이콘과 숫자(코인 개수)만 나옴.
- 진행도: 점(민트 = 끝낸 것), 바닥 얼룩을 다 지우면 체크
- 시계: 꽃 시계 아트(Art/UI/Timer). 게이지가 남은 비율만큼 줄고 색이 민트→노랑→주황→코랄, 가운데 MM:SS. 경고 시간부터 살짝 커졌다 작아짐. 이어하기 중엔 시계 아이콘
- 봉투/걸레/물통: 아이콘 + 칸. 지금 쓸 도구 칸에만 노란 테두리
- 못 할 때: 필요한 시설 아이콘(불꽃 = 화로, 물방울 = 급수대)이 화면 위쪽에 깜박이고 해당 장비 칸이 흔들림
- 버튼: 재생 = 시작/계속/이어하기, 둥근 화살표 = 다시 시작, 집, 카트 = 상점, 문 화살표 = 종료, 체크/X = 확인/취소
- 레벨 카드: 레벨 번호 = 점 개수, 체크 = 완료, 꽃 = 5분 안에 완료, 자물쇠 = 잠김
- 상점: 장비 그림, 단계 2칸, 용량 칸(+를 누르면 늘어날 칸이 흐리게), 가격 동전(모자라면 빈 동전 점선)

아이콘은 `Assets/Art/UI/Icons/icon_이름.png` (컬러 아트, 원래 색 그대로 표시). 같은 이름으로 덮어쓰면 그대로 바뀜.
점·칸·시계처럼 상태에 따라 색이 바뀌는 부분은 `Assets/Art/UI/Icons/Shapes/shape_*.png`(흰 모양)에 유니티에서 색을 입혀 씀.
레벨 카드 그림은 `Card → Picture → PlaceArt` 이미지를 장소 그림으로 바꾸면 됨.

## 레벨 배치 바꾸기
배치는 `script/Editor/CleanBloomSceneBuilder.cs` 의 `Levels()` 에 좌표로 들어 있음(12m × 7m, 기획서 평면도 기준).
씬에서 직접 옮겨도 됨. 쓰레기는 `Trash`, 얼룩은 `Stain`(Type: Mop 또는 Spray)만 붙어 있으면 개수는 자동 집계.
주의: 씬 자동 생성 메뉴를 다시 누르면 MainMenu/Level1~4 를 덮어씀(확인 창이 뜸).

## 테스트 메뉴
- CleanBloom → 테스트: 코인 +5 / 모든 장소 열기 / 저장 초기화

## 참고
- 숫자(코인)만 기본 UI Text(Legacy)로 표시
- 시작 전 준비등 3개, 우클릭 꽃잎 길안내, 도움말/설정 화면은 내 파트가 아니라 안 넣음

## 기획 데이터(CSV)
- `Assets/Resources/Data/ShopUpgrades.csv` : 장비별 단계 가격(cost_coins), 용량(capacity), 작업 시간(work_seconds: 줍기/걸레질/분사), 시설 시간(station_seconds: 화로/세척/보충)
- `Assets/Resources/Data/CoinRewards.csv` : 맵별 첫 완료/다시 완료 코인, 이어하기 후 지급 여부(allow_after_continue)
- `Assets/Resources/Data/TimerSettings.csv` : 맵별 제한 시간(time_limit_seconds), 경고 시간(warning_seconds), 게이지 색이 바뀌는 남은 초(노랑/주황/코랄)
- CSV만 고치면 수치가 바뀜. 에디터에서 확인: CleanBloom → 데이터(CSV) 다시 읽기 (Console에 값 출력)
- 급수대는 세척과 보충을 동시에 하므로 필요한 것 중 긴 시간만 걸림
- 엑셀에서 저장할 때는 "CSV UTF-8" 형식으로 (한글 깨짐 방지)
- `script/manager/Upgrades.cs` 는 빈 파일이 됨(ShopSystem으로 옮김) — 지워도 됨
