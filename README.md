<div align="center">

# Read4Research

**Read. Organize. Remember.**

논문을 분류하고, 핵심을 기록하고, 읽기의 흐름을 이어가는 데스크톱 서재.

<kbd>Windows</kbd> &nbsp; <kbd>C# · WPF</kbd> &nbsp; <kbd>PDF → Markdown</kbd> &nbsp; <kbd>MIT</kbd>

<br/>

[주요 기능](#주요-기능) · [시작하기](#시작하기) · [사용 안내](docs/USER_GUIDE.md) · [빌드](#빌드)

</div>

---

## 주요 기능

| 기능 | 할 수 있는 일 |
|---|---|
| **Organize** | Section / Subsection을 만들고, 논문 카드를 끌어 분류합니다. |
| **Read** | 읽기 진행 상황을 체크하고, 중요도·출판연도에 따라 정렬합니다. |
| **Remember** | 핵심 contribution, 나의 요점, 읽기 메모를 따로 기록합니다. |
| **Convert** | PDF와 같은 이름의 Markdown을 생성합니다. 스캔 페이지는 OCR로 처리합니다. |

예시 데이터 없이 시작합니다. 논문과 기록은 내 폴더에 저장되며, PDF 변환도 이 PC에서 처리합니다.

## 시작하기

1. Windows용 배포 폴더에서 **Read4Research.exe**를 실행합니다.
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

---

<div align="center">

[MIT License](LICENSE) · Freesentation · [Third-party notices](THIRD_PARTY_NOTICES.md)

</div>
