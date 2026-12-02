<p align="center">
  <img src="docs/images/logo.png" width="112" alt="Bus Depot 로고">
</p>

<h1 align="center">Bus Depot</h1>

<p align="center">
  Blender에서 내보낸 <b>obj → x → o3d</b> 변환을 폴더 단위로 한 번에 처리하고,<br>OMSI 오브젝트·스플라인 제작, 버스(.bus) 확인·편집, 맵 점검까지 하는 OMSI 2용 도구
</p>

<p align="center">
  <a href="https://github.com/HYB1022/obj2x/releases/latest"><img src="https://img.shields.io/github/v/release/HYB1022/obj2x?style=flat-square&label=%EC%B5%9C%EC%8B%A0%20%EB%B2%84%EC%A0%84&color=5046e5" alt="최신 버전"></a>
  <a href="https://github.com/HYB1022/obj2x/releases"><img src="https://img.shields.io/github/downloads/HYB1022/obj2x/total?style=flat-square&label=%EB%8B%A4%EC%9A%B4%EB%A1%9C%EB%93%9C&color=0a84ff" alt="다운로드 수"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4?style=flat-square" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/macOS-11%2B%20(openOMSI)-555555?style=flat-square&logo=apple" alt="macOS 11+ (openOMSI)">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPL--3.0-34c759?style=flat-square" alt="GPL-3.0"></a>
</p>

<p align="center">
  <a href="https://github.com/HYB1022/obj2x/releases/latest/download/BusDepot.zip"><b>⬇ BusDepot.zip 내려받기</b></a>
  &nbsp;·&nbsp;
  <a href="https://github.com/HYB1022/obj2x/releases/latest/download/BusDepot-mac-arm64.zip">맥 (Apple 실리콘)</a>
  &nbsp;·&nbsp;
  <a href="https://github.com/HYB1022/obj2x/releases/latest/download/BusDepot-mac-x64.zip">맥 (Intel)</a>
  &nbsp;·&nbsp;
  <a href="#사용법">사용법</a>
  &nbsp;·&nbsp;
  <a href="#문제-해결">문제 해결</a>
</p>

<p align="center">
  <b>한국어</b> · <a href="README.en.md">English</a> · <a href="README.de.md">Deutsch</a> · <a href="README.ja.md">日本語</a> · <a href="README.zh.md">中文</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/welcome-dark.webp">
    <img src="docs/images/welcome-light.webp" width="860" alt="첫 실행 환영 화면: 흐르는 그라데이션 위로 여러 언어의 인사말이 번갈아 나타난다">
  </picture>
</p>

> [!NOTE]
> **v2.7.3부터 이름이 obj2x에서 Bus Depot으로 바뀌었습니다.** 실행 파일은 `BusDepot.exe`, 설정은 `BusDepot.ini`입니다. 예전 설정(`obj2x.ini`)은 처음 실행할 때 그대로 옮겨 오고, 예전 버전의 자동 업데이트도 계속 동작합니다. v2.8.1부터는 `obj2x.exe` 런처를 포함해 예전 이름의 파일을 모두 지웁니다.

파일을 하나씩 열고 옵션을 맞추고 Convert를 누르던 작업을, **폴더만 지정하면** 자동으로 해 줍니다.

- **일괄 변환**: 폴더 안의 `.obj`를 Blender 2.79b로 `.x`로, 이어서 OmsiXConv로 `.o3d`까지 변환합니다. OmsiXConv의 체크박스(`X-File: z up` 등)는 정해 둔 상태로 알아서 맞춥니다.
- **병렬 처리**: OmsiXConv를 여러 개 동시에 띄우고, 그 창들은 화면 밖으로 치워 이 도구의 창만 보이게 합니다.
- **빠른 변환 (실험적)**: Blender와 OmsiXConv 없이 obj에서 바로 `.o3d`를 만듭니다. 파일당 0.1초 안팎입니다.
- **결과 표**: 파일별 정점·삼각형·재질 수, 걸린 시간, 상태(OK / 주의 / 실패)를 한눈에 보여 줍니다.
- **OMSI 제작**: o3d 모델로 오브젝트(`.sco`)를, 차선·인도 값으로 도로 스플라인(`.sli`)을 만들어 OMSI 폴더에 바로 넣습니다.
- **버스**: `.bus`를 열어 모델을 도색까지 3D로 보고, 애니메이션(`[newanim]`)을 움직여 보며 피벗·회전·factor를 고치고, 사람 길(`paths.cfg`)과 좌석(`passengercabin.cfg`)을 편집해 저장합니다. Blender 파일(`.blend`)이나 OBJ로도 저장합니다.
- **맵**: 맵 정보와 타일·스플라인·오브젝트 배치를 지도로 보고, 없는 오브젝트·스플라인·AI 차량·사람을 찾아 줍니다. HOF 파일도 볼 수 있습니다.
- **macOS (openOMSI)**: 같은 앱을 맥(Apple 실리콘 / Intel)에서도 씁니다. 빠른 변환, 버스·맵 보기, 오브젝트/스플라인 만들기를 모두 쓸 수 있고, openOMSI의 `~/.openomsi/content` 폴더를 자동으로 함께 봅니다. [설치 방법](#macos-openomsi)

`.o3d`는 `.x`와 같은 폴더에 생기고, 파일 이름은 obj 이름과 같습니다 (`face.obj` → `face.x` → `face.o3d`).

## 화면

<table>
  <tr>
    <td width="50%"><img src="docs/images/dashboard-light.png" alt="대시보드: 빠른 변환으로 9개 파일을 변환한 결과 표"></td>
    <td width="50%"><img src="docs/images/wizard-light.png" alt="변환 마법사: 변환 방식 선택"></td>
  </tr>
  <tr>
    <td align="center"><b>대시보드</b><br><sub>파일별 정점·삼각형·재질 수와 상태를 결과 표로 보여 줍니다</sub></td>
    <td align="center"><b>변환 마법사</b><br><sub>종류 → 경로 → 옵션 → 완료, 4단계로 변환을 시작합니다</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/images/about-light.png" alt="정보 탭: 새 버전 업데이트 알림"></td>
    <td width="50%"><img src="docs/images/about-dark.png" alt="다크 테마 정보 탭"></td>
  </tr>
  <tr>
    <td align="center"><b>업데이트 알림</b><br><sub>새 버전이 있으면 <code>정보</code> 메뉴에 표시되고, 버튼 하나로 설치합니다</sub></td>
    <td align="center"><b>다크 테마</b><br><sub><code>설정</code>에서 테마(시스템 / 라이트 / 다크), 강조 색(인디고 / 틸 / 로즈), 언어(한국어 / English / Deutsch / 日本語 / 中文), 글꼴을 고를 수 있습니다</sub></td>
  </tr>
</table>

## 필요한 것

| 필요한 것 | 설명 |
| --- | --- |
| Windows 10 / 11 | .NET이 프로그램 안에 들어 있어 따로 설치할 것이 없습니다 (64비트) |
| macOS 11 이상 (선택) | Apple 실리콘 / Intel. openOMSI와 함께 쓰는 맥 버전입니다. OmsiXConv 방식은 쓸 수 없습니다 ([macOS](#macos-openomsi)) |
| [Blender 2.79b](https://download.blender.org/release/Blender2.79/) | 2.79 기본 포함 `Import-Export: DirectX X Format` 애드온이 켜져 있어야 합니다. 다른 버전(2.8 이상)은 지원하지 않습니다 |
| OmsiXConv (Omsi X to O3D Converter 1.0) | **이 저장소에 포함되어 있지 않습니다.** 별도로 구해서 `OmsiXConv.exe` 위치를 지정하세요 |

obj를 만드는 Blender는 버전이 상관없습니다. 변환에만 2.79b가 필요합니다. 빠른 변환만 쓴다면 Blender와 OmsiXConv 모두 없어도 됩니다.

## 사용법

1. [Releases](https://github.com/HYB1022/obj2x/releases/latest)에서 최신 `BusDepot.zip`을 받아 **쓰기 가능한 폴더**에 풉니다. 설정은 같은 폴더의 `BusDepot.ini`에 저장됩니다.
2. `BusDepot.exe`(또는 `BusDepot.bat`)를 실행합니다. 처음 실행하면 면책 조항에 동의해야 합니다.
3. `고급` 탭에서 Blender 2.79의 `blender.exe`와 `OmsiXConv.exe` 위치를 지정합니다. 한 번 지정하면 저장됩니다.
4. `변환 마법사`에서 변환 방식을 고르고, OBJ 폴더(입력)와 출력 폴더를 지정한 뒤 변환을 시작합니다. obj 폴더(또는 obj 파일)를 창이나 `BusDepot.exe` 아이콘 위에 끌어다 놓으면 마법사가 그 폴더로 바로 열리고, 최근에 쓴 폴더를 눌러 고를 수도 있습니다.
5. 진행 상황은 `대시보드`의 진행 막대와 `로그` / `결과 표` 탭, 작업 표시줄의 Bus Depot 단추에 표시됩니다. 다른 창을 보고 있는 동안 변환이 끝나면 작업 표시줄 단추가 깜빡입니다.

| 변환 방식 | 하는 일 |
| --- | --- |
| **DirectX → O3D** (권장) | Blender 2.79b로 `.x`를 만든 뒤 OmsiXConv로 `.o3d`까지 변환하는 표준 방식 |
| **Blender .x 단독** | OmsiXConv 없이 `.x` 파일만 만듭니다 |
| **FastO3D** (실험적) | 내장 변환기로 obj에서 바로 `.o3d`를 만듭니다. 아래 [빠른 변환](#빠른-변환-실험적-기능)을 먼저 읽어 보세요 |

> [!NOTE]
> OmsiXConv로 변환하는 동안에는 보이지 않는 OmsiXConv 창이 입력을 받고 있으니 마우스와 키보드를 가급적 건드리지 마세요.

### macOS (openOMSI)

1. [Releases](https://github.com/HYB1022/obj2x/releases/latest)에서 Apple 실리콘 Mac은 `BusDepot-mac-arm64.zip`, Intel Mac은 `BusDepot-mac-x64.zip`을 받아 풀고 `BusDepot.app`을 `응용 프로그램` 폴더로 옮깁니다.
2. 서명이 없는 앱이라 처음 한 번은 터미널에서 아래 두 줄을 실행해야 열립니다 (Apple 실리콘은 두 번째 줄이 꼭 필요합니다).

```sh
xattr -dr com.apple.quarantine /Applications/BusDepot.app
codesign --force --deep --sign - /Applications/BusDepot.app
```

3. `설정`의 'OMSI 2 / openOMSI'에서 Windows에서 가져온 OMSI 2 폴더를 고릅니다 (맥에서는 자동으로 찾지 않습니다). openOMSI 모드 설치기가 쓰는 `~/.openomsi/content`는 자동으로 잡히고, 만든 오브젝트/스플라인도 여기에 들어갑니다.

맥에서는 빠른 변환(FastO3D), 버스·맵 보기, 오브젝트/스플라인 만들기를 모두 쓸 수 있습니다. OmsiXConv는 Windows 프로그램이라 DirectX → O3D 방식은 꺼져 있고, 맥용 Blender 2.79가 있으면 `.x` 단독 변환을 쓸 수 있습니다. 자동 업데이트 대신 릴리스 페이지가 열립니다.

## 기능

| 기능 | 설명 |
| --- | --- |
| 하위 폴더 포함 | 입력 폴더 안의 하위 폴더까지 obj를 찾아 변환합니다. 출력 폴더에도 같은 하위 폴더 구조로 `.x`/`.o3d`가 생깁니다 |
| 변경된 obj만 변환 | `.o3d`보다 새로 수정된 obj만 변환합니다 (`.x`만 만들 때는 `.x`와 비교). 모델링하며 반복해서 내보낼 때 유용합니다 |
| 중지 | Blender와 OmsiXConv를 모두 종료하고 대기열을 비웁니다 |
| 실패한 것만 다시 | 실패한 파일이 있으면 끝난 뒤 `결과 표`에 표시되고, `실패한 것만 다시`로 그 파일만 다시 돌립니다. `.x`까지 만든 파일은 O3D 단계부터, Blender나 빠른 변환에서 실패한 파일은 처음부터 다시 합니다 |
| 텍스처 누락 경고 | 변환하기 전에 `.mtl`에 적힌 텍스처가 폴더에 있는지 확인하고, 없으면 목록을 보여 주며 계속할지 묻습니다 |
| 동시 실행 개수 | OmsiXConv를 몇 개까지 동시에 띄울지 정합니다. 기본값은 PC 논리 코어 수 − 1입니다. OmsiXConv는 코어 하나만 쓰므로 코어 수보다 많이 띄우면 오히려 느려집니다 |
| 업데이트 확인 | 시작할 때 GitHub에서 최신 릴리스를 확인하고, 새 버전이 있으면 `정보` 메뉴의 `업데이트` 표시로 알려 줍니다 |

### 고급 / 설정 탭

- **OmsiXConv 세부 옵션** (`고급`): `z up`, `Separate Files`, `Show Details of X`, `Remove Specular`, `Opt. Materials`, `Opt. Vertices`, `All Normals Up`, `Use Submesh Local Pos. as Global Pos.` 변환할 때마다 여기서 정한 상태로 자동 설정됩니다. 기본값은 `z up` 해제, `Remove Specular` / `Opt. Materials` / `Opt. Vertices` 체크입니다.
- **Blender .x 내보내기 추가 옵션** (`고급`): 내보내기 애드온의 옵션을 `이름=값` 한 줄씩 적습니다 (예: `ApplyModifiers=True`). 실행 로그의 `x exporter options:` 목록에 있는 이름만 적용되고, 없는 이름은 `ignored options`로 표시됩니다.
- **성공 시 .x 파일 삭제** (`설정`): O3D 변환에 성공하면 중간 파일인 `.x`를 지웁니다.
- **글꼴** (`설정`): 나눔스퀘어 네오(기본), Noto Sans KR, MiSans, Windows 시스템 글꼴 중에서 고릅니다. 나눔스퀘어 네오와 Noto Sans KR은 프로그램 안에 들어 있습니다. MiSans는 라이선스상 함께 배포할 수 없으니 [샤오미 HyperOS 글꼴 페이지](https://hyperos.mi.com/font)에서 받아 Windows에 설치하거나 `BusDepot.exe` 옆 `fonts` 폴더에 넣으세요 (맥은 `~/Library/Application Support/BusDepot/fonts`). 없으면 나눔스퀘어 네오로 표시됩니다.
- **언어 파일** (`설정`): 한국어, English, Deutsch, 日本語, 中文을 지원합니다. `언어 파일` 버튼을 누르면 exe 옆에 `lang` 폴더와 번역 틀(`_template.json`)이 생깁니다. 틀을 복사해 `<언어 코드>.json`(예: `fr.json`)으로 저장하고 번역하면 언어 목록에 나타납니다. 기본 언어와 같은 이름으로 저장하면 그 언어의 일부 문구만 바꿀 수도 있습니다.

## OMSI 제작: 오브젝트 / 스플라인 / 버스 / 맵

OMSI 2 폴더는 Steam 설치 정보에서 자동으로 찾습니다. 못 찾으면 각 화면의 `OMSI 2 폴더` 줄을 눌러 `Omsi.exe`가 있는 폴더를 지정하세요.

- **오브젝트 만들기**: o3d 모델이 있는 폴더를 고르면(창 위에 끌어다 놓아도 됨) 모델 목록이 나옵니다. 만들기를 누르면 `Sceneryobjects\<폴더 이름>`에 `model\`, `texture\`, `.sco`가 생기고 맵 에디터의 오브젝트 목록에 나타납니다.
  - 모델마다 오브젝트를 하나씩 만들거나, 모두 합쳐 오브젝트 하나로 만들 수 있습니다.
  - 충돌, 위를 다닐 수 있음(다리·승강장), 그림자, 고정을 켜고 끌 수 있습니다.
  - 알파 채널이 있는 텍스처(tga/dds/png)는 투명 재질(`[matl_alpha]`)로 자동 설정합니다. 잘라내기(나뭇잎·철망) 또는 반투명(유리) 중에서 고릅니다.
  - 텍스처는 모델 폴더, 그 옆, `texture` 폴더에서 찾아 복사합니다. 못 찾은 텍스처는 끝난 뒤 목록으로 알려 줍니다.
  - **.sco 열어 보기**: 이미 있는 오브젝트의 `.sco`를 고르거나 창에 끌어다 놓으면 텍스처까지 입혀 3D로 보여 줍니다. 부품을 하나씩 켜고 끄려면 `버스 탭에서 자세히`를 누릅니다.
- **스플라인 만들기**: 차선 수, 차선 폭, 양방향/일방통행, 인도 폭, 연석 높이를 정하면 미리보기가 바로 바뀌고, 만들기를 누르면 `Splines\<폴더 이름>`에 `.sli`와 `texture\`가 생깁니다.
  - 차가 다니는 길(차선마다, 오른쪽 통행)과 사람이 다니는 길(인도마다)이 함께 들어갑니다. 양방향인데 차선 수가 홀수면 남는 한 차선을 왼쪽(역방향)과 오른쪽(정방향) 중 어디에 둘지 고릅니다.
  - 노면·인도 텍스처를 고르지 않으면 기본 아스팔트와 보도블록 텍스처를 만들어 넣습니다. 노면 텍스처는 도로 전체에 한 번 또는 차선마다 한 번 펼칠 수 있습니다.
  - **.sli 열어 보기**: 이미 있는 스플라인의 `.sli`를 고르거나 창에 끌어다 놓으면 40 m 길이의 곧은 길로 만들어 텍스처까지 3D로 보여 줍니다. 차 길(정방향 초록, 역방향 주황)과 사람 길(파랑)도 화살표로 겹쳐 보이고, 폭·단면·텍스처·길 개수를 알려 줍니다.

- **버스**: `.bus`(또는 `model.cfg`, 오브젝트 `.sco`)를 고르거나 창에 끌어다 놓으면 텍스처까지 입혀 3D로 보여 줍니다. 끌어서 돌리고, 오른쪽 버튼으로 옮기고, 휠로 확대합니다.
  - **애니메이션**: cfg의 `anim_rot` / `anim_trans`에 쓰인 변수마다 슬라이더와 `재생` 단추가 생기고, 문·와이퍼·계기 바늘 등이 OMSI처럼 움직입니다(피벗 `origin_trans`, 회전축 `origin_rot`, `origin_from_mesh`, 여러 블록 겹치기). 게임과 다르면 블록 적용 순서와 회전 방향을 바꿔 볼 수 있습니다.
  - **부품 편집**: 3D에서 부품을 누르거나 목록의 `편집`을 누르면 블록마다 피벗·회전·factor 칸이 나오고, 고치는 대로 바로 움직입니다. 피벗과 회전축도 3D에 표시됩니다. `cfg 저장`은 값이 적힌 줄만 바꾸므로 주석과 다른 내용은 그대로 남고, 처음 저장할 때 원래 파일을 `.bak`으로 남깁니다.
  - **사람 길 / 좌석**: `.bus`에 적힌 `paths.cfg`의 점(입구 주황, 출구 빨강)과 연결, `passengercabin.cfg`의 좌석(기사석 분홍, 막대는 앉는 방향)을 3D에 겹쳐 보여 주고, 좌표를 고치거나 점·연결·좌석을 더하고 지워 저장합니다. 3D에서 점이나 좌석을 눌러 끌면 바로 옮겨집니다(Blender처럼 화면과 평행하게 자유 이동, `Shift`를 누르면 1 m 단위). 고른 점·좌석에 나오는 빨강/초록/파랑 화살표를 끌면 x/y/z 축으로만 움직입니다. `모델 숨기기`를 켜면 모델을 모두 끄고 사람 길과 좌석만 볼 수 있습니다. `Ctrl+Z`로 되돌리고 `Ctrl+Y`(또는 `Ctrl+Shift+Z`)로 다시 실행합니다.
  - 처음에는 밖에서 보이는 가장 자세한 LOD의 부품만 켜집니다. 조건부 부품(`[visible]`)은 부품 목록에서 하나씩 켜고 끌 수 있습니다. `밖` / `안` / `전체`로 한 번에 바꿀 수도 있습니다.
  - **도색**: `[CTC]` 도색 폴더의 `.cti`를 골라 그 도색의 텍스처를 입히고, `.cti`의 `[setvar]` 옵션대로 조건부 부품을 켜고 끕니다. 한 `.cti`에 도색이 여러 개 있으면 따로따로 고를 수 있습니다. 차량 스크립트(`.osc`)가 도색 값을 보고 정하는 옵션(연식에 따른 문 모양 등)도 스크립트를 간단히 돌려서 맞춥니다. 정하지 않은 변수는 OMSI처럼 0으로 봅니다. 처음에는 첫 번째 도색이 골라집니다. 투명은 `[matl_alpha]`가 있는 재질에만 적용합니다(OMSI와 같게).
  - OMSI처럼 앞면만 그립니다. 노멀이 뒤집힌 면은 게임에서처럼 보이지 않고, `뒷면도 보기`를 켜면 양면으로 그립니다.
  - 게임에서 애니메이션으로 제자리에 옮겨지는 부품(꽂는 표지판 등)은 파일 속 위치가 차체 밖이라 처음에는 꺼 둡니다.
  - **Blender 파일로 저장**: 켜 둔 부품을 설치된 Blender 중 가장 새 버전(Program Files, Steam에서 자동으로 찾음. 직접 고를 수도 있음)으로 불러와 텍스처까지 파일 안에 넣은 `.blend`로 저장합니다. 부품마다 오브젝트가 하나씩 생기고, 면은 OMSI처럼 삼각형 그대로 둡니다. 방향은 OMSI와 같습니다(z 위, 차 길이는 y). Blender 없이 `.obj` + `.mtl`로만 저장할 수도 있습니다.
  - 암호화된 o3d(OMSI 기본 차량 등)는 열지 않습니다.
- **맵**: `maps` 안의 맵 폴더(`global.cfg`가 있는 곳)를 고르거나 끌어다 놓으면 맵 이름·설명·사진·연도·기본 차고지·노선/운행 수와 함께 타일·스플라인(곡선 포함)·오브젝트를 지도로 보여 줍니다. 끌어서 이동하고 휠로 확대합니다.
  - **없는 파일**: OMSI 폴더에 없는 오브젝트·스플라인(쓰인 횟수), AI 차량(`ailists.cfg`), 사람(`humans.txt`, `drivers.txt`)을 모아 보여 주고, 지도에서 빨갛게 표시합니다. `목록 복사`로 클립보드에 담을 수 있습니다.
  - **AI / 사람**: AI 그룹마다 차량 종류와 대수, 승객·기사 목록을 보여 줍니다.
  - **HOF 보기**: OMSI 차량 폴더의 `.hof`를 골라 종점·정류장 목록과 운행(노선, 코드, 정류장 순서)을 봅니다. 여러 차량에 이름과 내용이 똑같은 hof가 있으면 하나로 합쳐 보여 줍니다. `.hof`를 창에 끌어다 놓아도 됩니다.

> [!NOTE]
> 만든 파일은 OMSI의 기본 형식만 씁니다(밤 텍스처, LOD, 신호등, 교차로 등은 넣지 않음). 더 손볼 것은 만들어진 `.sco` / `.sli`를 메모장으로 열어 고치세요.

### 빠른 변환 (실험적 기능)

> [!WARNING]
> **실험적 기능입니다.** OmsiXConv의 동작을 파일 형식에서 역으로 분석해 만든 것이라 모든 모델에서 같은 결과가 나온다고 보장할 수 없습니다. 중요한 모델은 처음에는 기존 방식과 결과를 비교해 보고, 문제가 있으면 기존 방식으로 변환하세요.

OmsiXConv의 `.o3d`와 대조해 검증한 범위에서는 삼각형·재질·UV가 같습니다(노멀은 0.001 이내 차이, 정점 수는 몇 개 달라질 수 있음). 다음은 아직 지원하지 않거나 검증하지 못했습니다.

- 오브젝트가 여러 개로 나뉜 obj: 하나의 메시로 합쳐지며 오브젝트별 기준점은 유지되지 않습니다. OmsiXConv와 결과가 같은지는 확인하지 못했습니다
- 정점 또는 삼각형이 65,535개를 넘는 모델 (실패로 표시됨)
- OmsiXConv 세부 옵션(`z up` 등)과 Blender 추가 옵션은 적용되지 않음

## 업데이트

시작할 때 새 버전이 있으면 사이드바의 `정보` 메뉴 오른쪽에 `업데이트` 표시가 생기고, `정보` 탭의 `업데이트` 줄에도 `업데이트` 표시가 올라옵니다. `업데이트`를 누르면 릴리스의 zip을 내려받아 같은 폴더에 덮어쓰고 다시 시작합니다.

- 설정(`BusDepot.ini`)은 그대로 유지됩니다.
- 기존 `BusDepot.exe`, `BusDepot.bat`, `BusDepot.py`(v2.7.2 이하는 `obj2x.*`), `obj2x_gui.ps1`은 `BusDepot_backup` 폴더에 보관됩니다.
- v2.0(PowerShell 버전)에서도 그대로 최신 버전으로 업데이트됩니다. `obj2x_gui.ps1`은 이제 `BusDepot.exe`를 실행하는 런처입니다.
- 시작할 때 GitHub에 접속하는 게 싫으면 `설정`에서 `시작 시 업데이트 확인`을 끄세요.
- 내려받은 파일의 무결성은 따로 검증하지 않습니다. 이 저장소의 릴리스를 신뢰하는 경우에만 사용하세요.

## 문제 해결

| 증상 | 확인할 것 |
| --- | --- |
| Windows가 실행을 막거나 경고함 | `BusDepot.exe`는 코드 서명이 없어 SmartScreen 경고가 뜰 수 있습니다. `추가 정보` → `실행`을 누르거나, 소스(`app/`, `shared/`)를 확인하고 `python build.py win`으로 직접 빌드하세요 |
| `blender.exe` 관련 오류 | 2.79b의 `blender.exe`를 지정했는지 확인하세요 (자동 감지는 하지 않습니다) |
| `E/A-Fehler 103`이 간혹 뜸 | OmsiXConv 쪽 오류입니다. 자동으로 최대 3번 재시도하고, 계속 나면 동시 실행 개수를 줄여 보세요 |
| 로그에 `OmsiXConv 창을 못 찾음` | OmsiXConv 경로가 맞는지, 다른 프로그램이 그 창을 가로막지 않는지 확인하세요 |
| 로그에 `파일 선택창을 못 찾음` | 괄호 안에 나온 창 목록을 이슈로 알려주세요 |
| 방향이 틀어진 모델 | `고급` 탭에서 OmsiXConv의 `z up` 상태를 확인하세요 (기본은 해제) |

문제가 있으면 로그 내용과 함께 [이슈](https://github.com/HYB1022/obj2x/issues)로 알려주세요. 제 환경에서 만든 도구라 다른 환경에서는 동작이 다를 수 있습니다. 파일이 큰 `.x`(수 MB 이상)는 변환이 오래 걸릴 수 있습니다.

## 직접 빌드하기

Windows와 macOS가 같은 앱(`app/`, [Avalonia](https://avaloniaui.net/) + .NET 8)을 씁니다. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)와 Python 3이 필요합니다.

```bat
python build.py win        :: Windows → dist\win\BusDepot.exe, dist\BusDepot.zip
python build.py mac        :: macOS → dist\BusDepot-mac-arm64.zip, BusDepot-mac-x64.zip (Windows에서도 만들 수 있음)
dist\win\BusDepot.exe --selftest
```

`--selftest`는 설정·문구·변환기·3D·화면 구성을 자동으로 점검하고, 결과를 `BusDepot_selftest.txt`에 `PASS` / `FAIL` 줄로 남깁니다.

## 면책 조항

처음 실행하면 면책 조항이 표시되고, 내용에 동의해야 사용할 수 있습니다. 동의 여부는 `BusDepot.ini`에 저장되며, `정보` 탭의 `면책 조항`을 누르면 다시 볼 수 있습니다. 이 도구는 개인이 만든 비공식 도구이며 Blender, OmsiXConv, OMSI와 관련이 없고, 변환 결과나 파일 손상 등에 대해 보증하거나 책임지지 않습니다. 중요한 파일은 백업하고 결과를 직접 확인하세요.

이 저장소에는 Blender와 OmsiXConv가 포함되어 있지 않습니다. 각 프로그램의 라이선스는 각자 따릅니다.

**크레딧**: [HYB1022](https://github.com/HYB1022) · [qbasys08](https://github.com/qbasys08) · [Claude (Anthropic)](https://www.anthropic.com/claude)

## 변경 내역

- **v2.9.0** — 버스 탭: 도색 드롭다운에서 도색을 바꾸면 도색 목록이 비어 버리던 문제 수정
- **v2.8.9** — 알파가 전체에 같은 값으로 들어간 32비트 bmp(예: 후미등 덮개)도 반투명으로 처리 (.blend/OBJ 저장, 3D 보기). 기존 .blend에 반영할 때 직접 만든 원본 오브젝트와 같은 자리에 있는 o3d 부품은 넣지 않음(겹치지 않게), 직접 만든 오브젝트는 이름이 부품과 같아도 덮어쓰지 않음
- **v2.8.8** — 버스 탭 3D: 창문 밖에서 볼 때 사람 길(paths)과 좌석(passengercabin) 표시가 창유리에 가려 안 보이던 문제 수정. 창 너머의 점·좌석도 잡아 옮길 수 있음
- **v2.8.7** — 버스 탭: 이미 있는 .blend에 다시 저장하면 그 파일에 반영 (내보낸 부품만 새 모양·재질로 바꾸고, 직접 추가한 오브젝트와 저장한 뒤 직접 고친 부품은 그대로, 원래 파일은 `이름_before_update.blend`로 백업). 3D 보기에서 반투명 부품(32비트 bmp 알파, 예: 전조등 덮개)이 불투명으로 보이던 문제 수정
- **v2.8.6** — Windows에서 기본 글꼴(나눔스퀘어 네오)이 v2.7.x보다 가늘게 보이던 문제 수정 (NAVER 가변 글꼴에서 굵기를 맞춘 판을 넣음, 맥은 그대로). 버스 탭에서 .blend/OBJ로 저장할 때 반투명 부품(32비트 bmp 알파, 예: 전조등 덮개)이 불투명으로 나오던 문제 수정, 부품 이름에 cfg의 폴더 경로를 붙임(`ext_newpre/ext_flight_cover`)
- **v2.8.5** — `fonts` 폴더에 넣은 MiSans를 인식하지 못하던 문제 수정 (v2.8.0부터). MiSans의 보통/굵은 글씨가 Regular/Bold로 잡히게 함
- **v2.8.4** — 맥: 메뉴 막대의 페이지 바로 가기(⌘1~⌘7, ⌘,)가 동작하지 않던 문제 수정. 자체 점검 결과 맨 위에 버전·운영체제를 적고, 실패하면 어느 조건이 틀렸는지 보여 줌. README에 macOS 안내 보강. 맥: OBJ로 저장할 때 부품 이름이 `parts\body`처럼 폴더까지 붙던 문제와, 도색 텍스처·AI 차량 이름에서 같은 문제 수정
- **v2.8.3** — **macOS 버전을 처음 릴리스합니다** (openOMSI용, Apple 실리콘 / Intel). 맵 탭에서 오브젝트·스플라인이 모두 '없음'으로 나오던 문제, 맵 사진이 안 나오던 문제, 맥에서 Blender 경로가 Windows 기준으로 나오던 문제를 고쳤고, 맥 메뉴 막대에 앱 이름과 페이지 바로 가기(⌘1~⌘7, ⌘,)를 넣었습니다
- **v2.8.2** — 자동 업데이트가 설치는 끝내 놓고 새 버전을 다시 켜지 못하던 문제 수정(`System.Diagnostics.Process` 오류 창). v2.8.0/v2.8.1에서 이 버전으로 업데이트할 때는 아직 그 창이 한 번 뜰 수 있습니다. 닫고 Bus Depot을 다시 실행하면 v2.8.2입니다
- **v2.8.1** — **버스 모델 열기가 빨라짐**: 부품을 여러 코어로 함께 읽고, 텍스처는 모델을 먼저 보여 준 뒤 뒤에서 채움(시험한 버스 기준 6~7초 → 약 1초, 텍스처까지 약 1.5초). 큰 텍스처는 dds의 작은 밉맵을 쓰거나 한 번에 줄여서 읽음. **맵 읽기도 빨라짐**(안락문산 기준 3~5초 → 약 1초, 읽는 동안 화면이 멈추던 문제 해결). 프로그램 시작도 빨라짐(미리 컴파일 — v2.8.0이 느렸던 주된 원인). **obj2x 파일을 모두 정리**: `obj2x.exe` 런처, `obj2x.bat`, `obj2x.ini` 등 예전 이름의 파일을 지우고 Bus Depot만 남김(바로 가기가 `obj2x.exe`를 가리키면 `BusDepot.exe`로 다시 만드세요). 자동 업데이트가 런처를 빠뜨리던 문제 수정
- **v2.8.0** — 화면을 새로 만들었습니다 (WPF → [Avalonia](https://avaloniaui.net/) + .NET 8). 모양과 기능은 그대로이고, 버스 3D는 OpenGL로 그립니다. .NET이 함께 들어 있어 따로 설치할 것은 없지만 zip이 약 22 MB로 커졌습니다. 글꼴은 exe 안에 들어갑니다. macOS(openOMSI)도 같은 코드로 만들 수 있게 됐습니다(아직 릴리스하지 않음). **알려진 문제: 버스 모델과 맵 타일을 불러오는 속도가 이전보다 많이 느립니다.** 다음 버전에서 고칠 예정입니다
- **v2.7.8** — 맵 탭: AI 목록에서 차고지 차종(`[aigroup_depot_typgroup]`)이 빈 그룹으로 나오던 문제 수정(차고지의 차량으로 셈). 오브젝트 탭: 암호화된 o3d로 된 .sco를 열면 '파일을 못 찾음' 대신 암호화돼 열 수 없다고 알림
- **v2.7.7** — 버스 탭: 3D에서 **사람 길 점·좌석을 끌어서 옮기기**(자유 이동, 빨강/초록/파랑 화살표로 x/y/z 축 이동, `Shift`는 1 m 단위), **모델 숨기기**(길·좌석만 보기), **되돌리기/다시 실행**(`Ctrl+Z` / `Ctrl+Y`), 손잡이 위에서는 일반 커서. 유리 너머 실내가 안 보이던 문제 수정(투명 재질을 나중에 그림). README 언어별 화면
- **v2.7.6** — 오브젝트 탭에서 **.sco 열어 보기**(텍스처까지 3D), 스플라인 탭에서 **.sli 열어 보기**(40 m 곧은 길로 3D, 차/사람 길과 방향 표시, 폭·단면·텍스처 정보). `.sco`/`.sli`를 창에 끌어다 놓아도 열림
- **v2.7.5** — **버스** 탭: `.bus`를 열어 모델·도색·애니메이션(`[newanim]`)을 보고 피벗·회전·factor, 사람 길(`paths.cfg`), 좌석(`passengercabin.cfg`)을 편집해 저장(모델 보기 탭을 대신함). 애니메이션 변수 범위를 OMSI처럼 문·와이퍼는 0~1, 조향 등만 -1~1로. **맵** 탭: 맵 정보, 타일·스플라인·오브젝트 지도, 없는 오브젝트·스플라인·AI 차량·사람 찾기, AI 목록, HOF 보기(같은 hof는 하나로). 큰 맵에서도 멈추지 않게 보이는 것만 그림. obj2x에서 업그레이드한 뒤 남은 예전 파일 정리, 필수 프로그램 경고의 `경로 지정하기`가 고급 탭 맨 아래로 바로 이동, 사이드바 머리글을 하나로 합침, 둥근 카드에 마우스를 올리면 네모로 칠해지던 문제 수정, README 영어·독일어·일본어·중국어판
- **v2.7.4** — 모델 보기에서 **도색(.cti) 선택**: 도색의 텍스처를 입히고 `[setvar]` 옵션대로 조건부 부품(`[visible]`)을 켜고 끔. OMSI처럼 **앞면만 그리기**(노멀이 뒤집힌 면은 안 보임, `뒷면도 보기`로 켤 수 있음), Blender로 저장할 때도 재질마다 뒷면 감추기를 켬. **.blend는 설치된 Blender 중 가장 새 버전으로 저장**(Blender 2.8 이상에서 텍스처가 안 보이고 화면 배치가 아래로 가던 문제 수정, 직접 고를 수도 있음). 스플라인: 양방향 홀수 차선일 때 **남는 차선을 왼쪽/오른쪽** 중에서 고름. README 맨 위 움직이는 그림을 더 선명하게
- **v2.7.3** — 이름을 **Bus Depot**으로 변경(설정·바로 가기·예전 버전의 자동 업데이트는 그대로 이어짐), 새 로고. **모델 보기**: 버스 model.cfg / 오브젝트 .sco를 텍스처까지 3D로 보고 Blender 파일(.blend)이나 OBJ로 저장(cfg가 `Model\cfg\`처럼 하위 폴더에 있어도 부품을 찾음). **오브젝트 만들기**(.sco + 모델/텍스처 복사), **스플라인 만들기**(차선·인도 → .sli, 미리보기). 폴더/파일을 창이나 exe에 끌어다 놓기, 작업 표시줄 진행률과 완료 알림, 실패한 파일만 다시 변환(Blender·빠른 변환 단계 포함), 변환 전 텍스처 누락 경고, 기능 없는 줄에도 누름 물결 효과
- **v2.7.2** — Windows Defender가 v2.7.1을 `Trojan:Win32/Bearfoos.A!ml`로 잘못 진단하던 문제 수정 (개발자 옵션의 자체 점검이 exe를 임시 폴더에 복사해 실행하던 방식을 없애고, exe에 이름·버전·설명 정보를 넣음)
- **v2.7.1** — 정보 화면의 업데이트 버튼을 목록 바로 위로 내리고 글자를 키움, 버튼을 HyperOS처럼 뒤 그라데이션이 비치는 반투명 판으로
- **v2.7** — 업데이트가 있으면 정보 화면의 제목이 부드럽게 위로 올라가고 그 아래에 `업데이트` 버튼이 생김(HyperOS처럼), 고급·설정 화면을 HyperOS 설정 화면 모양으로(줄마다 마우스를 올리면 칠해짐), 면책 조항에 크레딧 추가, 언어를 바꾸면 글꼴 드롭다운이 비고 테마·강조 색 선택 표시가 어긋나던 문제 수정
- **v2.6** — 언어를 파일(`lang/*.json`)로 분리해 사용자가 직접 언어를 추가할 수 있게, 일본어(日本語)·중국어(中文) 추가, 기본 글꼴을 나눔스퀘어 네오로 바꾸고 글꼴 선택(나눔스퀘어 네오 / Noto Sans KR / 시스템) 추가, 업데이트 확인 결과가 `업데이트` 표시로 올라오며 나타나게, 누른 지점에서 퍼지는 물결 효과, 첫 실행 환영 화면을 새로 디자인(모든 언어로 인사), 샤오미 태블릿 설정 앱처럼 화면을 둘로 나눈 새 레이아웃, MiSans 글꼴 지원(설치한 경우), 창 모드로 시작
- **v2.5** — 독일어(Deutsch) 추가(Windows가 독일어면 처음부터 독일어로 시작), 애니메이션을 화면 주사율(60fps)에 맞춰 더 부드럽게, 환영 화면 인사말을 로고 아래 가운데로
- **v2.4** — 화면을 WPF로 새로 만들고 변환 로직과 화면 코드를 분리, 버전/상태 표시를 사이드바 아래로 옮겨 오른쪽 화면을 창 높이 전체로 사용, 동시 실행 개수 숫자 상자(직접 입력, 휠, 길게 눌러 반복), 언어 드롭다운, 테마 전환 애니메이션, 정보 화면 CPU 사용량 약 1/3로 감소(다른 창을 쓰는 중에는 멈춤), 글자·아이콘·입력 상자 세로 정렬 수정
- **v2.3** — 새 버전 알림을 빨간 점 대신 `정보` 메뉴 오른쪽의 `업데이트` 표시로 변경, 라이선스를 GPL-3.0으로 변경
- **v2.2** — 새 버전 알림을 전체 화면 창 대신 `정보` 탭의 업데이트 줄로 표시(`업데이트` 버튼으로 바로 설치), 사이드바 메뉴마다 아이콘 추가
- **v2.1** — PowerShell 스크립트에서 실행 파일(`obj2x.exe`, C#)로 전환. 기존 설정(`obj2x.ini`)과 면책 조항 동의는 그대로 이어지며, v2.0의 자동 업데이트로 설치할 수 있음

<details>
<summary>이전 버전 (v1.1 ~ v2.0)</summary>

v2.2 이하 버전의 실행 파일은 더 이상 배포하지 않습니다. 자동 업데이트로 최신 버전을 받아 주세요.

- **v2.0** — 화면 개편(카드형 영역, 진행 막대, 라이트/다크 테마: 옵션 창에서 선택), 빠른 변환 결과 표, 처음 실행 시 면책 조항 동의
- **v1.9** — 하위 폴더 포함 옵션, OBJ 폴더 칸에 폴더 끌어다 놓기, 빠른 변환 로그에 주의 표시(mtl 없음 / mtl에 없는 재질 / 오브젝트 여러 개 합침)
- **v1.8** — 빠른 변환(내장, 실험적) 추가: Blender/OmsiXConv 없이 obj에서 바로 `.o3d` 생성
- **v1.7** — 동시 실행 기본값을 PC의 코어 수에 맞춤(이전 10개 고정은 코어가 적은 PC에서 오히려 느려질 수 있음), 화면에 코어 수 표시
- **v1.6** — O3D 변환을 큰 파일부터 시작해서 전체 시간 단축
- **v1.5** — 변환 소요 시간 표시(Blender 단계, 파일별 준비/변환 시간, O3D 단계 총 시간)
- **v1.4** — 옵션 창에서 `확인`을 누르면 오류가 나고 설정이 저장되지 않던 문제 수정
- **v1.3** — 변경된 obj만 변환, 중지 / 실패한 것만 다시, 옵션 창(OmsiXConv 체크박스 전체 설정, .x 삭제, 내보내기 추가 옵션), 자동 업데이트 설치
- **v1.1** — 최초 공개: obj → x → o3d 일괄 변환, `z up` 자동 해제, 병렬 변환, 입력 폴더와 같게 옵션, 업데이트 확인

</details>

## 라이선스

Copyright (C) 2026 Hyunwoo Bang, Junyoung

[GNU General Public License v3.0 이상](LICENSE) (GPL-3.0-or-later). 자유롭게 사용·수정·재배포할 수 있지만, 수정한 버전을 배포할 때는 같은 GPL 라이선스로 소스 코드를 함께 공개해야 합니다.

v2.2 이전 버전은 MIT 라이선스로 배포되었습니다.
