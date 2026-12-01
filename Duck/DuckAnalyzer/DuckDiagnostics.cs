using Microsoft.CodeAnalysis;

namespace DuckAnalyzer
{
    internal static class DuckDiagnostics
    {
        private const string CATEGORY = "DuckStandard";

        public static readonly DiagnosticDescriptor SwitchMissingDefault = create(
            "DUCK0001",
            "switch 문에 default가 없습니다",
            "모든 switch 문에는 default: 케이스가 있어야 합니다 (표준 20, 21)");

        public static readonly DiagnosticDescriptor MissingBraces = create(
            "DUCK0002",
            "중괄호가 생략되었습니다",
            "if/else/for/foreach/while/do 문에는 항상 중괄호를 사용해야 합니다 (표준 II-3)");

        public static readonly DiagnosticDescriptor TargetTypedNew = create(
            "DUCK0003",
            "target-typed new 금지",
            "new() 대신 new 뒤에 자료형을 명시해야 합니다 (표준 50)");

        public static readonly DiagnosticDescriptor NullCoalescing = create(
            "DUCK0004",
            "null 병합 연산자 금지",
            "null 병합 연산자 '{0}'를 사용할 수 없습니다 (표준 48)");

        public static readonly DiagnosticDescriptor UsingDeclaration = create(
            "DUCK0005",
            "using 선언 금지",
            "using 선언 대신 using 문을 사용해야 합니다 (표준 49)");

        public static readonly DiagnosticDescriptor OutVariableInArgument = create(
            "DUCK0006",
            "인자 목록 안의 out 변수 선언 금지",
            "out 변수는 별도의 라인에 먼저 선언해야 합니다 (표준 47)");

        public static readonly DiagnosticDescriptor MultipleVariablesPerLine = create(
            "DUCK0007",
            "한 줄에 변수 하나만 선언",
            "한 문장에서 여러 변수를 선언할 수 없습니다 (표준 II-4)");

        public static readonly DiagnosticDescriptor NonGenericCollection = create(
            "DUCK0008",
            "비제네릭 컬렉션 사용 금지",
            "System.Collections의 '{0}' 대신 System.Collections.Generic 컨테이너를 사용해야 합니다 (표준 34)");

        public static readonly DiagnosticDescriptor AsyncVoid = create(
            "DUCK0009",
            "async void 금지",
            "async void 대신 async Task를 사용해야 합니다. 이벤트 핸들러만 예외입니다 (표준 37)");

        public static readonly DiagnosticDescriptor AsyncSuffix = create(
            "DUCK0010",
            "async 메서드에 Async 접미사 금지",
            "메서드 '{0}'의 이름 끝에 Async를 붙이지 않습니다 (표준 38)");

        public static readonly DiagnosticDescriptor ReturnNullWithoutOrNull = create(
            "DUCK0011",
            "null을 반환하는 함수 이름에 OrNull 필요",
            "메서드 '{0}'가 null을 반환할 수 있으므로 이름 끝에 OrNull을 붙여야 합니다 (표준 43, 44)");

        public static readonly DiagnosticDescriptor NullableParameterWithoutOrNull = create(
            "DUCK0012",
            "null 허용 매개변수 이름에 OrNull 필요",
            "null을 허용하는 매개변수 '{0}'의 이름 끝에 OrNull을 붙여야 합니다 (표준 41, 42)");

        public static readonly DiagnosticDescriptor RecursiveSuffix = create(
            "DUCK0013",
            "재귀 함수 이름에 Recursive 필요",
            "재귀 메서드 '{0}'의 이름은 Recursive로 끝나야 합니다 (표준 23)");

        public static readonly DiagnosticDescriptor EnumNaming = create(
            "DUCK0014",
            "열거형 이름 규칙",
            "열거형 '{0}'의 이름은 E로 시작하는 PascalCase여야 하며, 비트 플래그는 Flags로 끝나야 합니다 (표준 11, 30)");

        public static readonly DiagnosticDescriptor PrivateFieldPrefix = create(
            "DUCK0015",
            "private 멤버 변수 이름",
            "private 멤버 변수 '{0}'의 이름은 '{1}'로 시작하는 PascalCase여야 합니다 (표준 8, 13)");

        public static readonly DiagnosticDescriptor ConstantNaming = create(
            "DUCK0016",
            "상수 이름",
            "상수 '{0}'의 이름은 UPPER_CASE_WITH_UNDERSCORES여야 합니다 (표준 4)");

        public static readonly DiagnosticDescriptor BoolLocalPrefix = create(
            "DUCK0017",
            "bool 변수 이름",
            "bool 변수 '{0}'의 이름은 b로 시작하는 camelCase여야 합니다 (표준 8)");

        private static DiagnosticDescriptor create(string id, string title, string message)
        {
            return new DiagnosticDescriptor(
                id,
                title,
                message,
                CATEGORY,
                DiagnosticSeverity.Warning,
                isEnabledByDefault: true);
        }
    }
}
