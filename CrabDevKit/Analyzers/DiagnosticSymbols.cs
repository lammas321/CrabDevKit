using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CrabDevKit.Analyzers;

public static class DiagnosticSymbols
{
    public static ISymbol Find(SuppressionAnalysisContext context, Diagnostic diagnostic)
    {
        SyntaxTree tree = diagnostic.Location.SourceTree;
        if (tree == null)
            return null;

        SyntaxNode node = tree.GetRoot(context.CancellationToken).FindNode(diagnostic.Location.SourceSpan);
        return context.GetSemanticModel(tree).GetDeclaredSymbol(node, context.CancellationToken);
    }
}