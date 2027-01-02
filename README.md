# Duck

C#/.NET과 C++20 기반 개인 프로젝트를 한 저장소에서 관리하는 모노리포입니다.
2026년 3월에 시작했으며, 물리·게임 실험, 네이티브 데스크톱 앱, 개발 품질 자동화 도구를 포함합니다.

## 저장소 구조

| 경로 | 내용 |
| --- | --- |
| `Duck/` | .NET/C++ 프로젝트 대부분. 진입 솔루션은 `Duck/Duck.slnx` |
| `DuckLinux/` | Linux용 C++ 프로젝트 (`DuckStateViewer`) |
| `SarifOneDrive/` | SARIF 압축·업로드 스크립트, 문서, 테스트 |
| `.github/` | 주간 SARIF GitHub Actions 워크플로, 이슈 템플릿 |
| `.editorconfig`, `AGENTS.md` | 코드 스타일과 AI 코드 생성 규칙 |

## 프로젝트 지도

최근 커밋은 `main` 브랜치 기준입니다. 2026년 10월 이후 커밋이 없는 프로젝트는
실험·학습 단계로 보고 있으며, 필요 시 각 프로젝트 README를 참고하세요.

### 품질·분석 도구

| 프로젝트 | 기술 | 최근 커밋 | 역할 |
| --- | --- | --- | --- |
| DuckAnalyzer ([README](Duck/DuckAnalyzer/README.md)) | C# Roslyn (netstandard2.0) | 2026-12 | POCU C# 표준 분석기 (DUCK0001~0017) |
| DuckTrace ([README](Duck/DuckTrace/README.md)) | C# WPF, CLI, 테스트 | 2026-12 | SARIF 진단과 Git 이력 추적 |
| DuckMerge ([README](Duck/DuckMerge/README.md)) | C# WPF | 2026-12 | 텍스트 파일·Git 변경 파일 비교 |
| RuleGuard | C# WinForms (net11) | 2026-12 | 규칙 위반·커밋 메시지 점검 UI |
| DuckSarifMonitor | C# WinForms | 2026-11 | SARIF 대시보드 및 관리 |
| DuckAssert (`DuckLib`) | C# | 2026-12 | Debug/Assert 보조 라이브러리 |
| DLogger | C# | 2026-07 | BasicLogger |
| SarifOneDrive ([README](SarifOneDrive/README.md)) | Python, GitHub Actions | 2026-11 | SARIF ZIP을 OneDrive로 업로드 |

### 앱·시스템

| 프로젝트 | 기술 | 최근 커밋 | 역할 |
| --- | --- | --- | --- |
| DuckHex ([README](Duck/DuckHex/README.md)) | C++20, Win32, Direct3D 11, ImGui | 2026-11 | 대용량 파일용 Hex 편집기 |
| DHexEditor | C++, WinUI | 2026-07 | 초기 Hex 편집기 |
| DuckChat / DuckChatForm / DuckChatServer | C++20, C# WinUI3/WinForms | 2026-11 | 채팅 프로토콜, 서버, 클라이언트 |
| StreamIO / StreamIO.Host / StreamIO.Shared | .NET MAUI, WinForms, HIDMaestro, Windows.Graphics.Capture | 2027-01 | 모바일 입력 스트리밍, 화면 전송과 가상 컨트롤러 ([Host README](Duck/StreamIO.Host/README.md)) |
| DuckStateViewer | C++, CMake, ImGui (Linux) | 2026-09 | 시스템 상태 뷰어 |
| DuckLLM ([README](Duck/DuckLLM/README.md)) | C++, CMake, ONNX Runtime GenAI | 2026-09 | 로컬 LLM CLI |
| OnnxStudio / OnnxProjcet | C# WinUI3 / C++ WinUI | 2026-07 | ONNX 실험 UI |
| DAI | C# ONNX | 2026-06 | MobileNet 추론 샘플 |
| Communication | C# | 2026-05 | TCP 클라이언트·서버와 프로토콜 API |

### 실험·학습

| 프로젝트 | 기술 | 최근 커밋 | 역할 |
| --- | --- | --- | --- |
| Physics2D | C# | 2026-05 | 2D 물리 엔진 |
| PhysicsSimulator / TestPhysics2D / WatermelonGameMobile | C# WPF, MAUI | 2026-10 | 물리 시뮬레이터와 수박 게임 |
| DDirect3D11 ([README](Duck/DDirect3D11/README.md)) / DMedia | C# | 2026-05 | D3D11 래퍼, FFmpeg 연동 실험 |
| DStructLib | C++ | 2026-10 | LinkedList, Vector 등 자료구조 |
| DKernel / CPlusPlus | C++ | 2026-07 | 커널·I/O 학습 샘플 |
| TcpClientTest / TcpServerTest | C# | 2026-05 | TCP 통신 테스트 |
| kitronyxLogAnalyze | C# | 2026-03 | 로그 분석 테스트 |
| ProjectAssistant ([README](Duck/ProjectAssistant/README.md)) | C#, Blazor, MSSQL | 2026-07 | 학교 최종 프로젝트 |
| SampleProjects | C#, C++, MAUI | 2026-11 | 학교·학습용 샘플 모음 |
| PowerBI | Power BI | 2026-08 | GitHub 이슈 품질 리포트 |

## 빌드·실행

- **.NET**: 대부분 .NET 10 SDK를 사용합니다. 일부 프로젝트는 `net8.0-windows`
  (OnnxStudio, DuckChat) 또는 `net11.0-windows` (RuleGuard)를 대상으로 합니다.
  `Duck/Duck.slnx`를 Visual Studio에서 열거나 `dotnet build <프로젝트>.csproj`로 빌드합니다.
- **C++**: Visual Studio 2026(v145) 툴셋과 C++20을 사용합니다. C++/WinRT·Windows App SDK
  패키지는 `Duck/packages/`에 로컬로 복원된 것을 참조합니다.
- **DuckLLM**: CMake와 ONNX Runtime GenAI SDK가 별도로 필요합니다. 프로젝트 README를 참고하세요.
- `Duck/packages/CommunityToolkit.Mvvm.8.4.2`는 `ThreadTest`·`WormGame`이 `packages.config`로
  직접 참조하므로 저장소에 포함되어 있습니다.

## 테스트

- `Duck/DuckAnalyzer/DuckAnalyzer.Test`: Roslyn 분석기 단위 테스트
- `Duck/DuckTrace.Tests`: DuckTrace 서비스 테스트
- `SarifOneDrive/tests`: SARIF 업로드 스크립트 테스트

## 코딩 표준

- [AGENTS.md](AGENTS.md)에 정리된 POCU C# 코드 작성 규칙을 따릅니다.
- [.editorconfig](.editorconfig)가 명명·스타일 규칙과 진단 심각도를 제어합니다.
- C# 프로젝트는 `DuckAnalyzer`를 참조해 표준 위반을 빌드 단계에서 확인할 수 있습니다.

## 저장소 규칙

- `.vs/`, `obj/`, `bin/`, `*.user`, 로컬 NuGet 패키지(`Duck/packages/Microsoft.*/`)는 커밋하지 않습니다.
- 기능 작업은 `feature/<주제>` 브랜치에서 하고, `main`에 머지한 뒤 정리합니다.
- 커밋 메시지는 `fix:`, `add:`, `feat:` 등 접두어와 한국어 설명을 사용합니다.
- 새 프로젝트를 추가하면 이 README의 프로젝트 지도에 함께 등록합니다.
- 자동화 가능한 동작을 추가하면 테스트를 같은 프로젝트 또는 별도 테스트 프로젝트에 추가합니다.
