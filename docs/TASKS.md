# 할 일

현재 마일스톤: **0, Unity 6 기반 세팅**

규칙: "지금"은 3개 이하. 각 작업은 2~4시간 크기, 완료 기준 한 줄.
진행 상황은 여기에만 적는다. (DEVLOG에 복사하지 않음)

## 🔥 지금
- [ ] 플레이어 이동 (소유자 권한 `NetworkTransform`) + Cinemachine 3 쿼터뷰 — 완료 기준: 두 화면에서 각자 움직이고 상대가 부드럽게 보임

## ⏭️ 다음
- [ ] 세션 UI 남은 확인 (사람) — 완료 기준: 실제 다른 PC(빌드)에서 코드로 참가 + 호스트 Leave 시 클라에 "Host closed the session." 표시
- [ ] 구슬 튕김 시뮬레이션 (순수 C#, `Game.Core`) — 완료 기준: 고정 틱 튕김 로직 + "같은 입력이면 같은 궤적" EditMode 테스트 통과

## 🗂️ 나중
- 마일스톤 1 항목 (ROADMAP 참고)
- `Assets/DefaultNetworkPrefabs.asset`(NGO 자동 생성)을 `_Project/Data`로 옮기기, 안 쓰는 `Assets/Scenes/SampleScene` 정리
- 한글 TMP 폰트 (Noto Sans KR, OFL) — 지금 UI 문구는 기본 폰트에 한글이 없어 영어
- 세션 중 메뉴 패널을 작은 HUD(코드, Leave)로 줄이기 — 지금은 게임 화면 가운데를 가림 (플레이어 이동 작업 때)
- 이전 프로젝트에서 참고할 것: 네트워크 오브젝트 풀, 우주선 내부를 같은 씬의 먼 방으로 두는 구조, `teleportId` 상태 동기화 아이디어

## ❓ 결정 필요
- [ ] 상점 판매 목록·가격 (프로토타입에서 조정)

## ✅ 완료
- [x] 회색 박스 Y1 씬 (2026-11-26) — 우주에 뜬 행성 원판 + 박스 장애물 8 + 우주선 자리 + 스폰 2 + 보이지 않는 경계(PlayerBlocker), 우주 스카이박스 셰이더. Bootstrap 상주 + Y1 additive 로드(`GameSceneLoader`), 레벨 검증 EditMode 5개. MPPM 2인 참가 시 Y1 로드 확인
- [x] 세션 만들기/참가 UI (2026-11-25) — Sessions + Relay, MVP(View/Presenter) + `SessionService` + `SessionFlow`·`JoinCode`(EditMode 19개). MPPM 2인 Relay 참가 확인 (코드 PCDWKD). 다른 PC 확인은 "다음"에
- [x] 디버그 자동 시작 (2026-11-25) — `DebugAutoStart` + `Bootstrap` 씬. MPPM 태그로 역할 결정, 메인 에디터 Host + Player 2 Client 2인 접속 확인 (clientId=1)
- [x] 폴더·asmdef 구조 + 샘플 EditMode 테스트 (2026-11-25) — Game.Core / Game.Runtime / Tests, `FixedTickClock` 테스트 6/6 MCP로 통과
- [x] Claude Code + Unity MCP 연결 (2026-11-25) — Console 읽기, 오브젝트 생성·삭제, EditMode 테스트 실행 확인
- [x] 패키지 설치 (2026-11-25) — NGO 2.14.0, Multiplayer Services 2.5.0, Multiplayer Play Mode 2.0.2, Cinemachine 3.1.8, 컴파일 에러 0
- [x] 새 프로젝트 생성 (2026-11-25) — 6000.3.6f1 URP, `.gitignore`/`.gitattributes`, 첫 커밋
- [x] Unity 6 재시작 기획 확정 (기획서 v5: 스토리, 보석 엔진, 에너지 구슬·융합)
