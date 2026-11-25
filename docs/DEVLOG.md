# 개발 일지

<!-- 최신 날짜가 위. 하루 3~5줄: 한 일 / 설계 결정과 이유 / 배운 점. 할 일 목록은 TASKS.md에만. -->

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
