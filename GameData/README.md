# 게임 수치 편집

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
| Skills | 스킬 ID·이름·속성·계수·쿨다운·크기/범위 |
| SkillLevels | 카드 1~5단계의 배율 |
| PermanentUpgrades | 공격력·최대 HP·방어력의 기본 비용·비용 증가·능력치 증가·상한 |

첫 행의 열 이름과 필수 시트 이름은 유지한다. 입력 시트에는 수식을 넣지 않고 계산된 숫자를 입력한다. 별도의 메모·계산 시트는 입력 검사에서 제외한다.

- `Skills.Size/Range`: 물방울은 크기 배율/이동 거리, 불꽃 장판은 반경/지정 사거리, 땅울림은 길이/너비다. 물방울 기본 거리 17.6은 기존 속도 11 × 수명 1.6에서 가져왔다.
- `Equipment.Id`는 소문자·숫자·`_`·`-`로 고유하게 입력한다. 같은 ID의 `Assets/Resources/PrototypeItems/<ID>.png`가 필요하다. 시작 5종 ID는 제거하지 않는다.
- 열의 enum은 엑셀에서 `WaterBolt`, `Attack`, `Staff` 같은 코드 이름 또는 정의된 숫자를 사용한다. JSON 예제는 고정 enum 숫자를 사용한다. 기존 enum 번호와 장비 ID를 재사용·변경하면 저장 호환에 영향을 준다.
- `MaximumLevel=0`은 기획상 상한 없음이다. 비용과 능력치의 정수 범위에 도달하면 추가 구매를 제한한다.
- `HealOnHealthUpgrade=true`는 HP 구매 증가분만큼 현재 HP를 한 번 증가시킨다. 장비 재계산에는 회복을 적용하지 않는다.
- `RestoreBossBattle=false`가 현재 임시 기준이다. 보스 중 종료하면 같은 스테이지 일반 전투·게이지 0으로 복귀한다. 플레이어 성장·재화·저장 HP는 보존한다. `true` 경로는 저장한 보스 HP로 등장 연출 후 전투를 복원한다.

## JSON 원본 선택

`source.json`을 다음처럼 바꾼다.

```json
{"Format":"json","File":"GameData.json"}
```

JSON으로 전환할 때는 최신 수치를 옮긴 뒤 선택한다. 엑셀의 enum 이름과 달리 JSON은 예제의 숫자 enum 형식을 따른다. 활성 원본을 다시 엑셀로 바꾸려면 `Format`을 `xlsx`, `File`을 `GameData.xlsx`로 정한다.

`Assets/Resources/GameData/`는 생성 결과다. 수치·카탈로그를 직접 편집하지 않는다. `SourceHash`는 활성 파일의 SHA-256이며 변조 방지 서명이 아니다. 원본·`source.json`·생성 결과를 함께 Git에 보관한다.

영구 강화의 초기 수치·HP 구매 처리·보스 재접속 기준은 사용 가능한 프로토타입 연결을 위한 에이전트 선택 임시값이다. [기획](../GAME_DESIGN.md) · [구현 기록](../문서/기록/2026-11-01-DATA_AND_PROGRESSION_IMPLEMENTATION.md)에서 범위와 미검증 사항을 확인한다.
