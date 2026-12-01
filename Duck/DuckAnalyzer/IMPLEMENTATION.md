# DuckAnalyzer 구현 정리

## 1. 목적

`C# 코딩 표준.md`(POCU C# 코딩 표준)와 `코딩 표준 기반 SW 품질 향상 방안.md`의 규칙을 Roslyn 분석기로 구현하여, 코드 작성·빌드 시점에 위반을 자동으로 검출하고 빌드 오류로 강제한다.

품질 향상 방안 문서의 핵심 철학(null 계약의 명시, 내부 계약 위반은 버그로 간주, 숨기지 않고 빠르게 발견)을 `OrNull` 명명 규칙, `default` 필수, 중괄호 필수 등 기계적으로 검사 가능한 규칙으로 옮겼다.

## 2. 구성

위치: `Duck\DuckAnalyzer\`

| 파일 | 역할 |
|------|------|
| `DuckAnalyzer.csproj` | 분석기 프로젝트 (netstandard2.0, `Microsoft.CodeAnalysis.CSharp` 4.8.0) |
| `DuckAnalyzer.props` | 소비 프로젝트가 Import하면 분석기를 `Analyzer`로 참조하도록 하는 파일 |
| `DuckDiagnostics.cs` | 규칙(DUCK0001~0017) 정의. 카테고리 `DuckStandard`, 기본 심각도 Warning |
| `SyntaxStyleAnalyzer.cs` | 구문 기반 규칙 (DUCK0001~0008) |
| `NullContractAnalyzer.cs` | null 계약 규칙 (DUCK0011, 0012) |
| `NamingAndMethodAnalyzer.cs` | 이름·메서드 규칙 (DUCK0009, 0010, 0013~0017) |
| `README.md` | 사용법과 규칙 요약 |

루트 `.editorconfig`에는 다음 설정을 추가했다.

```ini
dotnet_analyzer_diagnostic.category-DuckStandard.severity = error
```

## 3. 규칙 목록

| ID | 내용 | 표준 항목 |
|----|------|-----------|
| DUCK0001 | `switch`에 `default:` 필수 | 20, 21 |
| DUCK0002 | `if/else/for/foreach/while/do` 중괄호 필수 (`else if` 체인은 허용) | II-3 |
| DUCK0003 | target-typed `new()` 금지 | 50 |
| DUCK0004 | `??`, `??=` 금지 | 48 |
| DUCK0005 | `using` 선언 금지 (using 문 사용) | 49 |
| DUCK0006 | 인자 목록 안의 `out` 변수 선언 금지 | 47 |
| DUCK0007 | 한 문장에 변수 하나 (지역 변수, 필드) | II-4 |
| DUCK0008 | 비제네릭 `System.Collections` 형식 금지 | 34 |
| DUCK0009 | 이벤트 핸들러(`(object, EventArgs 파생)`) 외 `async void` 금지 | 37 |
| DUCK0010 | async 메서드의 `Async` 접미사 금지 (override, 명시적 인터페이스 구현 제외) | 38 |
| DUCK0011 | `null`을 반환하는 메서드(`return null`, `=> null`, `T?` 반환)는 `OrNull` 접미사 필요 | 43, 44 |
| DUCK0012 | null 허용 매개변수(`= null`, `T?`)는 `OrNull` 접미사 필요 | 41, 42 |
| DUCK0013 | 자기 자신을 호출하는 메서드는 `Recursive` 접미사 필요 | 23 |
| DUCK0014 | enum은 `E` + 대문자로 시작, `[Flags]`는 `Flags`로 끝남 | 11, 30 |
| DUCK0015 | private 인스턴스 필드는 `m` + PascalCase, bool은 `mb` + PascalCase | 8, 13 |
| DUCK0016 | 상수(`const`)는 UPPER_CASE_WITH_UNDERSCORES | 4 |
| DUCK0017 | bool 지역 변수는 `b` + PascalCase | 8 |

인터페이스 `I` 접두사 등 나머지 명명 규칙은 기존 `.editorconfig`의 naming rule이 담당한다.

## 4. 적용 방법

강제할 프로젝트의 `.csproj`에 추가한다.

```xml
<Import Project="..\DuckAnalyzer\DuckAnalyzer.props" />
```

- 위반 시 빌드가 실패한다(`.editorconfig`에서 `error`).
- 기존 코드에 점진적으로 적용하려면 `.editorconfig`에서 심각도를 낮춘다.

```ini
dotnet_diagnostic.DUCK0008.severity = warning
dotnet_diagnostic.DUCK0015.severity = none
```

- 현재는 어떤 기존 프로젝트도 Import하지 않았으므로 기존 빌드에는 영향이 없다.
- 분석기 프로젝트는 아직 어느 `.sln`에도 포함되어 있지 않다.

## 5. 검증

- `dotnet build Duck\DuckAnalyzer\DuckAnalyzer.csproj`가 오류 0개로 성공했다.
- 위반 코드를 의도적으로 넣은 임시 샘플 프로젝트에서 위반한 줄마다 경고가 발생했고, 이벤트 핸들러인 `async void`는 경고가 없었다.
- 임시 샘플은 저장소에 포함하지 않았다.
- 아직 확인하지 못한 것: `.editorconfig`의 `error` 승격 동작, 실제 기존 프로젝트에 적용했을 때의 위반 규모.

## 6. 한계와 향후 과제

- 구문·단순 의미 분석 기반이므로 `null` 반환 판단은 `return null` 리터럴과 `T?` 반환 타입에 한정된다. 삼항식 등 간접 null 반환은 검출하지 못한다.
- 표준 중 다음 항목은 아직 구현하지 않았다.
  - 파일 이름과 클래스 이름 일치, 클래스당 파일 하나, partial 파일 이름 규칙
  - 클래스 내부 선언 순서(필드 → 프로퍼티 → 생성자 → 메서드)
  - `Debug.Assert` 사용 여부, 개체 초기자 금지, `var` 사용 제한
  - 파일 범위 namespace, 변수 가리기, 인라인 람다 길이, 싱글턴 금지
  - 외부 경계 검증과 예외 처리 위치 (정적 분석으로 판단하기 어려워 코드 리뷰 대상)
- 향후에는 분석기 단위 테스트 프로젝트(`Microsoft.CodeAnalysis.Testing`) 추가와 일부 규칙의 Code Fix 제공을 고려할 수 있다.
