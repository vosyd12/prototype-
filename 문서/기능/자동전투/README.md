# 자동전투

갱신일: 2026-11-01. 최신 관련 코드는 [쿨다운·UI 수정과 구현 대조](../../기록/2026-11-01-IMPLEMENTATION_AUDIT.md)를 따른다. [저장·복원 수정](../저장오프라인/기록/2026-11-01-SAVE_RESTORE_FIX.md)의 로드 실측과 전투 성능을 구분한다. [전면 포커스 재검증](기록/2026-11-01-FOCUSED_PERFORMANCE_RECHECK.md)의 전투 실측은 수정 전 코드의 결과다. 아래 이전 실행·구현 기록은 당시 자료다.

2026-10-31 월드·UI·투자/정산·드래그/펫의 구현 범위는 [사용 경로 완성 기록](../모바일UI/기록/2026-10-31-PLAYABLE_LAYOUT.md)에 남아 있다.

플레이어 자동 이동·원거리 기본 공격, 일반 슬라임 생성·추적·접촉 피해를 관리한다. 2026-10-31 카드 선택의 CombatPaused·범위/피격 표현 정지 경로를 추가했으며 최신 변경 코드의 기준은 [레벨업 일부 구현 기록](../레벨업/기록/2026-10-31-CARD_IMPLEMENTATION.md#코드-기준)이 우선한다. 이번 변경은 자체 검증하지 않았다.

## 현재 상태

P1 구현 완료. 기존 Editor 확인은 당시 기록이며 P6 전환·전투 정지와 연결된 현재 코드는 실행 재확인이 필요하다.

HP 0은 `HandleHealthDepleted` → 공통 스테이지 재시작으로 처리한다. 일반 전투·보스전 모두 최대 HP로 회복하고 게이지 0부터 시작하며 성장 상태·재화를 보존한다. [변경 이유·코드 기준·남은 확인](../보스/기록/2026-10-30-UNIFIED_DEATH_RESTART.md)을 따른다.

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

2026-11-01 최초 조사에서 약 5초 주기의 메인 스레드 저장과 Update 급증을 연결하고 HUD 할당·그래픽 표시 대기·EditorLoop 지연을 구분했다. 저장 선택 상태 복원 결함도 발견했다. 최초 조사는 수정 없이 끝났고, 이후 [저장 복원·보호만 수정](../저장오프라인/기록/2026-11-01-SAVE_RESTORE_FIX.md)했다. 전투 FPS 개선은 측정하지 않았다. [최초 조사·설계 분석](기록/2026-11-01-ATTACK_PERFORMANCE_INVESTIGATION.md)을 따른다.

추가 재검증에서 GameView 포커스 이탈 없이도 저장 Update 8.4~8.7ms와 별도의 표시 대기를 확인했다. 잦은 자동 저장 제거·오프라인 기준은 채택했고 아직 코드에는 미반영이다. [채택 내용·전투/저장 분리·추가 진단 설계](../../기록/2026-11-01-LIFECYCLE_AND_PERFORMANCE_DESIGN.md)를 따른다. 모바일 실기기는 확인하지 않았다.

사용자는 후속 확인에서 이전보다 렉이 줄었다고 평가했다. 이는 사용감 제보이며 이번에는 같은 조건의 전투 FPS/프레임 시간을 재측정하지 않았다. 로드 78.4% 감소를 전투 개선율로 사용하지 않는다. [문서 점검 결과](../../기록/2026-11-01-IMPLEMENTATION_AUDIT.md).

벽 탈출 필요성은 기존 제안의 근거이며 이번 작업에서 재현하지 않았다.

## 검증과 기록

[프로젝트 검증 상태](../../기록/MILESTONE_VALIDATION.md) · [당시 공통 검증 기록](../../기록/2026-10-29-PROTOTYPE_VALIDATION.md)

개별 기능의 새로운 실행 결과나 조치 기록은 실제 작업이 생길 때 추가한다. 이전 날짜의 결과를 현재 전체 코드의 통과로 표시하지 않는다.

## 후속 후보

[C-001](../../../MILESTONES.md#3-추가개선-후보) · [C-004](../../../MILESTONES.md#3-추가개선-후보)

후보 등록·폴더 생성은 착수 승인이 아니다. 현재 요청의 범위를 넘어 자동으로 다음 기능을 시작하지 않는다.
