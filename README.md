<div align="center">

# Read4Research

**Read. Organize. Remember.**

논문을 분류하고, 핵심을 기록하고, 읽기의 흐름을 이어가는 데스크톱 서재.

<kbd>Windows</kbd> &nbsp; <kbd>C# · WPF</kbd> &nbsp; <kbd>PDF → Markdown</kbd> &nbsp; <kbd>MIT</kbd>

<br/>

[다운로드](#다운로드) · [주요 기능](#주요-기능) · [시작하기](#시작하기) · [사용 안내](docs/USER_GUIDE.md)

</div>

---

## 다운로드

### [↓ Windows 설치 파일 다운로드](https://github.com/rottenbutcher/Read4Research/releases/latest/download/Read4Research-Setup-x64.exe)

Windows 10 2004 이상 · Windows 11 · x64 · .NET 별도 설치 불필요

[설치 없이 사용하기 · ZIP](https://github.com/rottenbutcher/Read4Research/releases/latest/download/Read4Research-win-x64.zip) · [버전 기록](https://github.com/rottenbutcher/Read4Research/releases)

설치 파일을 실행한 뒤 시작 메뉴에서 **Read4Research**를 여세요. 처음에는 문헌과 분류가 없는 빈 서재로 시작합니다.

<details>
<summary>기존 사용자 · OneDrive로 이어 읽기</summary>

기존 앱을 닫고 같은 폴더에 설치하면 논문과 읽기 기록을 유지하며 업데이트합니다. 기본 설치 위치는 내 계정의 `%LOCALAPPDATA%\Programs\Read4Research`입니다.

OneDrive에서 사용하려면 ZIP을 쓰기 가능한 동기화 폴더에 풀고 실행하세요. 앱·`data`·`paper_all`을 함께 유지하고, 다른 PC에서는 동기화 완료 후 같은 폴더의 앱을 실행합니다. 설치 프로그램은 OneDrive를 자동 설정하지 않습니다.

앱을 제거해도 논문과 읽기 기록은 폴더에 남습니다. 현재 배포 파일에는 코드 서명 인증서가 없어 Windows에서 게시자를 확인할 수 없다는 안내가 표시될 수 있습니다.

</details>

## 주요 기능

| 기능 | 할 수 있는 일 |
|---|---|
| **Organize** | Section / Subsection을 만들고, 논문 카드를 끌어 분류합니다. |
| **Read** | 읽기 진행 상황을 체크하고, 중요도·출판연도에 따라 정렬합니다. |
| **Remember** | 핵심 요약, 내 논문에서의 인용 역할, 읽기 메모와 이미지·설명을 기록합니다. |
| **Convert** | PDF와 같은 이름의 Markdown을 생성합니다. 스캔 페이지는 OCR로 처리합니다. |

예시 데이터 없이 시작합니다. 논문과 기록은 내 폴더에 저장되며, PDF 변환도 이 PC에서 처리합니다.

## 시작하기

1. 위에서 설치 파일을 내려받아 설치하고 **Read4Research**를 실행합니다.
2. **분류 관리**에서 Section과 Subsection을 만듭니다.
3. **논문 추가**로 PDF를 가져오고, 원하는 Subsection에 배치합니다.
4. 읽은 논문을 체크하고 핵심과 메모를 남깁니다.

**다른 PC에서도 이어서.** 앱·문헌·기록이 있는 폴더 전체를 OneDrive 등으로 동기화한 뒤 실행하세요.

<details>
<summary>실행 환경과 변환 안내</summary>

- Windows 10 버전 2004 이상 / Windows 11, x64. 배포 EXE에는 .NET 런타임이 포함됩니다.
- 기존 Markdown은 덮어쓰지 않습니다. 수식·표·OCR 문자는 PDF 원문과 대조하세요.
- 앱의 저장 완료 표시는 로컬 저장 기준입니다. PC를 바꾸기 전 동기화 상태를 확인하세요.

</details>

## 빌드

Windows와 .NET 10 SDK에서 실행합니다.

```powershell
./scripts/publish.ps1
```

결과: `artifacts/Read4Research-win-x64`<br/>
[빌드 자동화](https://github.com/rottenbutcher/Read4Research/actions) · [구조 설명](docs/ARCHITECTURE.md) · [GitHub 업로드](docs/GITHUB.md)

설치 파일·ZIP 만들기: `./scripts/package.ps1 -InstallCompiler`<br/>
결과: `artifacts/release/`. 버전 태그를 push하면 GitHub Actions가 검사 후 같은 파일들을 Releases에 게시합니다.

---

<div align="center">

[MIT License](LICENSE) · Freesentation · [Third-party notices](THIRD_PARTY_NOTICES.md)

</div>
