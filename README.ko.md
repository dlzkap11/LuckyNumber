<p align="center">
  <a href="README.md">English</a> · <b>한국어</b>
</p>

<p align="center">
  <img src="Docs/images/cover.png" alt="Jinx Fairy" width="420">
</p>

<h1 align="center">Jinx Fairy</h1>

<p align="center">
  <b>당신은 아무에게도 보이지 않는 행운 요정. 13일의 금요일까지, 일주일 내내 주인공의 운을 지켜 주세요.</b><br>
  <a href="https://itch.io/jam/official-unity-game-jam-2026">Official Unity Game Jam 2026</a> 출품작 (테마: <i>Lucky Number</i>), Unity로 제작
</p>

<p align="center">
  <a href="https://dlzkap11.itch.io/jinxfairy"><b>▶ itch.io에서 브라우저로 플레이하기</b></a>
</p>

---

## 소개

당신은 행운 요정이자 마우스 커서입니다. 주인공은 당신이 있는 줄도 모릅니다. 아침에 일어나 버스를 타고
회사에서 하루를 보내는 동안, 눈길이 닿는 곳마다 불길한 징조가 있습니다. 검은 고양이, 깨진 거울, 44번 버스,
13층, 6.66달러짜리 영수증. 주인공이 그런 징조를 *볼* 때마다 운이 깎입니다.

점선은 주인공이 곧 바라볼 곳을 보여 줍니다. 시선보다 먼저 가서 징크스를 막으세요. 반대로 네잎클로버,
7시 7분을 가리키는 시계, 7.77달러 같은 행운의 징조는 꼭 보여 줘야 하니 절대 가리면 안 됩니다.

매일 밤 그날의 운은 복권이 됩니다. 운 좋은 날에는 **777**, 운 나쁜 날에는 **666**이 나옵니다. 월요일과
수요일을 버텨 내면, 일 년 중 가장 불길한 날 **13일의 금요일**과 일주일 치 운을 모두 건 큰 복권이 기다립니다.

<p align="center">
  <img src="Docs/images/commute.png" alt="시선이 44번 버스로 향하고 요정이 가리러 가는 장면" width="49%">
  <img src="Docs/images/office.png" alt="13층 버튼을 누르려는 손가락을 끌어내는 장면" width="49%">
</p>

## 특징

- **전 세계의 미신 34가지**: 불길한 4와 13부터 행운의 7과 888까지. 처음 만난 징조는 징크스 도감에 기록됩니다.
- **사흘짜리 일주일**: 월요일, 수요일, 13일의 금요일. 하루는 집에서의 아침, 출근길, 회사로 나뉘고, 날이 갈수록
  빨라지고 바빠집니다.
- **막는 방법 네 가지**: 징크스마다 클릭, 홀드, 드래그, 연타 중 맞는 방법이 정해져 있습니다.
- **요정의 쉼터(Fairy's Rest)**: 반짝이를 모아 얻은 클로버로 편자, 행운의 눈, 클로버 부적 같은 아이템을 삽니다.
- **피버 타임**: 드물게 나타나는 황금 별을 잡으면 시간이 멈추고, 그동안 반짝이를 마음껏 모을 수 있습니다.
- 픽셀 아트, 칩튠 음악, 8비트 효과음은 모두 이 게임을 위해 만들었습니다.
- **한국어와 영어**로 플레이할 수 있습니다. 타이틀 화면 오른쪽 위 버튼으로 바꿉니다.

<p align="center">
  <img src="Docs/images/shop.png" alt="요정의 쉼터 상점" width="49%">
  <img src="Docs/images/lottery.png" alt="밤 복권에서 777 잭팟이 나온 화면" width="49%">
</p>

## 조작법

| 입력 | 동작 |
| --- | --- |
| 마우스 이동 | 행운 요정 이동 (당신이 곧 커서입니다) |
| 왼쪽 클릭 | 징크스 막기, 반짝이 줍기, 버튼 누르기 |
| 왼쪽 버튼 누르고 있기 | 징크스를 계속 가리기 (**HOLD** 징크스) |
| 클릭한 채로 끌기 | 징크스를 시야 밖으로 치우기 (**DRAG** 징크스) |
| 빠르게 연타 | 징크스를 두드려 없애기 (**MASH** 징크스) |

징크스 위의 작은 칩에 어떤 동작으로 막아야 하는지 표시됩니다.

## 소스에서 빌드하기

- **Unity 6000.6.4f1**, URP(2D 렌더러), Input System이 필요하고, 브라우저 빌드에는 **Web Build Support**
  모듈이 필요합니다.
- 에셋 스토어 패키지는 git에 포함되어 있지 않습니다(`.gitignore` 참고). 씬을 열기 전에 `Assets/Imports/`에
  직접 임포트하세요.
  - Demigiant의 [DOTween](https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676) (무료)
  - More Mountains의 [Feel](https://assetstore.unity.com/packages/tools/particles-effects/feel-183370) (유료)
- `Assets/Scenes/Main.unity`를 열고 Play를 누르면 됩니다.
- **웹 빌드:** 메뉴 **LuckyNumber › Build WebGL**을 실행하세요. `ItchFit` 템플릿(`Assets/WebGLTemplates/ItchFit`),
  Gzip 압축, 압축 해제 폴백을 적용해 `Builds/WebGL`에 빌드하며, 그대로 압축해서 itch.io에 올리면 됩니다.

### 프로젝트 구조

| 경로 | 내용 |
| --- | --- |
| `Assets/Scripts/GameManager*.cs` | 일주일 진행, 상점, 피버 타임, 징크스 생성 |
| `Assets/Scripts/UI/GameUI*.cs` | HUD, 타이틀, 상점, 징크스 도감, 밤 복권 카드 |
| `Assets/Scripts/Gameplay/` | 징크스 블록, 주인공, 요정 커서, 반짝이, 시선 점선 |
| `Assets/Data/` | 징크스와 시간대 데이터, 아트 세트 |
| `Assets/Editor/` | 씬·데이터 설정, 아트 임포터, WebGL 빌더 |
| `Assets/Audio/` | 음악과 효과음 ([SOUNDS.md](Assets/Audio/SOUNDS.md) 참고) |
| `Tools/Aseprite/` | Aseprite에서 픽셀 아트를 그리는 Lua 스크립트 |

## 크레딧

**Ceiling_Paper** 1인 개발: 기획, 코드, 아트, 오디오.

- More Mountains의 **Feel**, Demigiant의 **DOTween**
- Typodermic Fonts(Ray Larabie)의 **Orange Kid** 폰트, 이민서(quiple)의 **갈무리** 폰트(SIL OFL 1.1)
- 음악과 효과음은 이 게임을 위해 직접 만들었습니다. 자세한 내용은 [CREDITS.md](CREDITS.md)에 있습니다.

### 생성형 AI 사용

이 게임은 Anthropic의 Claude(Claude Code)의 도움을 받아 만들었습니다. C# 코드 대부분은 Claude와 함께 작성했고,
픽셀 아트는 Claude와 함께 작성한 Lua 스크립트로, 음악과 효과음은 Claude와 함께 작성한 Python 스크립트로
만들었습니다. 게임 안 문구, itch.io 페이지, 이 README도 Claude로 초안을 쓴 뒤 다듬었습니다. 텍스트로 이미지나
음악을 생성하는 AI는 사용하지 않았습니다.
