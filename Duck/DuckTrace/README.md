# DuckTrace 기능 및 코드 안내

DuckTrace는 C# 프로젝트를 빌드해 생성한 Roslyn SARIF 진단을 확인하고, 진단 위치와 로컬 Git 이력을 함께 살펴보는 WPF 도구다. 현재는 기획의 첫 실행 버전이며 전체 기획을 구현한 것은 아니다.

## 시작하기

1. Visual Studio에서 `Duck\Duck.slnx`의 `DuckTrace` 프로젝트를 실행하거나 다음 명령을 사용한다.

   ```powershell
   dotnet run --project Duck\DuckTrace\DuckTrace.csproj
   ```

2. **프로젝트 열기**에서 C# `.csproj` 파일을 선택하고 **분석**을 누른다.
3. 신뢰할 수 있는 프로젝트인지 확인한 뒤 빌드 실행에 동의한다.
4. 진단을 선택해 소스와 Git 이력을 확인한다. 검색창은 규칙 ID, 수준, 메시지, 경로를 필터링하며 표시 중인 진단 수를 보여준다.
   Git 이력 탭에서 커밋을 선택하면 해당 파일의 diff가 표시된다. 초록색은 추가, 빨간색은 삭제, 파란색은 변경 구간이다.
5. **SARIF 저장**으로 생성된 원본 SARIF를 저장할 수 있다. 화면의 검색 필터는 내보낸 결과에 적용되지 않는다.

분석은 대상 프로젝트에서 `dotnet build -t:Rebuild`와 복원을 실행한다. **빌드 대상은 MSBuild 작업이나 기타 임의 코드를 실행할 수 있으므로 신뢰하는 프로젝트만 선택한다.** .NET SDK, Git 및 대상 프로젝트에 필요한 빌드 도구가 필요하다.

DuckAnalyzer는 모든 프로젝트에 자동 삽입되지 않는다. 대상 프로젝트가 `DuckAnalyzer.props` 등을 통해 분석기를 참조하고 빌드에서 실행해야 DuckAnalyzer 진단이 나온다. 진단 심각도는 대상 프로젝트의 `.editorconfig`와 빌드 설정을 따른다.

## 화면별 기능

| 위치 | 기능 |
|---|---|
| 상단 | 프로젝트 선택, 분석 시작·취소, SARIF 저장, 진단 검색 |
| 왼쪽 목록 | 규칙 ID, 수준, 메시지, 파일, 줄 표시 |
| 진단 / 소스 탭 | 진단 설명과 디스크의 현재 소스 주변 표시 |
| Git 이력 탭 | 선택한 줄의 blame, 파일 관련 최근 커밋 20개와 선택한 커밋의 파일 diff |
| 빌드 출력 탭 | 빌드 표준 출력과 오류 출력 |
| 검사 범위 탭 | 수동 검토 대상과 현재 기능의 한계 |
| 하단 | 진행 상태, 빌드 종료 코드, 오류 및 결과 불완전 가능성 |

blame은 마지막 변경 단서이며 위반을 도입한 커밋이라는 뜻이 아니다. 파일에 커밋되지 않은 변경이 있으면 줄 매칭이 불확실하므로 blame을 생략한다. 파일 이력은 계속 표시하며 diff에는 커밋된 변경만 포함된다. diff는 해당 파일만 대상으로 하고 merge 커밋은 첫 번째 부모와 비교한다. 소스 탭은 분석 당시 스냅샷이 아니라 선택 시점의 디스크 파일을 표시한다.

## 코드 위치

| 파일 | 역할 |
|---|---|
| `App.xaml` | WPF 애플리케이션과 Fluent 리소스 |
| `MainWindow.xaml` | 화면 구성 |
| `MainWindow.xaml.cs` | 사용자 입력, 분석·조회 취소, 진단 필터 및 화면 상태 |
| `BuildAnalysisService.cs` | 프로젝트 빌드 실행, SARIF 2.1 수집 및 진단 파싱 |
| `AnalysisResult.cs` | 빌드 결과, SARIF, 진단 목록과 안내 |
| `TraceDiagnostic.cs` | 진단 정보와 소스 주변 표시 |
| `GitHistoryService.cs`, `GitHistory.cs`, `GitCommit.cs` | Git 저장소 확인, 변경 여부, blame, 커밋 목록과 선택한 커밋의 diff |
| `DiffLine.cs` | diff 줄의 표시 종류 구분 |
| `ProcessRunner.cs`, `ProcessResult.cs` | 셸 없이 인자를 전달하는 외부 프로세스 실행 및 결과 |
| `..\DuckTrace.Tests\Program.cs` | 실제 DuckAnalyzer 빌드 진단과 임시 Git 저장소를 이용한 서비스 테스트 |

## 서비스 테스트

저장소 루트에서 다음을 실행한다. 테스트는 임시 프로젝트와 임시 Git 저장소를 만들고 완료 후 정리한다.

```powershell
dotnet run --project Duck\DuckTrace.Tests\DuckTrace.Tests.csproj -- (Resolve-Path Duck\DuckAnalyzer\DuckAnalyzer.csproj).Path
```

Git 이력과 diff만 검증하려면 분석기 경로 대신 `--git-only`를 전달한다.

## 현재 한계 및 미구현

- `.sln`/`.slnx` 전체 분석은 지원하지 않으며 `.csproj` 하나를 빌드한다. 프로젝트 참조가 있는 빌드는 동일한 SARIF 경로를 공유하므로 결과가 덮어써지거나 일부만 포함될 수 있다. 빌드 출력도 확인해야 한다.
- 빌드에서 실행되는 컴파일러와 연결된 분석기의 결과만 표시한다. 빌드·복원 단계의 모든 오류가 SARIF에 포함되는 것은 아니며, 진단이 없다고 위반이 없음을 보장하지 않는다.
- SARIF의 첫 번째 물리적 위치만 표시한다. 외부 기준 URI 등 모든 SARIF 위치 표현은 아직 지원하지 않는다.
- 베이스라인, Git 기준 비교, 도입 커밋 탐색, 억제(`.ducktrace\suppressions.json`), Markdown 리포트는 GUI와 CLI(`DuckTrace.Cli`: analyze/baseline/origin/suppress)에 구현되어 있다. 도입 커밋은 이름 변경·다른 줄 변경이 원인인 위반에서는 틀릴 수 있는 단서이다.
- 자동 수정, .editorconfig 편집 UI, 검토 체크리스트, HTML 리포트, 작성자별 통계, 자동 재분석, 우선순위 추천은 **미구현**이다. 다크 모드와 GUI 흐름은 눈으로 검증하지 않았다.
- 파일 이력은 최근 20개만 표시하며 이름 변경 이전의 이력은 추적하지 않는다. 프로젝트·파일 트리는 미구현이다.
- 외부 입력 검증, 예외 처리, `Debug.Assert`의 충분성은 자동으로 보장하지 않는다. DuckAnalyzer의 검사 범위와 오탐 가능성은 `..\DuckAnalyzer\IMPLEMENTATION.md`를 참조한다.
- 분석 결과에는 빌드 당시 디스크의 코드가 사용된다. Visual Studio에 저장하지 않은 편집 내용은 포함되지 않는다.
