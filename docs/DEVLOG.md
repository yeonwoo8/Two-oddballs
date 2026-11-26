# 개발 일지

<!-- 최신 날짜가 위. 하루 3~5줄: 한 일 / 설계 결정과 이유 / 배운 점. 할 일 목록은 TASKS.md에만. -->

## 2026-11-26 (우주선 문 착륙 + 접속 로딩 화면)
- 한 일: 문 클릭 → 서버 검증 → 행성 착륙(`IInteractable`, `PlayerLocation`, `ShipDoor`), 접속 로딩 화면(`LoadingGate`). MPPM 2인 확인
- 설계 결정: 클라는 의도만 보내고 서버가 판정, 순간이동은 서버가 소유자에게 요청(소유자 권한 이동과 서버 판정을 같이 지키는 방법). 로딩은 시간 대신 상태로
- 배운 점: FBX 서브 메시 피벗이 방 중심이라 문 위치로 쓰면 거리 검증이 틀림 → 렌더러 바운드로 기준점. 씬은 파일 단위일 뿐 additive로 올리면 한 월드라 "우주선 안/행성"은 좌표 차이. 접속 중 깨짐은 활성 씬(조명)이 행성으로 바뀌기 전 상태였고, 회색 박스 잔재(민트 원기둥)도 남아 있었음. `RequireOwnership`은 deprecated → `InvokePermission`

## 2026-11-26 (플레이어 스폰·이동·카메라)
- 한 일: 우주선 내부 Ship 씬(상주), 서버 직접 스폰 → Ship 씬 소속, 쿼터뷰 이동(순수 C# + CharacterController), Cinemachine 3 추적, 세션 HUD. 면접용 `DESIGN_NOTES.md` 시작
- 설계 결정: 첫 스폰은 우주선 안(사용자 요구). 플레이어를 행성 씬이 아닌 Ship 씬에 두어 행성 교체에도 살아남게 함. 카메라는 `PlayerAvatar` 이벤트로만 연결
- 배운 점: 클라에서 NGO는 프리팹을 원점에 만든 뒤 옮긴다 → CharacterController가 원점을 기억해 클라 캐릭터가 행성에 나타남. 서버 로그가 정상이면 클라 생성 순서를 라이브러리 소스로 확인. 컨트롤러를 껐다 켜 재동기화

## 2026-11-26 (회색 박스 Y1)
- 한 일: 우주에 뜬 파스텔 행성 원판 Y1(장애물·우주선 자리·스폰 2·보이지 않는 경계), 우주 스카이박스 셰이더, 세션 시작 시 Y1 additive 로드
- 설계 결정: Bootstrap 상주 + 행성 씬 additive. Single 로드면 세션 메뉴(서비스 소유자)가 파괴되며 Dispose → LeaveAsync로 세션에서 나가 버림. 행성 이동도 "내리고 올리기"로 단순해짐
- 배운 점: NGO 클라 동기화 기본값(Single)은 접속한 클라의 씬을 전부 내린다 → `SetClientSynchronizationMode(Additive)`. NGO는 끊겨도 씬을 안 내리므로 `OnClientStopped`에서 로컬 정리. 레벨 검증을 EditMode 테스트(씬 additive 열기 + 레이캐스트)로 자동화. 프리미티브 Cylinder는 CapsuleCollider라 바닥엔 MeshCollider로 교체. MCP로 조작 중 플레이 일시정지가 Leave 직후에도 생김(Error Pause 꺼짐, 원인 미확인)

## 2026-11-25 (세션 UI)
- 한 일: Sessions + Relay로 세션 만들기/참가/나가기 UI. MPPM 2인으로 참가 코드 → Relay 접속 확인
- 설계 결정: MVP + 순수 C# 상태 머신(`SessionFlow`). 중복 클릭, 시간 초과 뒤 늦게 온 성공, 나가는 중 끊김 이벤트 같은 비동기 꼬임을 테스트로 막음. 나가기는 SDK가 NetworkManager를 소유하므로 `LeaveAsync`로만
- 배운 점: MPPM 가상 플레이어는 씬 파일은 동기화돼도 이미 열린 씬은 메모리 버전을 계속 씀 → 씬을 바꾸면 가상 플레이어를 껐다 켜야 함. 같은 PC 인스턴스끼리 익명 로그인이 겹치지 않게 인증 프로필을 분리. `Run In Background`가 꺼져 있으면 포커스를 잃을 때 플레이가 멈춤. MCP 스크린샷 직후 플레이 모드가 일시정지되는 현상이 2번 있었음 (원인 추정, 미확인)

## 2026-11-25 (마일스톤 0 세팅)
- 한 일: git·패키지·asmdef 구조 세팅, `FixedTickClock`(고정 틱 누적기) + EditMode 테스트, `DebugAutoStart`로 MPPM 2인 자동 접속까지 확인
- 설계 결정: asmdef를 시스템별이 아니라 계층별로 나눔. 시스템별 분리는 상호 참조 순환이 생기기 쉽고 지금 규모에선 과설계. Runtime → Core 단방향이면 순수 로직이 네트워크에 의존하는 것을 컴파일러가 막아 준다
- 설계 결정: `FixedTickClock`은 누적기 + 최대 틱 제한(스파이럴 방지). NGO `NetworkTime`과 별도로 두어 Core를 네트워크 없이 테스트 가능하게 함
- 배운 점: 에디터가 켜진 상태에서 Burst가 의존성으로 처음 설치되면 Unity Transport의 Burst 함수 포인터 컴파일이 실패해 `StartHost()`가 실패한다. 에디터 재시작으로 해결. MPPM은 Unity 6.3에서 엔진 모듈(`UnityEngine.MultiplayerModule`)이고 `CurrentPlayer.ReadOnlyTags()`는 obsolete → `CurrentPlayer.Tags`

## 2026-11-25
- 한 일: Unity 2022.3 + NGO 1.12 프로젝트를 Unity 6000.3 + NGO 2.x로 새로 시작하기로 하고 기획서 v4 확정
- 설계 결정: 플레이어 이동은 소유자 권한 `NetworkTransform`, 나머지 판정은 서버. 서버 권한 + 예측은 이동 효과(대시, 저속, 늪)를 두 번 구현해야 하고 러버밴딩 위험이 있어, 2인 친구 협동에서는 반응성과 개발 속도를 택함
- 기획 v5: 괴짜 외계인 발명가 둘의 무한동력 엔진 스토리. 배터리를 행성별 보석 게이지로 교체, 재화는 보석 조각·골드 두 가지
- 설계 결정: 메인 기술을 "네트워크 투사체 예측 + 두 플레이어 구슬 융합"으로. 메인 재미(구슬 전투)와 기술 깊이를 같은 기능에 두기 위해서. 융합 충돌은 두 소유자의 구슬이 얽혀 서버만 판정할 수 있음
- 배운 점: 이전 프로젝트에서 직접 클라 예측·재조정(`PredictedMove`)과 렉 보상(`HitboxHistory`)을 구현해 봄. 이전 기록은 `archive/2022-version/` (프로젝트 파일)
