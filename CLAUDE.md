# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 프로젝트 현황

MyMergeDrop은 이제 막 시작한 Unity 머지 퍼즐 게임입니다. 저장소는 기본 **Unity 6 (6000.7.0f1) URP 2D 템플릿** 그대로이고 게임 코드는 아직 없습니다. 빌드에 들어간 씬은 `Assets/Scenes/SampleScene.unity`(Main Camera + Global Light 2D) 하나뿐입니다. `Assets/TutorialInfo/`와 `Assets/Readme.asset`은 템플릿 잔여물이라 지워도 됩니다.

사용자는 한국어로 소통합니다. 작업은 `baek08102/MyMergeDrop`의 GitHub 마일스톤 단위로 진행합니다.
- **M0 출발선**: 작업 환경 갖추기
- **M1 원샷 코어**: 한 프롬프트로 머지 퍼즐 코어 만들기
- **M2 내 게임으로**: 테마·변형 기획, 구조 정리 → 변형 구현
- **M3 완성도**: 완성된 게임처럼 보이게 (아트·사운드·화면 흐름)
- **M4 손맛·튜닝 + 빌드**: 재미있게 다듬고 배포

## 도구와 명령

클라우드 컨테이너에는 Unity 에디터가 없어서 여기서는 컴파일·실행·테스트를 할 수 없습니다. C#은 신중하게 작성하고, 컴파일해 보지 않았다는 사실을 분명히 밝히세요. 실행 확인은 사용자가 에디터에서 합니다.

에디터가 있는 컴퓨터에서는 Unity Test Framework(`com.unity.test-framework`)로 테스트를 헤드리스로 돌릴 수 있습니다.

```bash
Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults results.xml
```

플레이 모드 테스트는 `-testPlatform PlayMode`를 쓰고, 테스트 하나만 돌리려면 `-testFilter <FullTestName>`을 붙입니다. 린터나 CI는 없습니다.

## 이 프로젝트에서 중요한 규칙

- **입력**: `activeInputHandler: 1`이라 새 Input System만 켜져 있습니다. 예전 API(`UnityEngine.Input`)는 실행 중에 예외를 던집니다. `UnityEngine.InputSystem`(예: `Mouse.current`, `Touchscreen.current`)이나 `Assets/Settings/InputSystem_Actions.inputactions`의 액션을 쓰세요. 이 파일에는 `Player`·`UI` 맵과 `Point`, `Click`, `Touch` 액션이 있습니다.
- **렌더링·물리**: URP 2D 렌더러(`Assets/Settings/Renderer2D.asset`)를 쓰므로 조명은 `Light2D`여야 합니다. 떨어뜨리고 합치는 방식의 물리를 위해 2D 물리 패키지(`com.unity.2d.physics`)가 설치돼 있습니다.
- **.meta 파일**: Unity는 `.meta` 파일의 GUID로 에셋을 추적합니다. 새 에셋은 반드시 `.meta`와 함께 커밋하고, 옮기거나 이름을 바꿀 때도 둘을 같이 다루세요. `.meta`를 직접 만들 때는 겹치지 않는 32자리 16진수 GUID를 새로 넣으세요.
- **씬·프리팹**은 YAML 파일입니다(`unity-yaml`, `unityyamlmerge`로 병합). 직접 고치지 마세요. 코드나 에디터 스크립트로 오브젝트를 만들거나, 사용자가 에디터에서 따라 할 단계를 설명하세요.
- **Git LFS**: `.gitattributes`가 이미지·사운드·폰트 같은 바이너리(png, psd, wav, ogg, mp3, ttf 등)를 LFS로 보냅니다. 에셋을 추가할 때도 이 설정을 유지하세요.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln`은 자동 생성 파일이라 gitignore 처리돼 있습니다.
