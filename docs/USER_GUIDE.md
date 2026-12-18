# Read4Research 사용 안내

논문을 읽고, 핵심을 기록하고, 리뷰의 흐름을 만드는 Windows 데스크톱 서재.

C# / WPF로 만든 네이티브 앱입니다. 브라우저, 웹 서버, Python 설치 없이 `Read4Research.exe`로 실행합니다. 밝은 회색 배경, 둥근 흰색 카드와 파란 선택 표시, Freesentation 글꼴을 사용합니다.

## 시작하기

Windows 10 버전 2004 이상 또는 Windows 11, x64 기준입니다. [설치 파일](https://github.com/rottenbutcher/Read4Research/releases/latest/download/Read4Research-Setup-x64.exe)을 실행하고 시작 메뉴에서 Read4Research를 여세요. .NET 런타임은 실행 파일에 포함됩니다. 기본 설치 폴더는 `%LOCALAPPDATA%\Programs\Read4Research`이며 관리자 권한을 요구하지 않습니다. ARM64는 소스에서 별도로 빌드할 수 있으며 현재 배포 검증은 x64에서 수행했습니다.

설치 없이 사용하려면 [ZIP](https://github.com/rottenbutcher/Read4Research/releases/latest/download/Read4Research-win-x64.zip)을 쓰기 가능한 위치에 풀고 `Read4Research.exe`를 실행하세요. OneDrive를 이용할 때는 이 방식이 편리합니다.

업데이트할 때는 앱을 닫고 기존 앱 폴더에 설치하세요. 설치 프로그램은 `data`와 `paper_all`을 포함하지 않으며, 앱 제거 시에도 사용자 문헌과 기록을 지우지 않습니다.

처음 실행하면 예시 문헌과 미리 지정된 분류가 없는 빈 서재가 열립니다. **분류 관리 → Section 추가 → Subsection 추가**로 구조를 만든 뒤 사용하세요. Section 이름 변경과 Subsection 이름 변경·상위 Section 이동도 지원합니다.

1. **논문 추가 → PDF 선택**으로 파일을 가져옵니다. PDF는 `paper_all`로 복사됩니다.
2. 제목·저자·연도와 쉬운 핵심 내용을 입력합니다. 동일 이름의 MD가 PDF 옆에 있으면 함께 가져옵니다.
3. 논문 상세에서 **Markdown 생성**을 누르면 PDF와 같은 이름의 MD를 만듭니다. 기존 MD는 덮어쓰지 않습니다.
4. 섹션 보드에 카드를 끌어 놓고, 읽은 논문을 체크합니다. 메모는 입력 후 약 1초 뒤 자동 저장됩니다.

## 읽기와 배치

- 중요도: **핵심 / 일반 / 참고**. 같은 논문이 여러 섹션에 있어도 중요도는 함께 바뀝니다.
- 각 섹션 정렬: **직접 정한 순서 / 오래된 논문부터 / 최신 논문부터 / 중요도순**. 연도 미상 논문은 시간순에서 맨 뒤에 표시합니다.
- 다른 섹션으로 끌면 이동합니다. **Shift + 끌기**는 원래 섹션에도 남깁니다.
- 직접 정한 순서에서는 다른 카드 앞에 놓아 순서를 조정합니다. 자동 정렬에서는 선택한 기준을 유지합니다.
- 상세 창의 **섹션 배치** 체크박스로 여러 절에 배치할 수도 있습니다.
- 읽기 순서 화면의 ↑ / ↓는 수동 순서를 바꾸며 해당 섹션을 직접 정한 순서로 전환합니다.
- 핵심 contribution, 내가 이해한 요점, 내 논문에서의 역할, 읽기 메모를 별도로 저장합니다. 이전 수정본은 **이전 메모 기록**에서 볼 수 있습니다.
- 서재 관리에서 섹션 추가, 기록 백업, 백업 기록 합치기를 할 수 있습니다.

## 이미지 메모

논문 상세의 읽기 메모 아래 **이미지 메모** 영역을 클릭하고 `Ctrl+V`를 누르거나 **이미지 붙여넣기** 버튼을 사용하세요. 캡처·복사한 그림을 여러 개 추가하고, 각 그림 아래에 설명과 쪽수·그림 번호를 기록할 수 있습니다. **이미지 파일 추가**도 지원합니다. 설명 칸에서는 일반 텍스트 붙여넣기도 그대로 사용할 수 있습니다.

이미지와 설명은 자동 저장되며 다음 실행에도 유지됩니다. 이미지는 `paper_all/_note_images`에 PNG로 저장됩니다. **이전 메모 기록**에서 이전 설명과 삭제한 이미지 메모를 확인할 수 있도록 원본 이미지 파일은 유지합니다. JSON 기록 백업에는 설명과 이미지 경로만 포함되므로 다른 PC로 옮기거나 백업할 때 `paper_all`도 함께 복사하세요. 같은 논문의 이미지 메모 목록을 두 PC에서 동시에 수정하면 마지막 기록의 목록이 표시됩니다.

이미지 파일은 20MB 이하를 지원하며, 매우 큰 이미지는 필요한 부분만 캡처해서 추가하세요.

## Markdown 변환

문자가 들어 있는 PDF는 PdfPig로 텍스트를 추출합니다. 텍스트가 부족한 페이지는 Windows OCR로 처리하며, 원본 페이지 이미지를 `paper_all/_md_assets`에 저장해 MD에 연결합니다. OCR은 영어를 우선 사용하고, 사용할 수 없으면 Windows 사용자 언어를 시도합니다. OCR을 사용할 수 없거나 문자를 인식하지 못한 페이지는 이미지로 남기고 결과에 표시합니다.

수식, 표, 다단 읽기 순서와 그림의 의미는 자동으로 완벽히 복원되지 않습니다. 텍스트 추출 페이지의 그림은 PDF에서 확인하세요. 앱 안의 Markdown 읽기는 텍스트 보기입니다. 변환은 모두 이 PC에서 처리하며 외부 AI API로 논문을 보내지 않습니다. 변환 취소 시 완성되지 않은 MD는 저장하지 않습니다.

## 다른 PC에서 이어 읽기

`Read4Research.exe`, `data`, `paper_all`이 있는 **폴더 전체**를 OneDrive 등에 넣으세요. 다른 PC에서 동기화 완료 후 같은 폴더의 EXE를 실행하면 읽기 상태와 메모를 이어서 사용할 수 있습니다. 원문을 오프라인에서도 열려면 폴더를 **항상 이 장치에 유지**로 설정하세요.

앱이 표시하는 ‘저장됨’은 로컬 저장 완료이며 클라우드 업로드 완료를 뜻하지 않습니다. 동기화 서비스의 상태도 확인하세요. 두 PC에서 서로 다른 항목을 수정한 기록은 합쳐집니다. 같은 항목을 동시에 수정하면 기록 순서에 따라 하나가 표시되며, 메모의 이전 값은 기록에 보존됩니다.

실행 파일 옆에 자동 생성되는 폴더:

```text
Read4Research.exe
data/
  catalog.json
  events/          # 변경마다 별도 파일을 추가
paper_all/
  논문이름.pdf
  논문이름.md
  _md_assets/
```

경로는 서재 폴더 기준 상대 경로입니다. 특정 드라이브 문자나 사용자 계정 경로를 요구하지 않습니다. 기록 백업은 JSON 메타데이터이며 PDF·MD는 포함하지 않습니다. 원문을 보존하려면 `paper_all`도 백업하세요.

## 소스에서 빌드

Windows와 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)가 필요합니다.

```powershell
dotnet run --project tests/Read4Research.Tests/Read4Research.Tests.csproj
./scripts/publish.ps1
```

완성된 배포 폴더: `artifacts/Read4Research-win-x64`.

개발 중 실제 서재와 분리하려면:

```powershell
dotnet run --project src/Read4Research.Desktop/Read4Research.Desktop.csproj -- --data-root C:\Temp\Read4Research-test
```

## GitHub에 올리기

이 저장소는 앱 소스와 빈 서재를 포함합니다. 원문 논문, 기존 요약, 개인 메모·읽기 기록은 포함하지 않습니다. Section과 Subsection은 사용자가 직접 구성합니다.

[Read4Research 저장소](https://github.com/rottenbutcher/Read4Research)에 올리는 방법은 [업로드 안내](GITHUB.md)를 참조하세요. EXE와 런타임은 Git에 넣지 않고 빌드 결과 또는 GitHub Release 첨부 파일로 배포합니다.

## 라이선스

앱 소스: MIT. [Freesentation](https://github.com/Freesentation/freesentation): SIL OFL 1.1. PdfPig: Apache 2.0. 글꼴과 라이브러리 고지는 [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) 및 `licenses`에 있습니다.

## 내 논문에서의 역할

논문 상세 화면에서 인용할 Section/Subsection, 뒷받침할 주장, 인용 목적(배경·방법·비교·한계), 근거 쪽수 또는 인용 문장 초안을 기록하세요. 이 항목은 자동 저장, 검색, 이전 메모 기록, 백업·동기화에 포함됩니다. 기존 읽기 메모와는 별도로 관리되며 내용을 자동으로 옮기거나 생성하지 않습니다.
