# 할 일

현재 마일스톤: **1, 프로토타입** (사냥 → 귀환 → 엔진에 보석 → Y2 이동 한 바퀴)

규칙: "지금"은 3개 이하. 각 작업은 2~4시간 크기, 완료 기준 한 줄.
진행 상황은 여기에만 적는다. (DEVLOG에 복사하지 않음)

## 🔥 지금
- [ ] 둥근 행성 Y1 (곡률 R60 확정, 2026-12-12) — 탄·조준·조준선·융합 구체·몬스터·드롭이 땅을 따라감, Y1 씬·NavMesh 다시 구움, EditMode 303개, 호스트 확인 끝. **남은 것(사람): 둘이 접속해 클라 화면에서 몬스터·탄·구체 높이, 내리막 사격·헤드샷 손맛, 가려지는 몬스터가 답답한지, 소품 위치**

## ⏭️ 다음
1~3: 메인 기술 마무리 + 위험 → 4~7: Y1 채굴 루프 완성 (마일스톤 1)
- [ ] 5. Y1 광맥 손채굴 — 코드·테스트·호스트(혼자 3초·보석 5 뭉치·같은 틱 완료 1회·캐는 중 이동/사격 막힘·놓으면 서서히 감소·W로 취소·60초 재생성) 확인 끝. **남은 것(사람): 둘이 1.5초, 동료가 캐는 동안 엄호 느낌, 링·떨림·Hold E 표시, 광맥 위치·크기**
- [ ] 6. Y1 등껍질 몬스터 — 코드·테스트(338개)·호스트(정면 70% 감소, 준비 1.2초·돌진·기절, 광맥 완료 1회, 등 반응으로 끊기, 보상 Y1 보석 5~10 + 골드 5~10, 내리고 60초 뒤 등장) 확인 끝. **남은 것(사람): 둘이 실제로 등 반응으로 끊기, 클라 화면의 바닥 예고·돌진, 피하는 손맛과 난이도(체력 400), 돌진·기절 동작이 어색한지(전용 클립 없음), 옮긴 광맥 2·3 위치**
- [ ] 7. 귀환 → 엔진에 보석 → 게이지 → 다음 행성 이동 (마일스톤 1 완료) — **귀환 끝**(2026-12-12: 우주선 문 앞 E, `ReturnRequestRules`·`PlayerReturner`·`ShipReturnPoint`, Y1에 `SM_Ship_Exterior`, EditMode 275개, 호스트 확인). **엔진 넣기 끝**(2026-12-12: 행성당 100개, 엔진 앞 E → 줌, E 누르고 있기 초당 10개, `EngineFeedRules`·`ShipEngine`·`PlayerEngineFeeder`·줌 카메라·HUD, 100% + 전원 탑승 = 출발 가능 표시, 쿨타임 없음, 호스트 확인). **다음 행성 이동 끝**(2026-12-12: 가득 찬 엔진에서 E 1.5초 → 3초 예고 → Y2, `TravelRules`·`PlanetTravel`·`TravelView`, 최소 Y2 씬·잡몹·아쿠아 보석, EditMode 370개, 호스트·MPPM 2인 이동과 도중 이탈 확인). **남은 것(사람): Player 2 화면의 이동 모습, 흔들림이 어지럽지 않은지, 출발 조작, 줌 손맛, 둘이 동시에 넣기**
- [ ] 확인 (사람): 다른 PC 빌드로 세션 참가 + 호스트 Leave 시 클라에 "Host closed the session." 표시
- [x] 마일스톤 1 수치 측정 (2026-12-12) — 빌드 두 개 + UDP 중계기, 결과는 `DESIGN_NOTES.md` 36장
- [x] 버그: 씬을 바꾸는 중에 접속하면 깨짐 (2026-12-13) — `JoinGate`(교체 중 접속은 승인 대기, 들어오는 중이면 교체가 대기), 접속 시점 23개 모두 정상, Relay 접속(MPPM) 확인, EditMode 379개
- [x] 버그: Player 2 화면에 자기 탄의 불꽃·히트 마커가 안 뜸 (2026-12-13) — 81발 중 0 → 81, 중복 0, EditMode 374개. 남은 것(사람): Player 2 창에서 불꽃·히트 마커·번쩍임과 몬스터가 쓰러지는 순간이 자연스러운지
- [ ] 발사 이벤트 줄이기 38 → 약 22바이트 (방향 2바이트, 번호들은 가변 길이) — 패킷 공부 겸 직접 해 보기. 쏜 사람도 줄인 방향으로 쏴야 두 화면 궤적이 같음

## 🗂️ 나중
- 마일스톤 1 항목 (ROADMAP 참고)
- `Assets/DefaultNetworkPrefabs.asset`(NGO 자동 생성)을 `_Project/Data`로 옮기기, 안 쓰는 `Assets/Scenes/SampleScene` 정리
- 한글 TMP 폰트 (Noto Sans KR, OFL) — 지금 UI 문구는 기본 폰트에 한글이 없어 영어
- 이전 프로젝트에서 참고할 것: 네트워크 오브젝트 풀, 우주선 내부를 같은 씬의 먼 방으로 두는 구조, `teleportId` 상태 동기화 아이디어

## ❓ 결정 필요
- [ ] 상점 판매 목록·가격 (프로토타입에서 조정)

## ✅ 완료
- [x] 에셋 끼워 넣기 1차 (2026-12-12) — `ASSET_HANDOFF.md` 기준. 줍기 뭉치(동전·코랄 조각), 광맥 결정(코랄 조각 묶음), 융합 구체, 스킨별 탄 구슬(`SkinData.BoltMesh`), 손에 총 + 쏠 때 팔만 움직이는 Shoot(팔 마스크 레이어, 탄 생성 이벤트로 재생), 몬스터를 `SK_Gemling_Y1`로(이동·공격·맞음·죽음 애니메이션, 공격 동작을 예고 시각에 맞춤, 히트박스 축소, 죽으면 로컬 복사본이 쓰러짐), Y1 소품 71개(충돌 없음), 우주선 엔진(`GemEngine` 프리팹, 게이지 표시만)·콘솔·상점 키오스크·상자. EditMode 268개. 호스트 확인(스크린샷). **남은 것(사람): 작아진 젬링 헤드샷 손맛, 공격 동작이 피할 타이밍으로 읽히는지, 소품 배치·밀도.** 안 넣은 것: 젬브루트(6번), Y2·Y3, 무한 엔진, 회복 캡슐, 우주선 외형
- [x] 4. 보석 조각·골드 드롭, 줍기, 플레이어별 인벤토리 (2026-12-12) — 항목마다 따로 추첨(`DropRoller`, 블롭 골드 100% 1~3·보석 30% 1), 아이템 종류당 뭉치 하나(개수 단계 크기, 풀링), E로 반경 1.5m 전부 줍기(서버 판정, 가득 차면 일부만), 캐릭터 쪽으로 빨려 드는 연출(로컬), 플레이어별 인벤토리 10칸×30(`Inventory`), 사망 시 비움, 60초·행성 비면 정리, 인벤토리 바 HUD. EditMode 260개. 호스트 확인 + 사람 확인
- [x] 3. 몬스터 공격 + 플레이어 체력·사망·부활 (2026-12-11) — 예고(뒤로 젖힘) 0.5초 후 근접 1회(`EnemyAttackRules`, 범위 1.6m·피해 10·쉬기 1.5초, 닿기 피해 없음), 플레이어 체력 100(`PlayerHealth`), 사망 → 바로 우주선·과열 초기화·부활 대기 5초 동안 문 거부, HUD(체력 막대·맞을 때 빨간 테·흔들림·카운트다운). 몬스터 벽 걸림 수정(미끄러짐·모서리 건너뛰기·걸림 복구, 40초 측정 116회 → 0회). EditMode 244개. 호스트 확인 + 사람 확인
- [x] 밸런스 창 (2026-12-11) — `Tools > Balance`: `Data`의 설정 SO를 한 창에서 수정 + 처치 시간·과열·초당 피해 계산(`BalanceMath`). EditMode 238개 통과, 창 화면 확인
- [x] 2.5 헤드샷 + 손맛 (2026-12-10) — 커서 판정은 Hitbox 레이어 트리거(머리 구·몸통 캡슐)에 `Physics.RaycastNonAlloc` + 순수 고르기 규칙(`HitboxPicking`). 가리킨 몬스터 쪽으로 조준(쿼터뷰 시차 2.16m 해결), 머리 노린 그 몬스터 명중 시 ×2(서버 시뮬레이션 판정). 조준점·히트 마커·명중 불꽃·반동. 탄속 20·사거리 20m. EditMode 220개. 호스트 판정·피해 확인
- [x] 2. 과열 (2026-12-10) — `HeatRules`(발사 시각으로 계산, 발당 10·최대 100·0.5초 뒤 초당 50·60에서 풀림), 소유자 예측 + 서버 같은 시각 재계산(`Overheated` 거부), 열 막대 HUD(60 눈금). 연사 0.20초·탄속 15(사거리 26m 유지)로 조정. EditMode 213개. 호스트 서버 판정·클라 막대 확인
- [x] MPPM 확인 (2026-12-10) — 우편함 수정 후 클라 자동 접속·봇 착륙, Bloop 초록 조준선·탄, 반응으로 게이지 → 채운 고리 → 연사 중엔 융합 안 나감·새 클릭에 융합
- [x] 1. 융합 승인 방식 (2026-12-02) — `FusionCoordinator`(Ship 씬, 서버 0.05초마다 교차·공명 확인), `FusionApprovalRules`(새 번호, 0.15초 유지, 같은 번호 1회 소모), 승인 상태 NetworkVariable, 선 고리(빈 = 내 계산, 채움 = 서버 승인), 승인 뒤 새로 누른 좌클릭만 융합. EditMode 203개. 호스트(동료 스폰)로 동시 발사 1회 처리 확인
- [x] 1. 두 색 반응 + 공명 게이지 (2026-11-30) — 표식(`ReactionRules`: 2초, 다른 색이면 반응, 적당 쿨타임 1.5초), 반응 폭발 2.5m·30, 공용 공명 게이지(Ship 씬 `ResonanceMeter`, 반응 +25, 가득 차야 합체 구체), 합체 구체 궁극기급 5m·120 + 화면 흔들림, 몬스터 머리 위 체력 바 + 표식 증표, 게이지 HUD, 봇이 몬스터 사격. EditMode 196개. 호스트 + 봇으로 확인
- [x] 융합 1단계 (2026-11-29) — 조준선 공유(시작·끝 Reliable, 방향 15Hz Unreliable 2바이트), 서버 교차 판정(`FusionRules`, 최소 20°·사거리), 합체 구체(`FusionOrb`: 두 탄이 날아와 합체 → 1.5초 뒤 스스로 가장 가까운 적에게 서버 유도 → 폭발), 교차 미리보기, 화면 밖 동료 표시, 테스트 봇(`DebugFusionPartnerBot`). EditMode 182개. 호스트 + 봇으로 확인
- [x] 우클릭 조준 (로컬) (2026-11-29) — 조준 방향 시야 밀기 4m + 줌 인 0.85 + 이동 60%(`IMoveSpeedModifier`) + 내 조준선, `FusionSettings` SO, 프레임 무관 감쇠(`AimCamera`). 스포너가 디스폰 이벤트로 목록 관리. 기획 v7 반영(튕김 0, ROADMAP·CLAUDE.md 정리). EditMode 163개. 호스트 확인
- [x] 에너지탄 3단계: 몬스터 명중 (2026-11-29) — `TargetField`(XZ 원 스윕), 장애물·표적 중 먼저 닿는 쪽, 튕긴 뒤 명중·catch-up 중 명중, 서버에서 맞으면 확인 RPC → 피해, 클라는 예측 소멸·깜빡임. EditMode 158개. 호스트 + MPPM 2인 확인
- [x] 피해 기반 + 몬스터 1종 (2026-11-29) — `IDamageable`, `Health`, `EnemyData` SO, `Enemy_Blob`(체력 NetworkVariable, 서버 권한 NetworkTransform X·Z·Y회전), 경로는 NavMesh·이동은 직접(`EnemySteering`), `EnemySpawner`(행성에 누군가 있을 때 최대 3, 2초 간격). EditMode 149개. 호스트 + MPPM 2인 확인
- [x] 에너지탄 2단계: 발사 이벤트 동기화 (2026-11-29) — 발사 이벤트(번호·원점·방향·서버 시각) RPC, 서버 검증 `FireRules`, 거부 시 예측 탄 제거, 관찰자 catch-up(최대 0.25초), 호스트 중복 없음. EditMode 131개. 호스트 거부 확인 + MPPM 2인에서 서로의 탄 확인
- [x] 에너지탄 1단계: 로컬 발사 (2026-11-29) — XZ 2D 결정적 시뮬레이션(`ObstacleField` 슬랩 스윕, `BoltSimulation` 60틱 반사·수명), `BoltSystem` 구조체 배열 + 풀 + 보간, `WeaponData` SO, 행성에서 커서 바라보기(`FacingRule`, `PlayerAim`), 우주선 탄 전용 충돌 박스, 착륙 직후 버튼 떼기 전 사격 막음. EditMode 122개. 호스트에서 튕김·조준 방향 확인
- [x] 기획서 v6 (2026-11-26) — 구슬 → 연사형 에너지탄(XZ 2D, 벽 튕김), 조준선 교차 융합, 공명 게이지, 일회용 포(크레이터), 위협도. CLAUDE.md·ROADMAP 용어 정리
- [x] 접속 로딩 화면 (2026-11-26) — `LoadingGate`(접속 중 또는 내 캐릭터 미준비면 덮음) + View/Presenter, 이벤트로만 재계산. 남은 회색 박스 엔진 자리(민트 원기둥) 제거. EditMode 99개. MPPM 2인에서 클라 접속 시 깨진 화면이 가려짐 확인
- [x] 우주선 문 클릭 → 행성 착륙 (2026-11-26) — `IInteractable`, `PlayerInteractor`(왼쪽 클릭, 우주선 안에서만), 서버 검증 `ExitRequestRules`, `PlayerLocation`(InShip/OnPlanet) + 서버→소유자 순간이동, 문 열림 연출. MPPM 2인 확인 (나간 사람만 착륙)
- [x] MPPM Relay 자동 접속 (2026-11-26) — `DebugAutoStart` Relay 모드: 호스트가 세션 생성 → 참가 코드를 파일 우편함 + 클립보드로 → 클라이언트가 읽어 자동 참가. `JoinCodeMailbox`(EditMode 8개, 전체 94개 통과). 호스트 단독 + MPPM 가상 플레이어 자동 참가 확인
- [x] 캐릭터 스킨 (2026-11-26) — `PlayerSkin`(NetworkVariable 번호 1개) + `SkinCatalog` SO, 접속 순서 배정(`SkinAssigner`), `AC_Character` + Bloop Override, 위치 변화로 Idle/Run. EditMode 72개. MPPM 2인에서 상대가 Bloop로 보이는 것 확인
- [x] 3D 에셋 반입 (2026-11-26) — 팔레트 머티리얼·임포트 자동화, 캐릭터 Avatar·루프, `Pip_Visual`/`Bloop_Visual`(총 `WeaponSocket`), Y1 행성 몸통, 우주선 내부를 `SM_ShipInterior`로 교체 + 카메라 쪽 벽 숨김 + 문 열림(표시). EditMode 62개. 캐릭터 프리팹 연결은 아래 '캐릭터 스킨'에서
- [x] 플레이어 스폰(우주선 안) + 이동 + 쿼터뷰 카메라 (2026-11-26) — 상주 Ship 씬, 서버 스폰 후 Ship 씬으로 이동, 소유자 권한 NetworkTransform, 순수 C# 이동 계산, Cinemachine 3 추적, 세션 HUD. EditMode 51개. MPPM 2인 확인 (클라 캐릭터가 원점에 나타나던 CharacterController 버그 수정 후)
- [x] 회색 박스 Y1 씬 (2026-11-26) — 우주에 뜬 행성 원판 + 박스 장애물 8 + 우주선 자리 + 스폰 2 + 보이지 않는 경계(PlayerBlocker), 우주 스카이박스 셰이더. Bootstrap 상주 + Y1 additive 로드(`GameSceneLoader`), 레벨 검증 EditMode 5개. MPPM 2인 참가 시 Y1 로드 확인
- [x] 세션 만들기/참가 UI (2026-11-25) — Sessions + Relay, MVP(View/Presenter) + `SessionService` + `SessionFlow`·`JoinCode`(EditMode 19개). MPPM 2인 Relay 참가 확인 (코드 PCDWKD). 다른 PC 확인은 "다음"에
- [x] 디버그 자동 시작 (2026-11-25) — `DebugAutoStart` + `Bootstrap` 씬. MPPM 태그로 역할 결정, 메인 에디터 Host + Player 2 Client 2인 접속 확인 (clientId=1)
- [x] 폴더·asmdef 구조 + 샘플 EditMode 테스트 (2026-11-25) — Game.Core / Game.Runtime / Tests, `FixedTickClock` 테스트 6/6 MCP로 통과
- [x] Claude Code + Unity MCP 연결 (2026-11-25) — Console 읽기, 오브젝트 생성·삭제, EditMode 테스트 실행 확인
- [x] 패키지 설치 (2026-11-25) — NGO 2.14.0, Multiplayer Services 2.5.0, Multiplayer Play Mode 2.0.2, Cinemachine 3.1.8, 컴파일 에러 0
- [x] 새 프로젝트 생성 (2026-11-25) — 6000.3.6f1 URP, `.gitignore`/`.gitattributes`, 첫 커밋
- [x] Unity 6 재시작 기획 확정 (기획서 v5: 스토리, 보석 엔진, 에너지 구슬·융합)
