using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DuckAnalyzer
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NullContractAnalyzer : DiagnosticAnalyzer
    {
        private const string OR_NULL = "OrNull";

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
            DuckDiagnostics.ReturnNullWithoutOrNull,
            DuckDiagnostics.NullableParameterWithoutOrNull);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterSyntaxNodeAction(analyzeMethod, SyntaxKind.MethodDeclaration);
            context.RegisterSyntaxNodeAction(analyzeParameter, SyntaxKind.Parameter);
        }

        private static void analyzeMethod(SyntaxNodeAnalysisContext context)
        {
            MethodDeclarationSyntax method = (MethodDeclarationSyntax)context.Node;
            string name = method.Identifier.ValueText;

            if (name.EndsWith(OR_NULL))
            {
                return;
            }

            if (method.ReturnType is NullableTypeSyntax || returnsNullLiteral(method))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.ReturnNullWithoutOrNull,
                    method.Identifier.GetLocation(),
                    name));
            }
        }

        private static bool returnsNullLiteral(MethodDeclarationSyntax method)
        {
            if (method.ExpressionBody != null)
            {
                return method.ExpressionBody.Expression.IsKind(SyntaxKind.NullLiteralExpression);
            }

            if (method.Body == null)
            {
                return false;
            }

            foreach (ReturnStatementSyntax returnStatement in method.Body.DescendantNodes().OfType<ReturnStatementSyntax>())
            {
                if (returnStatement.Expression == null || !returnStatement.Expression.IsKind(SyntaxKind.NullLiteralExpression))
                {
                    continue;
                }

                if (getEnclosingFunction(returnStatement) == method)
                {
                    return true;
                }
            }

            return false;
        }

        private static SyntaxNode getEnclosingFunction(SyntaxNode node)
        {
            foreach (SyntaxNode ancestor in node.Ancestors())
            {
                if (ancestor is BaseMethodDeclarationSyntax
                    || ancestor is LocalFunctionStatementSyntax
                    || ancestor is AnonymousFunctionExpressionSyntax
                    || ancestor is AccessorDeclarationSyntax)
                {
                    return ancestor;
                }
            }

            return null;
        }

        private static void analyzeParameter(SyntaxNodeAnalysisContext context)
        {
            ParameterSyntax parameter = (ParameterSyntax)context.Node;
            string name = parameter.Identifier.ValueText;

            if (name.EndsWith(OR_NULL) || parameter.Parent == null || parameter.Parent.Parent is AnonymousFunctionExpressionSyntax)
            {
                return;
            }

            bool bDefaultsToNull = parameter.Default != null && parameter.Default.Value.IsKind(SyntaxKind.NullLiteralExpression);

            if (parameter.Type is NullableTypeSyntax || bDefaultsToNull)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.NullableParameterWithoutOrNull,
                    parameter.Identifier.GetLocation(),
                    name));
            }
        }
    }
}
