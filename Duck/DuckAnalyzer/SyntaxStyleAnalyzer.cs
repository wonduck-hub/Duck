using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DuckAnalyzer
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class SyntaxStyleAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
            DuckDiagnostics.SwitchMissingDefault,
            DuckDiagnostics.MissingBraces,
            DuckDiagnostics.TargetTypedNew,
            DuckDiagnostics.NullCoalescing,
            DuckDiagnostics.UsingDeclaration,
            DuckDiagnostics.OutVariableInArgument,
            DuckDiagnostics.MultipleVariablesPerLine,
            DuckDiagnostics.NonGenericCollection);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterSyntaxNodeAction(analyzeSwitch, SyntaxKind.SwitchStatement);
            context.RegisterSyntaxNodeAction(
                analyzeBraces,
                SyntaxKind.IfStatement,
                SyntaxKind.ElseClause,
                SyntaxKind.ForStatement,
                SyntaxKind.ForEachStatement,
                SyntaxKind.ForEachVariableStatement,
                SyntaxKind.WhileStatement,
                SyntaxKind.DoStatement);
            context.RegisterSyntaxNodeAction(
                analyzeTargetTypedNew,
                SyntaxKind.ImplicitObjectCreationExpression);
            context.RegisterSyntaxNodeAction(
                analyzeNullCoalescing,
                SyntaxKind.CoalesceExpression,
                SyntaxKind.CoalesceAssignmentExpression);
            context.RegisterSyntaxNodeAction(analyzeUsingDeclaration, SyntaxKind.LocalDeclarationStatement);
            context.RegisterSyntaxNodeAction(analyzeOutArgument, SyntaxKind.Argument);
            context.RegisterSyntaxNodeAction(
                analyzeMultipleVariables,
                SyntaxKind.LocalDeclarationStatement,
                SyntaxKind.FieldDeclaration);
            context.RegisterSyntaxNodeAction(analyzeNonGenericCollection, SyntaxKind.IdentifierName);
        }

        private static void analyzeSwitch(SyntaxNodeAnalysisContext context)
        {
            SwitchStatementSyntax switchStatement = (SwitchStatementSyntax)context.Node;

            foreach (SwitchSectionSyntax section in switchStatement.Sections)
            {
                foreach (SwitchLabelSyntax label in section.Labels)
                {
                    if (label is DefaultSwitchLabelSyntax)
                    {
                        return;
                    }
                }
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DuckDiagnostics.SwitchMissingDefault,
                switchStatement.SwitchKeyword.GetLocation()));
        }

        private static void analyzeBraces(SyntaxNodeAnalysisContext context)
        {
            StatementSyntax body;

            switch (context.Node)
            {
                case IfStatementSyntax ifStatement:
                    body = ifStatement.Statement;
                    break;
                case ElseClauseSyntax elseClause:
                    // else if 체인은 허용한다.
                    body = elseClause.Statement is IfStatementSyntax ? null : elseClause.Statement;
                    break;
                case ForStatementSyntax forStatement:
                    body = forStatement.Statement;
                    break;
                case CommonForEachStatementSyntax forEachStatement:
                    body = forEachStatement.Statement;
                    break;
                case WhileStatementSyntax whileStatement:
                    body = whileStatement.Statement;
                    break;
                case DoStatementSyntax doStatement:
                    body = doStatement.Statement;
                    break;
                default:
                    return;
            }

            if (body == null || body is BlockSyntax)
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(DuckDiagnostics.MissingBraces, body.GetLocation()));
        }

        private static void analyzeTargetTypedNew(SyntaxNodeAnalysisContext context)
        {
            context.ReportDiagnostic(Diagnostic.Create(DuckDiagnostics.TargetTypedNew, context.Node.GetLocation()));
        }

        private static void analyzeNullCoalescing(SyntaxNodeAnalysisContext context)
        {
            string operatorText = context.Node.IsKind(SyntaxKind.CoalesceExpression) ? "??" : "??=";

            context.ReportDiagnostic(Diagnostic.Create(
                DuckDiagnostics.NullCoalescing,
                context.Node.GetLocation(),
                operatorText));
        }

        private static void analyzeUsingDeclaration(SyntaxNodeAnalysisContext context)
        {
            LocalDeclarationStatementSyntax declaration = (LocalDeclarationStatementSyntax)context.Node;

            if (declaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.UsingDeclaration,
                    declaration.UsingKeyword.GetLocation()));
            }
        }

        private static void analyzeOutArgument(SyntaxNodeAnalysisContext context)
        {
            ArgumentSyntax argument = (ArgumentSyntax)context.Node;

            if (argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) && argument.Expression is DeclarationExpressionSyntax)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.OutVariableInArgument,
                    argument.GetLocation()));
            }
        }

        private static void analyzeMultipleVariables(SyntaxNodeAnalysisContext context)
        {
            VariableDeclarationSyntax declaration;

            switch (context.Node)
            {
                case LocalDeclarationStatementSyntax local:
                    declaration = local.Declaration;
                    break;
                case FieldDeclarationSyntax field:
                    declaration = field.Declaration;
                    break;
                default:
                    return;
            }

            if (declaration.Variables.Count > 1)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.MultipleVariablesPerLine,
                    declaration.Variables[1].GetLocation()));
            }
        }

        private static void analyzeNonGenericCollection(SyntaxNodeAnalysisContext context)
        {
            IdentifierNameSyntax name = (IdentifierNameSyntax)context.Node;
            ISymbol symbol = context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol;

            if (symbol is INamedTypeSymbol type
                && !type.IsGenericType
                && type.ContainingNamespace != null
                && type.ContainingNamespace.ToDisplayString() == "System.Collections")
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.NonGenericCollection,
                    name.GetLocation(),
                    type.Name));
            }
        }
    }
}
