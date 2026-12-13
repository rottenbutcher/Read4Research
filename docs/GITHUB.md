# GitHub 업로드

저장소: https://github.com/rottenbutcher/Read4Research

로컬 저장소는 원격 main의 기존 LICENSE 커밋을 기반으로 준비되어 있습니다. origin도 위 주소로 연결되어 있습니다. 코드의 커밋과 push는 아직 실행하지 않았습니다.

현재 폴더에서 PowerShell로 실행합니다.

```powershell
git add .
git status --short
git commit -m "Add Read4Research desktop app"
git log -1 --format=full
git push -u origin main
```

이 저장소에만 적용한 작성자 설정:

```text
name: rottenbutcher
email: 107749463+rottenbutcher@users.noreply.github.com
```

이 이메일은 원격 저장소의 초기 커밋에 실제 사용된 GitHub noreply 주소입니다. 전체 PC의 Git 설정은 바꾸지 않았습니다. 이후 다른 폴더에서 새로 클론하면 필요에 따라 다음 설정을 그 저장소에서 적용하세요.

```powershell
git config --local user.name "rottenbutcher"
git config --local user.email "107749463+rottenbutcher@users.noreply.github.com"
```

GPT/Codex를 커밋 작성자나 공동 작성자로 추가하지 않습니다. 위 commit 명령에는 Co-authored-by 항목이 없으며, git log 결과에서 Author, Commit, 메시지를 확인할 수 있습니다. 앱 소스의 글꼴·라이브러리 라이선스 고지는 그대로 보존합니다.

[GitHub의 작성자 이메일 안내](https://docs.github.com/en/account-and-profile/how-tos/contribution-settings/troubleshooting-missing-contributions), [공동 작성자 표시 안내](https://docs.github.com/en/pull-requests/how-tos/commit-changes/creating-a-commit-with-multiple-authors).

git status에 실제 논문이나 읽기 기록이 포함되지 않는지 확인하세요. data, paper_all, reference, PDF, EXE, ZIP, 빌드 중간 파일은 .gitignore에 포함되어 있습니다. 공개용 앱은 예시 문헌과 기본 분류 없이 시작합니다.

실행 파일 배포는 GitHub Actions의 Read4Research-win-x64 artifact 또는 로컬 artifacts/Read4Research-win-x64.zip을 사용하세요. ZIP은 GitHub Releases 첨부 파일로 올릴 수 있습니다. 소스 push는 Release를 자동으로 공개하지 않습니다.
