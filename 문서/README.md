# 문서 목록

AGENTS.md는 작업 진입점, 게임 디자인·마일스톤은 현재 기준, 룰북은 작업 방법, 기능 README는 해당 기능의 현재 맥락을 제공한다.

## 프로젝트 기준

| 문서 | 역할 |
| --- | --- |
| [작업 진입점](../AGENTS.md) | 기본 원칙과 상황별 룰북 안내 |
| [게임 기획](../GAME_DESIGN.md) | 최신 규칙·현행 임시값, 하단 미정·보류 |
| [마일스톤](../MILESTONES.md) | 현행 구현 체크와 별도 추가·개선 후보 |
| [프로젝트 시작·기능 목록](../README.md#기능별-작업-진입점) | 기능별 README와 빈 폴더 연결 |
| [변경 추적](../CHANGELOG.md) | 날짜별 짧은 요약·상세 기록 링크 |
| [공통 기술](공통/README.md) | 여러 기능이 공유하는 코드·데이터의 대표 설명 |
| [검증·승인 상태](기록/MILESTONE_VALIDATION.md) | 단계별 실행 결과·평가·최종 승인 |

## 작업 방법

- [AI 활용·협업 사례](기록/2026-10-30-AI_COLLABORATION_WORKFLOW.md) — 대화에서 정리한 목적·역할·요청 방법·인계·검증의 근거. 실제 작업 규칙은 아래 룰북을 따름
- [문서화](작업규칙/DOCUMENTATION.md)
- [게임 규칙 판단·갱신](작업규칙/GAME_DESIGN_RULES.md)
- [마일스톤 관리](작업규칙/MILESTONE_RULES.md)
- [인계·재개](작업규칙/HANDOFF.md)

상황에 해당하는 룰북만 읽고 같은 작업의 유효한 정보는 재사용한다.

## 기능 문서

- [자동전투](기능/자동전투/README.md) — P1 구현 완료
- [보상·전리품](기능/보상전리품/README.md) — P2 일부 구현
- [수동 레벨업](기능/레벨업/README.md) — P3 미착수
- [영구 강화](기능/영구강화/README.md) — P4 미착수
- [장비·배낭](기능/장비배낭/README.md) — P5 일부 구현
- [보스·스테이지](기능/보스/README.md) — P6 구현 완료
- [스킬·합체](기능/스킬/README.md) — P7 일부 구현
- [모바일 UI](기능/모바일UI/README.md) — 프로토타입 HUD 존재·P8 통합 미착수
- [저장·오프라인](기능/저장오프라인/README.md) — P8 미착수
- [아트 표현](기능/아트표현/README.md) — 임시 표현 존재·최종 스타일 검토
- [직업](기능/직업/) — 보류·빈 폴더 유지(내용이 없는 폴더이며 README 없음)

각 기능의 README에서 필요한 기술·검증·기록만 읽는다. 폴더 전체와 과거 기록 전체를 자동으로 읽지 않는다.

## 공통 기록

- [코드 기준·마일스톤 역할 보완](기록/2026-10-30-DOCUMENTATION_FOLLOWUP.md) — 스냅샷 대조·검증 시점·기획 항목 분리
- [기술 후보 추적 보완](기록/2026-10-30-CANDIDATE_TRACEABILITY.md) — C-017·C-018의 출처·현재 동작·미채택 상태
- [문서화 Best Practice 검증](기록/2026-10-30-DOCUMENTATION_BEST_PRACTICE_REVIEW.md) — 검토 결과·보완 사항·확인 한계
- [이번 폴더·후보·로그 정리](기록/2026-10-30-FEATURE_DOCUMENTATION_LAYOUT.md)
- [게임 규칙 분류](기록/2026-10-30-GAME_DESIGN_CLASSIFICATION.md)
- [기획 역할과 과거 규칙 정리](기록/2026-10-30-DESIGN_RULES_REORGANIZATION.md)
- [기존 상세 변경 기록 보존](기록/2026-10-30-CHANGELOG_ARCHIVE.md)
- [당시 공통 검증 기록](기록/2026-10-29-PROTOTYPE_VALIDATION.md)
- [당시 개선 제안](기록/2026-10-29-PROTOTYPE_PROPOSALS.md)
