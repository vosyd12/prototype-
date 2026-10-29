# 장비배낭

갱신일: 2026-10-30. 코드 기준: [대조 가능한 스냅샷](../../기록/2026-10-30-DOCUMENTATION_BEST_PRACTICE_REVIEW.md#코드-기준과-보존-확인). 미커밋 변경을 포함하며 [대조 방법](../../기록/2026-10-30-DOCUMENTATION_FOLLOWUP.md#코드-기준과-대조-방법)을 따른다. 이번 문서 정리에서 새 실행 검증은 하지 않았다.

장비 보유·배치·해제와 배낭 빌드, 속성석 관련 범위를 관리한다.

## 현재 상태

P5 일부 구현. 시작 장비 5개·개수 한도 3개 배치와 스탯 재계산은 구현됐고 뽑기·공간 배치·속성석 시너지는 미구현이다.

## 규칙과 구현 범위

[현행 기획](../../../GAME_DESIGN.md#6-영구-강화배낭-장비골드-경제) · [미확정·보류 사항](../../../GAME_DESIGN.md#11-미확정보류검토-사항) · [관련 마일스톤](../../../MILESTONES.md#p5-장비-뽑기와-배낭-빌드--일부-구현)

현재 수치·규칙은 기획서에서 확인한다. 이 문서는 기획 전체를 복제하거나 후속 기능의 구현 순서를 확정하지 않는다.

## 코드와 처리 흐름

- [EquipmentInventory](../../../Assets/Scripts/Prototype/CombatRules.cs)
- [PlayerAgent.Recalculate](../../../Assets/Scripts/Prototype/PlayerAgent.cs)
- [MallowPrototype.ToggleEquipment](../../../Assets/Scripts/Prototype/MallowPrototype.cs)
- [PrototypeHud.BuildInventory](../../../Assets/Scripts/Prototype/PrototypeHud.cs)

ToggleEquipment → EquipmentInventory.Toggle → PlayerAgent.Recalculate. 현재 개수 한도는 공간 인접·아이템 형태 판정의 구현을 뜻하지 않는다.

## 연결 기능

[영구강화](../영구강화/README.md) · [보상전리품](../보상전리품/README.md) · [스킬](../스킬/README.md) · [보스](../보스/README.md) · [저장오프라인](../저장오프라인/README.md)

## 미해결·확인 필요

뽑기 가격·확률·중복, 배낭 크기·인접·확장, 속성석 획득·효과와 전리품 활용은 기획 하단을 따른다. 개수 한도 3개는 현행 임시 기준이다.

## 검증과 기록

[프로젝트 검증 상태](../../기록/MILESTONE_VALIDATION.md) · [당시 공통 검증 기록](../../기록/2026-10-29-PROTOTYPE_VALIDATION.md)

개별 기능의 새로운 실행 결과나 조치 기록은 실제 작업이 생길 때 추가한다. 이전 날짜의 결과를 현재 전체 코드의 통과로 표시하지 않는다.

## 후속 후보

[C-007](../../../MILESTONES.md#3-추가개선-후보) · [C-012](../../../MILESTONES.md#3-추가개선-후보)

후보 등록·폴더 생성은 착수 승인이 아니다. 현재 요청의 범위를 넘어 자동으로 다음 기능을 시작하지 않는다.
