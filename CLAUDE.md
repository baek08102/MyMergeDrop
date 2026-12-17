# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

# merge-drop

머지 드롭 퍼즐 개인 과제. (테마 한 줄)

## 환경

- Unity 6.3 LTS (6000.3.26f1), URP 2D
- 입력은 Input System
- Unity 스킬, Unity Pipeline 패키지 사용

## 폴더

- 스크립트: `Assets/Scripts/` 아래 역할·담당 오브젝트별 폴더 (`Game`, `Cell`, `Dropper`, `Player`, `Ghost`, `Stage`, `Title`, `UI`, `Common`)
- 프리팹: `Assets/Prefabs/` 아래 오브젝트별 폴더 (`Cell`)
- 그림: `Assets/Sprites/` 아래 오브젝트별 폴더 (`Cell`, `Ghost`, `Stage`, `UI`). 그림을 그리는 코드는 `Tools/` (공 `cell-art.html`, 거울 속 얼굴 `mirror-face.html`, 배경 `road-background.html`, 통 `box-art.html`, 향 `incense-art.html`, 화면의 손자국과 금 `glass-marks.html`)
- 폰트: `Assets/Fonts/`. 라이선스 글(`OFL.txt`)을 함께 둔다
- 소리: `Assets/Sounds/`. 출처는 `docs/sound-style-guide.md`에 적는다
- 셰이더와 머티리얼: `Assets/Shaders/`
- 새 파일은 기존 폴더를 먼저 찾아 맞는 곳에 넣고, 없을 때만 새 폴더를 만든다

## 이미지 작업

`Assets/Sprites/`에 들어가는 이미지를 만들거나 고칠 때 (크기 조절·자르기 같은 단순 처리는 제외)

1. Claude가 `docs/art-style-guide.md`(무구는 `docs/mugu-art-guide.md`도)를 읽고 `Tools/` 코드로 1차본을 만든다
2. Codex에 1차본과 위 가이드, 바꿀 점, 유지할 점(크기·투명 배경·윤곽 위치)을 넘겨 2차 작업을 시킨다
3. Claude가 2차본을 가이드와 비교해 확인하고, 안 맞으면 다시 시킨다 (최대 2번)
4. 통과한 것만 `Assets/Sprites/`에 넣는다

## 확인 방법

- 코드 수정 후 `unity recompile --project-path .` → `unity command console get --project-path . --level error`
- 에러 0개를 확인한 뒤 완료 보고

## 하지 말 것

- `.meta` 파일, 씬·프리팹 파일을 텍스트로 직접 수정
- `ProjectSettings/`, `Packages/packages-lock.json` 직접 수정
