# Mallow Spellpack · 말랑 스펠팩

모바일 세로형 방치형 RPG의 Unity 프로토타입입니다. 자동 전투로 자원을 모으고 수동 레벨업·스킬·장비 배치로 성장하는 게임을 개발합니다.

## 다른 PC에서 작업 이어가기

1. 저장소 접근 권한이 있는 GitHub 계정으로 로그인합니다. 비공개 저장소이므로 다운로드와 복제에도 권한이 필요합니다.
2. **Code → Download ZIP**으로 내려받아 압축을 풀거나 Git으로 복제합니다.

   ```powershell
   git clone https://github.com/vosyd12/Mallow-Spellpack.git
   ```

3. Unity Hub에서 **Unity 6000.5.10f1**을 설치하고 **Add → Add project from disk**로 프로젝트 루트를 추가합니다. `Assets`, `Packages`, `ProjectSettings`가 함께 있는 폴더를 선택합니다.
4. 프로젝트를 열고 패키지 다운로드·에셋 임포트·컴파일이 끝날 때까지 기다립니다. 최초 실행에는 인터넷과 Unity 라이선스 활성화가 필요합니다. Git URL 패키지를 가져오므로 Git도 설치되어 있어야 합니다.
5. `Assets/Scenes/SampleScene.unity`를 열고 Play를 누릅니다.

반복해서 여러 PC에서 작업할 때는 Git 복제를 권장합니다. 작업 전에는 `git pull --ff-only`, 작업 후에는 변경 내용을 확인해 커밋하고 `git push`합니다. 다른 PC로 옮기기 전에 Unity에서 씬·에셋을 저장하고 푸시해야 최신 작업을 받을 수 있습니다. ZIP 다운로드에는 Git 이력이 포함되지 않습니다.

## 현재 플레이와 검증

- 플레이어는 적을 찾아 자동 이동하고 원거리 Bullet을 발사합니다. 맵 가장자리에서 점프하며 다가오는 슬라임은 최대 40마리이며 접촉 시 몸통박치기 피해를 줍니다.
- 물방울 버튼 또는 `1`: 빨간 실선으로 방향을 조준합니다. 마우스는 이동 후 클릭, 터치는 전투 화면을 누른 채 드래그한 뒤 떼면 발사합니다. 같은 버튼·`Esc`·전투 화면 우클릭으로 취소하며 쿨다운은 발사할 때 시작합니다.
- 스킬 버튼 우클릭: 해당 스킬의 자동 사용을 켜고/끕니다. `[자동]` 상태에서는 가까운 적에게 쿨다운마다 시전하며, 쿨다운 중에도 해제할 수 있습니다. 설정은 실행 중에만 유지됩니다.
- 불꽃 장판 버튼 또는 `2`: 전투 화면을 클릭/탭해 위치를 지정합니다. 같은 버튼, `Esc`, 전투 화면 우클릭으로 지정을 취소합니다.
- 장비 인벤토리에서 배치·해제하여 능력치 변화를 확인할 수 있습니다.
- 저장된 씬에서 Play Mode를 종료한 뒤 **Mallow → 검증 → 프로토타입 실행 검사** 메뉴 또는 `Ctrl+Shift+F9`로 실행 검사를 시작할 수 있습니다. 검사는 SampleScene을 열고 Play Mode에 진입합니다. 결과와 화면은 `Temp/PrototypeChecks/`에 생성합니다.

구현·검증 범위는 [MILESTONES.md](MILESTONES.md)를 확인합니다. 모바일 빌드·실기기, 앱 재시작 후 성장 복원·오프라인 보상은 아직 검증 또는 구현되지 않았습니다. 저장소는 개발 프로젝트를 보관하며 실행 중 메모리의 성장 상태는 보관하지 않습니다.

## 프로젝트 구조와 기획 기준

| 경로 | 내용 |
| --- | --- |
| `Assets/Scripts/Prototype/` | 전투·스킬·장비·HUD 코드 |
| `Assets/Prefabs/Bullet.prefab` | 기본 공격·물방울 스킬 공용 투사체, 수명·적중 반경 설정 |
| `Assets/Editor/PrototypeChecks.cs` | Editor에서 실행하는 프로토타입 검사 |
| `Assets/Scenes/` · `Assets/Settings/` | 씬과 렌더·입력 설정 |
| `Packages/` · `ProjectSettings/` | 의존성 및 Unity 프로젝트 설정 |
| [GAME_DESIGN.md](GAME_DESIGN.md) | 현재 적용하는 기획과 미정 사항 |
| [문서 목록](문서/README.md) | 마일스톤·변경 이력·개선 제안 링크 |
| [AGENTS.md](AGENTS.md) | 기여·작업 규칙 |

`Idle_Survivor_Game_Design_v02.md`, 같은 이름의 `.pptx`, `deck_montage.png`는 기존 기획 초안과 발표 참고 자료입니다. 현재 기획과 충돌하는 과거 규칙이 있으므로 실제 구현 기준은 `GAME_DESIGN.md`를 따릅니다.

## 저장소 포함 범위

소스·에셋과 `.meta`, 패키지 잠금 파일·프로젝트 설정·개발 문서를 함께 보관합니다. Unity가 재생성하는 `Library`, `Temp`, `Logs`, `obj`, 개인 Editor 설정과 빌드 결과물은 `.gitignore`로 제외합니다. 새 에셋은 대응하는 `.meta`와 함께 커밋하고, 인증 토큰·비밀번호·서명 키는 올리지 않습니다.
