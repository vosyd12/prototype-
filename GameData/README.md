# 게임 수치 편집

2026-11-05 [빌드 아이템·고블린 확장](../문서/기능/장비배낭/기록/2026-11-05-BUILD_ITEMS_AND_GOBLIN.md): 활성 엑셀 Equipment 24종/23열, 수치 형식 4·내용 2026-11-05.1·저장 payload 10이다. 신규 16종과 모든 펫의 표정 그림을 카탈로그에 연결했다. 아래 8종/형식 3 설명은 선행 기록이다.

Equipment의 Strength/MinimumAttack/CriticalChance/CriticalDamage/DurationPercent/PetDamagePercent/MagicalDefense는 배치 중 추가되는 정수 옵션이다. PetAppearance는 Slime=0/Goblin=1이며 PetAttackScale/PetAttackInterval은 펫 공격 배율/간격이다. 기존 Effect 0~3을 유지하고 MagicSkillDamage=4, CooldownReduction=5, PetDamageAdjacent=6, AmplifySupportAdjacent=7을 추가했다. EffectValue는 이 네 효과에서 0.05=5%처럼 입력한다. 문양은 개당 5%, 최종 감소 상한은 코드의 30%다. 최소 공격은 최대 공격에 제한된다. 모든 DTO 열을 유지하고 사용하지 않는 옵션에는 0을 입력한다. 펫 배율/간격 열은 비펫 행에도 양수 기본값을 유지한다.

새 PNG의 원본은 [임시 아이콘 생성 코드](임시아트/GenerateItemIcons.ps1)이며 사용자 최종 아트 승인이 아니다. 새 펫에는 ID.png와 ID_waiting.png/ID_open_mouth.png가 필요하다. 그림의 기존 .meta GUID는 유지한다.

2026-11-04 [창별 리셋·배낭 판매/간소화](../문서/기록/2026-11-04-MENU_RESETS_BACKPACK_AND_SALES.md): 내용 2026-11-04.4·저장 10, 기존 영구 투자 이행 주의사항 포함. 정적 컴파일 오류 0·기존 경고 10개이며 실행 검증은 남아 있다.

[Skills 필수 열 복구](../문서/기능/스킬/기록/2026-11-04-SKILL_WORKBOOK_COLUMNS_FIX.md): Duration 등 누락 열을 DTO 기준으로 복구하고 모든 7행을 검사했다. Unity 재가져오기 실행 결과는 미확인이다.

2026-11-04 [최신 탄성/펫 분산/속도 강화](../문서/기록/2026-11-04-ELASTIC_SLIME_PET_SPACING_AND_ORB_SPEED.md): 내용 2026-11-04.3·저장 payload 9, 정적 컴파일 오류 0/기존 경고 10개. 이번 수정 후 실행 검증은 남아 있다.

현재 수정 기준: [Ground·10종 강화·재클릭 구매](../문서/기록/2026-11-04-GROUND_AND_STAT_REVISIONS.md). 저장 형식 8/내용 2026-11-04.2이며 아래 5종/형식 7 설명은 선행 구현이다. 후보는 숙련/지속력/유대와 촉매 한정 공명을 실제 적용했다.

현재 수치 형식은 3, 내용 버전은 2026-11-04.1, 저장 payload는 7이다. Settings의 확장 Player, PermanentUpgrades의 호환 3종/구매 5종, CandidateStats의 후보 4종을 사용한다. 후보 값은 실제 장비/전투에 연결하지 않았다. [임시값·구현 경계](../문서/기능/영구강화/기록/2026-11-04-ATTRIBUTE_UPGRADE_IMPLEMENTATION.md)를 따른다. 아래 형식 2/이전 저장 설명은 선행 기록이다.

현재 수정 원본은 `GameData.xlsx`다. `source.json`이 읽을 형식을 지정하며 엑셀과 JSON 중 하나만 활성 원본이다. `GameData.json`은 JSON 형식을 선택할 때 사용할 초기 예제이며 엑셀 변경과 자동으로 동기화하지 않는다.

## 수정·반영

1. Play Mode를 종료하고 활성 원본을 수정·저장한다.
2. Unity Editor가 변경을 감지하면 지정 입력 시트를 검사하고 `Assets/Resources/GameData/Tables.json`과 공유 카탈로그를 갱신한다.
3. 직접 실행하려면 **Mallow → 데이터 → 수치 가져오기**를 사용한다. Play 진입·빌드 직전에도 다시 검사하며 오류가 있으면 진입·빌드를 중단한다.
4. Console 오류를 수정한 뒤 다시 가져온다. 타입 오류에는 시트·행·열을 표시한다. ID·범위·성장표 오류도 검사한다.

배포 게임은 생성된 JSON과 ScriptableObject를 읽는다. 배포본에서 엑셀 원본을 직접 읽거나 서버에서 갱신하는 기능은 없다. 플레이 중에는 정의를 다시 읽지 않는다.

## 시트

| 시트 | 관리 대상 |
| --- | --- |
| Settings | Game/Player/Enemy/Stage/LevelUp 섹션의 필드·값 |
| Equipment | 장비 정의 ID·이름·크기·능력치·속성 |
| Skills | 기본 5종·합체 2종의 ID·이름·속성·계수·쿨다운·크기/범위·지속/타격 간격·연쇄 대상/거리 |
| Enemies | 고유 ID·이름·AttackId·HP/공격/속도/골드 배율·종류별 경험치·Scale/Radius/HopHeight |
| EnemyAttacks | Id·TriggerRange·Windup/Flight/Height·HitRadius·Recovery |
| EnemySpawns | EnemyId·FirstStage/LastStage·Weight·GroupMin/GroupMax |
| SkillLevels | 카드 1~5단계의 배율 |
| PermanentUpgrades | 공격력·최대 HP·방어력의 기본 비용·비용 증가·능력치 증가·상한 |

첫 행의 열 이름과 필수 시트 이름은 유지한다. 입력 시트에는 수식을 넣지 않고 계산된 숫자를 입력한다. 별도의 메모·계산 시트는 입력 검사에서 제외한다.

- `Skills.Size/Range`: 물방울은 크기 배율/이동 거리, 불꽃 장판은 반경/지정 사거리, 땅울림은 길이/너비, 바람 벽은 반경/띠 두께, 번개는 기본 크기 배율/첫 대상 사거리다. 물방울 기본 거리 17.6은 기존 속도 11 × 수명 1.6에서 가져왔다.
- `Duration/HitInterval`은 바람의 지속시간/타격 간격, `ChainTargets/ChainRange`는 번개의 첫 대상 포함 최대 대상 수/전이 거리다. 해당하지 않는 스킬의 셀은 0으로 채운다. 필수 열을 삭제하지 않는다.
- 현재 기본 ID는 WaterBolt=0·FireArea=1·Earthquake=2·WindWall=3·ChainLightning=4다. 바람의 지속시간은 쿨다운 이하, 띠 두께는 반경 미만이며 번개 대상 수는 1~40으로 검사한다.
- `Equipment.Id`는 소문자·숫자·`_`·`-`로 고유하게 입력한다. 같은 ID의 `Assets/Resources/PrototypeItems/<ID>.png`가 필요하다. 시작 5종 ID는 제거하지 않는다.
- 열의 enum은 엑셀에서 `WaterBolt`, `Attack`, `Staff` 같은 코드 이름 또는 정의된 숫자를 사용한다. JSON 예제는 고정 enum 숫자를 사용한다. 기존 enum 번호와 장비 ID를 재사용·변경하면 저장 호환에 영향을 준다.
- `MaximumLevel=0`은 기획상 상한 없음이다. 비용과 능력치의 정수 범위에 도달하면 추가 구매를 제한한다.
- `HealOnHealthUpgrade=true`는 HP 구매 증가분만큼 현재 HP를 한 번 증가시킨다. 장비 재계산에는 회복을 적용하지 않는다.
- `RestoreBossBattle=false`가 현재 임시 기준이다. 보스 중 종료하면 같은 스테이지 일반 전투·게이지 0으로 복귀한다. 플레이어 성장·재화·저장 HP는 보존한다. `true` 경로는 저장한 보스 HP로 등장 연출 후 전투를 복원한다.

합체는 FlameWall=5·ElectricOrb=6입니다. None=-1은 빈 슬롯 전용이며 Skills 행으로 넣지 않습니다. MaterialA/MaterialB/RequiredRank로 재료 둘·요구 레벨을 입력하고 기본 5종의 해당 셀은 0으로 채웁니다. ProjectileUpgradeLimit/ProjectileUpgradeCost/FanAngle은 전기 물방울의 투사체 수 강화 횟수 상한·기본 비용·전체 부채꼴 각도입니다. 화염 장벽은 바람과 같은 Size/Range·Duration/HitInterval, 전기 물방울은 Range에 이동 거리·ChainRange에 방전 반경을 사용합니다. 합체 추가 당시 내용 버전은 2026-11-03.2였으며 새 수치는 에이전트 임시값입니다. [합체 데이터·확인](../문서/기능/스킬/기록/2026-11-03-FUSION_IMPLEMENTATION.md).

## 몬스터 종류·공격·등장

현재 게임 수치 SchemaVersion은 2, ContentVersion은 2026-11-03.3이다. 플레이어 저장 payload 4와 별개다. 기존 Settings의 Enemy.Health/Speed·Stage.EnemyAttack/Gold를 기준 수치로 유지하고 Enemies 배율을 적용한다. 기본 slime은 배율 1·경험치 10, swarm_slime/heavy_slime은 별도 경험치를 사용한다. 경험치는 스테이지 배율 없이 지급한다.

Enemies의 모든 열은 EnemyDefinitionDto, EnemyAttacks는 EnemyAttackDto, EnemySpawns는 EnemySpawnDto와 대응한다. 공격 높이는 월드 단위이며 이동 점프 높이×Scale보다 커야 한다. Radius는 크기가 이미 반영된 지면 반경이다. 공격 시작 거리/타격 반경에 플레이어 반경을 더한다. 시간은 초 단위이며 0초 준비/비행/후딜은 거부한다.

LastStage=0은 상한 없음이다. Weight는 개체별 확률이 아닌 그룹 추첨 비중이고 GroupMin/Max는 한 요청의 개체 수다. 활성 상한 때문에 실제 군집 수는 줄어들 수 있다. ID 중복·없는 공격/등장 참조·군집 상한 초과·기본 등장 행 누락을 검사한다. 기본 slime의 1스테이지~무제한 행을 유지해 후보 없는 구간을 막는다. 수치 형식 1·새 세 시트 누락은 거부하므로 다른 JSON 원본을 선택할 때도 세 배열을 옮긴다. CSV는 추가하지 않았다.

초기 수치·생성 경로·실행 한계는 [몬스터 구현](../문서/기능/자동전투/기록/2026-11-03-ENEMY_VARIETY_AND_LEAP.md)을 따른다. 수정 후 Editor가 새 코드를 재컴파일하고 기존 수치 가져오기를 수행해야 한다. 자동 가져오기 실패는 Console의 최초 오류를 확인한다.

## JSON 원본 선택

`source.json`을 다음처럼 바꾼다.

```json
{"Format":"json","File":"GameData.json"}
```

JSON으로 전환할 때는 최신 수치를 옮긴 뒤 선택한다. 엑셀의 enum 이름과 달리 JSON은 예제의 숫자 enum 형식을 따른다. 활성 원본을 다시 엑셀로 바꾸려면 `Format`을 `xlsx`, `File`을 `GameData.xlsx`로 정한다.

`Assets/Resources/GameData/`는 생성 결과다. 수치·카탈로그를 직접 편집하지 않는다. `SourceHash`는 활성 파일의 SHA-256이며 변조 방지 서명이 아니다. 원본·`source.json`·생성 결과를 함께 Git에 보관한다.

영구 강화의 초기 수치·HP 구매 처리·보스 재접속 기준은 사용 가능한 프로토타입 연결을 위한 에이전트 선택 임시값이다. [기획](../GAME_DESIGN.md) · [구현 기록](../문서/기록/2026-11-01-DATA_AND_PROGRESSION_IMPLEMENTATION.md)에서 범위와 미검증 사항을 확인한다.

2026-11-03.1 원본의 바람·번개 수치는 에이전트가 선택한 조정 가능한 초기값이며 사용자 최종 밸런스 확정과 구분한다. [5종 구현·수치 출처·확인 범위](../문서/기능/스킬/기록/2026-11-03-FIVE_SKILL_EFFECTS.md)를 따른다. 당시 외부 수치 스키마는 1·플레이어 저장 payload는 3이었다. 현재 버전은 위 몬스터 안내를 따른다.

## 배낭 효과와 먹이 성장

현재 ContentVersion은 2026-11-03.4이며 게임 수치 형식 2를 유지한다. Equipment에 Effect/EffectValue 열을 추가했다. 기존 5종은 None/0, 촉매는 WeaponDamageLeft/0.1, 부적은 EmptyNeighborDefense/1, 간식은 FeedPet/1이다. Kind의 기존 번호는 유지하고 Support=4/Food=5를 추가했다. 8개 행은 균등 추첨하며 시작 지급은 기존 5종이다.

새 아이템 ID와 같은 이름의 PNG를 포함한다. 개별 먹이 성장은 공유 원본이 아닌 플레이어 payload 5의 EquipmentStateDto.PetAttackBonus에 기록한다. 원본 1~4는 성장 0으로 이행한다. 계산된 시너지는 저장하지 않는다. [선택 이유·호환·한계](../문서/기능/장비배낭/기록/2026-11-03-ITEM_SYNERGY_AND_PET_FEEDING.md).
