# 보스

갱신일: 2026-11-01. 현재 코드·임시값·확인 범위는 [데이터·성장 구현 기록](../../기록/2026-11-01-DATA_AND_PROGRESSION_IMPLEMENTATION.md)을 따른다.

이전 월드·UI·배낭의 코드와 확인 범위는 [2026-10-31 당시 기록](../모바일UI/기록/2026-10-31-PLAYABLE_LAYOUT.md)에 보존하며 현재 코드 전체의 실행 결과로 소급하지 않는다.

공통 처치 게이지·보스 등장·사망 재시작·재도전·다음 스테이지를 관리한다. 최신 데이터 분리·저장 연결은 위의 현재 구현 기록을 따른다.

## 현재 상태

지정 보스 최초 처치의 배낭 확장 보상은 새로 채택·미구현이며 [배낭](../장비배낭/README.md)에서 추적한다. 기본 저장 복원 결함은 수정했으나 실제 보스전 종료/재접속 전체 흐름은 이번 검사 범위 밖이다. [저장 상태](../저장오프라인/README.md)를 함께 확인한다.

후속 수정으로 일반/보스전 사망 재시작 시 세 액티브 스킬의 쿨다운을 초기화한다. 자동 설정은 유지하며 보스 처치 후 다음 스테이지 이동에서는 남은 쿨다운을 이어간다. [변경·경계 검사](../스킬/기록/2026-11-01-SKILL_COOLDOWN_RESET.md)를 따른다.

P6 구현 완료. StageRules.Goal로 최초·재도전·HUD·다음 스테이지 목표를 `30 + (스테이지 - 1)`로 통일했다. 사망 재시작·성장 보존·약 1초 등장·클리어 흐름을 유지한다. 자동 저장과 보스 종료 복귀를 연결했으며 게임 실행 재확인·사용자 승인은 남아 있다.

## 규칙과 구현 범위

[현행 기획](../../../GAME_DESIGN.md#7-스테이지보스반복-파밍) · [미확정·보류 사항](../../../GAME_DESIGN.md#11-미확정보류검토-사항) · [관련 마일스톤](../../../MILESTONES.md#p6-보스-도전과-반복-파밍--구현-완료)

현재 수치·규칙은 기획서에서 확인한다. 이 문서는 기획 전체를 복제하거나 후속 기능의 구현 순서를 확정하지 않는다.

## 코드와 처리 흐름

- [MallowPrototype: RecordKill·ApplyPendingTransition·TickBossIntro](../../../Assets/Scripts/Prototype/MallowPrototype.cs)
- [StageRules](../../../Assets/Scripts/Prototype/StageRules.cs)
- [PlayerAgent.OnPlayerRevived 호출](../../../Assets/Scripts/Prototype/PlayerAgent.cs)
- [SlimeEnemy](../../../Assets/Scripts/Prototype/SlimeEnemy.cs)
- [PrototypeHud.RefreshStage](../../../Assets/Scripts/Prototype/PrototypeHud.cs)

PlayerAgent.ReceiveDamage → HandleHealthDepleted → OnPlayerRevived → RequestTransition → ApplyPendingTransition. 처치 전환도 RequestTransition을 사용한다. 상세 상태 머신·카메라·수치 계산은 ARCHITECTURE.md에서 확인한다.

## 연결 기능

[자동전투](../자동전투/README.md) · [보상전리품](../보상전리품/README.md) · [스킬](../스킬/README.md) · [장비배낭](../장비배낭/README.md) · [모바일UI](../모바일UI/README.md) · [저장오프라인](../저장오프라인/README.md)

## 미해결·확인 필요

- [공통 사망 재시작](기록/2026-10-30-UNIFIED_DEATH_RESTART.md): 구현·정적 검토 완료. 일반 전투와 보스전의 반복 사망·게이지 초기화·성장 보존은 실행 확인이 남았다. [이전 진단 기록](기록/2026-10-30-PLAYER_DEATH_STAGE_RESTART.md)은 당시 경위로 보존한다.

P6 실행 확인은 남아 있다. 인벤토리 닫기·쿨다운 보존·임시 외형·카메라 세부 비율은 기획 하단의 확인 필요 사항이며 문서 분류만으로 코드를 바꾸지 않는다.

## 검증과 기록

[검증 상태](VALIDATION.md) · [현재 구조](ARCHITECTURE.md) · [기존 구현·수동 확인 기록](기록/2026-10-29-P6_BOSS_IMPLEMENTATION.md)

개별 기능의 새로운 실행 결과나 조치 기록은 실제 작업이 생길 때 추가한다. 이전 날짜의 결과를 현재 전체 코드의 통과로 표시하지 않는다.

## 후속 후보

[C-006](../../../MILESTONES.md#3-추가개선-후보) · [C-007](../../../MILESTONES.md#3-추가개선-후보) · [C-017](../../../MILESTONES.md#3-추가개선-후보)

큰 수 표현의 기존 검토안은 [후보 추적 기록](../../기록/2026-10-30-CANDIDATE_TRACEABILITY.md#c-017--장기-진행의-큰-수-표현)과 연결한다. 현재 정수 포화 처리와 성장 규칙은 유지한다.

후보 등록·폴더 생성은 착수 승인이 아니다. 현재 요청의 범위를 넘어 자동으로 다음 기능을 시작하지 않는다.
