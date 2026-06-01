# GhostVoice

GhostVoice는 매장 안내 방송용 TTS 도구입니다. 언어별 프로필을 만들고, 안내문을 순서대로 작성한 뒤, 필요한 순서만 직접 넘기거나 이어서 재생할 수 있습니다.

## 주요 기능

- 언어별 안내 프로필 관리
- 순서별 안내문 작성
- 순서별 미리듣기와 음성 준비
- 체크한 순서는 다음 안내까지 이어서 재생
- 재생 화면에서 이전/다음 순서 이동
- 라이트/다크 테마 지원
- 안내 데이터와 음성 데이터는 실행 파일 옆 `DATA` 폴더에 저장

## 사용 방법

1. 프로필 추가에서 이름, 언어, 목소리를 정합니다.
2. 프로필을 열고 안내 순서를 작성합니다.
3. 저장하면 재생에 필요한 음성이 준비됩니다.
4. 안내 재생에서 순서대로 재생합니다.

새 음성을 준비하려면 인터넷 연결이 필요할 수 있습니다.

## 개발 환경

- Windows
- .NET 10
- WPF
- HandyControls
- SQLite / linq2db
- EdgeTTS.DotNet
- NAudio

## 빌드

```powershell
dotnet build .\GhostVoice\GhostVoice.csproj
```

## 단일 파일 배포

```powershell
dotnet publish .\GhostVoice\GhostVoice.csproj -p:PublishProfile=win-x64-self-contained-single-file
```

결과 파일:

```text
GhostVoice\bin\Release\net10.0-windows\win-x64\publish\single-file\GhostVoice.exe
```

## 라이선스

GhostVoice는 MIT 라이선스로 배포됩니다.

사용한 외부 NuGet 패키지는 각 패키지의 라이선스를 따릅니다.
