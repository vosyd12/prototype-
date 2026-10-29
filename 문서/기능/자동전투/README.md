# 자동전투

갱신일: 2026-10-30. 코드 기준: [대조 가능한 스냅샷](../../기록/2026-10-30-DOCUMENTATION_BEST_PRACTICE_REVIEW.md#코드-기준과-보존-확인). 미커밋 변경을 포함하며 [대조 방법](../../기록/2026-10-30-DOCUMENTATION_FOLLOWUP.md#코드-기준과-대조-방법)을 따른다. 이번 문서 정리에서 새 실행 검증은 하지 않았다.

플레이어 자동 이동·원거리 기본 공격, 일반 슬라임 생성·추적·접촉 피해를 관리한다.

## 현재 상태

P1 구현 완료. 기존 Editor 확인은 당시 기록이며 P6 전환·전투 정지와 연결된 현재 코드는 실행 재확인이 필요하다.

## 규칙과 구현 범위

[현행 기획](../../../GAME_DESIGN.md#3-자동-전투와-hp-0-처리) · [미확정·보류 사항](../../../GAME_DESIGN.md#11-미확정보류검토-사항) · [관련 마일스톤](../../../MILESTONES.md#p1-자동-전투--구현-완료)

현재 수치·규칙은 기획서에서 확인한다. 이 문서는 기획 전체를 복제하거나 후속 기능의 구현 순서를 확정하지 않는다.

## 코드와 처리 흐름

- [PlayerAgent.cs](../../../Assets/Scripts/Prototype/PlayerAgent.cs)
- [SlimeEnemy.cs](../../../Assets/Scripts/Prototype/SlimeEnemy.cs)
- [MallowPrototype.cs](../../../Assets/Scripts/Prototype/MallowPrototype.cs)
- [SpellBolt.cs](../../../Assets/Scripts/Prototype/SpellBolt.cs)

PlayerAgent.Tick → 타깃 탐색·FireBolt → SpellBolt.Tick·SlimeEnemy.TakeDamage. 일반 적은 SpawnFromEdge로 보충하며 보스 상태에서는 일반 생성이 중단된다.

## 연결 기능

[보스](../보스/README.md) · [보상전리품](../보상전리품/README.md) · [스킬](../스킬/README.md) · [아트표현](../아트표현/README.md)

## 미해결·확인 필요

새로 확인한 실행 결함은 없다. 벽 탈출 필요성은 기존 제안의 근거이며 이번 작업에서 재현하지 않았다. 모바일·다수 적 성능은 별도 확인 대상이다.

## 검증과 기록

[프로젝트 검증 상태](../../기록/MILESTONE_VALIDATION.md) · [당시 공통 검증 기록](../../기록/2026-10-29-PROTOTYPE_VALIDATION.md)

개별 기능의 새로운 실행 결과나 조치 기록은 실제 작업이 생길 때 추가한다. 이전 날짜의 결과를 현재 전체 코드의 통과로 표시하지 않는다.

## 후속 후보

[C-001](../../../MILESTONES.md#3-추가개선-후보) · [C-004](../../../MILESTONES.md#3-추가개선-후보)

후보 등록·폴더 생성은 착수 승인이 아니다. 현재 요청의 범위를 넘어 자동으로 다음 기능을 시작하지 않는다.
