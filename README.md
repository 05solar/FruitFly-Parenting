# 초파리 육아 VR 게임 — 행복한 초파리 만들기

VR 육아·관찰 시뮬레이션 게임. 플레이어는 초파리 아이의 보호자가 되어 시대별 방을 거치며 자유롭게 행동하는 아이를 지켜보거나 '사랑의 매'로 방향을 유도한다. 개입의 빈도와 강도가 아이의 성향과 부모-자녀 관계, 그리고 14가지 엔딩으로 돌아온다.

## 이 저장소의 구조

```
docs/
  spec.md             # 기획 명세서 (단일 진실 소스 — 모든 구현 판단의 기준)
  tech-stack.md       # Unity + XR Interaction Toolkit 기술 스택과 프로젝트 규칙
prompts/
  README.md           # 단계별 구현 프롬프트 사용 가이드
  01-17...            # 번호 순서대로 실행할 구현 프롬프트 17개
```

Unity 프로젝트 본체는 이 루트의 `Assets/`, `Packages/`, `ProjectSettings/`에 있다.

2026-12-04 마우스 잠금 수정: Windows 빌드는 기본 1280×800 크기 조절 가능한 창 모드로 시작한다. 게임 창 안에서 새로 우클릭할 때만 시점을 돌리며 커서를 잠그고, 버튼을 놓거나 Esc·포커스 상실·PC/VR 전환·컴포넌트 종료 시 즉시 해제한다. 창 밖에서 누른 버튼이나 포커스 복귀 시 남아 있는 입력으로는 다시 잠그지 않는다. [검증 기록](docs/reports/cursor-release-validation.json).

2026-12-03 사과 오버핸드 투구: PC에서 **좌클릭을 누른 채 준비하고 놓으면** 팔을 머리 옆으로 뺐다가 앞으로 뻗으며 던진다. 준비 시간에 따라 세기가 달라지고, 사과는 손이 앞으로 나온 순간 분리된다. VR에서는 **오른손 B로 사과 선택 → 그립을 쥔 채 팔을 뒤로 준비 → 앞으로 휘두르며 그립을 놓기**로 던진다. 지원되는 컨트롤러의 실제 선속도·각속도와 손목 오프셋을 사용하고, 미지원 시 추적 위치 변화로 계산한다. 최근 70ms를 시간 기준으로 반영해 버튼을 놓는 한 프레임에 속도가 사라지는 현상을 줄였다. 멈춰서 놓으면 떨어지며, 추적 끊김·일시정지·장비 전환 시 준비 동작을 취소한다. [준비 자세](docs/images/baseball-windup.png), [팔로스루](docs/images/baseball-follow-through.png), [검증 기록](docs/reports/baseball-throw-validation.json).

2026-12-03 플레이어와 사과 잡기 개선: 사과를 옆으로 가로질러 잡던 고정 손 방향을 없애고, 팔뚝에서 손목까지 이어지는 방향으로 아래에서 감싸 쥐도록 수정했다. 손목 굽힘은 30도 이내로 제한하며 손의 회전을 팔뚝에도 분배한다. 기존 CC0 캐릭터의 피부·손·얼굴은 두 단계, 의복·머리카락·신발은 한 단계로 메시를 세분화해 총 52,720개 삼각형으로 다듬고 부드러운 노멀과 직물 재질을 적용했다. 새로운 실사 모델로 교체한 것은 아니다. 사과를 쥔 동안 짧은 캐릭터 팔이 실제 컨트롤러에 닿도록 시각적 팔 길이를 보정하며, HMD와 컨트롤러 위치는 변경하지 않는다. [사과 잡기](docs/images/right-hand-apple-grip.png), [플레이어 시점](docs/images/right-hand-apple.png), [검증 기록](docs/reports/player-wrist-refinement.json).

2026-11-30 콘솔 잡는 자세 수정: 왼손을 세워 엄지와 네 손가락이 조이스틱 봉을 감싸도록 조정했다. 손 위치와 회전은 조이스틱 기울기를 따라간다. [손 자세 미리보기](docs/images/player-console-grip-close.png), [검증 기록](docs/reports/console-grip-validation.json). 최신 Windows 실행 파일은 `Builds/ConsoleGrip/FruitFlyParenting.exe`이며 상세 가구 개선도 포함한다.

2026-11-30 가구 재질 개선: 청년기·중년기와 청소년기 상담/부모 대화 자리에 Poly Haven CC0 가구 5종을 적용했다. 가죽 의자·소파, 원목 수납장, 돌 상판 커피 테이블, 천이 덮인 식탁을 사용하고 작업 책상에서는 천을 제거한다. 원본 UV와 노멀을 유지한 1K 색상·노멀·금속/매끄러움·음영 맵, 직물 러그와 러너를 연결했다. 청년기 조명은 재질의 색이 드러나도록 주황빛을 줄였다. [출처·라이선스](Assets/_Project/Art/ThirdParty/DetailedFurniture/License.txt), [중년기 가구](docs/images/detailed-furniture-middleage-seating.png), [청년기 식탁](docs/images/detailed-furniture-youngadult_dinner.png), [검증 기록](docs/reports/detailed-furniture-validation.json). 재생성: `python tools/prepare_detailed_furniture.py` → Unity 메뉴 `Fruit Fly Parenting/Art/Prepare Detailed Furniture`. 새 Windows 실행 파일은 `Builds/DetailedFurniture/FruitFlyParenting.exe`이며 이전 `FlatHUD` 빌드는 별도로 남긴다.

2026-11-30 방·복도 아트 업데이트: Kenney Furniture Kit에서 수납장·주방·소파·조명 등 34종을 추가했다. 47개 활동 구역을 넓은 가구 묶음으로 재배치하고, 벽면 가구와 러그·천장 장식을 연결했다. 영유아기는 크림색 놀이방, 아동기는 청록색 학교·놀이터, 청소년기는 남색 저녁의 음악·공부방, 청년기는 벽돌·원목과 도시 창문이 있는 집·작업실로 구분한다. 중년기는 소파·책장·식탁과 해 질 녘 창문이 있는 거실이며 기존 엔딩 소품과 연출을 유지한다. 복도에는 다음 방의 색상, 벽 조명, 창문, 벤치, 식물을 적용했다. [원본 출처와 라이선스](Assets/_Project/Art/ThirdParty/README.md), [검증 기록](docs/reports/expanded-art-validation.json). 전체 재생성·렌더 검증: `FruitFlyParenting.Editor.ExpandedArtVerification.Prepare`.

전동 휠체어·전기봉도 CC0 모델로 교체했다. 휠체어 왼쪽 앞에 조이스틱과 상태 표시 패널을 배치하여 기본 착석 시점에서 볼 수 있고, 방향키 또는 VR 왼손 스틱 입력에 따라 조이스틱이 기울어진다. PC의 전기봉은 오른쪽 시야에 보관되며 클릭하면 기존 접촉 방식으로 뻗는다. VR에서는 오른손 추적을 따른다. [에셋 출처](Assets/_Project/Art/ThirdParty/PlayerEquipment/License.txt), [착석 화면](docs/images/player-equipment-seated.png), [휠체어 외형](docs/images/player-equipment-exterior.png), [검증 기록](docs/reports/player-equipment-validation.json)을 참고한다. 에셋 재생성 메뉴는 `Fruit Fly Parenting/Art/Prepare Player Equipment`이다.

2026-11-30 주인공 캐릭터: Quaternius의 CC0 Casual Character를 전동 휠체어에 앉혔다. 청록색 상의·남색 바지에 좌석 높이와 발판을 맞춘 자세를 적용하고, 왼손은 조이스틱, 오른팔은 전기봉 위치를 따른다. 팔 길이는 늘리지 않으며 휠체어 충돌체와 HMD/컨트롤러 추적은 유지한다. 자기 시점에서만 머리를 숨기고 외부 카메라에는 얼굴이 보인다. [캐릭터 출처](Assets/_Project/Art/ThirdParty/PlayerCharacter/License.txt), [외형](docs/images/player-character-exterior.png), [검증 기록](docs/reports/player-character-validation.json). 재생성: `python tools/convert_player_character.py` 후 Unity 메뉴 `Fruit Fly Parenting/Art/Prepare Seated Player Character`를 실행한다.

2026-11-27 초파리 캐릭터 업데이트: AroniaStudios의 CC BY 3.0 Fly 모델(648개 삼각형)을 초록색 등·짙은 몸통·붉은 눈·밝은 날개로 적용했다. 성장 단계별 턱받이·모자·스카프·가방, 이동과 비행에 반응하는 날개 움직임을 추가했다. 기존 임시 몸통은 숨기고 이동·충돌·접촉 판정은 유지하며, 청소년기의 의상 변화와 중년기 엔딩에도 연결했다. 말풍선은 새 날개 높이 위에 표시된다. 원작자 표기는 배포본의 `StreamingAssets/Fly-Attribution.txt`에도 포함한다. [라이선스](Assets/_Project/Art/ThirdParty/Fly/License.txt), [게임 내 캐릭터](docs/images/fly-character-in-game.png), [검증 기록](docs/reports/fly-character-validation.json)을 참고한다. 재생성 메뉴는 `Fruit Fly Parenting/Art/Prepare Fly Character`이다.

초파리는 각 방의 실제 진행 시간에 따라 부드럽게 커진다. 몸길이는 영유아기 1.15→1.40m, 아동기 1.40→1.70m, 청소년기 1.70→2.00m, 청년기 2.00→2.25m이며 중년기에는 2.25m를 유지한다. 방 전환 시 크기가 줄지 않고 일시정지 중에는 성장도 멈춘다. 말풍선은 커진 날개 위를 따라가며 기존 이동·접촉 판정은 유지한다. [성장 비교](docs/images/fly-growth.png).

가구는 최대 2.5배를 기준으로 각 구역의 폭 3.8m·깊이 3.4m·높이 3.45m 안에 비율을 유지해 맞춘다. 중앙 동서 통로를 비워 두고, 가구 크기에 맞게 충돌 상자·NavMesh 장애물·접근 반경을 계산한다. 이동한 가구의 이전 위치가 빈 장애물로 남지 않도록 활성화된 방의 NavMesh를 한 번 다시 만든다. 씬 원본과 루트 XR 설정은 변경하지 않는다.

옷은 다운로드한 초파리의 실제 몸통 곡면을 따라 감싸는 소매 없는 조끼로 다듬었다. 몸에서 약간만 띄운 원단에 목둘레·밑단 배색을 넣고, 날개·다리·얼굴을 가리던 사람용 소매와 나비넥타이는 제거했다. 다운로드한 캡모자와 가방도 줄여 머리·몸통 가까이에 붙였다. 성장 단계별 색상과 청소년기 대체 의상은 유지한다. [의상 출처 및 라이선스](Assets/_Project/Art/ThirdParty/FlyClothing/License.txt)는 실행 파일에도 포함된다. 조끼 재생성: `python tools/fit_fly_garment.py` 실행 후 `Fruit Fly Parenting/Art/Prepare Fly Character`.

47개 활동 구역은 이름에 맞게 다시 구성했다. 산책길·공원에는 야외 배경 벽, 나무, 돌과 보도블록을 배치하고, 별보기에는 밤하늘과 망원경을 사용한다. 축구장에는 골대와 잔디, 생일상에는 케이크, 공연장에는 기타와 스피커, 합숙반에는 이층침대와 공부 책상을 배치했다. 가구는 중앙 통로를 향하며 실제 외형 크기에 맞춰 충돌 상자·NavMesh 장애물·접근 반경을 계산한다. [추가 소품 출처](Assets/_Project/Art/ThirdParty/ActivityProps/License.txt). 전체 재생성 및 검증: `FruitFlyParenting.Editor.RoomArtSetup.PrepareActivityReview`.

## 기술 스택 요약

- **엔진:** Unity (URP), XR Interaction Toolkit + OpenXR
- **1단계 타깃:** PCVR (개발/반복 속도 우선)
- **2단계 타깃:** Meta Quest 스탠드얼론 (15번 프롬프트에서 최적화)

자세한 내용은 [`docs/tech-stack.md`](docs/tech-stack.md) 참고.

## 시작하는 법

1. [`docs/spec.md`](docs/spec.md)를 읽고 게임 전체 설계를 이해한다.
2. [`prompts/README.md`](prompts/README.md)의 사용법을 따라 `prompts/01-project-setup.md`부터 순서대로 Claude Code에 지시한다.
3. 각 프롬프트의 "완료 조건"을 전부 통과해야 다음 번호로 넘어간다. 자동 테스트(EditMode/PlayMode)와 16번의 헤드리스 시뮬레이션으로 수치·엔딩·경계 조건을 검증하고, 17번에서 사람이 직접 플레이하며 느낌을 다듬는다.

## 현재 진행 상태 (2026-11-25)

- **HUD·대사 수정:** 왼쪽 한 열의 작은 상태 막대에 현재값만 표시한다. 성장일지 상자·카드 배경·우측 상단 위치 표시는 제거했다. 상호작용 대사는 연령별 말투로 바꾸고 초파리 머리 위 작은 반투명 말풍선에 표시한다. 메뉴 명칭은 ‘설정’이다. [구현·검증](docs/ui-journal-design.md). 최신 실행 파일은 `Builds/DetailedFurniture/FruitFlyParenting.exe`다.
- **17단계 진행 중:** 아이 이름표·위치 안내, PC/XR별 조작 안내, 회복 물품 표시와 세이브가 분리된 플레이테스트 기록 도구를 추가했다. [실행 안내](docs/playtest-guide.md), [세션 양식](docs/playtest-log-template.md), [검증 보고](docs/playtest-validation.md). 실제 사람의 세 스타일 전체 완주·체감 평가·관계 중심 L=100 확인은 남아 있다.
- **16단계 완료:** 씬 로드 없이 3,494회와 동일 조건 재실행을 약 130초에 검증했다. 14개 엔딩 모두 도달, 수치·중복 효과 위반 0건, 전체 로그 재현율 100%다. 도달 불가능했던 히든 엔딩의 신뢰 경로를 첫 자율 관계 방문 보상으로 보완했다. EditMode 259개와 PlayMode 76개를 검증했고, 성장 네 방의 FlyAgent 및 중년기 휠체어를 각각 5분 검사했다. [실행법·빈도표·수정 내용·검증 범위](docs/simulation-validation.md).
- **PC 조작 추가(2026-11-25):** VR 기기가 없으면 방향키/WASD로 휠체어를 전후 이동·좌우 회전하고, 마우스 오른쪽 드래그로 시점을 조절한다. 가까운 아이에게는 왼쪽 버튼을 눌러 봉을 내밀 수 있다. 설정·엔딩 버튼은 마우스로 클릭하며 Esc는 마우스 잠금 해제다. VR 기기가 활성화되면 기존 왼손 스틱/오른손 봉으로 전환한다. 새 Windows 실행 파일은 `Builds/PC/FruitFlyParenting.exe`다. 프롤로그 60초 동안은 기존 연출대로 이동을 잠근다. 전체 PlayMode 74개 통과 후, 씬의 끊어진 참조를 정리하고 PC·편안함 통합 11개와 씬 감사 5개를 재검증했다. Windows 실행본은 기존 OpenXR/XRI 격리 프로젝트로 빌드했으며 루트 Meta XR 설정은 유지했다. [검증 범위](docs/reports/desktop-controls.json).
- 15에서 **Quest 2·72Hz 임시 기준**, Android OpenXR/Vulkan/ARM64/IL2CPP 설정, 별도 URP 품질, 정적 배칭·조명·접근 피드백 최적화와 개발용 성능 기록을 추가했다. `scripts/Build-Quest.ps1`로 독립 복사본에서 APK를 빌드한다. 보유 기종은 미확인이고 연결된 HMD가 없어 설치·실제 프레임 및 드로우콜·F8 입력 검증은 남아 있다. [예산·측정 범위·빌드·검증 보고](docs/quest-performance.md)를 참고한다.
- Unity `6000.6.2f1`에서 02~12의 본편, 13 커넥톰 독립 시각화, 14 편안함·접근성 패스를 구현했다. 13의 데이터 버전·라이선스·전처리 규칙은 [데이터 명세](docs/connectome-data-spec.md)에 고정한다. 실제 HMD 수동 검증은 아래와 같이 남아 있다.
- 14에서 스틱 해제 즉시 정지, **왼손 Y / 휠체어 설정 버튼**으로 여는 편안함 메뉴, 회전 속도·비네팅·암전 중 높이 보정과 PlayerPrefs 저장을 적용했다. 공개 수치 변화는 **▲/▼ + 부호 + 색**, 감전·망설임·흡연은 자막으로도 표시한다. 본편 7개 씬·133개 물품 슬롯에 접근 그림자/소리와 첫 방문 조명 감소를 적용했다. [스펙 8장 감사·기본값·검증 범위](docs/vr-comfort-audit.md)를 참고한다.
- 13은 FAFB v783의 실제 뉴런 **17개/연결 16개**, 기억 모티브 **5개/연결 4개**를 전환하는 데스크톱 실험이다. `Experimental_ConnectomeViewer.unity`는 본편 빌드에서 제외한다. **`scripts/Build-Connectome.ps1 -Test`**로 XR 패키지 없이 독립 프로젝트를 생성·검증·빌드한다. **M** 전환, **Space** 빛 일시정지, **R** 초기화, 우클릭 드래그/좌우 화살표 회전, 휠 확대. [구현·검증 보고](docs/tech-stack.md#16-13-커넥톰-독립-시각화)를 참고한다.
- URP 렌더러를 모든 품질 레벨에 연결했다. 실제 GPU 렌더링 테스트에서 빈 화면·분홍색 셰이더 오류가 없음을 확인했다.
- `RoomShell.prefab`은 저장된 `RoomShellNavMesh.asset`을 참조한다. 초파리는 가구 중심 대신 상호작용 영역 내 도달 가능한 바닥 점으로 이동한다.
- `00_Bootstrap`, `03_RoomShellTest`에 XR Origin을 포함한 `WheelchairRig.prefab`을 배치했다. 왼손 스틱이 XRI Continuous Move/Turn을 구동하고 오른손에는 버튼 없이 접촉하는 전기 봉이 고정된다. 휠체어 폭은 0.8m이며 가감속을 적용했다.
- 범퍼는 이동 중에만 1초 간격으로 약한 밀기를 적용한다. 전기 봉은 접촉 중 중복을 제거하고 완전히 뗐다 다시 대면 즉시 별도 접촉으로 센다. 두 소스의 스트레스·신뢰·최근 60초 집계를 공유하고, 연속 4회 접촉 시 12초 동안 밀림에 저항한다. [04 구현 및 검증 보고](docs/tech-stack.md#7-04-휠체어전기-봉접촉-모델)를 참고한다.
- `01_Infant`를 기본 시작 씬으로 등록했다. 물품 9개 최초 방문 효과·재방문 대사, 8분 문 개방, 10분 새 효과 종료, 체크포인트 저장을 연결했다. 당시의 초반 90초 개입 제한은 2026-11-25 사용자 요청으로 제거하여 모든 성장 방에서 도구를 바로 사용할 수 있다. 관찰 후 출구까지 운전한 당시 자동 플레이스루는 게임 시간 약 **8분 17초**, 개입 없이 서로 다른 물품 **9개**를 경험했다. [05 구현 및 검증 보고](docs/tech-stack.md#8-05-영유아-방--첫-손길)를 참고한다.
- 06에서 복도 임시 화면을 **폭 4m·길이 14m의 실제 복도**로 교체했다. 이번 방의 실제 방문 3개와 아이 대사, 개입·밀려남의 흔적을 표시한다. 회상→내레이션→실루엣 구간을 왼손으로 운전하고, 같은 씬의 다음 방으로 진입한다. 카메라 강제 이동 없이 실제 시간 0.75초 페이드와 소리 크로스페이드를 적용했다. [구현·검증·스크린샷](docs/tech-stack.md#9-06-복도와-방-전환)을 참고한다. 09에서 아동기 게임플레이와 복도 2를 연결했다.
- 07에서 반항 R, ★ 물품 최초 효과 ±25, 방향에 따른 강제 훈련, 서로 다른 성취 물품 3·4·5번째의 반복 훈련, 60초 관찰 회복을 연결했다. R=100에서도 전기 봉 4회로 순응하며, 도달 가능한 경로로 이동한 뒤 2초 방문 완료 또는 8초 만료 시 자율 이동으로 돌아간다. 청소년기 특별 이벤트는 10번에서 출구 개방 시 R을 확정해 사용하는 API까지 준비했다. [상태 전이·수치·각도·검증 보고](docs/tech-stack.md#10-07-반항강제반복-훈련방향-순응)를 참고한다.
- 08에서 실제 저지·방문 결과를 태그 기억으로 저장하고 자율 선택에 반영했다. 시기별 균등 탐색 하한을 유지해 회피가 높아도 접근을 금지하지 않는다. 같은 시드 20,000회 비교에서 놀이 선택은 개입 없음 5,031회 / 이전 방에서 반복 저지 3,100회였다. **F8**로 선택 이유·확률·시드를 볼 수 있으며 Windows 개발/릴리즈 플레이어의 표시·비표시를 각각 검증했다. [학습 로그·확률 공식·빌드 검증](docs/tech-stack.md#11-08-태그-선호회피-학습)을 참고한다.
- 09에서 하나의 연결된 방에 교실·놀이터와 **일반 8개/★ 4개 물품**을 배치했다. ★ 물품은 2초 망설임 후 체류 효과를 적용하며, **3분 30초의 종이비행기 사건**은 당시 방문·신뢰에 따라 세 장면으로 나뉜다. 복도 2 회상과 영유아·아동기 종료 Stress 저장을 연결했다. [좌표·분기·종료 기록 보고](docs/tech-stack.md#12-09-아동기-방--놀이터와-첫-약속)를 참고한다.
- 10에서 청소년기 **일반 8개/★ 5개 물품**, 외형만 바꾸는 히든 의상, 절도 제안의 비행기록, 선호·저지·30초 기다림 대사를 구현했다. 문 개방 순간 R≥60이면 카메라를 강제 이동시키지 않고 **12초 비행·흡연·소화 연출**을 한 번 재생한다. 복도 3 사진·낙서·그림자는 신뢰를 반영한다. [트리거·임계값·검증 보고](docs/tech-stack.md#13-10-청소년기-방--갈림길)를 참고한다.
- 11에서 청년기 **일반 8개/★ 5개 물품**, 고위험계약·연락차단·퇴사·도박파산, 편지·일터의 회복 경로를 연결했다. 도박은 6초 몽타주 후 손실을 한 번만 적용하며 T<30에서는 도구 접촉 후 15초간 기존 활동을 유지한다. 복도 4에 마지막 편지와 아이가 여는 문을 표시하고, 실제 퇴장 시 불변 `FinalYoungAdultSnapshot`을 저장한다. [배치·플래그 규칙·검증 보고](docs/tech-stack.md#14-11-청년기-방--자기-방)를 참고한다.
- 12에서 **14개 엔딩을 청년기 종료 스냅샷과 우선순위로 판정**하고, 결과별 거실 소품·실제 S/R/T 변화 상위 3개 경험·아이의 한마디·개입 요약을 연결했다. 중년기 마지막 15초는 조용히 둘러보는 시간이며 이후 시선으로 여섯 방의 회고 갤러리와 새 회차 시작을 선택할 수 있다. 기본 시작점에 60초 프롤로그를 추가했다. [판정·방문 집계·소품 매핑·검증 보고](docs/tech-stack.md#15-12-중년기-방과-14개-엔딩)를 참고한다.
- EditMode **240/240**, PlayMode **62/62** 통과(실패·생략 0개). 12의 모델 검사 36개와 씬 통합 검사 4개를 포함하며 기존 02~11 회귀 검사도 통과했다. 프롤로그부터 엔딩·갤러리까지 실제 자율 방문과 휠체어 입력으로 자동 완주했고 방별 종료값을 [기록](docs/reports/step12-playthrough.json)했다. 청년기 NavMesh는 154개 삼각형, 청소년기는 158개, 아동기는 148개, 기존 쉘은 116개이며 각각 연결 영역 1개다. Windows 개발·릴리즈 플레이어 빌드와 실행은 08에서 검증했으며, 09~12는 에디터 모델·씬 통합 검증을 수행했다. 실제 HMD 전체 수동 완주는 남아 있다.
- 이 PC에는 OpenXR 런타임과 연결된 HMD가 없어 양안 출력·실제 컨트롤러 추적을 검증하지 못했다. 15단계에서는 설치된 Android Build Support로 APK 생성 및 구조 검증을 수행한다. 사용자 Standalone Meta XR 설정의 MRUK 실행 문제와 실기기 검증은 남아 있다.

Unity에서 `Assets/_Project/Scenes/00_Bootstrap.unity`를 열고 Play하면 프롤로그부터 시작한다. 이후 PC 방향키/WASD 또는 VR 왼손 스틱으로 성장 방의 출구와 복도를 운전해 중년기 거실과 엔딩에 도착한다. 성장기부터 바로 시작하려면 `01_Infant.unity`, `03_Childhood.unity`, `04_Adolescence.unity`, `05_YoungAdult.unity`를 연다. `06_MiddleAge.unity`는 청년기 종료 스냅샷이 있어야 결과를 표시한다. 엔딩·설정 버튼은 PC에서 마우스 클릭, VR에서 2초 시선 머무르기로 선택한다. PC 시점은 마우스 오른쪽 버튼을 누른 채 움직여 조절하며 차체 방향은 좌우 방향키로 돌린다. `03_RoomShellTest.unity`는 기존 방·접촉 검사용으로 유지한다. 자동 테스트는 에디터를 닫은 뒤 프로젝트 루트에서 실행한다:

```powershell
.\scripts\Test-Project.ps1
```

결과는 `Logs/editmode-results.xml`, `Logs/playmode-results.xml`에 저장한다. 영유아 방의 물품별 최초 방문 로그는 `Logs/infant-first-visits.txt`, 플레이스루 시간은 `Logs/infant-playthrough.txt`, 화면 캡처는 `Logs/infant-room.png`와 `Logs/infant-corridor.png`다. 기존 방 캡처는 `Logs/room-render.png`에 저장한다. `Logs/`는 Git에서 제외한다. 설정 복구 방법과 검증 범위는 [기술 스택 문서](docs/tech-stack.md#6-현재-설정과-재검증)를 참고한다.

복도 재생 기록은 `Logs/corridor-playthrough.txt`, 서로 다른 두 회차의 원본 로그는 `Logs/corridor-recap-a.json`, `Logs/corridor-recap-b.json`이다. 검증한 복도·회상·다음 방 스크린샷은 `docs/images/`에도 보관한다.

## 진행 단계 한눈에 보기

| 단계 | 내용 |
|---|---|
| 01~03 | 프로젝트 셋업, 핵심 데이터 아키텍처, 방 쉘/NavMesh |
| 04 | 도구(사랑의 매)와 기본 스트레스 공식 |
| 05~06 | 영유아 방 수직 시연, 복도/전환 시스템 |
| 07~08 | 반항·강제훈련·순응 상태머신, 선호/회피 학습 |
| 09~12 | 아동·청소년·청년·중년 방, 14개 엔딩 분기 |
| 13 | 초파리 뇌지도(FlyWire 커넥톰) 시각화 — 별도 실험 빌드 |
| 14~15 | VR 편안함/접근성 감사, Quest 최적화 |
| 16~17 | 자동 시뮬레이션 전수 검증, 수동 플레이테스트·밸런스 |

게임 수치·태그·서사·엔딩 규칙은 이 기획을 위해 창작된 것이며, FlyWire 커넥톰 데이터(7장)는 연출·시각화 참고 자료로만 쓰이고 실제 초파리 행동이나 인간 발달을 재현한다고 주장하지 않는다.
