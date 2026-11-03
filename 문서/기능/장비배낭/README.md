# 배낭

갱신일: 2026-11-04. 현재 UI는 [표정/메뉴 밀도/투명 테두리 수정](../모바일UI/기록/2026-11-04-PET_FACE_AND_COMPACT_UI.md)과 해당 코드 지문을 따른다. 비정형 형태/재화/직접 공격은 [선행 구현](기록/2026-11-03-FREEFORM_EXPANSION_AND_PET_FEEDBACK.md)을 유지한다. 이번 변경은 정적 확인만 했고 사용자 지시로 MCP/실행 검증은 하지 않았다.

## 현재 상태와 사용

8종 뽑기·개별 ID·장비 그림 드래그·왼쪽 속성 부착/촉매·빈칸 방어·펫 먹이 성장에 보스 보상 재화와 최대 81칸 비정형 확장을 연결했다. 기본 3×3의 칸 좌표를 기준으로 인접한 칸을 개방한다. 이전의 가로/세로 9칸 제한과 지정 보스 최초 처치 확장 방식은 대체되었다.

- 보관함은 2열×3행의 페이지당 6개다. 우측 배낭 → 보관함 그림을 칸으로 드래그해 배치한다. 장착 그림을 옮기거나 보관함에 놓아 해제한다. 실패/취소는 기존 배치를 보존한다.
- 속성석/촉매는 효과를 받는 아이템의 실제 영역을 테두리로 안내한다. 선택한 수호 부적은 유효 빈칸을 강조한다. 방향 화살표는 사용하지 않는다.
- 펫 간식을 끌면 먹일 수 있는 배치 펫들이 원래 입 위치의 기다림/벌림 표정으로 교체된다. 펫 위에 놓으면 간식 하나를 소모하고 그 개체의 공격력이 +1 오른다.
- 배치된 펫 중 한 마리가 동행하며 적과 같은 준비·도약·착지 공격을 한다. 투사체 발사 방식은 대체되었다. 아이템 그림만 미세하게 일렁여 조작 영역은 움직이지 않는다.
- 보스를 처치하면 확장 재화 2개를 받는다. 배낭의 반투명 `+ / 1 재화` 칸을 누르면 한 칸을 개방한다. 사용한 확장량+잔액은 최대 추가 72칸이다. 기존 저장에는 과거 보상을 소급하지 않는다.

세부 수치와 판정은 [현행 기획 6절](../../../GAME_DESIGN.md#6-영구-강화배낭-장비골드-경제), 구현 체크는 [P5](../../../MILESTONES.md#p5-장비-뽑기와-배낭-빌드--일부-구현), 사용자 확인은 [VALIDATION](VALIDATION.md)을 따른다. 아이템 회전·그 밖의 추가 효과·다중 동행 펫은 이번 범위가 아니다.

## 코드와 연결

- [CombatRules](../../../Assets/Scripts/Prototype/CombatRules.cs) · [BackpackShape](../../../Assets/Scripts/Prototype/BackpackShape.cs): 보유/배치, 개방 좌표, 확장 재화·후보·저장 이행.
- [InventorySynergy](../../../Assets/Scripts/Prototype/InventorySynergy.cs): 왼쪽 대상·유효 빈칸·먹이 소모/성장·변경 캐시.
- [PrototypeHud](../../../Assets/Scripts/Prototype/PrototypeHud.cs) · [InventoryDragItem](../../../Assets/Scripts/Prototype/InventoryDragItem.cs) · [InventorySynergyGraphic](../../../Assets/Scripts/Prototype/InventorySynergyGraphic.cs): 보드·스크롤·좌표 변환·드래그·대상 테두리.
- [InventoryItemMotion](../../../Assets/Scripts/Prototype/InventoryItemMotion.cs) · [BackpackCellReveal](../../../Assets/Scripts/Prototype/BackpackCellReveal.cs): 그림 일렁임/먹이 제스처·칸 개방 알파/테두리.
- [MallowPrototype](../../../Assets/Scripts/Prototype/MallowPrototype.cs): 정상 보스 처치 → 재화 → 다음 스테이지, 칸 클릭/먹이 → 모델 → 스탯 재계산 → 저장 변경 표시.
- [PetCompanion](../../../Assets/Scripts/Prototype/PetCompanion.cs) · [SlimeMotion](../../../Assets/Scripts/Prototype/SlimeMotion.cs): 동행·공유 공격 모션·착지 판정. [보스](../보스/README.md) · [모바일 UI](../모바일UI/README.md) · [저장](../저장오프라인/README.md).

정의 원본은 기존 [공통 데이터](../../공통/데이터관리/README.md)를 유지한다. 이번에는 엑셀/JSON의 아이템 정의·확률을 바꾸지 않고 저장 payload만 6으로 확장했다. 구조·대안은 [ARCHITECTURE](ARCHITECTURE.md)에 정리한다.

## 경위·미확인 사항·후속 후보

이전 [세 아이템 구현](기록/2026-11-03-ITEM_SYNERGY_AND_PET_FEEDING.md)과 [CanvasRenderer 수정](기록/2026-11-03-SYNERGY_CANVAS_RENDERER_FIX.md)은 당시 자료다. CanvasRenderer 필수 구성은 유지하며 현재 메시 변경의 실행 결과로 이전 20회 결과를 소급하지 않는다.

현재 요청의 남은 확인은 실제 보스 보상/확장·음수 좌표 드래그/스크롤·제스처/직접 공격·저장 재접속·실기기 사용감이다. 구현하지 않은 기능과 실행 미확인을 구분한다. [후속 설계](기록/2026-11-03-SYNERGY_AND_ITEM_EXTENSIBILITY.md)의 C-033 범용 역색인과 C-034 소지/소켓/합성은 검토이며 추가 아이템은 캐릭터 스탯 확장 후 논의한다. C-032의 추가 발동/통계 표현도 후보로 유지한다. [후보 표](../../../MILESTONES.md#3-추가개선-후보)는 자동 착수 승인이 아니다.
