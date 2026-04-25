# Proto FPS-Rail Concept — 1인칭 슈팅 × 갈래 레일

> **생성:** 2026-04-25 — 사용자 첫 컨셉 입력 기반
> **상위 문서:** `design/proto-concept.md` (3장르 통합) Phase 3 RailShooter 의 1인칭 변형
> **VKL 모드:** 경량 (Proto 브랜치 기본)
> **목표:** 20시간 / 3분 플레이 가능 빌드

---

## 1. 핵심 컨셉

- **장르:** 1인칭 슈팅 (FPS) + 자동 레일 이동 + 갈래길 선택
- **한 문장:** "방마다 적을 다 잡으면 카메라가 자동으로 다음 방까지 데려가고, 갈림길에서 내가 길을 골라서 진행하는 1인칭 슈팅."
- **레퍼런스 조합:** F.E.A.R. (불릿타임) + Time Crisis (엄폐 + 레일) + Devil May Cry (갈래길)

## 2. 3분 플레이 시나리오 (4 룸 / 2 갈림길)

| 시간 | 내용 |
|---|---|
| 0:00~0:20 | **Room A (튜토리얼)** — 적 2 처치, WASD/마우스/Crouch 학습 |
| 0:20~0:30 | **갈림길 1** — 2갈래 (좌/우) UI 선택 → 카메라 자동 이동 |
| 0:30~1:00 | **Room B** — 적 4 처치, 첫 슬로우모션 사용 권장 |
| 1:00~1:10 | **갈림길 2** — 2갈래 선택 |
| 1:10~2:00 | **Room C** — 적 5~6 처치, 엄폐물 활용 강제 (탁트인 시야 위험) |
| 2:00~3:00 | **Room D (피날레)** — 적 다수 + 클리어 시 "CLEAR" UI |

총 전투 룸 4개, 갈림길 2개, 가능한 경로 4가지.

## 3. 조작 (Time Crisis / House of the Dead 식)

> **자유 이동 없음.** 플레이어는 항상 정해진 **엄폐 슬롯(CoverSlot)** 중 하나에 위치하며, 키보드로 슬롯을 전환하거나 숨을 수만 있다. 시점 회전도 없음 — 카메라는 슬롯에 고정된 1인칭 뷰. 마우스는 화면 위 조준 커서(라이트건처럼).

- **마우스 이동** — 화면 위 조준 커서 이동 (커서 = 사격 위치)
- **마우스 좌클릭** — 사격 (커서 → 카메라 raycast hitscan). 탄창 11발, 0발이면 자동 재장전
- **R** — 자율 재장전 (탄 남아 있어도 가능, 1.5s)
- **Space (HOLD)** — 엄폐 (숨기). 누르고 있는 동안 시야 차단, 피격 불가, 사격 불가
- **Q / E** — 현재 룸의 다른 엄폐 슬롯으로 이동 (이전/다음, 사용 가능한 슬롯 사이만)
- **Shift** — 슬로우모션 토글 (게이지 소모)
- **갈림길 UI** — 마우스 클릭 또는 1/2 키

## 4. 핵심 시스템 (MVP)

| 시스템 | 구현 범위 |
|---|---|
| **CoverSlot** | 룸마다 1~3개의 엄폐 슬롯(Transform). 각 슬롯은 카메라 위치 + 바라보는 방향 보유. 이웃 슬롯 리스트로 Q/E 전환 정의. |
| **Player Cover State** | `Exposed`(기본) ↔ `Hidden`(Space HOLD). Hidden 동안 카메라가 살짝 내려가고 사격/피격 모두 불가. |
| **Slot Switch** | Q/E 입력 시 이웃 슬롯으로 0.3s 트윈 이동 (이동 중에는 사격/피격 잠시 잠금). |
| **Aim Cursor** | 화면 중앙 기준 마우스 델타로 커서 이동 (또는 Cursor.lockState=None 으로 마우스 위치 사용). 커서 = 화면 좌표. |
| **Weapon (단일)** | Hitscan 권총. **탄창 11발**, 0.3s 쿨타임. 11발 다 쓰면 **강제 재장전**(1.5s). R 키로 **자율 재장전 가능**(미사용 탄도 충전됨, 1.5s). 총 탄약은 무제한. |
| **Enemy (Static)** | 정지형 큐브 적, HP 30, 플레이어 발견 시 1.5s 후 사격 (피해 10). Hidden 상태 플레이어는 못 맞춤. |
| **Enemy (Patroller)** | 좌우 이동형 적. 두 웨이포인트 사이 2 m/s 왕복, 이동 중에도 1.8s 주기로 사격(피해 10), HP 25. 명중 난이도 ↑. |
| **Wave Lock** | 룸 내 적 모두 처치 → "CLEAR" 표시 + 0.5s 후 카메라 자동 이동 시작 |
| **Rail Camera** | 적 처치 후 카메라가 다음 룸의 첫 엄폐 슬롯까지 자동 이동 (수동 lerp / Cinemachine Path) |
| **Branch Picker** | 갈림길 노드 도달 시 일시정지 + UI에 2개 옵션 표시 |
| **Slow-Mo** | Time.timeScale = 0.3 (플레이어 입력은 unscaledDeltaTime 사용), 게이지 100, 사용 시 초당 30 소모, 비활성 시 초당 10 회복 |
| **HP / 게임오버** | 플레이어 HP 100, 0이면 "GAME OVER" + 재시작 |

## 5. 씬 구조

```
Assets/Scenes/Proto_FpsRail.unity   — 단일 씬, 4룸 + 2갈림길 모두 포함
```

레벨은 1개 씬 안에서 콜라이더 트리거 노드로 룸 경계 처리. 씬 분리·로딩 없음.

## 6. 코드 디렉토리

```
Assets/Proto/Sample/FpsRail/
  Runtime/
    Player/
      FpsPlayerController.cs       — 입력 라우팅(엄폐 토글 / 슬롯 전환 / 사격 / 재장전)
      FpsAimCursor.cs              — 화면 커서 위치 갱신 + 사격 raycast
      FpsHealth.cs                 — HP 관리
      FpsWeaponHitscan.cs          — 11발 탄창 + 강제/자율 재장전 + 사격
      CoverSlot.cs                 — 슬롯 정의 (위치/방향/이웃)
      CoverSlotController.cs       — 현재 슬롯 추적 + Q/E 전환 트윈 + Hidden 토글
    Enemy/
      RailEnemy.cs                 — HP + 사격 (정지형 기본)
      RailEnemyPatroller.cs        — 좌우 웨이포인트 왕복 + 사격
      RailEnemyDamage.cs           — 피해 처리
    Flow/
      RailRoom.cs                  — 룸 트리거 + 적 카운트
      RailNode.cs                  — 레일 경로 노드
      RailCameraMover.cs           — 자동 이동
      BranchPicker.cs              — 갈림길 UI + 선택
      RailFlowController.cs        — 전체 흐름 제어
    Skill/
      SlowMoController.cs          — Time.timeScale 토글 + 게이지
    UI/
      FpsHud.cs                    — HP / 게이지 / "CLEAR" / "GAME OVER"
  Editor/
    (필요 시)
  FpsRail.asmdef
```

## 7. 가정 / Spec Gap (사용자 확인 필요)

판정 근거: VKL FT-01 (spec gap), OR-08 (사용자 스펙 확인). 신뢰도 **MEDIUM** — 큰 그림은 명확하나 아래 디테일 미정의.

| 결정점 | 기본 가정 (변경 시 말씀해주세요) |
|---|---|
| 전투 이동 자유도 | **Time Crisis식 엄폐 슬롯 전환** (Q/E로 미리 정의된 슬롯 사이만, WASD 자유 이동 없음) |
| 시점 | **슬롯에 고정된 1인칭 뷰** (마우스 시점 회전 없음). 마우스는 화면 커서. |
| 엄폐 입력 | **Space HOLD = 숨기, 떼면 노출** (토글 아님) |
| 무기 | **단일 권총, 11발 탄창, 0.3s 쿨, 강제+자율 재장전(R, 1.5s), 총 탄약 무제한** |
| 슬로우모션 자원 | **게이지(자동 회복)** — F.E.A.R. 스타일 |
| 갈림길 구조 | **2갈래 × 2번** = 4 경로 |
| 적 종류 | **2종: 정지형 사격수 + 좌우 이동형 사격수** — 좀비/근접 적은 v2 |
| 적 처치 후 동작 | **자동 카메라 이동** (사용자가 이동 시작 트리거 안 눌러도 자동 진행) |
| 갈림길 도달 시 | **UI 팝업 + 일시정지** (커서는 UI 위에서 작동) |
| 룸 크기·환경 | **상자/벽 몇 개로 만든 회색 박스 룸** (아트는 v2) |
| 사운드 | **MVP에선 없음** (v2) |

## 8. 작업 순서 (예상 20시간 분배)

| Phase | 내용 | 예상 |
|---|---|---|
| 0 | 어셈블리 정의 + 빈 씬 + CoverSlot 1개 + 카메라 슬롯 고정 + Aim Cursor + Space 엄폐 | 2h |
| 1 | Hitscan 권총(11발 탄창+재장전) + Enemy(정지+HP+사격) + Q/E 슬롯 전환 + 룸 1개 클리어 검증 | 5h |
| 2 | Wave Lock + 게이트 + Rail Camera 자동 이동 (룸 1→2) | 3h |
| 3 | Branch Picker UI + 갈림길 2개 노드 | 3h |
| 4 | 슬로우모션 게이지 + HUD (HP / 탄창 11/11 / 게이지) | 2h |
| 5 | 4룸 레벨 배치 (룸당 슬롯 2~3개) + 적 배치 튜닝 + 엄폐물 비주얼 | 3h |
| 6 | 게임오버/클리어 UI + 재시작 + 빌드 검증 | 2h |
| 여유 | 버그픽스/튜닝 | 1h |

## 9. 다음 액션

사용자 OK 받으면 **Phase 0** 부터 시작:
1. `Assets/Proto/Sample/FpsRail/` 폴더 + asmdef 생성
2. `Proto_FpsRail.unity` 씬 생성 + 플레이어 캡슐 + 단순 바닥
3. `FpsPlayerController.cs` + `FpsMouseLook.cs` 작성
4. Unity Play 버튼으로 동작 확인
