# FpsRail — 1인칭 슈팅 × 갈래 레일 프로토타입

> **상위 컨셉:** `design/proto-fps-rail-concept.md`
> **현재 단계:** Phase 0 (어셈블리 + 슬롯 고정 카메라 + Aim Cursor + Space 엄폐)

## 조작 (Phase 0)

- **마우스 이동** — 화면 위 빨간 조준 커서 이동
- **Space (HOLD)** — 엄폐 (카메라가 약간 내려감)

> 사격 / Q-E 슬롯 전환 / 재장전은 Phase 1 부터.

## 씬 셋업 (수동)

1. `Assets/Proto/Sample/FpsRail/Scenes/Proto_FpsRail.unity` 새 씬 생성.
2. Hierarchy 기본 구성:
   - `Main Camera` — `CoverSlotController` + `FpsPlayerController` + `FpsAimCursor` 컴포넌트 부착
   - `Directional Light` — 기본
   - `Ground` (Cube, Scale 20×0.2×20, 회색 머터리얼) — 바닥
   - `Box_01` (Cube) — 시야에 배치할 엄폐물 더미
   - `CoverSlot_A` (빈 GameObject) — 위치 (0, 1.6, -3), 회전 (0, 0, 0), `CoverSlot` 컴포넌트 부착
3. `Main Camera` 의 `CoverSlotController.currentSlot` 에 `CoverSlot_A` 드래그.
4. Play → 카메라가 슬롯 위치에 고정되고 마우스 빨간 점 표시, Space 누르면 카메라가 살짝 내려가는지 확인.

## 코드 구조

```
Runtime/Player/
  CoverSlot.cs              — 슬롯 정의 (위치/회전/이웃)
  CoverSlotController.cs    — 카메라를 currentSlot 에 고정 + Hidden 시 dip
  FpsAimCursor.cs           — 화면 좌표 커서 + 사격 위치 제공 (ScreenPosition)
  FpsPlayerController.cs    — Space TOGGLE → SetHidden 라우팅
```

## 다음 단계 (Phase 1)

- Hitscan 권총 (`FpsWeaponHitscan.cs`) — 11발 탄창 + R 재장전
- `RailEnemy.cs` (정지형, HP 30, 사격 피해 10)
- Q/E 슬롯 전환 (`CoverSlotController.SwitchTo`)
- 룸 1개 클리어 검증
