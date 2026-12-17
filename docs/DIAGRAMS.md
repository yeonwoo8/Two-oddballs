# 다이어그램

기획을 그림으로 정리한다. 코드는 이 그림을 따르고, 둘이 달라지면 **그림부터 고친다.**
편집할 때는 https://mermaid.live 에서 미리 보면서 고치고, GitHub에서는 그림으로 보인다.

- 실선 상자: 지금 있는 것 / 점선 상자(`계획`): 아직 없는 것
- 수치는 초안이고, 실제 값은 데이터 에셋(ScriptableObject)에 있다

---

## 1. 플레이어 상태

플레이어는 언제나 **우주선 안 / 행성 위** 중 한 곳에 있다 (서버가 정하는 `PlayerPlace`).
행성 위에서는 **움직임**(왼쪽)과 **사격 열**(오른쪽)이 따로 돌아간다. 예를 들어 조준 중에도 과열될 수 있다.

```mermaid
stateDiagram-v2
    direction LR
    [*] --> InShip

    state "우주선 안" as InShip {
        direction TB
        [*] --> ShipWalk
        state "걷기" as ShipWalk
        state "엔진 보기 (줌)" as EngineView
        state "보석 넣는 중" as Feeding
        state "출발 누르는 중 (1.5초)" as LaunchHold
        ShipWalk --> EngineView : 엔진 앞에서 E
        EngineView --> ShipWalk : 이동 키 또는 Esc
        EngineView --> Feeding : E 누르고 있기
        Feeding --> EngineView : E 뗌, 보석 없음, 게이지 가득
        EngineView --> LaunchHold : 게이지 100%에서 E 새로 누름
        LaunchHold --> EngineView : 중간에 뗌
    }

    state "행성 위" as OnPlanet {
        direction TB
        state "움직임" as Body {
            [*] --> Free
            state "자유 (이동, 사격)" as Free
            state "융합 조준 (느려짐)" as Aiming
            state "채굴 (제자리, 사격 불가)" as Mining
            state "구르기 (계획)" as Roll
            Free --> Aiming : 우클릭 누름
            Aiming --> Free : 우클릭 뗌
            Free --> Mining : 광맥 옆에서 E 새로 누름
            Mining --> Free : E 뗌, 이동 키, 완료
            Free --> Roll : Space (쿨타임 끝)
            Aiming --> Roll : Space
            Mining --> Roll : Space (채굴 놓음)
            Roll --> Free : 0.4초 뒤
        }
        --
        state "사격 열" as Heat {
            [*] --> CanFire
            state "쏠 수 있음" as CanFire
            state "과열 (잠깐 못 쏨)" as Overheat
            CanFire --> Overheat : 열 100%
            Overheat --> CanFire : 식음
        }
    }

    state "죽음 (우주선에서 부활 대기)" as Dead

    InShip --> OnPlanet : 출격문 클릭 (서버 확인)
    OnPlanet --> InShip : 우주선 앞에서 E (체력 회복, 발밑 뭉치 줍기)
    OnPlanet --> Dead : 체력 0 (보석, 골드, 캡슐 잃음)
    Dead --> InShip : 5초 뒤 체력 가득

    class Roll planned
    classDef planned stroke-dasharray: 5 5
```

### 어느 상태에서나 되는 것 (행성 위, 살아 있을 때)
상태를 바꾸지 않는 짧은 행동이라 그림에서 뺐다.

| 행동 | 키 | 비고 |
|---|---|---|
| 줍기 | `E` | 반경 1.5m |
| 회복 캡슐 | `Q` | 체력 40, 가득이면 안 쓰임 |
| 가방 홀로그램 | `Tab` 누르고 있기 | 클릭하면 아이템 떨어뜨리기. 엔진 줌 중에는 안 뜸 |

### 누가 정하나
| 상태 | 정하는 쪽 | 이유 |
|---|---|---|
| 우주선 안 / 행성 위 / 죽음 | 서버 | 피해, 스폰, 드롭이 여기에 달려 있다 |
| 자유, 조준, 구르기 | 소유자 (서버는 무적·쿨타임만 확인) | 이동은 소유자 권한이라 바로 반응해야 한다 |
| 채굴, 보석 넣기, 출발 | 소유자가 요청, 서버가 승인 | 보상이 걸려 있다. 거부되면 소유자 상태를 되돌린다 |
| 과열 | 소유자 예측, 서버 검증 | 바로 쏠 수 있어야 하지만 속이면 안 된다 |

---

## 2. 게임 루프

```mermaid
flowchart TD
    Start([시작: Y1 결정평원]) --> Ship

    subgraph ShipBox["우주선 (안전)"]
        Ship["우주선 안"]
        Engine["엔진에 보석 넣기<br/>= 보석 확정"]
        Shop["상점, 작업대 (계획)<br/>골드로 캡슐, 자석펫, 강화"]
        Ship --> Engine
        Ship -.-> Shop
    end

    Ship -->|출격문| Planet

    subgraph PlanetBox["행성 (위험)"]
        Planet["행성 위"]
        Fight["잡몹 사냥<br/>반응 폭발 → 공명 → 융합"]
        Mine["광맥 채굴<br/>(Y1 손채굴, 돌진 유도)"]
        Loot["보석, 골드, 캡슐 줍기"]
        Planet --> Fight --> Loot
        Planet --> Mine --> Loot
        Loot --> Choice{"더 버틸까?"}
        Choice -->|"버틴다<br/>(위협도 상승, 계획)"| Planet
    end

    Choice -->|"우주선 앞에서 E"| Ship
    Planet -->|"체력 0: 들고 있던 것 잃음"| Dead["죽음<br/>5초 뒤 우주선에서 부활"]
    Dead --> Ship

    Engine --> Full{"게이지 100%<br/>+ 둘 다 우주선 안?"}
    Full -->|아니오| Ship
    Full -->|"예: E 1.5초"| Next["다음 행성으로 이동<br/>Y1 → Y2 → Y3"]
    Next --> Last{"Y3까지 채웠나?"}
    Last -->|아니오| Ship
    Last -->|예| End([엔딩: 엔진이 너무 잘 돌아 우주로])

    class Shop planned
    classDef planned stroke-dasharray: 5 5
```

### 핵심 긴장
- **들고 있는 것은 아직 내 것이 아니다.** 엔진에 넣어야 확정되고, 죽으면 잃는다.
- 그래서 매번 **"더 버틸까, 돌아갈까"** 를 고른다. 오래 있을수록 위협도가 올라 위험하지만 보상도 커진다 (위협도는 계획).
- 두 사람은 따로 귀환할 수 있다. 하지만 다음 행성으로 가려면 **둘 다 우주선 안**이어야 한다.
