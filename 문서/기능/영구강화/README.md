# 영구 강화

갱신일: 2026-11-01. 코드·임시값 출처·실제 확인 범위는 [최신 구현 기록](../../기록/2026-11-01-DATA_AND_PROGRESSION_IMPLEMENTATION.md)을 따른다.

## 현재 상태와 사용

P4 구현 완료. 우측 캐릭터 강화 버튼에서 공격력·최대 HP·방어력을 골드로 1단계씩 구매한다. 현재 단계·실제 전후 능력치·비용·부족액을 표시하고 카드 선택·보스 등장 중에는 구매를 차단한다.

영구 투자는 배낭·스킬 세부 강화와 별도다. 사망·스테이지 이동·스킬 재분배·앱 재시작 후에도 보존한다. HP 구매 증가분 회복과 비용·증가량은 조정 가능한 에이전트 선택 임시값이다. 정확한 값은 [기획 6절](../../../GAME_DESIGN.md#6-영구-강화배낭-장비골드-경제), 편집 원본은 [수치 관리](../../../GameData/README.md)를 따른다.

## 코드와 처리 흐름

- [PermanentProgression](../../../Assets/Scripts/Prototype/PermanentProgression.cs): 정의/단계 조회·비용·구매 가능 조건·투자 보존.
- [MallowPrototype.BuyPermanentUpgrade](../../../Assets/Scripts/Prototype/MallowPrototype.cs): 골드 차감·재계산·구매 HP 처리·저장.
- [PlayerAgent.Recalculate](../../../Assets/Scripts/Prototype/PlayerAgent.cs) · [CharacterState](../../../Assets/Scripts/Prototype/CharacterState.cs): 기본값·영구 투자·배낭 합산과 실제 HP.
- [PrototypeHud](../../../Assets/Scripts/Prototype/PrototypeHud.cs): 캐릭터 강화 창·전후 값·비용 표시.
- [GameDataDtos](../../../Assets/Scripts/Prototype/GameDataDtos.cs) · [PlayerSaveStore](../../../Assets/Scripts/Prototype/PlayerSaveStore.cs): 골드·투자 단계를 같은 저장 묶음으로 기록.

자세한 선택 이유·자료구조·정수 상한은 [구조 설명](ARCHITECTURE.md)을 따른다. 장비 재계산은 회복을 일으키지 않고 기존 탄환의 성능을 소급 갱신하지 않는다.

## 확인과 남은 범위

연결된 저장 경로의 복원 결함을 수정해 투자/장비 모델 복원과 원본 보호를 검사했다. [수정·검증 범위](../저장오프라인/기록/2026-11-01-SAVE_RESTORE_FIX.md). 잦은 동기 기록 비용은 남아 있다. [저장 현재 상태](../저장오프라인/README.md)를 함께 확인한다. 이 결과는 영구 강화 구매·합산·경제 전체를 실행 검사한 것으로 확대하지 않는다.

런타임·Editor 정적 컴파일과 데이터 구조를 확인했다. 게임 실행·구매·저장 복원·경제·실기기 확인과 사용자 최종 승인은 남아 있다. [사용자 확인 목록](VALIDATION.md)과 [프로젝트 상태표](../../기록/MILESTONE_VALIDATION.md)를 따른다.

기존 [설계 제안](기록/2026-10-31-PERMANENT_UPGRADE_DESIGN.md)은 당시 자료다. 영구 강화 초기화·환급은 제공하지 않으며 스킬 재분배와 섞지 않는다. 다중 구매·자동 강화는 [C-029](../../../MILESTONES.md#3-추가개선-후보) 후속 제안이다.

## 게임성 참고 대화

[기존 기획·사례 대조](../../기록/2026-11-03-GAMEPLAY_REFERENCE_REVIEW.md)를 따른다. 기본 능력치 누적은 현행 구현이고 다중/자동 구매는 기존 C-029다. 선택형 영구 특성·3개 중 1개 장착은 기존 패시브와의 관계부터 검토할 미채택 예시다. 이번 대화로 새 트리·해금·환급 규칙이나 착수 순서를 확정하지 않았다.

## 연결 기능

[보상전리품](../보상전리품/README.md) · [장비배낭](../장비배낭/README.md) · [레벨업](../레벨업/README.md) · [저장오프라인](../저장오프라인/README.md) · [공통 데이터](../../공통/데이터관리/README.md).
