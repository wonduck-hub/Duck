# DuckAnalyzer

POCU C# 코딩 표준과 "코딩 표준 기반 SW 품질 향상 방안"을 Roslyn 분석기로 강제한다.

## 적용 방법

강제할 프로젝트의 `.csproj`에 추가한다.

```xml
<Import Project="..\DuckAnalyzer\DuckAnalyzer.props" />
```

루트 `.editorconfig`가 `category-DuckStandard` 전체를 `error`로 지정하므로 위반 시 빌드가 실패한다.
기존 코드에 점진적으로 적용하려면 `.editorconfig`의 프로젝트별 섹션에서 `warning`으로 낮추거나 개별 규칙을 `none`으로 지정한다.

## 규칙

| ID | 내용 | 표준 |
|----|------|------|
| DUCK0001 | switch에 default 필수 | 20, 21 |
| DUCK0002 | if/else/for/foreach/while/do 중괄호 필수 | II-3 |
| DUCK0003 | target-typed `new()` 금지 | 50 |
| DUCK0004 | `??`, `??=` 금지 | 48 |
| DUCK0005 | using 선언 금지 | 49 |
| DUCK0006 | 인자 목록 안의 out 변수 선언 금지 | 47 |
| DUCK0007 | 한 문장에 변수 하나 | II-4 |
| DUCK0008 | 비제네릭 `System.Collections` 금지 | 34 |
| DUCK0009 | 이벤트 핸들러 외 `async void` 금지 | 37 |
| DUCK0010 | async 메서드의 `Async` 접미사 금지 | 38 |
| DUCK0011 | null을 반환하는 메서드는 `OrNull` 접미사 | 43, 44 |
| DUCK0012 | null 허용 매개변수는 `OrNull` 접미사 | 41, 42 |
| DUCK0013 | 재귀 메서드는 `Recursive` 접미사 | 23 |
| DUCK0014 | enum은 `E` 접두사, `[Flags]`는 `Flags` 접미사 | 11, 30 |
| DUCK0015 | private 멤버 변수 `m`/`mb` 접두사 | 8, 13 |
| DUCK0016 | 상수 UPPER_CASE_WITH_UNDERSCORES | 4 |
| DUCK0017 | bool 지역 변수 `b` 접두사 | 8 |

인터페이스 `I` 접두사 등 나머지 명명 규칙은 `.editorconfig`의 naming rule이 담당한다.
