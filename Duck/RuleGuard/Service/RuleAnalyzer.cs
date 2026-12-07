using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.IO;
using RuleGuard;

namespace RuleGuard.Service
{
    internal sealed class RuleAnalyzer
    {
        private static readonly IReadOnlyList<MetadataReference> SYSTEM_REFERENCES = loadMetadataReferences();
        public List<CodeIssue> Analyze(string filePath, IReadOnlyList<string> originalLines, IReadOnlyList<string> currentLines, CancellationToken cancellationToken)
        {
            List<CodeIssue> issues = new List<CodeIssue>();
            if (!string.Equals(Path.GetExtension(filePath), ".cs", StringComparison.OrdinalIgnoreCase))
            {
                return issues;
            }

            HashSet<int> changedLines = DifferenceEngine.GetChangedLineNumbers(originalLines, currentLines);
            if (changedLines.Count == 0)
            {
                return issues;
            }

            string currentText = string.Join(Environment.NewLine, currentLines);
            SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(currentText, new CSharpParseOptions(LanguageVersion.Preview), filePath);
            CSharpCompilation compilation = CSharpCompilation.Create(
                "RuleGuardAnalysis",
                new[] { syntaxTree },
                SYSTEM_REFERENCES,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
            SemanticModel semanticModel = compilation.GetSemanticModel(syntaxTree, true);
            SyntaxNode syntaxRoot = syntaxTree.GetRoot();

            foreach (MethodDeclarationSyntax method in syntaxRoot.DescendantNodes().OfType<MethodDeclarationSyntax>())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (method.Body == null || !containsChangedLine(method.Span, syntaxTree, changedLines))
                {
                    continue;
                }

                IMethodSymbol? methodSymbolOrNull = semanticModel.GetDeclaredSymbol(method);
                if (methodSymbolOrNull == null)
                {
                    continue;
                }

                List<InvocationExpressionSyntax> ioCalls = getIoCalls(method, semanticModel);
                ECodeRegion region = classifyMethod(method, methodSymbolOrNull, ioCalls.Count > 0 || hasPInvoke(method, methodSymbolOrNull));
                analyzeBoundaryRules(method, methodSymbolOrNull, ioCalls, semanticModel, syntaxTree, changedLines, filePath, issues);
                analyzeInternalRules(method, methodSymbolOrNull, semanticModel, syntaxTree, changedLines, filePath, issues);
                analyzeSharedContracts(method, methodSymbolOrNull, region, syntaxTree, changedLines, filePath, issues);
                analyzeSwitchRules(method, semanticModel, syntaxTree, changedLines, filePath, issues);
                analyzeStyleRules(method, region, syntaxTree, changedLines, filePath, issues);

                int statementCount = method.DescendantNodes().OfType<StatementSyntax>().Count();
                if (ioCalls.Count > 0 && statementCount >= 6)
                {
                    addIssue(issues, "RG100", "경계/내부 혼재", EIssueSeverity.Info, ECodeRegion.Review, method.Identifier.GetLocation(), syntaxTree, changedLines, filePath,
                        "외부 I/O와 여러 내부 상태 변경이 한 메서드에 함께 있습니다. 경계 어댑터와 내부 로직을 분리할지 검토하세요.");
                }
            }

            return issues
                .GroupBy(issue => string.Format("{0}:{1}:{2}", issue.RuleID, issue.LineNumber, issue.Message), StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(issue => issue.LineNumber)
                .ThenBy(issue => issue.RuleID, StringComparer.Ordinal)
                .ToList();
        }

        private static void analyzeBoundaryRules(MethodDeclarationSyntax method, IMethodSymbol methodSymbol, List<InvocationExpressionSyntax> ioCalls, SemanticModel semanticModel, SyntaxTree syntaxTree, HashSet<int> changedLines, string filePath, List<CodeIssue> issues)
        {
            ECodeRegion region = ioCalls.Count > 0 || hasPInvoke(method, methodSymbol) || isExplicitBoundary(method, methodSymbol) || methodSymbol.DeclaredAccessibility == Microsoft.CodeAnalysis.Accessibility.Public
                ? ECodeRegion.Boundary
                : ECodeRegion.Internal;
            if (region != ECodeRegion.Boundary)
            {
                return;
            }

            foreach (InvocationExpressionSyntax ioCall in ioCalls)
            {
                bool bIsHandled = method.DescendantNodes().OfType<TryStatementSyntax>()
                    .Any(tryStatement => tryStatement.Catches.Count > 0 && tryStatement.Block.Span.Contains(ioCall.Span));
                if (!bIsHandled)
                {
                    addIssue(issues, "RG101", "Boundary 예외 처리", EIssueSeverity.Warning, ECodeRegion.Boundary, ioCall.GetLocation(), syntaxTree, changedLines, filePath,
                        "외부 I/O 호출을 감싸는 try-catch가 없습니다. 시스템 경계에서 예외를 문맥과 함께 처리하세요.");
                }
            }

            foreach (IParameterSymbol parameter in methodSymbol.Parameters)
            {
                if (!isRawInput(parameter.Type))
                {
                    continue;
                }

                bool bIsUsed = method.DescendantNodes().OfType<IdentifierNameSyntax>()
                    .Any(identifier => string.Equals(identifier.Identifier.ValueText, parameter.Name, StringComparison.Ordinal));
                if (!bIsUsed)
                {
                    continue;
                }

                bool bIsValidated = hasInputValidation(method, parameter.Name, semanticModel);
                if (!bIsValidated)
                {
                    addIssue(issues, "RG102", "Boundary 입력 검증", EIssueSeverity.Warning, ECodeRegion.Boundary, parameter.Locations[0], syntaxTree, changedLines, filePath,
                        string.Format("외부 입력 '{0}'의 null·길이·유효성 검사 없이 사용합니다.", parameter.Name));
                }
            }
        }

        private static void analyzeInternalRules(MethodDeclarationSyntax method, IMethodSymbol methodSymbol, SemanticModel semanticModel, SyntaxTree syntaxTree, HashSet<int> changedLines, string filePath, List<CodeIssue> issues)
        {
            List<InvocationExpressionSyntax> ioCalls = getIoCalls(method, semanticModel);
            ECodeRegion region = classifyMethod(method, methodSymbol, ioCalls.Count > 0 || hasPInvoke(method, methodSymbol));
            if (region != ECodeRegion.Internal)
            {
                return;
            }

            foreach (IfStatementSyntax ifStatement in method.DescendantNodes().OfType<IfStatementSyntax>())
            {
                if (!containsReturn(ifStatement.Statement))
                {
                    continue;
                }

                string? guardedParameterOrNull = getNullGuardedParameterOrNull(ifStatement.Condition);
                if (guardedParameterOrNull == null || guardedParameterOrNull.EndsWith("OrNull", StringComparison.Ordinal))
                {
                    continue;
                }

                addIssue(issues, "RG201", "Internal 방어 코드", EIssueSeverity.Warning, ECodeRegion.Internal, ifStatement.IfKeyword.GetLocation(), syntaxTree, changedLines, filePath,
                    string.Format("내부 메서드가 '{0}' 매개변수의 null을 방어합니다. 계약상 non-null이면 Debug.Assert로 가정을 확인하세요.", guardedParameterOrNull));
            }

            foreach (CatchClauseSyntax catchClause in method.DescendantNodes().OfType<CatchClauseSyntax>())
            {
                bool bSwallowsException = catchClause.Block.Statements.Count == 0 || catchClause.Block.Statements.Any(statement => statement is ReturnStatementSyntax);
                if (bSwallowsException)
                {
                    addIssue(issues, "RG202", "Internal 예외 삼킴", EIssueSeverity.Error, ECodeRegion.Internal, catchClause.CatchKeyword.GetLocation(), syntaxTree, changedLines, filePath,
                        "내부 로직에서 예외를 삼키고 반환합니다. 예외를 숨기지 말고 불변식 위반을 드러내세요.");
                }
            }
        }

        private static void analyzeSharedContracts(MethodDeclarationSyntax method, IMethodSymbol methodSymbol, ECodeRegion region, SyntaxTree syntaxTree, HashSet<int> changedLines, string filePath, List<CodeIssue> issues)
        {
            foreach (IParameterSymbol parameter in methodSymbol.Parameters)
            {
                if (parameter.NullableAnnotation == NullableAnnotation.Annotated && !parameter.Name.EndsWith("OrNull", StringComparison.Ordinal))
                {
                    addIssue(issues, "RG301", "OrNull 계약", EIssueSeverity.Warning, region, parameter.Locations[0], syntaxTree, changedLines, filePath,
                        string.Format("null을 허용하는 매개변수 '{0}' 이름 끝에 OrNull을 붙이세요.", parameter.Name));
                }
            }

            bool bReturnsNull = method.DescendantNodes().OfType<ReturnStatementSyntax>()
                .Any(returnStatement => returnStatement.Expression != null && isNullExpression(returnStatement.Expression));
            if (bReturnsNull && !methodSymbol.Name.EndsWith("OrNull", StringComparison.Ordinal))
            {
                addIssue(issues, "RG302", "OrNull 계약", EIssueSeverity.Warning, region, method.Identifier.GetLocation(), syntaxTree, changedLines, filePath,
                    string.Format("null을 반환하는 메서드 '{0}' 이름 끝에 OrNull을 붙이세요.", methodSymbol.Name));
            }
        }

        private static void analyzeSwitchRules(MethodDeclarationSyntax method, SemanticModel semanticModel, SyntaxTree syntaxTree, HashSet<int> changedLines, string filePath, List<CodeIssue> issues)
        {
            foreach (SwitchStatementSyntax switchStatement in method.DescendantNodes().OfType<SwitchStatementSyntax>())
            {
                ITypeSymbol? switchedTypeOrNull = semanticModel.GetTypeInfo(switchStatement.Expression).Type;
                if (switchedTypeOrNull == null || switchedTypeOrNull.TypeKind != TypeKind.Enum)
                {
                    continue;
                }

                SwitchSectionSyntax? defaultSectionOrNull = switchStatement.Sections
                    .FirstOrDefault(section => section.Labels.Any(label => label is DefaultSwitchLabelSyntax));
                if (defaultSectionOrNull == null)
                {
                    addIssue(issues, "RG401", "Enum switch", EIssueSeverity.Warning, ECodeRegion.Internal, switchStatement.SwitchKeyword.GetLocation(), syntaxTree, changedLines, filePath,
                        "enum switch에 default 케이스가 없습니다. default에서 Debug.Fail 또는 예외로 새 enum 값을 드러내세요.");
                    continue;
                }

                bool bFailsExplicitly = defaultSectionOrNull.DescendantNodes().OfType<InvocationExpressionSyntax>()
                    .Any(invocation => invocation.Expression.ToString().Contains("Debug.Fail", StringComparison.Ordinal))
                    || defaultSectionOrNull.DescendantNodes().OfType<ThrowStatementSyntax>().Any();
                if (!bFailsExplicitly)
                {
                    addIssue(issues, "RG402", "Enum switch", EIssueSeverity.Warning, ECodeRegion.Internal, defaultSectionOrNull.GetLocation(), syntaxTree, changedLines, filePath,
                        "enum switch의 default가 새 값을 명시적으로 실패 처리하지 않습니다. Debug.Fail 또는 예외를 사용하세요.");
                }
            }
        }

        private static void analyzeStyleRules(MethodDeclarationSyntax method, ECodeRegion region, SyntaxTree syntaxTree, HashSet<int> changedLines, string filePath, List<CodeIssue> issues)
        {
            foreach (VariableDeclarationSyntax declaration in method.DescendantNodes().OfType<VariableDeclarationSyntax>())
            {
                if (declaration.Type.IsVar)
                {
                    addIssue(issues, "RG501", "명시적 문법", EIssueSeverity.Info, region, declaration.Type.GetLocation(), syntaxTree, changedLines, filePath,
                        "var 대신 변수 타입을 명시하세요.");
                }
            }

            foreach (BinaryExpressionSyntax coalesceExpression in method.DescendantNodes().OfType<BinaryExpressionSyntax>()
                .Where(expression => expression.IsKind(SyntaxKind.CoalesceExpression)))
            {
                addIssue(issues, "RG502", "명시적 문법", EIssueSeverity.Info, region, coalesceExpression.OperatorToken.GetLocation(), syntaxTree, changedLines, filePath,
                    "null 병합 연산자(??) 대신 명시적인 조건문으로 의도를 드러내세요.");
            }

            foreach (ImplicitObjectCreationExpressionSyntax objectCreation in method.DescendantNodes().OfType<ImplicitObjectCreationExpressionSyntax>())
            {
                addIssue(issues, "RG503", "명시적 문법", EIssueSeverity.Info, region, objectCreation.NewKeyword.GetLocation(), syntaxTree, changedLines, filePath,
                    "target-typed new() 대신 new 다음에 생성할 타입을 명시하세요.");
            }

            foreach (LocalDeclarationStatementSyntax usingDeclaration in method.DescendantNodes().OfType<LocalDeclarationStatementSyntax>()
                .Where(statement => !statement.UsingKeyword.IsKind(SyntaxKind.None)))
            {
                addIssue(issues, "RG504", "명시적 문법", EIssueSeverity.Info, region, usingDeclaration.UsingKeyword.GetLocation(), syntaxTree, changedLines, filePath,
                    "using 선언 대신 명시적인 using 블록을 사용하세요.");
            }
        }

        private static ECodeRegion classifyMethod(MethodDeclarationSyntax method, IMethodSymbol methodSymbol, bool bHasIO)
        {
            bool bExplicitBoundary = isExplicitBoundary(method, methodSymbol);
            bool bPublicEntryPoint = methodSymbol.DeclaredAccessibility == Microsoft.CodeAnalysis.Accessibility.Public;
            if (bExplicitBoundary || bHasIO || bPublicEntryPoint)
            {
                return ECodeRegion.Boundary;
            }

            return ECodeRegion.Internal;
        }

        private static bool isExplicitBoundary(MethodDeclarationSyntax method, IMethodSymbol methodSymbol)
        {
            if (hasBoundaryAttribute(method.AttributeLists) || methodSymbol.GetAttributes().Any(attribute => isBoundaryAttribute(attribute.AttributeClass)))
            {
                return true;
            }

            TypeDeclarationSyntax? containingTypeOrNull = method.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault();
            if (containingTypeOrNull == null)
            {
                return false;
            }

            INamedTypeSymbol? containingTypeSymbolOrNull = methodSymbol.ContainingType;
            return hasBoundaryAttribute(containingTypeOrNull.AttributeLists)
                || (containingTypeSymbolOrNull != null && containingTypeSymbolOrNull.GetAttributes().Any(attribute => isBoundaryAttribute(attribute.AttributeClass)));
        }

        private static bool hasBoundaryAttribute(SyntaxList<AttributeListSyntax> attributeLists)
        {
            foreach (AttributeListSyntax attributeList in attributeLists)
            {
                foreach (AttributeSyntax attribute in attributeList.Attributes)
                {
                    string[] nameParts = attribute.Name.ToString().Split('.');
                    string simpleName = nameParts[nameParts.Length - 1];
                    if (simpleName.EndsWith("Attribute", StringComparison.Ordinal))
                    {
                        simpleName = simpleName.Substring(0, simpleName.Length - "Attribute".Length);
                    }

                    if (string.Equals(simpleName, "Boundary", StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool isBoundaryAttribute(INamedTypeSymbol? attributeTypeOrNull)
        {
            if (attributeTypeOrNull == null)
            {
                return false;
            }

            return string.Equals(attributeTypeOrNull.Name, "BoundaryAttribute", StringComparison.Ordinal)
                || string.Equals(attributeTypeOrNull.Name, "Boundary", StringComparison.Ordinal);
        }

        private static List<InvocationExpressionSyntax> getIoCalls(MethodDeclarationSyntax method, SemanticModel semanticModel)
        {
            List<InvocationExpressionSyntax> ioCalls = new List<InvocationExpressionSyntax>();
            foreach (InvocationExpressionSyntax invocation in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                IMethodSymbol? invokedMethodOrNull = semanticModel.GetSymbolInfo(invocation).Symbol as IMethodSymbol;
                if (invokedMethodOrNull == null)
                {
                    continue;
                }

                string namespaceName = invokedMethodOrNull.ContainingType.ContainingNamespace.ToDisplayString();
                bool bIsIOCall = namespaceName.StartsWith("System.IO", StringComparison.Ordinal)
                    || namespaceName.StartsWith("System.Net", StringComparison.Ordinal)
                    || namespaceName.StartsWith("System.IO.Ports", StringComparison.Ordinal)
                    || namespaceName.StartsWith("System.Data", StringComparison.Ordinal)
                    || namespaceName.StartsWith("Microsoft.Data.SqlClient", StringComparison.Ordinal)
                    || namespaceName.StartsWith("System.Data.SqlClient", StringComparison.Ordinal)
                    || hasPInvokeAttribute(invokedMethodOrNull);
                if (bIsIOCall)
                {
                    ioCalls.Add(invocation);
                }
            }

            return ioCalls;
        }

        private static bool hasPInvoke(MethodDeclarationSyntax method, IMethodSymbol methodSymbol)
        {
            bool bHasSyntaxAttribute = method.AttributeLists.SelectMany(attributeList => attributeList.Attributes)
                .Any(attribute => attribute.Name.ToString().EndsWith("DllImport", StringComparison.Ordinal)
                    || attribute.Name.ToString().EndsWith("DllImportAttribute", StringComparison.Ordinal)
                    || attribute.Name.ToString().EndsWith("LibraryImport", StringComparison.Ordinal)
                    || attribute.Name.ToString().EndsWith("LibraryImportAttribute", StringComparison.Ordinal));
            if (bHasSyntaxAttribute)
            {
                return true;
            }

            return hasPInvokeAttribute(methodSymbol);
        }

        private static bool hasPInvokeAttribute(IMethodSymbol methodSymbol)
        {
            return methodSymbol.GetAttributes().Any(attribute => attribute.AttributeClass != null
                && (string.Equals(attribute.AttributeClass.Name, "DllImportAttribute", StringComparison.Ordinal)
                    || string.Equals(attribute.AttributeClass.Name, "LibraryImportAttribute", StringComparison.Ordinal)));
        }

        private static bool isRawInput(ITypeSymbol parameterType)
        {
            return parameterType.SpecialType == SpecialType.System_String
                || parameterType.TypeKind == TypeKind.Array
                || parameterType.SpecialType == SpecialType.System_Byte
                || parameterType.SpecialType == SpecialType.System_Int16
                || parameterType.SpecialType == SpecialType.System_Int32
                || parameterType.SpecialType == SpecialType.System_Int64
                || parameterType.SpecialType == SpecialType.System_Boolean;
        }

        private static bool hasInputValidation(MethodDeclarationSyntax method, string parameterName, SemanticModel semanticModel)
        {
            bool bHasNullOrLengthCheck = method.DescendantNodes().OfType<IfStatementSyntax>()
                .Any(ifStatement => ifStatement.Condition.ToString().Contains(parameterName, StringComparison.Ordinal)
                    && (ifStatement.Condition.ToString().Contains("null", StringComparison.Ordinal)
                        || ifStatement.Condition.ToString().Contains("Length", StringComparison.Ordinal)
                        || ifStatement.Condition is BinaryExpressionSyntax));
            if (bHasNullOrLengthCheck)
            {
                return true;
            }

            foreach (InvocationExpressionSyntax invocation in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                IMethodSymbol? invokedMethodOrNull = semanticModel.GetSymbolInfo(invocation).Symbol as IMethodSymbol;
                if (invokedMethodOrNull != null && string.Equals(invokedMethodOrNull.Name, "ThrowIfNull", StringComparison.Ordinal)
                    && invocation.ArgumentList.Arguments.Any(argument => argument.Expression.ToString().Contains(parameterName, StringComparison.Ordinal)))
                {
                    return true;
                }
            }

            return false;
        }

        private static string? getNullGuardedParameterOrNull(ExpressionSyntax condition)
        {
            foreach (BinaryExpressionSyntax binaryExpression in condition.DescendantNodesAndSelf().OfType<BinaryExpressionSyntax>())
            {
                bool bIsEquality = binaryExpression.IsKind(SyntaxKind.EqualsExpression) || binaryExpression.IsKind(SyntaxKind.NotEqualsExpression);
                if (!bIsEquality)
                {
                    continue;
                }

                if (isNullExpression(binaryExpression.Left))
                {
                    return getIdentifierNameOrNull(binaryExpression.Right);
                }

                if (isNullExpression(binaryExpression.Right))
                {
                    return getIdentifierNameOrNull(binaryExpression.Left);
                }
            }

            foreach (IsPatternExpressionSyntax patternExpression in condition.DescendantNodesAndSelf().OfType<IsPatternExpressionSyntax>())
            {
                if (patternExpression.Pattern is ConstantPatternSyntax constantPattern && isNullExpression(constantPattern.Expression))
                {
                    return getIdentifierNameOrNull(patternExpression.Expression);
                }
            }

            return null;
        }

        private static string? getIdentifierNameOrNull(ExpressionSyntax expression)
        {
            if (expression is IdentifierNameSyntax identifierName)
            {
                return identifierName.Identifier.ValueText;
            }

            return null;
        }

        private static bool containsReturn(StatementSyntax statement)
        {
            return statement is ReturnStatementSyntax || statement.DescendantNodes().OfType<ReturnStatementSyntax>().Any();
        }

        private static bool isNullExpression(ExpressionSyntax expression)
        {
            return expression.IsKind(SyntaxKind.NullLiteralExpression)
                || expression is DefaultExpressionSyntax
                || expression is LiteralExpressionSyntax literalExpression && literalExpression.IsKind(SyntaxKind.DefaultLiteralExpression);
        }

        private static bool containsChangedLine(TextSpan span, SyntaxTree syntaxTree, HashSet<int> changedLines)
        {
            FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(span);
            int startLine = lineSpan.StartLinePosition.Line + 1;
            int endLine = lineSpan.EndLinePosition.Line + 1;
            for (int lineNumber = startLine; lineNumber <= endLine; lineNumber++)
            {
                if (changedLines.Contains(lineNumber))
                {
                    return true;
                }
            }

            return false;
        }

        private static void addIssue(List<CodeIssue> issues, string ruleID, string category, EIssueSeverity severity, ECodeRegion region, Location location, SyntaxTree syntaxTree, HashSet<int> changedLines, string filePath, string message)
        {
            FileLinePositionSpan lineSpan = location.GetLineSpan();
            int lineNumber = lineSpan.StartLinePosition.Line + 1;
            int columnNumber = lineSpan.StartLinePosition.Character + 1;
            if (!changedLines.Contains(lineNumber))
            {
                return;
            }

            string codeSnippet = syntaxTree.GetText().Lines[lineNumber - 1].ToString().Trim();
            issues.Add(new CodeIssue(ruleID, category, severity, region, lineNumber, columnNumber, filePath, message, codeSnippet));
        }

        private static IReadOnlyList<MetadataReference> loadMetadataReferences()
        {
            string? trustedAssembliesOrNull = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
            if (string.IsNullOrEmpty(trustedAssembliesOrNull))
            {
                return Array.Empty<MetadataReference>();
            }

            List<MetadataReference> references = new List<MetadataReference>();
            string[] assemblyPaths = trustedAssembliesOrNull.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
            foreach (string assemblyPath in assemblyPaths)
            {
                if (File.Exists(assemblyPath))
                {
                    references.Add(MetadataReference.CreateFromFile(assemblyPath));
                }
            }

            return references.AsReadOnly();
        }
    }
}
