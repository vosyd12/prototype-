# 스킬

갱신일: 2026-10-30. 코드 기준: [대조 가능한 스냅샷](../../기록/2026-10-30-DOCUMENTATION_BEST_PRACTICE_REVIEW.md#코드-기준과-보존-확인). 미커밋 변경을 포함하며 [대조 방법](../../기록/2026-10-30-DOCUMENTATION_FOLLOWUP.md#코드-기준과-대조-방법)을 따른다. 이번 문서 정리에서 새 실행 검증은 하지 않았다.

수동 조준·스킬별 자동 사용과 성장·합체의 연결 범위를 관리한다.

## 현재 상태

P7 일부 구현. 물방울·불꽃 장판의 수동/자동 사용은 구현됐고 최대 5슬롯·합체·패시브는 미구현이다. P6 전투 정지·조준 취소·자동 시전 연결은 실행 재확인이 필요하다.

## 규칙과 구현 범위

[현행 기획](../../../GAME_DESIGN.md#4-경험치-누적형-수동-레벨업과-스킬) · [미확정·보류 사항](../../../GAME_DESIGN.md#11-미확정보류검토-사항) · [관련 마일스톤](../../../MILESTONES.md#p7-스킬-자동수동-사용과-합체--일부-구현)

현재 수치·규칙은 기획서에서 확인한다. 이 문서는 기획 전체를 복제하거나 후속 기능의 구현 순서를 확정하지 않는다.

## 코드와 처리 흐름

- [MallowPrototype: Begin/Cast·ToggleAutomaticSkill·TickAutomaticSkills](../../../Assets/Scripts/Prototype/MallowPrototype.cs)
- [SpellBolt](../../../Assets/Scripts/Prototype/SpellBolt.cs)
- [PrototypeHud](../../../Assets/Scripts/Prototype/PrototypeHud.cs)
- [공통 피해: CombatRules](../../../Assets/Scripts/Prototype/CombatRules.cs)

버튼·입력 → 조준 또는 자동 타깃 → Cast/FireSkill → 투사체·범위 피해. 쿨다운은 실제 시전과 공유한다.

## 연결 기능

[자동전투](../자동전투/README.md) · [보스](../보스/README.md) · [레벨업](../레벨업/README.md) · [장비배낭](../장비배낭/README.md) · [모바일UI](../모바일UI/README.md)

## 미해결·확인 필요

당시 수동/자동 검사 기록은 있으나 현재 전체 코드의 재검증 결과로 확대하지 않는다. 합체 조합·요구 레벨·원본 처리, 속성표·적용 순서와 패시브 운용은 미정·제안으로 구분한다.

## 검증과 기록

[프로젝트 검증 상태](../../기록/MILESTONE_VALIDATION.md) · [당시 공통 검증 기록](../../기록/2026-10-29-PROTOTYPE_VALIDATION.md)

개별 기능의 새로운 실행 결과나 조치 기록은 실제 작업이 생길 때 추가한다. 이전 날짜의 결과를 현재 전체 코드의 통과로 표시하지 않는다.

## 후속 후보

[C-002](../../../MILESTONES.md#3-추가개선-후보) · [C-009](../../../MILESTONES.md#3-추가개선-후보) · [C-010](../../../MILESTONES.md#3-추가개선-후보) · [C-011](../../../MILESTONES.md#3-추가개선-후보) · [C-013](../../../MILESTONES.md#3-추가개선-후보) · [C-019](../../../MILESTONES.md#3-추가개선-후보)

후보 등록·폴더 생성은 착수 승인이 아니다. 현재 요청의 범위를 넘어 자동으로 다음 기능을 시작하지 않는다.
