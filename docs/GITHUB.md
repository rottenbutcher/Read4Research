# GitHub에 새 버전 올리기

저장소: https://github.com/rottenbutcher/Read4Research

소스와 버전 태그를 push하면 GitHub Actions가 테스트 → 빌드 → 설치 파일 생성 → Releases 게시를 수행합니다. README의 다운로드 링크는 항상 최신 정식 릴리스의 같은 파일명을 가리킵니다.

## 2.3.0 업로드

이 저장소 폴더에서 PowerShell을 열고 실행합니다. 아래 명령은 사용자가 직접 실행하는 게시 단계입니다.

```powershell
git status --short
git add README.md .github docs installer scripts src tests
git commit -m "Release 2.3.0 with image notes and Windows installer"
if ($LASTEXITCODE -ne 0) { throw "Commit failed. Stop and check the message." }
git tag -a v2.3.0 -m "Read4Research 2.3.0"
if ($LASTEXITCODE -ne 0) { throw "Tag creation failed. Do not overwrite an existing release tag." }
git push --atomic origin main v2.3.0
```

[Actions](https://github.com/rottenbutcher/Read4Research/actions)의 태그 실행이 성공하면 [Releases](https://github.com/rottenbutcher/Read4Research/releases)에 아래 파일이 공개됩니다.

- `Read4Research-Setup-x64.exe`: Windows 설치 프로그램
- `Read4Research-win-x64.zip`: 설치 없이 사용하는 배포 폴더
- `SHA256SUMS.txt`: 위 파일의 SHA-256 해시

첫 릴리스가 게시되기 전까지 README의 다운로드 링크는 동작하지 않습니다. main만 push하면 빌드 결과만 생성하며, 버전 태그를 push해야 Releases에 게시됩니다. 별도의 개인 액세스 토큰이나 GitHub CLI 설치는 필요하지 않습니다. 워크플로의 릴리스 작업만 저장소 쓰기 권한을 사용합니다.

## 다음 버전

1. 데스크톱 프로젝트의 `Version`과 `docs/RELEASE_NOTES.md`를 갱신합니다.
2. 로컬 검증이 필요하면 `./scripts/package.ps1 -InstallCompiler`를 실행합니다. 결과는 `artifacts/release/`입니다.
3. 변경을 커밋하고 프로젝트 버전과 같은 태그를 만들어 push합니다. 예: 버전 `2.3.1` → `v2.3.1`.
4. Actions 성공 후 다운로드와 설치를 확인합니다. 기존 태그를 강제로 바꾸지 않습니다.

패키징은 매번 새로운 임시 폴더에서 빌드하며 빈 서재와 허용한 앱 파일만 포함하는지 검사합니다. `-InstallCompiler`는 Inno Setup이 없으면 공식 설치 파일의 해시·서명을 검증한 뒤 빌드 도구 폴더에 설치합니다. 직접 설치한 컴파일러는 `-CompilerPath`로 지정할 수 있습니다.

## 작성자와 공개 자료

이 저장소의 기존 작성자 설정:

```text
name: rottenbutcher
email: 107749463+rottenbutcher@users.noreply.github.com
```

새 클론에서 필요하면 해당 저장소에만 적용합니다.

```powershell
git config --local user.name "rottenbutcher"
git config --local user.email "107749463+rottenbutcher@users.noreply.github.com"
```

위 커밋에는 GPT/Codex 작성자나 공동 작성자 항목이 없습니다. 글꼴과 라이브러리의 라이선스 고지는 유지합니다.

실제 논문·읽기 기록·개인 이미지·빌드 결과는 소스에 포함하지 않습니다. 공개용 seed는 Section, Subsection, 논문, 배치가 모두 비어 있습니다. EXE와 ZIP은 Git 저장소가 아닌 Releases 첨부 파일로 배포합니다.

[GitHub 릴리스 링크 규칙](https://docs.github.com/en/repositories/releasing-projects-on-github/linking-to-releases)
