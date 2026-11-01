# 배낭

갱신일: 2026-11-01. 현재 코드·임시값·확인 범위는 [최신 구현 기록](../../기록/2026-11-01-DATA_AND_PROGRESSION_IMPLEMENTATION.md)을 따른다. 이전 배치·화면 기록은 당시 자료다.

## 현재 상태와 사용

기본 3×3 배낭·5종 뽑기·이미지 드래그·왼쪽 속성 부착·펫 동행에 외부 장비 정의·영구 강화 합산·보유/배치 저장을 연결했다. 추가 시너지·회전은 미구현이다.

우측 배낭 버튼 → 보관함의 그림을 칸으로 드래그 → 놓으면 장착한다. 장착 그림을 다른 칸으로 옮기거나 보관함에 놓아 해제한다. 경계/겹침 실패·화면 밖 취소는 원래 배치를 보존한다. 선택 후 해제 버튼도 제공한다. 고스트·가능/불가 칸·문구로 드롭을 안내한다.

[현행 기획](../../../GAME_DESIGN.md#6-영구-강화배낭-장비골드-경제) · [P5](../../../MILESTONES.md#p5-장비-뽑기와-배낭-빌드--일부-구현)

## 코드와 연결

장비 정의는 활성 엑셀/JSON 원본과 GameDataCatalog에서 읽는다. EquipmentCatalog는 ID별 정의를 공유 캐시하고 장비 인스턴스의 ID·배치를 별도로 관리·복원한다. [공통 데이터](../../공통/데이터관리/README.md)를 따른다.

- [EquipmentInventory](../../../Assets/Scripts/Prototype/CombatRules.cs): 개별 ID·동적 격자·배치 보존 확장·부착·스탯 캐시.
- [PrototypeHud](../../../Assets/Scripts/Prototype/PrototypeHud.cs) · [InventoryDragItem](../../../Assets/Scripts/Prototype/InventoryDragItem.cs): 보드/보관함/페이지·스크롤·포인터 드래그·드롭 확정.
- [PrototypeIcons](../../../Assets/Scripts/Prototype/PrototypeIcons.cs) · [실제 PNG](../../../Assets/Resources/PrototypeItems/): 아이템·메뉴 그림.
- [MallowPrototype](../../../Assets/Scripts/Prototype/MallowPrototype.cs): 장착/뽑기/스탯·펫 동행/자동 공격.
- [현재 구조](ARCHITECTURE.md) · [사용자 확인 목록](VALIDATION.md).

Columns/Rows·Expand API와 UI는 최대 9×9를 수용한다. 기본은 3×3이며 지정 보스 최초 처치 보상으로 확장하는 규칙을 채택했다. 실제 보상 연결은 미구현이고 대상 보스·확장량은 미정이다. [채택 경위·후속 범위](../../기록/2026-11-01-LIFECYCLE_AND_PERFORMANCE_DESIGN.md). 확장은 기존 ID/배치를 보존하고 큰 보드는 스크롤한다.

속성석은 바로 왼쪽 장비에만 부착한다. 현재 단일 공격 출처 지팡이의 부착만 전투에 반영하며 다른 장비로 전역 전파하지 않는다. 펫은 배치하면 한 마리가 동행/자동 공격하고 중복 배치로 수가 늘지 않는다.

아이콘은 투명 PNG이며 [생성 원본](도구/GENERATE_ICONS.mjs)을 보관한다. 프로젝트 루트에서 Node로 재생성하고 기존 GUID를 보존한다. 실제 확인 범위는 최신 기록을 따르며 실기기·전체 회귀·경제·사용자 최종 승인은 별도다.
