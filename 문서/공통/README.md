# 공통 기술

갱신일: 2026-10-30. 여러 기능이 공유하는 설명의 대표 진입점이다. 코드 기준은 [스냅샷](../기록/2026-10-30-DOCUMENTATION_BEST_PRACTICE_REVIEW.md#코드-기준과-보존-확인)과 [대조 방법](../기록/2026-10-30-DOCUMENTATION_FOLLOWUP.md#코드-기준과-대조-방법)을 따른다.

## 현재 연결

- [CombatRules.Damage](../../Assets/Scripts/Prototype/CombatRules.cs): 일반 적·보스·스킬이 공유하는 피해 계산.
- [StageRules.Stats](../../Assets/Scripts/Prototype/StageRules.cs): 스테이지 적·보스 능력치와 보상 계산.
- [보스 구조](../기능/보스/ARCHITECTURE.md): 현재 상태 전환·계산 경계와 풀 처리.
- [장비배낭](../기능/장비배낭/README.md): 같은 소스 파일에 있는 EquipmentInventory의 기능 설명.

## 후속 후보

[C-003](../../MILESTONES.md#3-추가개선-후보): ScriptableObject 데이터 분리. 기존 미승인 제안이며 현재 구조를 바꾸라는 지시가 아니다. 현재 동작·검증 상태는 관련 기능 README를 따른다.

[C-017](../../MILESTONES.md#3-추가개선-후보): 장기 진행의 큰 수 표현. 기존 기술 검토안의 출처·현재 포화 처리·미정 사항은 [추적 기록](../기록/2026-10-30-CANDIDATE_TRACEABILITY.md#c-017--장기-진행의-큰-수-표현)에서 확인한다. 기술 채택·구현은 미진행이다.
