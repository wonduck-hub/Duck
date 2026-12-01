using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DuckAnalyzer
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NamingAndMethodAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
            DuckDiagnostics.AsyncVoid,
            DuckDiagnostics.AsyncSuffix,
            DuckDiagnostics.RecursiveSuffix,
            DuckDiagnostics.EnumNaming,
            DuckDiagnostics.PrivateFieldPrefix,
            DuckDiagnostics.ConstantNaming,
            DuckDiagnostics.BoolLocalPrefix);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterSyntaxNodeAction(analyzeMethod, SyntaxKind.MethodDeclaration);
            context.RegisterSyntaxNodeAction(analyzeEnum, SyntaxKind.EnumDeclaration);
            context.RegisterSyntaxNodeAction(analyzeField, SyntaxKind.FieldDeclaration);
            context.RegisterSyntaxNodeAction(analyzeLocal, SyntaxKind.LocalDeclarationStatement);
        }

        private static void analyzeMethod(SyntaxNodeAnalysisContext context)
        {
            MethodDeclarationSyntax method = (MethodDeclarationSyntax)context.Node;
            IMethodSymbol symbol = context.SemanticModel.GetDeclaredSymbol(method, context.CancellationToken);

            if (symbol == null)
            {
                return;
            }

            bool bAsync = method.Modifiers.Any(SyntaxKind.AsyncKeyword);

            if (bAsync && symbol.ReturnsVoid && !isEventHandler(symbol))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.AsyncVoid,
                    method.Identifier.GetLocation()));
            }

            if (bAsync && !symbol.IsOverride && symbol.ExplicitInterfaceImplementations.IsEmpty
                && method.Identifier.ValueText.EndsWith("Async"))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.AsyncSuffix,
                    method.Identifier.GetLocation(),
                    method.Identifier.ValueText));
            }

            if (!method.Identifier.ValueText.EndsWith("Recursive") && callsItself(context, method, symbol))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.RecursiveSuffix,
                    method.Identifier.GetLocation(),
                    method.Identifier.ValueText));
            }
        }

        private static bool isEventHandler(IMethodSymbol symbol)
        {
            if (symbol.Parameters.Length != 2)
            {
                return false;
            }

            for (INamedTypeSymbol type = symbol.Parameters[1].Type as INamedTypeSymbol; type != null; type = type.BaseType)
            {
                if (type.ToDisplayString() == "System.EventArgs")
                {
                    return true;
                }
            }

            return false;
        }

        private static bool callsItself(SyntaxNodeAnalysisContext context, MethodDeclarationSyntax method, IMethodSymbol symbol)
        {
            SyntaxNode body = method.Body;

            if (body == null)
            {
                body = method.ExpressionBody;
            }

            if (body == null)
            {
                return false;
            }

            foreach (InvocationExpressionSyntax invocation in body.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                ISymbol called = context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol;

                if (called != null && SymbolEqualityComparer.Default.Equals(called.OriginalDefinition, symbol.OriginalDefinition))
                {
                    return true;
                }
            }

            return false;
        }

        private static void analyzeEnum(SyntaxNodeAnalysisContext context)
        {
            EnumDeclarationSyntax enumDeclaration = (EnumDeclarationSyntax)context.Node;
            string name = enumDeclaration.Identifier.ValueText;

            bool bFlags = enumDeclaration.AttributeLists
                .SelectMany(list => list.Attributes)
                .Any(attribute => attribute.Name.ToString().EndsWith("Flags") || attribute.Name.ToString().EndsWith("FlagsAttribute"));

            bool bValidPrefix = name.Length > 1 && name[0] == 'E' && char.IsUpper(name[1]);
            bool bValidSuffix = !bFlags || name.EndsWith("Flags");

            if (!bValidPrefix || !bValidSuffix)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DuckDiagnostics.EnumNaming,
                    enumDeclaration.Identifier.GetLocation(),
                    name));
            }
        }

        private static void analyzeField(SyntaxNodeAnalysisContext context)
        {
            FieldDeclarationSyntax field = (FieldDeclarationSyntax)context.Node;

            foreach (VariableDeclaratorSyntax variable in field.Declaration.Variables)
            {
                IFieldSymbol symbol = context.SemanticModel.GetDeclaredSymbol(variable, context.CancellationToken) as IFieldSymbol;

                if (symbol == null)
                {
                    continue;
                }

                if (symbol.IsConst)
                {
                    reportIfNotConstantName(context, variable.Identifier);
                    continue;
                }

                if (symbol.IsStatic || symbol.DeclaredAccessibility != Accessibility.Private)
                {
                    continue;
                }

                string prefix = symbol.Type.SpecialType == SpecialType.System_Boolean ? "mb" : "m";
                string name = symbol.Name;

                bool bValid = name.Length > prefix.Length
                    && name.StartsWith(prefix)
                    && char.IsUpper(name[prefix.Length]);

                if (!bValid)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        DuckDiagnostics.PrivateFieldPrefix,
                        variable.Identifier.GetLocation(),
                        name,
                        prefix));
                }
            }
        }

        private static void analyzeLocal(SyntaxNodeAnalysisContext context)
        {
            LocalDeclarationStatementSyntax local = (LocalDeclarationStatementSyntax)context.Node;

            foreach (VariableDeclaratorSyntax variable in local.Declaration.Variables)
            {
                ILocalSymbol symbol = context.SemanticModel.GetDeclaredSymbol(variable, context.CancellationToken) as ILocalSymbol;

                if (symbol == null)
                {
                    continue;
                }

                if (symbol.IsConst)
                {
                    reportIfNotConstantName(context, variable.Identifier);
                    continue;
                }

                string name = symbol.Name;
                bool bValid = name.Length > 1 && name[0] == 'b' && char.IsUpper(name[1]);

                if (symbol.Type.SpecialType == SpecialType.System_Boolean && !bValid)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        DuckDiagnostics.BoolLocalPrefix,
                        variable.Identifier.GetLocation(),
                        name));
                }
            }
        }

        private static void reportIfNotConstantName(SyntaxNodeAnalysisContext context, SyntaxToken identifier)
        {
            string name = identifier.ValueText;

            foreach (char character in name)
            {
                bool bAllowed = char.IsUpper(character) || char.IsDigit(character) || character == '_';

                if (!bAllowed)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        DuckDiagnostics.ConstantNaming,
                        identifier.GetLocation(),
                        name));
                    return;
                }
            }
        }
    }
}
