# 사운드 스타일 가이드

모든 소리에 적용한다. 소리가 나는 순간의 규칙은 [기획](game-design.md)을 따른다.

## 분위기

조용한 · 눅눅한 · 낡은 쇳소리

- 평소에는 거의 조용하게 두고, 놀라게 하는 순간에만 크게 터뜨린다
- 밤의 빗길에서 들릴 법한 소리와, 굿판의 쇠와 가죽 소리로 만든다

## 효과음

| 순간 | 톤 규칙 |
| --- | --- |
| 드롭 | 짧고 낮은 "툭". 머지보다 작게 |
| 머지 | 낡은 놋쇠를 치는 "댕". 단계가 오를수록 낮고 길게 울림 |
| 무구 사용 | 종이가 타는 "치익" 뒤, 화면이 번쩍일 때 징 소리 한 번 |
| 경계선 경고 | 나무가 눌려 "끼익" 하는 소리를 낮게 반복. 거슬리지 않게 짧게 |
| 귀신 발소리 | 젖은 도로를 딛는 "철벅". 가까울수록 크고 묵직함 |
| 중간 거리 | 바로 뒤에서 나는 듯한 숨소리. 작게 |
| 코앞 | 손으로 유리를 두드리는 "쿵쿵". 불규칙하게 |
| 가로등 꺼짐 | 전기가 튀는 "지직" 뒤 "탁" |
| 귀 기울이기, 정전 | 빗소리와 발소리가 뚝 끊김. 새 소리를 넣지 않음 |
| 들켰을 때 | 얼굴이 떨어질 때 "쿵", 덮칠 때 비명 0.5초. 가장 크게 |
| 바로 뒤 | 손이 걸릴 때마다 나무를 긁는 소리, 눈이 드러나면 낮은 "쿵" |
| 클리어 | 맑은 방울 소리가 길게 퍼짐. 2초 안팎 |
| 게임오버 | 낮게 짓눌린 비명이 뚝 끊김. 장면 길이에 맞춰 2초 안팎 |
| 버튼 | 나무를 두드리는 아주 짧은 "딱" |

- 모든 효과음은 같은 생성기로 만든다. 쇠, 나무, 가죽, 물, 숨소리 다섯 가지 재료만 쓰고, 맑은 전자음은 쓰지 않는다
- 높은 음을 깎아 먹먹하게 만든다. 비명과 클리어만 예외로 또렷하게 둔다
- 크기는 세 단계로 나눈다. 놀라는 소리 > 머지와 무구 사용 > 드롭, 발소리, 숨소리
- 같은 소리가 이어지면 높이와 크기를 조금씩 바꾼다

## BGM

- 멜로디가 있는 음악은 쓰지 않는다. 빗소리와 낮은 바람 소리를 끊김 없이 반복 재생
- 효과음을 가리지 않게 작게. 발소리보다 작아야 한다
- 귀신이 가까워져도 빠르거나 크게 바꾸지 않는다. 긴장은 발소리와 숨소리로 만든다

## 하지 않을 것

- 통통 튀는 소리, 8비트 전자음, 밝은 장조
- 놀라는 소리를 들켰을 때, 바로 뒤, 게임오버 말고 다른 곳에 쓰기. 자주 내면 무뎌진다
- 소리로만 알려 주기. 소리를 꺼도 화면만 보고 할 수 있어야 한다

## 출처

공개 저장소이므로 직접 만들었거나 재배포가 허용된 파일만 쓴다. 파일을 넣을 때마다 적는다.

Freesound의 녹음을 자르고 다듬어 썼다. 직접 합성한 소리도 조금 섞었다.

| 파일 | 출처 | 라이선스 |
| --- | --- | --- |
| `rain_loop.wav` | [Light Rain](https://freesound.org/people/soundrecorder7/sounds/167034/), soundrecorder7 | CC0 1.0 |
| `drop.wav` | [Wood crack](https://freesound.org/people/Diramus/sounds/351422/), Diramus | CC0 1.0 |
| `merge.wav` | [End Or Beginning_Processed Gong](https://freesound.org/people/cabled_mess/sounds/372008/), cabled_mess | CC0 1.0 |
| `burn.wav` | [Crackling and Tearing](https://freesound.org/people/CheatinSloth/sounds/738785/), CheatinSloth | CC0 1.0 |
| `gong.wav` | [End Or Beginning_Processed Gong](https://freesound.org/people/cabled_mess/sounds/372008/), cabled_mess | CC0 1.0 |
| `creak.wav` | [Wood crack](https://freesound.org/people/Diramus/sounds/351422/), Diramus | CC0 1.0 |
| `footstep.wav` | [Splashing Footsteps Shallow Water](https://freesound.org/people/ChristopherJngs/sounds/861369/), ChristopherJngs | CC0 1.0 |
| `breath.wav` | [Man breathing regularly then faster](https://freesound.org/people/exe2be/sounds/512741/), exe2be | CC0 1.0 |
| `glass_knock.wav` | [Window_tapping.wav](https://freesound.org/people/ceich93/sounds/333788/), ceich93 | CC0 1.0 |
| `lamp_out.wav` | [Wood crack](https://freesound.org/people/Diramus/sounds/351422/), Diramus | CC0 1.0 |
| `impact.wav` | [Wood crack](https://freesound.org/people/Diramus/sounds/351422/), Diramus | CC0 1.0 |
| `scream.wav` | [Woman Screaming](https://freesound.org/people/DanJFilms/sounds/845164/), DanJFilms | CC0 1.0 |
| `scratch.wav` | [Light Wood Surface Scratching 1_1](https://freesound.org/people/Joao_Janz/sounds/477717/), Joao_Janz | CC0 1.0 |
| `clear.wav` | [Little bell](https://freesound.org/people/marcusgar/sounds/360948/), marcusgar | CC0 1.0 |
| `game_over.wav` | [Woman Screaming](https://freesound.org/people/DanJFilms/sounds/845164/), DanJFilms | CC0 1.0 |
