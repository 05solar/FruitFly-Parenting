# Quest 3를 PC에 연결해 실행

2026-11-30. 사용 기기: Meta Quest 3. 방식: Windows PC에서 실행하는 Quest Link.
참고 자료: 사용자가 제공한 `18.0 HMD 환경설정.pptx` 전체 30쪽, 특히 13쪽과 26~29쪽.

## 현재 확인한 상태

### 2026-11-30 현재 Windows 계정의 Link 시작 오류

- LinkTest Windows 계정에서는 Link 연결 성공을 사용자가 확인했다. 주 계정에서는 재설치 후에도 `OVRServer_x64.exe`가 반복 종료됐다(208.0.84.535, 예외 `0xc0000409`).
- 주 계정의 라이브러리 등록을 복원하는 것만으로는 해결되지 않았다. 같은 주 계정에서 사용자 폴더를 영문 junction 경로로 읽도록 실행하자 런타임과 Link 앱이 유지되고 연결 방법 선택 화면까지 열렸다. 사용자 경로 처리와 관련된 문제로 추정하며, Meta 내부의 정확한 결함은 확인하지 않았다.
- 현재 계정 전용 실행기는 `scripts/Start-MetaLinkCurrentUser.ps1`, 서비스 복원 도우미는 `scripts/Watch-MetaLinkService.ps1`이다. 바탕 화면의 **Meta Link - 현재 계정** 바로가기로 실행한다. 최초 실행 시 서비스 제어를 위한 Windows 관리자 확인이 표시될 수 있다.
- 실행기는 동일 계정의 프로필에 대한 `C:\Users\Public\Documents\MetaLinkProfileAlias` junction을 사용한다. 자식 프로세스의 USERPROFILE/APPDATA/LOCALAPPDATA만 변경하며, Windows 계정 이름과 실제 프로필 폴더는 바꾸지 않는다. 실행 중 OVRService를 잠시 멈추고 동일 사용자의 런타임을 직접 실행한다. 실행기가 끝나면 도우미가 원래 서비스를 복원한다. 서비스 시작 유형은 변경하지 않는다.
- 진단 상태는 `%LOCALAPPDATA%\MetaLinkCurrentUser\state.json`에 저장한다. 원래 Meta 바로가기는 기존 경로로 실행하므로 같은 오류가 재발할 수 있다. 앱 시작 복구와 실제 헤드셋 Link 스트리밍 성공은 별도로 확인한다.

### 프로젝트 설정 기록

2026-12-01 실행 오류 후속 조치: 전날 수정본 실행 시 MRUK의 자동 초기화에서 `CreateGlobalContext` 실패와 `Illegal byte sequence` 오류가 발생한 뒤 종료됐다. 프로젝트에서 MRUK와 기타 All-in-One 모듈을 참조하지 않는 것을 확인하고, `Packages/manifest.json`의 Meta All-in-One 의존성을 같은 버전(209.0.0)의 Core 의존성으로 교체했다. Android용 OVRPlugin 의존성은 Core로 유지한다. Windows 빌드를 다시 생성하고 앱이 실제 게임 초기화까지 진행해 실행 상태를 유지하는 것을 확인했다. 확인 시점에는 헤드셋 세션이 준비되지 않아 데스크톱 모드로 실행됐다(`Logs/quest-link-player-20261201-111050-035-fixed.log`).

2026-11-30 VR 회전·눈높이 수정:

- `Builds/ConsoleGrip/FruitFlyParenting.exe`를 다시 빌드했다. VR 기본 회전은 30도 스냅 회전이며, 스틱을 중립으로 놓아야 다음 회전이 가능하다. 데스크톱 조작은 기존 연속 회전을 유지한다. 왼손 Y 설정 메뉴에서 VR 연속 회전도 선택할 수 있다.
- 실제 머리 추적과 착용 상태가 확인되고 높이가 안정되면, 화면을 어둡게 가린 상태에서 휠체어 기준 눈높이 1.20m로 한 번 보정한다. 카메라와 양손이 함께 속한 XR 하위 원점만 이동한다. 이후 고개 움직임은 그대로 추적한다. Y 메뉴에서 재보정 및 ±5cm 미세 조절이 가능하다.
- 이전 높이 설정은 추적 원점 오차를 보상하던 값이므로 v2 설정으로 이행할 때 초기화한다. 새 미세 조절 범위는 ±35cm이며 원점 보정과 별개다.
- 빌드를 막던 PC용 `MetaHandTrackingDataSourceFeature`의 충족되지 않은 의존성을 발견해 해당 선택 기능을 껐다. 이 게임의 Touch 컨트롤러 입력 프로필은 유지했다.
- EditMode 관련 검사 27개 통과, Windows 빌드 성공(`Logs/build-vr-comfort-final.log`). PlayMode 자동 검사는 Unity.exe의 `ucrtbase.dll / 0xc0000409` 충돌로 보고서를 생성하지 못했다. 수정본의 실제 착용 시 회전과 높이 체감은 후속 확인이 필요하다.

- Unity 6000.6.2f1, Android SDK/NDK/OpenJDK 설치됨. 이번 PC 실행에는 APK 빌드가 필요하지 않다.
- 프로젝트의 Windows OpenXR 로더와 시작 시 XR 초기화가 설정되어 있다.
- Oculus Touch 및 Meta Quest Touch Plus 입력 프로필이 활성화되어 있다. 모의 런타임은 꺼져 있다.
- 기존 XRI 휠체어 리그에 머리/손 추적과 VR 입력 전환이 구현되어 있다. PPT의 샘플용 Camera Rig를 추가하면 중복되므로 추가하지 않는다.
- PC GPU: NVIDIA GeForce RTX 4070.
- 최초 점검에서 Meta Link 서비스와 등록된 OpenXR 런타임이 없었다. 공식 Link 설치 파일을 내려받고 Meta Platforms의 유효한 서명을 확인한 뒤 설치 프로그램을 실행했다. 설치·로그인 완료는 사용자 확인이 필요하다.
- 최신 게임: `Builds/ConsoleGrip/FruitFlyParenting.exe`. 가구 개선과 콘솔을 감싸 쥐는 자세 포함.
- 실제 헤드셋 화면과 양손 추적은 아직 검증하지 않았다. ADB 목록은 비어 있었지만 ADB는 PC Link 연결 성공 여부의 판정 기준이 아니다.

## 사용자가 할 일

1. 열린 Meta Horizon Link 설치창에서 설치를 마친다. Windows 권한 요청이 나타나면 허용한다. 설치 후 헤드셋에서 쓰는 Meta 계정으로 로그인한다.
2. Quest 3를 켜고 데이터 전송 가능한 USB 3 케이블로 PC에 연결한다. 처음에는 유선으로 진행한다. Link PC 앱의 Devices에서 Quest 3를 추가하고 USB 연결 테스트를 실행한다.
3. Link PC 앱의 Settings > General > OpenXR Runtime에서 **Set Meta Horizon Link as active**를 선택한다. 버전에 따라 앱 이름은 Meta Quest Link로 표시될 수 있다. 자체 빌드 실행이 차단되면 General의 Unknown Sources도 허용한다.
4. 개발 기능을 시험할 때는 Settings > Developer의 Developer Runtime Features를 켠다. 구버전에서는 Beta 탭에 있을 수 있다. 이 게임의 기본 VR 실행에는 패스스루·눈/얼굴 추적 옵션을 모두 켤 필요가 없다.
5. 헤드셋을 착용하고 Settings에서 Quest Link를 찾아 켠다. PC를 선택하고 **Launch / 실행**하여 PC Link 공간으로 들어간다. 컨트롤러 두 개도 켠다.
6. 프로젝트 폴더의 PowerShell에서 아래 명령을 실행한다. 기존 게임 창은 정상 종료 후 다시 열린다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Start-QuestLink.ps1
```

진단만 하려면 `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Start-QuestLink.ps1 -CheckOnly`를 사용한다. 진단의 `PcPrerequisitesReady`는 PC의 런타임·서비스·실행 파일 확인이며 헤드셋 연결 보장은 아니다.

## Unity 에디터에서 Play하려면

- 이 프로젝트를 연 뒤 File > Build Profiles에서 **Windows**를 활성화한다. Android/Meta Quest 프로필로 바꾸는 것은 헤드셋에 APK를 설치할 때의 절차다.
- Edit > Project Settings > XR Plug-in Management의 PC 탭에서 OpenXR와 Initialize XR on Startup을 확인한다.
- OpenXR에서 Oculus Touch Controller Profile / Meta Quest Touch Plus Controller Profile을 확인한다.
- `Assets/_Project/Scenes/00_Bootstrap.unity`를 열고, 헤드셋의 Link 연결을 먼저 완료한 뒤 Play한다.
- Link 런타임을 바꾼 직후라면 Unity 에디터를 다시 연다.

## 연결 확인과 문제 해결

- 고개를 움직일 때 게임 시점이 따라가고, 왼손 스틱으로 휠체어가 움직이며 오른손 도구가 추적되는지 확인한다.
- PC 바탕화면의 평면 게임 창만 보인다면 게임을 종료하고 **헤드셋 안에서 Link 실행 → 게임 재실행** 순서로 진행한다.
- `Logs/quest-link-player-*.log`에서 입력 모드와 OpenXR 오류를 확인한다. `XR_ERROR_RUNTIME_UNAVAILABLE`이면 Link 설치와 활성 OpenXR 런타임부터 점검한다.
- USB 장치가 안 잡히면 데이터 케이블/다른 PC USB 포트로 다시 연결하고 Link 앱의 USB Test를 사용한다.
- PPT의 개발자 인증, 휴대폰의 개발자 모드, USB 디버깅 승인은 주로 APK 설치/ADB 디버깅 경로의 준비다. PC Link용 USB 연결과 USB 디버깅 승인은 서로 다른 절차다. 강의의 조직 링크는 특정 조직이므로 그대로 가입 대상으로 사용하지 않는다.

공식 참고: [Meta의 Link 개발 설정](https://developers.meta.com/vr/documentation/unity/unity-link/), [Meta의 기기·소프트웨어 설정](https://developers.meta.com/vr/documentation/unity/unity-software-setup/).

## 2026-12-01 실내 공간 수정

이전 고해상도 가구는 일부 후기 성장 단계에만 적용되어 첫 영유아 방에서는 변화가 거의 보이지 않았다. 이번 변경은 영유아·아동·청소년·청년 4개 방에 적용한다.

- 실제 바닥과 벽 충돌 범위를 24×22m에서 24×32m로 확장했다. 동서 출입문과 복도 접점은 유지하고 남북 방향으로 각각 5m 늘렸다. RoomCoordinates의 저작용 기본 좌표와 실행 시 확장된 실내 크기는 구분된다.
- 초기 단계에도 상세 책상·수납장·소파 모델을 적용하고, 활동 가구의 최대 높이를 2.35m로 조절했다. 활동 위치 사이 간격도 확장했다.
- 원목 바닥·하부 벽 패널, 미세 질감의 벽지, 커튼, 간접조명, 창밖 입체 정원을 추가했다. 배경에 붙어 있던 야외 활동 벽판과 지지대 없이 떠 있던 구형 장식은 표시하지 않는다.
- PremiumInteriorVerification.Review에서 실행 시 가구/충돌 배치를 사용해 4개 방 크기, 상세 가구 포함 여부, 활동 위치 총 47곳 및 양쪽 출입문까지의 완전한 NavMesh 경로를 검증했다. 결과: Logs/PremiumInterior/validation.txt. 시점별 이미지: Logs/PremiumInterior/*-wide.png 및 *-seated.png.
- 이번 실내 확장은 프롤로그와 중년 엔딩에는 적용하지 않았다. 실제 헤드셋의 성능·체감은 별도 확인이 필요하다.
- Windows 빌드 성공: Logs/build-premium-interior.log. Builds/ConsoleGrip/FruitFlyParenting.exe 재실행 후 VR 초기화와 눈높이 1.20m 보정을 확인했다. 이후 Link 세션이 IDLE로 전환되어 프롤로그 화면에서 대기 중이다. 실행 로그: Logs/premium-interior-player-20261201-115040.log. 첫 방의 실제 헤드셋 화면은 아직 확인하지 않았다.

## 2026-12-01 PC 자유 이동 조작

PC의 WASD/방향키를 차체 회전 방식에서 화면 기준 전후좌우 평행 이동 방식으로 변경했다. A/D는 옆으로 이동하고, 시점은 기존 우클릭 드래그로 회전한다. 가속과 충돌 처리는 기존 XRI 이동 제공자를 사용하며, 대각선 속도는 직선 속도로 제한하고 키를 놓으면 즉시 정지한다. VR 스틱의 스냅 회전 조작은 유지한다.

PlayMode 이동 통합 테스트 2개 통과: 옆 이동 시 차체 회전 없음, 정지, 벽 충돌, 메뉴 일시정지, 기울이고 돌린 시점 기준 이동, 수평 높이 유지 및 대각선 속도. 결과 파일은 Logs/desktop-strafe-tests-verified.xml이다. 속도 비교는 가속이 끝난 뒤 장애물이 없는 별도 바닥에서 수행한다.
## 2026-12-01 VR 콘솔 자유 이동

왼손 스틱을 휠체어 기준 전후좌우·대각선 이동 전용으로 변경했다. 머리/오른손 자세가 이동 기준을 바꾸지 않으며, 스틱 기울기 크기에 따라 속도를 조절하고 대각선 최고 속도는 직선과 동일하다. 데드존 내 입력 및 중립 입력에서는 정지한다. PC는 기존 화면 기준 WASD 이동을 유지한다.

회전 입력은 오른손 스틱의 좌우 축으로 분리했다. 기본 30도 스냅, 중립 복귀 후 다음 회전, 메뉴/높이 보정 중 입력 차단을 유지한다. 기존 연속 회전 설정도 오른손 스틱에 적용된다. 오른손 도구 동작과 왼손 Y 설정 메뉴는 유지한다.

PlayMode 통합 테스트 6개 통과(Logs/vr-free-movement-tests.xml): VR 8방향 이동·고개 회전 독립성·대각선 속도·중립/작은 입력 정지·일시정지, 양손 이동/회전 분리, 스냅 회전 재입력 조건, 연속 회전 설정 및 PC 이동 회귀 검사. 실제 헤드셋 착용 체감은 자동 테스트와 별도로 확인해야 한다.
- 새 Windows 빌드 성공: Logs/build-vr-free-movement.log. 실행 확인: Logs/vr-free-movement-player-20261201-132442.log. 실행 시 OpenXR가 XR_ERROR_FORM_FACTOR_UNAVAILABLE을 반환해 현재 PC 입력 모드로 대체 실행 중이다. VR 조작 확인은 헤드셋에서 Link 연결 후 재실행해야 한다.

## 2026-12-01 모든 방 테스트 모드

실행 인자 `-open-rooms`로 영유아·아동·청소년·청년의 출구를 입장 즉시 개방한다. 일반 실행에서는 기존 문 개방 시간 조건을 유지한다. 테스트 모드에서는 프롤로그를 자동으로 넘어가며, 활동 시간 제한과 아이의 강제 출구 이동, 출구를 막는 청소년/청년 연출을 생략한다. 중년 방은 입장 후 엔딩을 자동 재생하며, 테스트 중에는 이동을 계속 허용한다.

설정 메뉴(PC 오른쪽 위 설정 / VR 왼손 Y)에 영유아·아동·청소년·청년·중년 방 선택 버튼이 나타난다. PC에서는 클릭, VR에서는 2초 시선 유지로 선택하며 암전 후 장면을 이동한다. 방 선택으로 이전 방을 다시 방문할 수 있고 일반 출구/복도 경로도 동작한다. 테스트 저장은 실행별 `room-test-<id>.json`으로 분리한다.

PlayMode 검사 통과: 5개 방 버튼을 이용한 이동, 실제 출구 충돌 제거, 이동 복원, 중년 자유 이동, 영유아→복도→아동 전환, 일반 RoomTimeline의 원래 잠금 조건 및 테스트 저장 경로. 결과: Logs/open-rooms-tests.xml.
- 빌드 성공: Logs/build-open-rooms.log. -open-rooms 실행 확인: Logs/open-rooms-player-20261201-152527.log. 프롤로그 자동 통과 후 영유아 방 로딩을 확인했다. 실행 시 헤드셋이 인식되지 않아 현재 PC 입력 모드다.

## 2026-12-01 엔딩 위치 안내와 방별 가구 구분

중년 엔딩 입장 시 주변광과 환경 반사를 낮추고, 로컬 좌표 (12, 0, 10.5)에 따뜻한 스포트라이트와 반경 1.1m 금빛 원을 표시한다. 입장 암전이 끝난 뒤 3초가 지나면 자동 재생하며, 그 전에 원에 들어가면 즉시 시작한다. 원은 감상 위치 안내이며 필수 진행 조건이 아니다. 모든 방 테스트 모드에서도 자동 진행하며 이동은 유지한다. 일반 플레이도 감상 위치 밖에서 자동 시작했을 때는 자유롭게 가까이 갈 수 있다.

Poly Haven의 CC0 가구 모델 10종을 추가로 내려받고 2K 텍스처를 적용했다. 청소년은 금속 책상·학교 의자·데이베드, 청년은 미드센추리 의자·라운지 소파·별도 커피 테이블, 중년은 클래식 소파·흔들의자·빈티지 수납장·조각 테이블로 구분한다. 자산별 출처와 라이선스는 Assets/_Project/Art/ThirdParty/DetailedFurniture/catalog.json 및 License.txt에 기록했다. 내려받은 sofa_03 대신 청년 중앙에는 기존 sofa_02를 최종 사용한다.

성장기 활동 가구 47곳을 벽 주변으로 재배치하고 중앙에는 청소년 책상/의자, 청년 소파/테이블 각각 2개만 배치했다. 공부·작업·음악·식사·휴식·정원에 맞춘 벽 패널, 타일, 바닥 마감과 국부 조명을 붙였다. 청소년은 청회색 벽과 콘크리트, 청년은 세이지 벽과 밝은 목재 바닥, 중년은 짙은 녹색 벽·목재 패널·헤링본 바닥과 벨벳 커튼을 사용한다. 일부 활동 소품과 캐릭터는 기존 스타일을 유지한다.

최고 이동 속도는 PC 3.2→4.8m/s, VR 0.8→1.6m/s로 올렸다. 가속, 입력을 놓았을 때 정지, 대각선 속도 제한, 스냅 회전은 유지한다.

검증: Logs/distinct-interiors-tests.xml의 PlayMode 테스트 7개 통과. 엔딩 위치 밖 대기/안쪽 진입, 세 종류 엔딩 완료와 조용한 마지막 15초, 5개 방 이동과 출구, PC·VR 이동과 회전 회귀를 확인했다. Logs/PremiumInterior/validation.txt에서 성장기 방 4개와 활동 지점 47곳 및 양쪽 문까지 NavMesh 경로를 확인했다. 실제 HMD 착용 시 가독성과 프레임 성능은 자동 테스트와 별도다.

최종 빌드 성공: Logs/build-distinct-interiors.log. Builds/ConsoleGrip/FruitFlyParenting.exe를 모든 방 테스트 모드로 재실행했다. 실행 로그 Logs/distinct-interiors-player-20261201-155624.log에서 변경된 4개 성장기 실내 로딩과 영유아 방 진입을 확인했다. 시작 시 OpenXR가 XR_ERROR_FORM_FACTOR_UNAVAILABLE을 반환했고, 최종 입력 모드는 PC 키보드/마우스다. 검토 이미지: docs/images/distinct-adolescence.png, distinct-youngadult.png, ending-spotlight.png.

## 2026-12-01 자동 재생 및 가구 방향 재수정

기존 엔딩은 금빛 원 진입을 필수로 기다렸고 대사를 방 안 고정 판에만 표시했다. 이제 방 진입 전환이 완료된 후 3초에 자동 재생한다. 원에 먼저 진입하면 즉시 시작한다. 메뉴를 연 동안에는 대기 시간을 진행하지 않는다. 장면 설명은 화면 자막으로 먼저 표시하고 8초 후 아이의 대사로 전환하며, 마지막 조용한 15초에는 자막도 숨긴다. 시작 로그는 ENDING_AUTOPLAY_STARTED다.

기존 가구 교체 목록에 빠진 수납장·벤치·보조 의자·침대를 포함해 시기별 매핑을 확장했다. 새 원본 drawer_cabinet, painted_wooden_bench도 추가했다. 실제 생성된 MeshFilter의 원본 경로를 대조한 결과 청소년 상세 가구 6종과 청년 상세 가구 5종 사이에 공통 모델이 없다. 책·화분·스포츠 장비 같은 활동 소품까지 모두 다른 종류로 바꾼 것은 아니다.

원본 모델을 앞뒤에서 렌더링해 +Z가 사용 면인 책상·수납장·소파·의자를 확인하고, 활동 배치의 사용 면인 -Z로 정규화했다. 휴식 의자는 통로, 책상·식탁 의자는 해당 테이블을 향한다. 게임기의 원본 사용 면은 -X라 별도로 보정했고 골대의 불필요한 180도 회전을 제거했다. 각 활동 배치의 뒤쪽을 벽 패널 앞 8cm 지점으로 맞췄다. 네 벽의 검토 이미지는 Logs/PremiumInterior/*-wall-*.png, 원본 방향 검토는 Logs/FurnitureFacing/에 있다.

검증: Logs/ending-autoplay-corrections-tests.xml의 PlayMode 테스트 4개 모두 통과. 방 선택을 통한 중년 진입과 실제 청년→복도→중년 진입에서 금빛 원에 가지 않아도 시작함을 확인했다. 세 엔딩의 자동 완료·마지막 무음 시간, 선택 대사, 갤러리와 재시작도 확인했다. 최종 실내 검증은 47개 활동 경로, 출입문, 책상·수납장 앞면 방향 및 청소년/청년 모델 중복 여부를 검사한다.

빌드 완료: Logs/build-ending-furniture-corrections.log. 모든 방 테스트 모드로 재실행했고 영유아 방 로딩과 실행 응답을 확인했다(Logs/ending-furniture-corrections-player-20261201-161646.log). 현재 입력은 PC 모드이며 실제 HMD 확인은 수행하지 않았다. 빌드 시 Meta 후처리가 기존 RuntimeActionBindings.json 복사에서 이미 존재한다는 메시지를 남겼지만 최종 빌드는 성공했다. 이번 수정은 입력 바인딩을 변경하지 않는다.

## 2026-12-01 엔딩 대기 시간·실물 비율·복도 마감

기존 실행 로그에는 ENDING_AUTOPLAY_STARTED 후 ending_card가 기록되었다. 진행 자체가 정지한 것은 아니었지만, 180초 동안 대사 두 줄만 표시해 긴 정지처럼 보였다. 엔딩 길이를 45초로 줄이고 진행 단계·남은 시간·진행 막대·'엔딩 결과 보기' 버튼을 추가했다. 마지막 15초에는 기존처럼 대사를 숨기고 결과까지의 남은 시간만 안내한다. 결과 버튼은 최종 스탯을 바꾸지 않으며 중복 완료 이벤트를 만들지 않는다. VR 결과 카드와 갤러리는 고정된 좌석 좌표 대신 현재 시야 앞 2.5m에 한 번 배치하고 월드에 고정한다.

폭 기준으로 개별 축소하던 의자를 식탁 높이에 맞춰 다시 비례 조절했다. 모델별 좌판 높이 비율을 적용해 좌판이 상판 높이의 약 60%가 되도록 했다. 청소년·청년의 책상/식탁은 0.78m, 좌판은 약 0.47m이며 활동 구역의 폭·깊이·높이 한도도 유지한다. 중복 보조 의자와 바닥에 작게 놓이던 장식 수납장, 반복 러그를 제거했다.

복도는 넓은 석재 판, 아이보리 직물 벽지와 미세한 자카드 노멀, 목재 하부 패널, 얇은 황동 마감, 따뜻한 조명으로 다시 제작했다. 빨간 원본 직물 색은 사용하지 않고 무늬의 노멀만 중성 벽지에 적용한다. 작은 반복 타일, 촘촘한 나무살과 작업벽 구멍, 각진 나무·바위 장식을 단순화했다. 복도 장식 프리팹은 360삼각형이며 기본 충돌 셸·텍스트·기존 게임 캐릭터까지 포함한 전체 장면 수치는 아니다.

검증: Logs/refined-ending-tests.xml 6개 통과(정상 속도 45초 자동 완료, 결과 버튼 중복 방지, 세 엔딩, 선택 대사, 갤러리/재시작, 방 선택/복도 진입). Logs/PremiumInterior/validation.txt에는 실제 식탁·좌판 높이와 47개 활동 경로, 가구 방향, 시기별 원본 중복 검증을 기록했다.

VR 시야 앞 결과 배치·갤러리 회귀 검사 2개도 통과했다(Logs/ending-result-placement-tests.xml). 최종 빌드: Logs/build-refined-final.log. 실행 파일의 PC 모드에서 설정 메뉴를 통한 중년 진입을 확인했고, Logs/refined-final-player-20261201-164753.log에 ENDING_AUTOPLAY_STARTED, ENDING_RESULT_SHOWN 및 new_run이 기록되었다. 실제 헤드셋 착용 확인은 하지 않았다. 모든 방 테스트 모드로 실행 중이다. 이미지: docs/images/corridor-refined.png, dining-proportions.png, ending-result-verified.png(정상 속도 자동 완료 테스트 캡처).

## 2026-12-01 설정·대사·엔딩 인터페이스

2026-12-01. Unity UI의 설정 창, 하단 자막, 엔딩 진행 표시, 결과 보드와 회고 갤러리를 동일한 짙은 녹색·아이보리·금색 스타일로 정리했다.

- 설정: 회전/시야와 앉은 눈높이를 나누고, 방 바로가기와 계속하기 버튼을 분리했다. 기존 클릭, 2초 시선 선택, 일시정지, 검은 화면에서의 높이 보정을 유지한다.
- 자막: 이야기 아이콘, 제목 구분선, 여백을 추가했다. 긴 대사는 24–28 크기로 맞추며 진행 표시와 겹치지 않는다.
- 엔딩: 왼쪽 주요 경험, 오른쪽 아이의 말, 하단 회고/재시작 버튼으로 구성했다. 기록 없는 빈 경험 카드는 숨긴다. 감상 위치 안내도 작은 패널로 바꿨다.
- 회고: 여섯 방을 선택하는 목록과 해당 방의 실제 기록을 읽는 영역으로 정리했다.

외부 에셋은 [Lucide](https://lucide.dev/license) 0.468.0 아이콘 16종이다. 원본 SVG, 라이선스, 출처 URL과 SHA-256을 `Assets/_Project/Art/ThirdParty/Lucide`에 보관했다. Unity용 96px PNG는 `Resources/Interface`에 있고, 라이선스는 실행 파일의 StreamingAssets에도 포함된다. 패널과 구분선은 기존 Unity UI 도형을 사용하며 추가 런타임 패키지를 설치하지 않는다.

검증: `Logs/interface-tests.xml`의 PlayMode 테스트 4개 통과. 설정의 PC 클릭과 VR 시선 조작, 일시정지와 높이 보정, 갤러리/재시작, 엔딩 결과 버튼의 중복 실행 방지를 검사했다. 실행 파일에서 설정·하단 자막·엔딩 진행·결과·갤러리를 직접 캡처해 확인했다. 실제 HMD 착용 상태의 가독성은 이번 검증에 포함하지 않았다.

검토 이미지: `docs/images/interface-settings.png`, `interface-subtitle.png`, `interface-ending.png`, `interface-gallery.png`.

최종 빌드: Logs/build-interface-final.log (Success). 재실행 로그: Logs/interface-final-player.log. 모든 방 테스트 모드에서 설정 → 중년 방 → 결과 보기 → 회고 갤러리 → 엔딩 카드 이동을 확인했다.

## 2026-12-01 수동 대사 진행과 간결한 UI

이전의 45초 자동 엔딩과 진행 바를 제거했다. 14개 엔딩을 상황 소개, 상황 변화, 대사, 마무리의 네 장면으로 구성했다. 각 장면은 시간 경과로 넘어가지 않으며 클릭, Enter, 숫자패드 Enter 또는 VR 오른손 A의 새 입력으로 진행한다. 키를 길게 누르거나 시선만 두어도 자동 진행하지 않는다. 장면의 문/촛불 애니메이션은 현재 대사 단계에 맞춰 천천히 변한다. 프롤로그도 세 문장을 직접 넘기는 방식으로 바꿨고, 모든 방 테스트 모드에서는 바로 방으로 들어가는 동작을 유지했다.

대화창은 하단의 어두운 직사각형과 본문, 작은 다음 입력 안내만 표시한다. 전체 건너뛰기는 대화창 위 오른쪽에 배경 없는 텍스트로 배치했다. 설정은 회전 방식, 연속 회전 속도, 이동 중 시야 축소, 눈높이를 행 단위로 정리했다. 금색 포인트와 아이콘, 큰 둥근 카드, 불필요한 장식을 제거하고 엔딩 결과/갤러리도 회색 계열로 통일했다. 메뉴가 열려 있으면 대사 입력을 무시하며, 대사를 넘기는 클릭은 전기 봉의 사용으로 처리하지 않는다.

가구는 Poly Haven의 dining_chair_02(22,013 triangles), WoodenChair_01(19,992 triangles)을 추가하고 식탁 의자 매핑을 정리했다. 좌판의 실제 메시 높이 비율을 측정해 식탁 높이의 60%가 되도록 맞췄다. 청년 소파는 sofa_03으로 변경했다. 정밀 모델로 대체되지 않았던 침대와 쿠션은 곡면 가장자리, 이어지는 표면 노멀, 매트리스/이불 층과 PBR 직물·목재 재질을 적용했다. 소품까지 모두 실사 모델로 교체한 것은 아니다.

검증: 수동 진행, 키 길게 누르기, 설정 중 입력 차단, VR A, 클릭과 도구 입력 분리, 세 가지 엔딩의 상태 보존, 건너뛰기, 응답 선택, 갤러리/재시작, 모든 방 선택을 포함한 관련 PlayMode 9개 시나리오를 검증했다. 최초 7개 통과 후 테스트 입력 전달 방식과 이전 자동 대사 기대값을 수정해 남은 2개도 통과했다. 로그: Logs/manual-story-tests.xml, Logs/manual-story-input-tests.xml, Logs/dialogue-input-final-tests.xml. 실내 검증은 47개 활동 지점 및 양쪽 출입문 접근, 의자/식탁 비율, 청소년/청년 정밀 모델 중복 여부를 검사한다. 실제 HMD 착용 상태의 시각 품질과 프레임률은 이번 자동 검증 범위에 포함하지 않았다.

최종 빌드: Logs/build-minimal-final.log (Success), 실행 파일: Builds/ConsoleGrip/FruitFlyParenting.exe. Logs/minimal-final-player.log로 모든 방 테스트 모드를 재실행했다. 앞선 실행 파일에서 대사 클릭 진행과 전체 건너뛰기 → 결과 이동을 직접 확인했다. 마지막 빌드의 창은 정상 응답 중이지만 Windows 전경 창 전환이 거부되어 최종 결과창 추가 캡처는 완료하지 못했다. 검토 이미지: docs/images/minimal-settings.png, minimal-dialogue.png, refined-bed.png, refined-dining.png.

## 2026-12-02 생활방 폭 축소

영유아·아동·청소년·청년 생활방을 24×32m에서 18×32m로 변경했다. 양옆 벽과 활동 가구를 각각 3m 안쪽으로 옮기고 북쪽 네 가구 구역과 남쪽 세 구역의 간격을 다시 배치했다. 가구 모델 자체의 크기와 식탁/의자 비율은 유지한다. 천장, 벽 마감, 창문, 몰딩과 조명도 좁아진 폭에 맞게 다시 생성했다. 기존 복도 및 출입문 좌표는 유지하며 양쪽에 길이 3m, 통과 폭 3m의 출입 공간을 연결한다. 중년 엔딩방의 무대와 스토리 배치는 이번 변경에 포함하지 않는다.

검증: Logs/PremiumInterior/validation.txt에서 네 방의 47개 활동 지점 접근, 양쪽 출입 공간과 문까지의 경로, 가구의 벽 침범 여부, 식탁/의자 비율을 통과했다. 빌드 로그: Logs/build-narrow-rooms.log (Success). 검토 이미지: docs/images/narrow-infant-room.png, docs/images/narrow-youngadult-room.png.

실제 방 선택 및 복도 이동을 포함한 RoomTestModeTests도 통과했다(Logs/narrow-room-tests.xml, 1/1). 모든 방 테스트 모드로 새 빌드를 재실행했다(Logs/narrow-rooms-player.log).

## 2026-12-02 사과 던지기와 가구 선호도 보상

휠체어 왼쪽의 사과를 집어서 던질 수 있다. VR은 사과 25cm 이내에서 왼손 그립을 잡고, 손을 움직이다 그립을 놓으면 실제 손 이동 속도로 던진다. PC는 E로 집기/내려놓기, 든 상태에서 왼쪽 클릭으로 던지기다. 던진 뒤 1초 후 다음 사과를 제공하며 날아간 사과는 8초 후 정리한다. PC의 던지기 클릭은 버튼을 놓을 때까지 전기봉 입력으로 전달하지 않는다.

초파리가 방문을 확정한 가구를 실제로 사용 중이고 멈춰 있을 때 명중하면, 그 itemId에만 선택 점수 +0.08을 저장한다. 가구별 최대 +0.8이며 태그 선호도와 다른 가구, 사랑/스트레스 등의 스탯은 바꾸지 않는다. 가중 선택의 탐색 비율과 즉시 같은 가구를 다시 고르지 않는 규칙은 유지한다. 영유아 초기 자유 탐색 중에도 사과 보너스만 약하게 반영한다. 저장/불러오기에는 포함하고 새 게임에서는 초기화한다.

한 사과는 한 번만 처리하며 들고 접촉, 속도 1m/s 미만으로 떨어뜨리기, 바닥/가구에 부딪힌 뒤 굴러오는 사과, 이동 중이거나 가구를 이용하지 않는 초파리에는 보너스를 주지 않는다. 메뉴와 대사 진행 중에는 집기/던지기 및 보상을 막는다. 빠른 투사체는 이동 구간을 따라 실제 캐릭터의 시각적 범위까지 검사하고 벽/가구를 통과한 명중은 차단한다. 기존 초파리의 이동 및 가구 방문 트리거는 변경하지 않는다.

검증: Logs/apple-preference-tests.xml 24/24, Logs/apple-throw-tests.xml 8/8. 선택 확률의 작은 증가와 상한, 같은 태그의 다른 가구 격리, 저장 호환, 실제 물리 충돌의 단일 보상, 비유효 접촉 제외, 왼손 집기 거리와 놓는 속도, PC 키/마우스 입력과 전기봉 분리를 검사했다. 실제 HMD 손 던지기의 감각은 착용 테스트가 필요하다.

최종 PC/PCVR 빌드 성공: Logs/build-apple-reward.log. 모든 방 테스트 모드 재실행: Logs/apple-reward-player.log.

PC에서 사과를 드는 위치를 조이스틱 위로 조정한 최종 빌드: Logs/build-apple-final.log (Success), 실행 로그: Logs/apple-final-player.log.

## 2026-12-02 활동별 가구 구성 구분

기존 작업은 a1f6feb로 커밋하고 origin/master에 먼저 업로드했다. 이후 Poly Haven CC0 모델 36개를 추가해 상세 가구 카탈로그가 56개가 됐다. 원본 파일, 출처, 저자, 라이선스와 체크섬은 Assets/_Project/Art/ThirdParty/DetailedFurniture에, 배포용 출처 목록은 Assets/StreamingAssets/Detailed-Furniture-Attribution.txt에 보관한다. 추가 다운로드는 tools/prepare_detailed_furniture.py --roles-only로 재현할 수 있다.

47개 활동의 가구 구성을 각 역할에 맞게 별도로 제작했다. 영유아는 아기 식탁 의자·그림책 진열대·기어가기 아치, 아동은 학교 책상·공예 테이블·도서 선반·텐트, 청소년은 계산대·공구 카트·연습 무대·덤벨 선반·이층 침대, 청년은 연구 장비·작업대·회의 테이블·러닝머신·카드 테이블 등으로 구분한다. 상세 모델과 곡면 모서리의 자체 제작 가구를 함께 사용한다. 식탁의 짝 의자와 책·컵 같은 보조 소품까지 모두 다른 원본으로 만든 것은 아니다.

활동 가구에는 이름만 보고 일반 책상이나 캐비닛으로 바꾸던 공통 대체 규칙을 적용하지 않는다. RoleFurnitureSetup에서 실제 용도에 맞는 모델과 배치를 명시한다. 책장의 원본 정면 축을 보정하고 책을 선반 위에 배치했으며, 식탁 의자는 양옆에서 마주 보도록 놓았다. 의자는 모델별 실제 좌판 높이를 기준으로 식탁 높이의 약 60%에 맞춘다.

검증은 Logs/PremiumInterior/validation.txt에 기록한다. 47개 구성의 메시·배치 조합 중복, 가구의 벽 침범, 활동 지점과 양쪽 출입문까지의 NavMesh 접근, 식탁·좌판 비율을 확인한다. 개별 활동의 렌더링은 Logs/RoleFurniture에 저장한다. 실제 HMD를 착용한 프레임률과 시각적 편안함 검사는 별도로 필요하다.

최종 가구 검증과 빌드는 Logs/build-role-furniture-final.log에서 성공했다. 방 선택과 실제 복도 이동을 확인하는 RoomTestModeTests는 1/1 통과했다(Logs/role-room-tests.xml). 기타의 세워진 방향과 받침대를 마지막으로 보정한 뒤 가구 검증과 빌드를 다시 수행했다. 검토 이미지: docs/images/role-library.png, role-dining.png, role-workshop.png, role-training.png. 모든 방 테스트 모드 실행 로그: Logs/role-furniture-player.log.

## 2026-12-02 설정과 대화 인터페이스 개선

출시 게임의 실제 화면과 공식 안내를 조사했다. Hades II의 왼쪽 분류와 오른쪽 옵션 구조, Life is Strange: True Colors의 화자 구분·크기 조절·대비 배경을 참고했다. 장식과 이미지 자산을 복제하지 않고 기존 게임의 한국어 UI와 PC/VR 조작에 맞춰 구현했다.

- Hades II 공식 옵션 안내: https://www.supergiantgames.com/faqs/hades-ii/
- Hades II 실제 설정 화면: https://www.pcguide.com/software/guide/best-settings-for-hades-2/ (2024년 화면의 구조 참고)
- Life is Strange: True Colors 공식 접근성 안내: https://support.square-enix-games.com/hc/en-gb/articles/5673097409823-What-Accessibility-options-are-offered-in-Life-is-Strange-True-Colors
- 자막 크기·배경 사례: https://gameaccessibilityguidelines.com/life-is-strange-subtitle-settings/

설정은 편안함, 화면·소리, 대화, 조작 안내로 분류한다. 방 선택은 기존 전체 방 테스트 모드에서만 보인다. 불투명한 메뉴 표면과 배경 어둡게 처리, 일정한 행 간격, 설명 문구, 선택 강조와 시선 선택 진행 표시를 적용했다. Esc와 왼손 Y로 열고 닫으며, Tab·방향키·Enter, 마우스, 시선 유지와 VR 오른손 A로 조작한다. 화면 모드 전환은 10초 내 확인하지 않으면 이전 모드로 돌아간다. 음량·마우스 감도·하단 안내와 대화 가독성 설정을 추가했고, 분류별 기본값 복원과 종료에는 확인 창을 둔다.

대화창은 화자, 본문, 장면 번호와 다음 입력을 구분한다. 본문은 28/32/36 크기와 75–100% 배경 농도를 지원하며 설정에서 실제 글꼴 미리보기를 제공한다. 본문을 작게 줄이지 않고 실제 글꼴의 높이를 측정해 긴 문장을 수동 페이지로 나눈다. 문자와 공백을 보존하고 유니코드 문자 중간을 자르지 않는다. 클릭·Enter·VR 오른손 A로만 진행하며, 전체 건너뛰기는 위쪽의 배경 없는 작은 버튼으로 유지한다. H 또는 대화 기록 버튼으로 현재 장면의 기록을 읽고 돌아올 수 있다. 기록과 설정 조작은 스토리 진행·도구 사용과 분리한다. 대화 중에는 PC 하단 이동 안내를 숨긴다.

새 UI 테스트는 PresentationIntegrationTests에서 설정 저장·장면 간 복원, 분류별 초기화, 긴 본문 보존, 기록 중 진행 차단, 한 번만 건너뛰기, Esc/Enter 충돌 방지, 최대 글자 크기의 본문·미리보기 높이를 검증한다. 이는 UI 개선 검증이며 전체 게임의 Steam 출시 적합성이나 실제 HMD 프레임률을 인증하는 검사는 아니다.

첫 회귀 검사 20개 중 19개를 통과했고, 기존 이동속도 증가 이전의 PC→VR 속도 기대값 1개를 현재 VR 속도 1.6 m/s로 수정한 재검사가 통과했다. 관련 로그: Logs/presentation-regression-tests.xml, presentation-final-tests.xml. 후속 보완의 7개 검사 중 6개 통과 후, 월드 공간 메뉴의 글꼴이 가림 방지 셰이더에서 검게 나오는 문제를 발견했다. 알파 전용 글꼴 텍스처를 위한 색 보정을 추가하고, 물체 가림과 불투명 전환 2개 검사를 통과했다(Logs/presentation-polish-tests.xml, presentation-overlay-tests.xml). 총 22개의 서로 다른 관련 검사가 최종적으로 통과했다.

실행 파일에서 PC 설정 탭, 엔딩 대화의 Enter 진행, H로 기록 열기와 Esc로 복귀, 전체 화면 변경 후 10초 자동 복구를 확인했다. VR 메뉴의 물체 가림 검사는 모의 XR 장치와 렌더링으로 수행했으며 실제 헤드셋 착용 테스트를 대신하지 않는다. 대화 배경 기본값은 95%이며 최대·최소 값에서는 해당 방향 조절 버튼을 비활성화한다. PC/VR에 따라 설정 하단의 조작 안내도 바뀐다.

최종 빌드: Logs/build-presentation-release.log (Success). 실제 실행 로그: Logs/presentation-release-player.log. 1280×800 창, 1024×768 창의 큰 글자 미리보기, 2560×1440 전체 화면 전환과 복구를 확인했다. 최종 빌드의 설정·대화·기록 캡처는 docs/images/refined-settings.png, refined-dialogue-settings.png, refined-settings-small-window.png, refined-dialogue.png, refined-dialogue-history.png에 보관한다. 전체 방 테스트 모드로 실행하고 설정의 대화 탭을 열어 두었다.


## 2026-12-03 의상 구분과 수집 도감

화면 오른쪽 위의 **도감**, 설정의 **수집 도감**, 엔딩 카드의 **수집 도감**에서 도감을 연다. PC는 클릭·Tab·방향키·Enter로 조작하고 VR은 시선 선택 또는 오른손 A를 사용한다. Esc / 왼손 Y는 도감을 닫는다. 설정에서 열었다면 설정으로 돌아가고, 게임에서 열었다면 기존 시간 배율로 복귀한다. 도감이 열린 동안 이동, 도구, 뒤쪽 메뉴 및 대사 진행을 막는다.

도감에는 의상 7종과 엔딩 14종을 구분해 표시한다. 의상은 게임과 같은 프리팹 및 장식을 사용한 3D 모델을 좌우로 회전해 확인한다. 턱받이, 파란 모자, 교복의 깃·넥타이, 반항기의 거꾸로 쓴 모자·가방, 청년기의 스카프, 중년기의 안경, 별빛 의상의 별·망토로 형태를 구분한다. 실제 방에서 의상을 처음 만나면 수집하고, 전환 시 의상 이름을 알린다. 청소년기에는 실제 착용한 의상만 기록하며 입장 당시 스트레스 스냅샷 조건은 유지한다.

엔딩은 결과 카드까지 진행한 뒤 수집한다. 도감에서 4개 장면을 직접 넘기며 다시 읽고, 수집 당시 선택으로 달라진 아이의 대사도 보존한다. 미수집 엔딩의 제목과 대사는 노출하지 않는다. 중년 의상은 첫 엔딩 완료, 별빛 의상은 해당 엔딩 완료 시 해금한다. 새 회차와 설정 초기화는 수집 기록을 지우지 않는다. 저장 키는 FruitFlyParenting.Collection.v1이며 에디터는 .editor 접미사로 실제 플레이 기록과 분리한다. 자동 테스트는 매번 독립 키와 체크포인트를 사용한다.


도감의 각 탭은 수집한 항목부터 선택하고, 엔딩 카드에서 열면 방금 수집한 엔딩을 바로 보여 준다. 모델 미리보기는 독립 RenderTexture와 URP 카메라를 사용하며 해당 카메라의 XR 렌더링을 끈다. 게임 카메라와 머리 추적은 유지한다.

검증: collection-regression-tests.xml 13/13, collection-final-tests.xml 8/8, collection-polish-tests.xml 2/2 (중복을 제외한 관련 검사 14종). 실제 방 입장에서 착용 의상만 수집, 청소년기 스냅샷 유지, 엔딩 완료 후 단일 해금, 선택 대사 보존, 별도 저장·중복 방지, 잠긴 엔딩 비노출, 도감의 일시정지 복귀와 뒤쪽 UI 차단, 모든 의상 프리팹 렌더링을 확인했다. 실제 PC 실행에서 유아기·청소년기 의상과 엔딩 14번을 수집하고 도감의 모델·대사를 확인했다. 캡처: docs/images/collection-outfits.png, collection-endings.png. 실제 헤드셋 착용 시 가독성·조작감은 추가 확인이 필요하다.


최종 빌드 성공: Logs/build-collection-final.log. 실행 로그: Logs/collection-final-player.log. 재실행 후 의상 3/7, 엔딩 1/14 기록이 그대로 복원되고, 수집한 엔딩 자동 선택·3D 모델 회전·대사 이전/다음 이동을 확인했다. 1024×768 창에서도 잘림 없이 표시됨을 확인했다(docs/images/collection-small-window.png). 1280×800 전체 방 테스트 모드로 실행하고 교복 도감을 열어 두었다.


## 2026-12-03 오른손 장비 전환과 도감 격자

오른손 장비는 **PC E / Quest 오른손 B**로 전기봉과 사과를 전환한다. 사과를 선택하면 오른손에 들고 유지하며, VR에서는 오른손 그립을 한 번 쥐었다 놓으면 손의 이동 속도로 던진다. PC는 좌클릭으로 던진다. 사과 모드는 던진 뒤 1초 후 새 사과를 준비하며, 그동안에도 전기봉은 비활성화된다. 전기봉으로 다시 바꾸면 시각 모델과 물리 접촉이 복구된다. 왼손은 콘솔과 이동 조작을 유지한다. 이전 왼손 트레이 집기 방식과 E 내려놓기 안내는 이 조작으로 대체했다.

사과는 오른손 컨트롤러의 손바닥 위치에 부착하고, 오른쪽 손목·엄지·손가락 관절은 사과를 감싸는 자세로 부드럽게 전환한다. PC는 사과가 화면에 들어오도록 손을 들어 올리고 던진 직후 짧게 팔을 뻗는다. VR에서는 컨트롤러의 실제 움직임을 유지한다. 일시정지 중에는 장비 전환과 투척을 막고, 추적이 끊기면 사과를 숨기며 속도 표본을 버린다. 재개·추적 복구만으로 투척하지 않으며 새 그립 입력이 필요하다. 사과 명중에 의한 가구 선호도 보상 규칙은 유지한다.

도감은 엔딩 01–14를 두 열의 격자로 모두 표시한다. 획득한 카드는 녹색 바탕과 수집 표식, 미획득 카드는 어두운 바탕과 ???로 구분한다. 미획득 의상·엔딩을 선택해도 해금 힌트나 설명을 표시하지 않는다. 획득한 항목의 실제 모델 회전·대사 다시 읽기 및 회차와 분리된 저장은 유지한다.


검증: equipment-grid-regression-tests.xml의 24개 검사 중 23개 통과 후, VR 버튼 모의 장치의 값 형식 불일치(테스트 코드)를 수정해 right-equipment-button-tests.xml 1/1을 통과했다. 관련 검사 24종이 최종 통과했다. 실제 장비 숨김·충돌 차단, 오른손 B와 왼손 Y 구분, 메뉴 중 전환 금지, 그립 놓기 속도, 일시정지·추적 복구 시 비의도 투척 방지, 왼손 콘솔 유지, 오른손 손가락 변화와 사과 화면 내 위치, 14개 번호·미획득 설명 제거·획득 색 구분을 확인했다. VR 버튼 검사는 모의 컨트롤러로 수행했으며 실제 착용 시 손 위치의 감각은 별도 확인이 필요하다.

최종 PC/PCVR 빌드: Logs/build-right-apple-grid.log (Success). 손 자세 렌더링: docs/images/right-hand-apple-grip.png.


추가 그립 보완: 사과를 손에 맞는 약 11 cm 지름으로 줄이고 시각 모델과 충돌 반경을 함께 맞췄다. 손바닥을 세워 엄지가 위쪽, 나머지 네 손가락이 반대쪽 표면을 감싸게 한다. 손목 회전은 고정 각도 추정 대신 실제 중지·검지·새끼손가락 뼈의 방향에서 계산한다. 손가락 두 마디를 풀어 표면에 맞추고 끝마디를 굽히며, 관절이 서로 교차하지 않도록 순서를 유지한다. 캐릭터 팔 길이가 짧아 손이 사과에서 떨어지는 경우에는 시각 손목만 목표 위치로 보정한다. 카메라·컨트롤러 위치는 변경하지 않는다.

apple-grasp-final-tests.xml 7/7: 보완한 쥐기 자세와 투척·장비 전환을 재검증했다. 네 손끝 관절이 사과 표면 근처에 있으며 검지→중지→약지→새끼손가락 순서가 뒤집히지 않는 검사도 통과했다. 1인칭과 외부 시점 캡처는 docs/images/right-hand-apple.png, right-hand-apple-grip.png에 보관한다. 도감 캡처는 collection-ending-grid.png (1280×800), collection-locked-grid.png (1024×768)이다.


최종 쥐기 보완 빌드: Logs/build-apple-grasp-final.log (Success). 실행 로그: Logs/apple-grasp-final-player.log. 실행 파일의 1인칭 화면에서 사과를 감싼 오른손을 확인했고, 전체 방 테스트 모드에서 사과를 든 상태로 실행해 두었다. PC↔XR 장치 상태 전환 후 PC 복귀 시에도 보유 중인 사과가 다시 표시되는 것을 확인했다.
