# 설계 노트 (면접용)

> 기능마다 **문제 → 선택 → 고려한 대안 → 근거·검증** 순서로 정리한다. 면접에서 "왜 이렇게 했나요?"에 바로 답할 수 있게.
> 한 줄짜리 결정 목록은 `GAME_DESIGN.md` 11장, 날짜별 기록은 `DEVLOG.md`. 여기는 **설명할 거리**만 모은다.

목차
1. [어셈블리 구조: 계층으로 나누기](#1-어셈블리-구조-계층으로-나누기)
2. [고정 틱 시계](#2-고정-틱-시계)
3. [플레이어 이동은 소유자 권한](#3-플레이어-이동은-소유자-권한)
4. [세션 UI: MVP + 상태 머신](#4-세션-ui-mvp--상태-머신)
5. [씬 구조: 상주 씬 + 행성 씬 additive](#5-씬-구조-상주-씬--행성-씬-additive)
6. [플레이어 스폰: 우주선 씬 소속](#6-플레이어-스폰-우주선-씬-소속)
7. [이동 계산 분리와 카메라 연결](#7-이동-계산-분리와-카메라-연결)
8. [레벨 검증 자동화](#8-레벨-검증-자동화)
9. [데이터로 확장하는 지점](#9-데이터로-확장하는-지점)
10. [디버그 자동 시작](#10-디버그-자동-시작)
11. [트러블슈팅 사례](#11-트러블슈팅-사례)
12. 아트 반입 / 13. 캐릭터 스킨 / 14. 우주선 문: 클릭 → 서버 검증 → 소유자 순간이동 / 15. 접속 로딩 화면 / 16. 에너지탄 1단계

---

## 1. 어셈블리 구조: 계층으로 나누기
- **문제**: 테스트할 수 있는 순수 규칙이 네트워크·엔진 코드에 섞이면 테스트도, 재사용도 어렵다.
- **선택**: asmdef를 계층 기준으로 `Game.Core`(순수 C#, Unity.Mathematics만 참조) / `Game.Runtime`(MonoBehaviour·NetworkBehaviour) / `Tests`로 나누고, 네임스페이스는 시스템 기준(`Game.Net`, `Game.Player`, `Game.Level` …).
- **대안**: 시스템별 asmdef(Net.asmdef, Player.asmdef …). 시스템끼리 서로 참조하는 순간 순환 참조가 생기기 쉽고, 지금 규모에선 과설계.
- **근거**: 참조 방향이 Runtime → Core 한쪽이라, Core가 Netcode를 쓰려 하면 **컴파일러가 막는다**. 규칙을 사람이 지키는 게 아니라 구조가 지키게 했다.
- 코드: `Assets/_Project/Scripts/Core/Game.Core.asmdef`

## 2. 고정 틱 시계
- **문제**: 에너지탄 시뮬레이션을 서버·클라가 각자 돌려 같은 결과를 내야 한다. 프레임 시간(`Time.deltaTime`)에 의존하면 30fps와 144fps의 결과가 달라진다.
- **선택**: 누적기 패턴(Fix Your Timestep). 가변 프레임 시간을 쌓아 고정 dt 틱 단위로만 진행. 오래 멈췄다 돌아오면 최대 틱 수에서 잘라 "죽음의 나선"을 막는다. 경계 틱 판정에 작은 epsilon을 둬 부동소수 누적 오차로 틱을 놓치지 않게 했다.
- **대안**: NGO의 `NetworkTime`/`NetworkTickSystem`. Core가 네트워크에 의존하게 돼 순수 테스트가 불가능해진다. NGO 틱과의 정렬은 Runtime에서 한다.
- **검증**: "30fps와 144fps로 3초 진행하면 틱 수가 같다" EditMode 테스트.
- 코드: `FixedTickClock.cs`, `FixedTickClockTests.cs`

## 3. 플레이어 이동은 소유자 권한
- **문제**: 판정은 서버가 하는 게 원칙인데, 이동까지 서버 권한이면 입력 지연이 생긴다.
- **선택**: 이동만 예외로 소유자 권한 `NetworkTransform`(Authority Mode = Owner). 이동에 영향 주는 상태(저속, 늪 갇힘)는 서버가 정해 동기화하고 소유자가 적용. 순간이동은 서버가 소유자에게 요청.
- **대안**: 서버 권한 + 클라 예측·재조정. 대시·저속·늪 같은 이동 효과를 예측 쪽과 서버 쪽에 두 번 구현해야 하고 러버밴딩 위험이 있다. 이전 프로젝트에서 직접 구현해 봐서 비용을 안다.
- **근거**: 친구 2인 협동이라 위치 조작 치트의 위험이 낮고, 반응성과 개발 속도의 이득이 크다. **피해·드롭·융합 같은 결과 판정은 여전히 서버.**
- 대역폭: 위치 + Y 회전만 동기화(X/Z 회전, 스케일 끔).

## 4. 세션 UI: MVP + 상태 머신
- **문제**: 세션 만들기/참가는 비동기라 꼬이기 쉽다. 버튼 중복 클릭, 시간 초과 뒤에 늦게 도착한 성공, 나가는 중에 오는 끊김 이벤트.
- **선택**
  - **MVP**: View는 버튼 이벤트만 올리고 그리기만 한다. Presenter가 View와 `SessionService`를 잇는다. UI와 로직은 서로를 모른다.
  - **순수 C# 상태 머신 `SessionFlow`**: Idle → Connecting → InSession → Leaving / Failed. 허용된 전이만 통과시키고, 거부된 전이는 호출자가 정리한다 (예: 취소된 뒤 들어온 세션은 바로 나간다).
  - **세션 종료는 `ISession.LeaveAsync`로만**: Multiplayer Services SDK가 NetworkManager의 생명주기를 소유하므로 `NetworkManager.Shutdown`을 직접 부르지 않는다 (SDK 코드에 경고가 있다).
- **대안**: View가 서비스를 직접 호출 → UI 없이 테스트할 수 없고, UI 교체가 로직 수정으로 번진다. bool 플래그 몇 개로 상태 관리 → 조합이 늘면 불가능한 상태가 생긴다.
- **검증**: 상태 전이 8개, 참가 코드 정규화 11개 EditMode 테스트. MPPM 2인으로 Relay 참가 확인.
- 부가 포인트: 같은 PC의 여러 인스턴스(MPPM)가 같은 익명 계정으로 로그인하지 않도록 **인스턴스별 인증 프로필**(`AuthProfile`).
- 코드: `SessionFlow.cs`, `JoinCode.cs`, `SessionService.cs`, `SessionMenuView.cs`, `SessionMenuPresenter.cs`

## 5. 씬 구조: 상주 씬 + 행성 씬 additive
```
Bootstrap (항상)        NetworkManager, 세션 메뉴, 카메라
  + Ship   (세션 동안)  우주선 내부, 플레이어가 사는 곳
  + Y1 → Y2 → Y3       행성마다 교체, 활성 씬(하늘·환경광)
```
- **문제**: 행성을 Single 로드하면 Bootstrap이 내려가며 세션 메뉴(=서비스 소유자)가 파괴되고, `Dispose → LeaveAsync`로 **세션에서 나가 버린다**.
- **선택**: Bootstrap과 Ship은 상주, 행성만 additive로 올리고 내린다. 행성 이동 = "내리고 올리기". 우주선은 행성을 따라다니므로 별도 씬.
- **NGO 함정 두 개**
  - 클라 동기화 모드 기본값(Single)은 접속한 클라의 씬을 **전부 내리고** 서버 활성 씬을 Single로 로드한다 → `SetClientSynchronizationMode(Additive)`.
  - NGO는 연결이 끊겨도 씬을 내리지 않는다 → `OnClientStopped`에서 각자 로컬 정리.
  - 씬 이벤트는 한 번에 하나라 Ship → 행성 순서로 `OnLoadEventCompleted`에서 이어서 로드.
- **대안**: 우주선 내부를 행성 씬 안의 먼 방으로 → 행성마다 내부를 복제해야 한다.
- 코드: `GameSceneLoader.cs`

## 6. 플레이어 스폰: 우주선 씬 소속
- **문제**: NGO는 스폰한 오브젝트를 활성 씬(행성)에 넣는다. 행성을 바꾸면 플레이어가 같이 파괴된다. 또 자동 플레이어 스폰은 Ship 씬이 로드되기 전에 일어날 수 있다.
- **선택**: 자동 스폰을 끄고 서버가 직접 스폰. `SpawnAsPlayerObject(destroyWithScene: false)` 후 `SceneManager.MoveGameObjectToScene`으로 Ship 씬에 옮긴다. `SceneMigrationSynchronization`(기본 true)으로 클라도 따라 옮겨진다.
- 스폰 시점: 호스트는 Ship 로드 완료 시, 나중에 온 클라는 씬 동기화 완료(`OnSynchronizeComplete`) 시.
- 빈 지점 고르기(`SpawnPointPicker`)는 순수 C#으로 빼서 테스트.
- `SpawnPoint`(우주선 안 첫 스폰)와 `LandingPoint`(행성 착륙)를 **다른 컴포넌트로 분리**: 뜻이 다른 데이터를 이름·태그로 구분하지 않는다.
- 코드: `PlayerSpawner.cs`, `SpawnPointPicker.cs`

## 7. 이동 계산 분리와 카메라 연결
- **이동**: 입력 → 쿼터뷰 카메라 기준 월드 방향, 회전은 순수 C# `QuarterViewMovement`. 컴포넌트는 입력을 읽어 CharacterController에 적용만 한다. 남의 캐릭터에서는 CharacterController를 꺼서 NetworkTransform과 다투지 않게 한다.
  - 테스트로 고정한 것: 대각선 입력이 더 빠르지 않다, 아날로그 스틱 크기 유지, 180° 경계를 짧은 쪽으로 돈다.
- **카메라**: 플레이어와 카메라는 서로 모른다. `PlayerAvatar.LocalPlayerSpawned` 이벤트를 카메라 쪽이 구독해 Follow 대상을 정한다. 플레이어가 둘이어도 각 화면은 **자기 소유 캐릭터만** 따라간다 ("플레이어는 하나" 가정 금지).
- **대안**: 플레이어가 `FindObjectOfType<CinemachineCamera>()`로 카메라를 찾아 설정 → 시스템 간 직접 참조, 씬 구성에 의존.
- 코드: `QuarterViewMovement.cs`, `PlayerMovement.cs`, `PlayerAvatar.cs`, `LocalPlayerCameraBinder.cs`

## 8. 레벨 검증 자동화
- **문제**: 레벨을 고치다가 스폰 지점을 벽 속에 넣거나, 경계에 틈을 내거나, 빌드 목록에서 빼먹는 실수는 플레이해 봐야 안다.
- **선택**: EditMode 테스트가 씬을 additive로 열어 물리 쿼리로 검사한다. 지금 열린 씬은 건드리지 않는다.
  - 스폰·착륙 지점: 2개 이상, 서로 떨어짐, 아래에 바닥, 플레이어 캡슐이 아무것과도 안 겹침
  - 경계: 중심에서 2°마다 레이캐스트해 틈이 없음
  - 레이어 매트릭스: 경계는 Player만 막음
  - 빌드 목록, PlanetData의 씬 이름 일치
- **근거**: "레벨 디자이너 실수"를 CI에서 잡을 수 있는 형태로 만든다. 공용 검사는 `LevelAssert`로 모아 행성이 늘어도 테스트 몇 줄이면 된다.
- 코드: `LevelAssert.cs`, `Y1SceneTests.cs`, `ShipSceneTests.cs`

## 9. 데이터로 확장하는 지점
- `PlanetData`(SO): 행성 = 씬 이름 + 표시 이름부터 시작. 보석·몬스터·행성 효과는 필요할 때 필드 추가.
- `SpaceSkybox` 셰이더: 그라데이션 + 성운(3D 값 노이즈 fbm) + 해시 별, 텍스처 없음. 색이 전부 머티리얼 값이라 **Y2·Y3 하늘은 머티리얼만 추가**.
- `PlayerMovementSettings`, `SessionSettings`: 수치는 SO. Y2 저속은 나중에 Modifier로 이 값 위에 얹는다.
- 보이지 않는 경계: `PlayerBlocker` 레이어가 Player와만 충돌. 에너지탄은 통과해 우주로 날아간다 (연출 + 충돌 대상 감소).
- **과설계를 피한 곳**: Editor asmdef는 넣을 코드가 생길 때까지 만들지 않음. PlanetData는 최소 필드로 시작.

## 10. 디버그 자동 시작
- **문제**: 매번 버튼을 눌러 세션을 만들고 코드를 복사하면 2인 테스트 반복이 느리다.
- **선택**: Multiplayer Play Mode 플레이어 **태그**(Host/Client)로 역할을 정해 플레이 모드 진입 시 자동 접속. Relay 없이 localhost 직접 연결. 에디터 전용(`#if UNITY_EDITOR`).
- **근거**: 역할이 코드가 아니라 데이터(태그)라, 인원·역할 구성을 바꿔도 코드 수정이 없다.
- **Relay 자동 접속 추가 (2026-11-26)**: Direct는 출시 경로(Sessions + Relay)를 거치지 않는다. 그래서 `Mode = Relay`를 추가했다. Host 태그 인스턴스가 세션을 만들고 참가 코드를 **파일 우편함**(`%TEMP%/TwoOddballs-MPPM/joincode-<프로젝트 해시>.txt`)과 클립보드에 올린다. Client 태그 인스턴스는 0.5초마다 우편함을 읽어 코드로 참가한다.
  - **대안**: 클립보드만 쓰기(사람이 다른 걸 복사하면 깨지고, 오래된 값과 구분이 안 됨) / MPPM 프로세스 간 통신 API(공개 API 없음) / 로컬 소켓(과설계).
  - **오래된 코드 방지**: 파일에 작성 시각을 함께 적는다. 클라이언트는 자기 시작 30초 전 이후의 코드만 받는다. 호스트는 시작·종료 때 파일을 지운다. 참가에 실패하면 그 코드보다 새 코드가 올라올 때까지 기다린다.
  - **세션 메뉴 재사용**: 자동 접속은 `SessionMenuPresenter.Service`로 버튼과 같은 경로를 탄다. 그래서 메뉴의 단계·코드 표시가 그대로 맞고, 서비스가 둘로 갈라지지 않는다.
  - **검증**: 우편함 파싱·신선도 EditMode 8개. 호스트 단독 플레이로 세션 생성 → 우편함·클립보드 기록 → 종료 시 파일 삭제 확인. 가상 플레이어 2인 참가는 사람 확인.
- 코드: `DebugAutoStart.cs`, `JoinCodeMailbox.cs`(순수 C#)

## 11. 트러블슈팅 사례
면접 단골 질문 "어려웠던 점"에 쓸 것. **증상 → 원인 → 해결 → 배운 점.**

| 증상 | 원인 | 해결 | 배운 점 |
|---|---|---|---|
| 플레이 시 `StartHost()` 실패, Burst 함수 포인터 컴파일 에러 | 에디터가 켜진 상태에서 Burst가 의존성으로 처음 설치됨 | 에디터 재시작 | 네이티브 컴파일러가 붙는 패키지는 설치 후 재시작 |
| 클라가 접속하면 클라의 메뉴(Bootstrap)가 사라질 수 있음 | NGO 클라 동기화 기본값 Single | `SetClientSynchronizationMode(Additive)` | 문서의 기본값과 그 의미를 먼저 확인 |
| 세션 생성이 "Connecting..."에서 멈춤 | `Run In Background` 꺼짐 → 포커스 잃으면 플레이 정지 | Player Settings에서 켬 | 네트워크 게임의 호스트는 백그라운드에서도 돌아야 한다 |
| MPPM 가상 플레이어에 새 UI가 안 보임 | 씬 파일은 동기화되지만 이미 열린 씬은 메모리 버전을 계속 씀 (로그로 확인) | 가상 플레이어 재시작 | 추측 대신 가상 플레이어의 `Editor.log`를 읽어 원인 확인 |
| 2인 접속 시 클라이언트 자기 캐릭터만 우주선이 아니라 행성(원점)에 나타남. 서버 로그로는 둘 다 우주선 스폰 지점에 배치됨 | 클라에서 NGO는 프리팹을 원점에 `Instantiate`한 뒤 `SetPositionAndRotation`으로 옮김(NGO 소스 확인). CharacterController는 내부 위치를 따로 들고 있어(Auto Sync Transforms 꺼짐) 첫 `Move`에서 원점으로 되돌아감. 남의 캐릭터는 컨트롤러를 꺼 두어 문제없었음 | 소유자 스폰 시 컨트롤러를 껐다 켜 위치 재동기화. 같은 순서(원점 생성 → 이동 → Move)로 재현 스크립트를 돌려 버그와 수정을 둘 다 확인 | 서버 로그가 맞으면 "클라에서 오브젝트가 어떻게 만들어지는가"를 라이브러리 소스로 확인. 순간이동(우주선 문)에도 같은 처리가 필요 |
| 같은 PC 2인 테스트에서 로그인 충돌 위험 | MPPM 인스턴스들이 같은 익명 계정 사용 | 인스턴스별 인증 프로필 | 로컬 테스트 환경도 "다른 플레이어"처럼 만들어야 한다 |
| (겪기 전에 발견) 원판 바닥의 충돌 모양이 실제 모양과 다름 | 프리미티브 Cylinder의 기본 콜라이더는 CapsuleCollider | MeshCollider로 교체, 레벨 검증 테스트로 바닥 확인 | 프리미티브 기본 콜라이더 확인 |
| MCP로 플레이 모드를 확인할 때 입력이 안 들어감 | Unity 창에 포커스가 없으면 Input System이 키보드를 막음 | 검증 중에만 메모리상 입력 설정을 바꿔 가상 키 입력 | 자동 검증 환경과 실제 플레이 환경의 차이를 알고 써야 한다 |
| 반입한 우주선 모델이 씬에서 세로로 서 버림 (바닥 레이캐스트 실패로 발견) | Blender FBX는 루트에 X 270° 회전을 담아 축을 맞춤. 인스턴스를 놓으며 회전을 0으로 덮어씀. 행성 FBX는 루트 회전이 0이라 같은 코드가 거기선 맞았음 | 회전 오버라이드를 되돌려 FBX 루트 값을 씀 | FBX 루트 트랜스폼은 축 변환의 일부. 배치할 땐 위치만 정하고 회전은 건드리지 않는다. 레벨 검증 테스트가 눈보다 먼저 잡았다 |
| 스폰 직전에 스킨 번호를 넣으면 NGO 경고 "NetworkVariable is written to, but doesn't know its NetworkBehaviour yet" (값은 전달됨) | NetworkVariable은 스폰 전에 소속 NetworkBehaviour와 연결되지 않음 | 스폰 전 값은 일반 필드에 보관했다가 서버의 `OnNetworkSpawn`에서 씀 | 경고도 "지금은 되지만 보장 안 됨" 신호. 라이브러리가 정한 쓰기 시점을 지킨다 |
| 반입 문서대로 총을 손 뼈에 회전 0으로 붙이면 총구가 하늘을 봄, 좌우 이름이 반대(Arm_R이 -X) | 모델링 툴과 Unity의 축·손잡이 규칙 차이. 문서는 Blender에서만 검증됨 | 손과 총 사이에 `WeaponSocket`을 두고 회전을 Idle 자세 기준으로 계산. 문은 이름 대신 실제 위치로 여는 방향을 정함 | 외부 에셋의 "규칙"은 임포트 후 숫자(월드 좌표)로 확인한다 |
| 착륙 직후 탄이 캐릭터 뒤로 나감 | 순간이동한 프레임엔 카메라가 아직 옛 위치(우주선 아래). 화면→바닥 레이의 교점이 카메라 뒤(t<0)에 생김 + 문 클릭이 사격으로 이어짐 | t ≤ 0이면 조준 무효, 장소가 바뀌면 버튼을 뗄 때까지 사격 막음 | 레이-평면 교차는 t 부호를 반드시 검사. 순간이동 직후 1프레임은 카메라·입력 상태가 어긋날 수 있다 |

## 12. 아트 반입: 팔레트 1장 + 카메라 쪽 벽 숨김
- **문제**: 저폴리 에셋 수십 개를 들여오면서 머티리얼이 늘어나면 배치·재채색이 어렵다. 쿼터뷰에서 원형 우주선 방은 카메라 쪽 벽이 플레이어를 가린다.
- **선택**:
  - 모든 모델이 머티리얼 `M_Palette` 1개 + 팔레트 텍스처 1장. UV가 색 칸 중앙을 가리켜 색 변경은 PNG만 고친다. 임포트 설정은 `PaletteModelPostprocessor`가 폴더 규칙으로 자동 적용 (Ship만 콜라이더, Characters만 애니메이션).
  - 벽 숨김: `WallOcclusion`(순수 C#)이 "방 중심→조각 방향"과 "카메라 쪽 방향"의 각도만 비교. `ShipWallFader`가 카메라 yaw가 바뀔 때만 다시 계산하고, 렌더러를 끄는 대신 `ShadowsOnly`로 바꿔 그림자는 남긴다. 콜라이더는 그대로라 숨겨도 막는다.
  - 문: `ShipDoorSlide`는 표시 전용. 여는 방향은 문짝 이름이 아니라 문틀 기준 실제 위치로 계산.
- **대안**: 카메라→플레이어 레이캐스트로 가린 벽 찾기(플레이어가 둘이고 벽 사이 틈에서 깜빡임), 디더 반투명 셰이더(머티리얼 변형이 생겨 SRP Batcher 묶음이 갈림). 각도 비교는 방이 원형이라 충분하고 할당·물리 쿼리가 없다.
- **근거·검증**: `WallOcclusionTests`(각도 경계, 길이 무관, 0 벡터), `ShipSceneTests`(문짝이 서로 반대로 열림, 스폰이 새 바닥 위·벽과 안 겹침). 호스트 플레이 모드에서 카메라 쪽 Wall_00~04만 숨는 것 확인.
- 코드: `WallOcclusion.cs`, `ShipWallFader.cs`, `ShipDoorSlide.cs`, `Editor/PaletteModelPostprocessor.cs`

## 13. 캐릭터 스킨: 네트워크 프리팹 1개 + 번호 하나
- **문제**: 두 플레이어가 다른 캐릭터(Pip/Bloop)로 보여야 하고, 스킨은 계속 늘어날 수 있다.
- **선택**:
  - Player 네트워크 프리팹은 1종. 루트에 로직, 자식 `VisualRoot`에 외형. 동기화하는 건 `PlayerSkin`의 `NetworkVariable<int>` 스킨 번호 하나.
  - 번호는 서버가 스폰 때 접속 순서로 정함: `SkinAssigner`(순수 C#)가 "아무도 안 쓰는 가장 작은 번호". clientId는 재접속마다 늘어 순서로 못 쓴다.
  - 외형은 각자 로컬에서 `SkinCatalog`(SO)를 보고 생성. 새 스킨 = `SkinData` 에셋 추가.
  - 애니메이션: 상태 머신은 `AC_Character` 하나, 캐릭터마다 Override Controller로 클립만 교체 (뼈 경로가 달라 클립 공유 불가). 속도는 `PlayerAnimationDriver`가 위치 변화로 구함 → 내 캐릭터·남의 캐릭터가 같은 코드, 동기화 값 추가 없음. `NetworkAnimator` 안 씀.
- **대안**: 캐릭터마다 네트워크 프리팹(네트워크 컴포넌트 중복, 스킨마다 NGO 등록), `NetworkAnimator`(Idle/Run은 위치로 알 수 있어 대역폭 낭비).
- **근거·검증**: `SkinAssignerTests`(첫 플레이어 0, 재접속이 빈자리 채움, 전부 차면 순환), `SkinCatalogTests`(Controller·Avatar 존재, Root Motion 꺼짐, 외형에 NetworkObject·Collider 없음, Player 프리팹 연결). 호스트 플레이: Pip(0) 스폰, 이동 시 Run(속도 4.9) → 멈추면 Idle.
- **주의**: 에너지탄 발사 위치는 외형의 `Muzzle` 뼈가 아니라 게임 데이터로 정한다 (애니메이션은 화면마다 달라 결정성이 깨짐). 총구 뼈는 이펙트 위치에만.
- 코드: `SkinAssigner.cs`, `PlayerSkin.cs`, `PlayerAnimationDriver.cs`, `SkinData.cs`, `SkinCatalog.cs`

## 14. 우주선 문: 클릭 → 서버 검증 → 소유자 순간이동
```
[소유자] 왼쪽 클릭 → 카메라 레이(Interactable 레이어, NonAlloc) → IInteractable이면 요청 RPC (소유자만 호출 가능)
[서버]   ShipDoor: 우주선 안인가? 문까지 수평 거리 ≤ 3m? (ExitRequestRules)
         → 활성 씬(=현재 행성)의 빈 LandingPoint → 위치 상태 OnPlanet → 소유자에게 순간이동 RPC → 모두에게 문 열림 RPC
[소유자] NetworkTransform.Teleport + CharacterController 재동기화 + 카메라 OnTargetObjectWarped
```
- **문제**: 이동은 소유자 권한인데 "나갈 수 있는가"는 서버가 정해야 한다. 클라가 직접 순간이동하면 조건 검사를 우회할 수 있다.
- **선택**
  - **클라는 의도만, 서버가 판정**: RPC에는 "이 물건을 쓰겠다"(`NetworkObjectReference`)만 담는다. 위치·거리는 서버가 자기가 아는 값으로 다시 확인한다. 판정은 순수 C# `ExitRequestRules`(Ok / NotInShip / TooFar).
  - **순간이동은 서버 → 소유자 요청**: 소유자 권한 NetworkTransform은 소유자만 옮길 수 있다. `Teleport`는 다른 클라에서 보간 없이 바로 옮긴다(우주선→행성을 미끄러지듯 날아가지 않음).
  - **위치 상태는 `NetworkVariable<PlayerPlace>`**: 서버가 쓰고 모두 읽음. 같은 왼쪽 클릭이 우주선 안이면 상호작용, 행성이면 사격(예정)으로 갈린다. 나중에 "둘 다 우주선 안이면 스폰 정지"에도 쓴다.
  - **`IInteractable`**: 엔진·상점·작업대·상자가 곧 붙는 실제 확장 지점. 클릭 처리(`PlayerInteractor`)는 대상이 무엇인지 모른다.
  - **문은 착륙 지점을 서버 활성 씬에서 찾는다**: Ship 씬의 문이 Bootstrap의 로더를 직접 참조하지 않는다. 행성이 바뀌어도 문 코드는 그대로.
  - 클릭 판정 콜라이더는 이동을 막는 문짝 콜라이더와 분리(`Interactable` 레이어 트리거, 물리 충돌 없음).
- **대안**: 클라가 직접 순간이동 후 서버에 통보(검증 우회 가능), 서버가 위치를 직접 덮어쓰기(소유자 권한과 충돌, 소유자가 다음 프레임에 원래 위치를 다시 보냄), 문 근처 트리거에 들어가면 자동 퇴장(실수로 나감, 기획은 클릭).
- **근거·검증**: `ExitRequestRulesTests`(거리 경계, 높이 무시, 이미 나간 플레이어의 재요청 거부), `ShipSceneTests`(문이 NetworkObject + Interactable 트리거, 기준점이 방 가장자리, 스폰이 문 범위 밖), `PlayerPrefabTests`. 호스트 플레이: 멀리서 요청 → TooFar, 문 앞 → LandingPoint_1 착륙·카메라 즉시 이동·문 열렸다 닫힘, 다시 요청 → NotInShip.
- **발견한 것**: FBX 서브 메시(`DoorFrame`)의 피벗이 방 중심이라 문 위치로 쓰면 거리 검증이 틀린다 → 렌더러 바운드로 실제 문 위치를 구해 별도 기준점을 두고, 테스트로 "기준점이 방 가장자리"를 고정.
- 코드: `IInteractable.cs`, `PlayerInteractor.cs`, `PlayerLocation.cs`, `ShipDoor.cs`, `ExitRequestRules.cs`, `PlayerMovement.Warp`

## 15. 접속 로딩 화면: 상태를 모아 한 규칙으로
- **문제**: 클라가 들어올 때 중간 상태가 그대로 보였다. Ship만 로드되고 행성이 아직 활성 씬이 아니라 해·환경광이 없고(우주선이 칙칙하게 보임), 캐릭터·외형이 없고, 카메라는 메뉴 위치.
- **선택**: "접속 중이거나, 네트워크는 도는데 내 캐릭터(외형 포함)가 아직 없으면 덮는다"를 순수 함수 `LoadingGate.ShouldShow`로. Presenter는 세션 단계·네트워크 시작/정지·로컬 플레이어 스폰·외형 생성 **이벤트가 올 때만** 다시 계산한다(Update 없음). 준비되면 카메라가 자리 잡을 0.3초 뒤 페이드아웃, 실패·나가기는 즉시 끔(로딩 화면에 갇히지 않게).
- **대안**: 고정 시간(예: 2초) 덮기 → 느린 네트워크에선 모자라고 빠른 곳에선 낭비. 씬 로드 완료만 보기 → 스폰·외형 생성 전 빈 화면이 남는다. 각 시스템이 로딩 화면을 직접 켜고 끄기 → 서로를 참조하게 되고 누가 끄는지 꼬인다.
- **근거·검증**: `LoadingGateTests`(메뉴, 접속 중, 접속됐지만 캐릭터 없음, 준비 완료, 실패). 호스트 플레이: 자동 세션 생성 직후부터 Ship·Y1 로드·스폰 동안 덮여 있다가 캐릭터 준비 후 사라짐, 나가기 후 메뉴 복귀.
- **확장**: 행성 이동(Y1 → Y2)도 "씬 교체 중"을 입력 하나로 더하면 같은 오버레이를 쓴다.
- 코드: `LoadingGate.cs`, `LoadingScreenView.cs`, `LoadingScreenPresenter.cs`

## 16. 에너지탄 1단계: XZ 2D 결정적 시뮬레이션 + 로컬 발사
```
[소유자] 좌클릭 누르고 있음 + 행성 위 → 커서가 가리키는 바닥 방향 → LocalFireRequests.Raise(BoltSpawn)
[각자]   BoltSystem: 상태 배열(struct) + FixedTickClock(60Hz) → BoltSimulation.Step → 풀링한 BoltView를 틱 사이 보간 위치에
```
- **문제**: 탄을 서버·클라가 각자 돌려 같은 궤적을 내야 한다(탄은 네트워크 오브젝트가 아님). 그런데 Unity 물리는 프레임·기기에 따라 결과가 달라질 수 있고 테스트하기 어렵다.
- **선택**
  - **2D로 줄인다**: 탄은 XZ 평면에서만 움직이고 높이는 표시용. 장애물은 씬 로드 때 BoxCollider(Obstacle 레이어)를 **XZ 축 정렬 사각형 목록**(`ObstacleField`)으로 한 번 뽑는다. Physics를 쓰지 않는다.
  - **스윕 + 반사**: 틱마다 "이번 이동 선분 vs 사각형"(슬랩 방법)으로 가장 먼저 닿는 면을 찾고 법선으로 반사. 한 틱에 여러 번(모서리) 처리, 상한 4회. 탄 반지름은 사각형을 그만큼 부풀려 처리(탄 = 점). 빠른 탄도 벽을 뚫지 않는다.
  - **고정 틱**: `CombatTick.Rate` = 60. 프레임 시간은 쓰지 않고 `FixedTickClock`이 준 틱 수만큼만 진행. 그리기는 직전·현재 틱 위치를 보간해 144Hz 화면에서도 부드럽게.
  - **할당 없는 런타임**: 탄은 struct 배열, 죽은 탄은 마지막과 자리 바꿔 제거, 겉모습은 `ObjectPool`. Update는 탄이 있을 때만.
  - **쏘는 쪽과 그리는 쪽 분리**: `PlayerShooter`는 요청만 올리고(`LocalFireRequests`) `BoltSystem`이 받는다. 2단계에서 네트워크로 받은 발사도 같은 통로로 들어온다.
  - **발사 위치는 데이터**: 외형의 총구 뼈가 아니라 `WeaponData`(총구 거리·높이). 애니메이션은 화면마다 달라 결정성이 깨진다.
- **대안**: Physics 레이캐스트(빠르지만 결정성 보장 없음·Unity 없이 테스트 불가), 고정소수점(완전 결정적이지만 비용 큼. float + 서버가 정답 + 보정으로 충분), 탄마다 GameObject Update(GC·호출 비용).
- **근거·검증**: `BoltSimulationTests` 12개 — 직선 이동량, 반사(입사각=반사각), 벽면 정확 위치, 터널링 방지(틱당 10m), 모서리 이중 튕김, 튕김 소진·수명 소멸, 벽 속 발사, 반지름, **같은 입력 → 비트 단위 같은 궤적**, **30fps·144fps 같은 결과**. 레벨 검증: Y1 장애물이 모두 축 정렬·Obstacle 레이어, 빌더 사각형 수 = 장애물 수. 호스트 플레이: 착륙 후 좌클릭 연사 → 장애물 면에서 Z만 반전되어 튕김(튕김 1회 소진).
- **플레이 테스트에서 나온 문제 3개와 결정**
  - *탄이 우주선을 통과*: 장애물은 Obstacle 레이어의 박스만 본다. 우주선은 원기둥·구가 섞인 메시라 그대로 못 넣는다 → **탄 전용 충돌 박스(`ShipBoltBlocker`)를 보이는 메시와 분리**해 둔다. 아트가 바뀌어도 박스만 맞추면 되고, 레벨 테스트(`Ship_BlocksBolts`)가 우주선 쪽으로 쏜 선분이 막히는지 확인한다. 원형 장애물 지원은 적 명중 판정에서 원이 필요해질 때 같이.
  - *앞을 보는데 탄이 등 뒤로 나감*: 몸은 이동 방향, 탄은 커서 방향이라 따로 놀았다 → **행성에서는 항상 커서를 바라보는 트윈스틱 표준**(`FacingRule`, 순수 C#). 우주선 안은 이동 방향. 조준은 `PlayerAim` 한곳에서 프레임당 한 번 계산해 사격과 몸 방향이 같은 값을 쓰고, 회전은 `PlayerMovement`만 쓴다(두 컴포넌트가 rotation을 두고 다투지 않게). 조준 중 회전 속도를 빠르게(2160°/s) 해 몸이 다 돌기 전에 탄이 옆구리에서 나가지 않게. 회전은 이미 NetworkTransform으로 동기화돼 **동료가 내 조준 방향을 본다** → 융합(조준선 교차)에도 유리. 남은 어색함: Idle/Run 애니메이션뿐이라 뒷걸음이 문워크처럼 보임(아트 추가 시 해결).
  - *착륙 직후 클릭하면 탄이 뒤로*: 문을 누른 클릭이 착륙 프레임까지 눌린 채 이어져 바로 발사됐고, 그 프레임에는 카메라가 아직 우주선(y −300)에 있어 조준 광선이 바닥(y 0)과 **카메라 뒤에서** 만났다 → 교점이 반대편이라 방향이 뒤집힘. 두 겹으로 막음: ① `PlayerAim`이 교점이 카메라 뒤(t ≤ 0)면 "조준 없음" ② `PlayerShooter`는 장소가 바뀌면 **버튼을 한 번 뗄 때까지** 쏘지 않음(같은 버튼이 우주선에선 상호작용). 대안은 착륙 후 1초 사격 금지였지만, 시간값은 너무 짧으면 그대로 새고 길면 답답하다 — 원인(이어진 입력)을 직접 끊는 쪽을 택함. 호스트에서 '누른 채 착륙' 재현: 수정 전 즉시 4발, 수정 후 누르는 동안 0발 → 떼고 다시 누르면 정상 발사.
- 코드: `ObstacleField.cs`, `BoltSimulation.cs`, `BoltSystem.cs`, `PlayerShooter.cs`, `WeaponData.cs`, `ObstacleFieldBuilder.cs`, `FacingRule.cs`, `PlayerAim.cs`

---
*새 기능을 끝낼 때마다 해당 절을 추가하거나 갱신한다.*
