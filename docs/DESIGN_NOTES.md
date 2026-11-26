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

---

## 1. 어셈블리 구조: 계층으로 나누기
- **문제**: 테스트할 수 있는 순수 규칙이 네트워크·엔진 코드에 섞이면 테스트도, 재사용도 어렵다.
- **선택**: asmdef를 계층 기준으로 `Game.Core`(순수 C#, Unity.Mathematics만 참조) / `Game.Runtime`(MonoBehaviour·NetworkBehaviour) / `Tests`로 나누고, 네임스페이스는 시스템 기준(`Game.Net`, `Game.Player`, `Game.Level` …).
- **대안**: 시스템별 asmdef(Net.asmdef, Player.asmdef …). 시스템끼리 서로 참조하는 순간 순환 참조가 생기기 쉽고, 지금 규모에선 과설계.
- **근거**: 참조 방향이 Runtime → Core 한쪽이라, Core가 Netcode를 쓰려 하면 **컴파일러가 막는다**. 규칙을 사람이 지키는 게 아니라 구조가 지키게 했다.
- 코드: `Assets/_Project/Scripts/Core/Game.Core.asmdef`

## 2. 고정 틱 시계
- **문제**: 구슬 시뮬레이션을 서버·클라가 각자 돌려 같은 결과를 내야 한다. 프레임 시간(`Time.deltaTime`)에 의존하면 30fps와 144fps의 결과가 달라진다.
- **선택**: 누적기 패턴(Fix Your Timestep). 가변 프레임 시간을 쌓아 고정 dt 틱 단위로만 진행. 오래 멈췄다 돌아오면 최대 틱 수에서 잘라 "죽음의 나선"을 막는다. 경계 틱 판정에 작은 epsilon을 둬 부동소수 누적 오차로 틱을 놓치지 않게 했다.
- **대안**: NGO의 `NetworkTime`/`NetworkTickSystem`. Core가 네트워크에 의존하게 돼 순수 테스트가 불가능해진다. NGO 틱과의 정렬은 Runtime에서 한다.
- **검증**: "30fps와 144fps로 3초 진행하면 틱 수가 같다" EditMode 테스트.
- 코드: `FixedTickClock.cs`, `FixedTickClockTests.cs`

## 3. 플레이어 이동은 소유자 권한
- **문제**: 판정은 서버가 하는 게 원칙인데, 이동까지 서버 권한이면 입력 지연이 생긴다.
- **선택**: 이동만 예외로 소유자 권한 `NetworkTransform`(Authority Mode = Owner). 이동에 영향 주는 상태(저속, 늪 갇힘)는 서버가 정해 동기화하고 소유자가 적용. 순간이동은 서버가 소유자에게 요청.
- **대안**: 서버 권한 + 클라 예측·재조정. 대시·저속·늪 같은 이동 효과를 예측 쪽과 서버 쪽에 두 번 구현해야 하고 러버밴딩 위험이 있다. 이전 프로젝트에서 직접 구현해 봐서 비용을 안다.
- **근거**: 친구 2인 협동이라 위치 조작 치트의 위험이 낮고, 반응성과 개발 속도의 이득이 크다. **피해·드롭·구슬 융합 같은 결과 판정은 여전히 서버.**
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
- 보이지 않는 경계: `PlayerBlocker` 레이어가 Player와만 충돌. 구슬은 통과해 우주로 날아간다 (연출 + 충돌 대상 감소).
- **과설계를 피한 곳**: Editor asmdef는 넣을 코드가 생길 때까지 만들지 않음. PlanetData는 최소 필드로 시작.

## 10. 디버그 자동 시작
- **문제**: 매번 버튼을 눌러 세션을 만들고 코드를 복사하면 2인 테스트 반복이 느리다.
- **선택**: Multiplayer Play Mode 플레이어 **태그**(Host/Client)로 역할을 정해 플레이 모드 진입 시 자동 접속. Relay 없이 localhost 직접 연결. 에디터 전용(`#if UNITY_EDITOR`).
- **근거**: 역할이 코드가 아니라 데이터(태그)라, 인원·역할 구성을 바꿔도 코드 수정이 없다. Relay 경로는 세션 UI에서 따로 검증한다.
- 코드: `DebugAutoStart.cs`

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

---
*새 기능을 끝낼 때마다 해당 절을 추가하거나 갱신한다.*
