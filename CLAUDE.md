# 프로젝트 개요: Two Oddballs

- Unity 6000.3.6f1, URP, C#. 2인 온라인 협동 쿼터뷰 슈터 (리슨 서버). 메인 기술: 네트워크 투사체(에너지탄) 예측 + 조준선 교차 융합(합체 유도탄)
- 개발자는 Unity와 설계 패턴을 배우는 중이고, 취업 포트폴리오로 쓸 프로젝트다.
- 기획: `docs/GAME_DESIGN.md` / 계획: `docs/ROADMAP.md`, `docs/TASKS.md` / 일지: `docs/DEVLOG.md` / 면접용 설계 노트: `docs/DESIGN_NOTES.md`
- 작업 전에 `docs/TASKS.md`의 "지금"을 확인하고, 끝나면 업데이트를 제안한다.

# 기술 스택 (다른 것을 도입하려면 먼저 물어본다)

- Netcode for GameObjects 2.x + Unity Transport, 리슨 서버
- Multiplayer Services (Sessions + Relay): 참가 코드로 접속
- Multiplayer Play Mode: 2인 테스트 (ParrelSync 쓰지 않음)
- Input System, Cinemachine 3, TextMeshPro(uGUI)
- Unity Test Framework (EditMode/PlayMode)
- 지형: Burst, Collections, Mathematics, AI Navigation (`NavMeshSurface`)

# 작업 원칙

1. 코드를 쓰거나 고친 뒤에는 **왜 이렇게 설계했는지 2~3줄** 설명한다. (쓴 패턴, 고려한 대안. 면접용)
   기능이 끝나면 `docs/DESIGN_NOTES.md`에 "문제 → 선택 → 대안 → 근거·검증"으로 추가·갱신한다. 겪은 문제는 11장 트러블슈팅 표에.
2. 여러 파일에 걸친 큰 구조 변경은 **계획을 먼저 보여주고 승인받는다.**
3. 모르는 기존 코드는 추측하지 말고 먼저 읽는다.
4. **작업은 스스로 검증하고 끝낸다.** 가능한 순서대로:
   1) 컴파일 에러 0 (MCP로 Console 확인)
   2) 순수 로직은 EditMode 테스트 작성·실행
   3) 플레이 모드 자동 시작(디버그 옵션)으로 호스트 단독 확인
   4) 사람만 할 수 있는 확인(2인 실제 입력, 손맛)은 체크리스트로 남긴다
   "코드 작성, 실행 안 함" 상태로 끝내지 않는다. 못 했으면 못 했다고 명확히 적는다.
5. 프리팹·씬·인스펙터 연결은 사용자에게 수작업을 넘기기 전에 **MCP로 직접 할 수 있는지 먼저 시도**한다.
6. 최적화와 확장성이 부딪히면 이유를 설명하고 물어본다.

# 설계 규칙

- **데이터와 로직 분리**: 수치·설정은 ScriptableObject. 새 아이템/적/스킬은 에셋 추가만으로.
- **순수 로직 분리**: 인벤토리, 스탯 Modifier, 드롭 추첨, 게이지 계산처럼 테스트할 수 있는 규칙은
  `NetworkBehaviour` 밖의 순수 C# 클래스로 만들고, 네트워크 컴포넌트는 이를 감싸 동기화만 한다.
- 하드코딩 금지: 매직 넘버, 문자열 태그 비교, 긴 switch 대신 데이터·enum·인터페이스
- 상속보다 조합. 공통 동작은 인터페이스 (`IDamageable`, `IInteractable`)
- 시스템끼리 직접 참조하지 않는다. UI ↔ 로직은 C# event 또는 SO 이벤트 채널
- 싱글톤 최소화. 플레이어를 "하나"로 가정하는 코드 금지 (상태는 플레이어당 1세트)
- 과설계 금지: 실제로 늘어날 곳에만 확장 지점을 둔다.

# 네트워크 규칙

- **판정은 서버**: 피해, 사망, 스폰, 드롭, 줍기, 구매, 게이지, 쿨타임, 과열(검증), 색 표식·반응 폭발, 광맥 진행·보상, 기둥 탑승·붕괴, 고래 호흡, 행성 이동, 융합(교차점 승인·승인 번호 소모)·유도탄 목표와 명중·연쇄 타격, 공명 게이지, 위협도, 크레이터 생성
- **에너지탄(투사체)은 네트워크 오브젝트로 스폰하지 않는다.** 발사 이벤트만 보내고 각자 같은 순수 C# 시뮬레이션(XZ 평면 2D)을 돌린다. 시뮬레이션 코드(장애물 소멸, 결정 굴절 분기 포함)는 결정적으로(고정 틱, 프레임 시간 의존 금지) 작성하고 테스트한다.
- 예외: 융합 유도탄의 **유도 구간**은 적 위치에 의존해 결정적이지 않으므로 서버 권한. 교차점까지의 비행만 결정적 예측.
- 서버가 조준 방향 입력으로 교차점을 승인한다. 클라가 보간한 조준선은 표시용이다. 같은 승인 번호의 융합은 공명 100 소모와 구체 생성을 한 번만 처리한다.
- **예외: 플레이어 이동은 소유자 권한** (`NetworkTransform`, Authority Mode = Owner).
  이동에 영향 주는 상태(기둥 탑승·착지)는 서버가 정해 동기화하고 소유자가 적용한다.
  순간이동은 서버가 소유자에게 요청한다.
- 호스트는 서버이자 플레이어다. "서버면 로컬 플레이어가 없다" 가정 금지. 양쪽에서 확인.
- RPC는 `[Rpc(SendTo.Server)]` 등 통합 `Rpc` 속성을 쓴다. (`ServerRpc`/`ClientRpc` 속성은 새로 쓰지 않음)
- 랜덤은 서버에서만. 클라이언트 요청은 서버에서 검증한다 (거리, 소지 여부, 골드).
- 동기화 변수는 꼭 필요한 것만. 이펙트·사운드·UI는 로컬.
- 새 기능에는 "누가 실행하는가(서버 / 소유자 / 모두)"를 주석으로 적는다.
- 아군 오사 없음.

# 행성 구현 기준

- Y1 결정평원에서는 손채굴과 등껍질 돌진이 같은 광맥 완료 처리를 공유한다. 광맥별 보상·크레이터의 중복 생성을 검증한다.
- Y2는 중앙 평지와 먼 고리로 구성한다. 서버는 발사 시 기둥 탑승 여부를 확인해 고리 결정 타격을 허용한다. 기둥 위에서도 바닥의 몹을 쏠 수 있다. 기존 XZ 탄 계산을 사용하고 화면에서 탄 높이를 맞춘다.
- 기둥 내구도가 소진되면 서버가 탑승 해제와 안전 착지를 확정한다. 고리 보상은 결정 파괴 시 채굴자에게 한 번만 지급하고 집게는 로컬에서 연출한다. 호스트와 게스트의 역할을 바꿔 검증한다.
- Y3은 서버 호흡 시각에 맞춰 등껍질을 열고 닫는다. 광맥별 진행도를 보존해 다음 호흡에 이어 캔다. 기본 잡몹과 전투 코드는 세 행성에서 공유한다.

# 최적화 규칙

- 매 프레임 코드: `GetComponent`/`Find` 금지(캐싱), 할당 금지(LINQ, 문자열 합치기, new 리스트, 박싱, 람다 캡처)
- 필요 없으면 Update를 쓰지 않는다.
- 자주 생성/파괴되는 것은 풀링 (`UnityEngine.Pool`, 네트워크 오브젝트는 `INetworkPrefabInstanceHandler`)
- `CompareTag`, NonAlloc 물리 쿼리, 해시로 캐싱한 Animator 파라미터
- `FindObjectsOfType` 대신 `FindObjectsByType`
- 추측성 미세 최적화보다 프로파일러로 확인된 병목 우선

# 코드 스타일

- `[SerializeField] private`, 클래스/메서드 PascalCase, private 필드 `_camelCase`
- 한 클래스 한 책임, 300줄 넘으면 분리 검토
- 네임스페이스: `Game.Core`, `Game.Combat`, `Game.Player`, `Game.Ship`, `Game.UI`, `Game.Net`, `Game.Level`
- public API에 짧은 `///` 주석

# 폴더 구조

- `Assets/_Project/Scripts/<시스템>/` + 어셈블리 정의(asmdef)
  - `Game.Core`: 순수 로직 (UnityEngine 의존 최소, 테스트 대상)
  - `Game.Runtime`: MonoBehaviour / NetworkBehaviour
  - `Game.Tests.EditMode`, `Game.Tests.PlayMode`
- `Assets/_Project/Data/`: SO 에셋
- `Assets/_Project/Prefabs/`, `Assets/_Project/Scenes/`

# 결정 기록

중요한 설계 결정은 `docs/GAME_DESIGN.md` 11장에 한 줄씩 추가한다. (결정이 생기면 추가를 제안할 것)
