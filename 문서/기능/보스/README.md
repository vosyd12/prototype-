# 보스

갱신일: 2026-10-30. 코드 기준: [대조 가능한 스냅샷](../../기록/2026-10-30-DOCUMENTATION_BEST_PRACTICE_REVIEW.md#코드-기준과-보존-확인). 미커밋 변경을 포함하며 [대조 방법](../../기록/2026-10-30-DOCUMENTATION_FOLLOWUP.md#코드-기준과-대조-방법)을 따른다. 이번 문서 정리에서 새 실행 검증은 하지 않았다.

최초 처치 진행·보스 등장·실패 파밍·자동 재도전·다음 스테이지 전환을 관리한다.

## 현재 상태

P6 구현 완료. 사용자 검증 중 사망 후 스테이지 복귀 미동작이 제보됐다. 원인 조사·수정·AI 재현·사용자 최종 승인은 대기 중이다.

## 규칙과 구현 범위

[현행 기획](../../../GAME_DESIGN.md#7-스테이지보스반복-파밍) · [미확정·보류 사항](../../../GAME_DESIGN.md#11-미확정보류검토-사항) · [관련 마일스톤](../../../MILESTONES.md#p6-보스-도전과-반복-파밍--구현-완료)

현재 수치·규칙은 기획서에서 확인한다. 이 문서는 기획 전체를 복제하거나 후속 기능의 구현 순서를 확정하지 않는다.

## 코드와 처리 흐름

- [MallowPrototype: RecordKill·ApplyPendingTransition·TickBossIntro](../../../Assets/Scripts/Prototype/MallowPrototype.cs)
- [StageRules](../../../Assets/Scripts/Prototype/StageRules.cs)
- [PlayerAgent.OnPlayerRevived 호출](../../../Assets/Scripts/Prototype/PlayerAgent.cs)
- [SlimeEnemy](../../../Assets/Scripts/Prototype/SlimeEnemy.cs)
- [PrototypeHud.RefreshStage](../../../Assets/Scripts/Prototype/PrototypeHud.cs)

RecordKill/OnPlayerRevived → 단일 전환 요청 → ApplyPendingTransition. 상세 상태 머신·카메라·수치 계산은 ARCHITECTURE.md에서 확인한다.

## 연결 기능

[자동전투](../자동전투/README.md) · [보상전리품](../보상전리품/README.md) · [스킬](../스킬/README.md) · [장비배낭](../장비배낭/README.md) · [모바일UI](../모바일UI/README.md) · [저장오프라인](../저장오프라인/README.md)

## 미해결·확인 필요

- [캐릭터 사망 후 스테이지 재시작 미동작](기록/2026-10-30-PLAYER_DEATH_STAGE_RESTART.md): 사용자 제보 기록. 다음 조사에서 발생 상태와 복귀 경로를 확인한다.

P6 실행 확인은 남아 있다. 인벤토리 닫기·쿨다운 보존·임시 외형·카메라 세부 비율은 기획 하단의 확인 필요 사항이며 문서 분류만으로 코드를 바꾸지 않는다.

## 검증과 기록

[검증 상태](VALIDATION.md) · [현재 구조](ARCHITECTURE.md) · [기존 구현·수동 확인 기록](기록/2026-10-29-P6_BOSS_IMPLEMENTATION.md)

개별 기능의 새로운 실행 결과나 조치 기록은 실제 작업이 생길 때 추가한다. 이전 날짜의 결과를 현재 전체 코드의 통과로 표시하지 않는다.

## 후속 후보

[C-006](../../../MILESTONES.md#3-추가개선-후보) · [C-007](../../../MILESTONES.md#3-추가개선-후보) · [C-017](../../../MILESTONES.md#3-추가개선-후보)

큰 수 표현의 기존 검토안은 [후보 추적 기록](../../기록/2026-10-30-CANDIDATE_TRACEABILITY.md#c-017--장기-진행의-큰-수-표현)과 연결한다. 현재 정수 포화 처리와 성장 규칙은 유지한다.

후보 등록·폴더 생성은 착수 승인이 아니다. 현재 요청의 범위를 넘어 자동으로 다음 기능을 시작하지 않는다.
