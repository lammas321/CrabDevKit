using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;
using System.Linq;

namespace CrabDevKit.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class InjectedFieldSuppressor : DiagnosticSuppressor
{
    private const string InjectedFieldAttribute = "CrabDevKit.Utilities.InjectedSerializeFieldAttribute";
    private const string Justification = "Unity sets fields marked with [InjectedSerializeField]";


    private static readonly SuppressionDescriptor MakeReadonly = new("CRAB0001", "IDE0044", Justification);
    private static readonly SuppressionDescriptor NeverAssigned = new("CRAB0002", "CS0649", Justification);


    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions { get; } = [MakeReadonly, NeverAssigned];


    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        INamedTypeSymbol attribute = context.Compilation.GetTypeByMetadataName(InjectedFieldAttribute);
        if (attribute == null)
            return;

        foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
            if (IsOnInjectedField(context, diagnostic, attribute))
                context.ReportSuppression(Suppression.Create(SupportedSuppressions.First(suppression => suppression.SuppressedDiagnosticId == diagnostic.Id), diagnostic));
    }


    private static bool IsOnInjectedField(SuppressionAnalysisContext context, Diagnostic diagnostic, INamedTypeSymbol attribute)
        => DiagnosticSymbols.Find(context, diagnostic) is IFieldSymbol field &&
            field.GetAttributes().Any(data => SymbolEqualityComparer.Default.Equals(data.AttributeClass, attribute));
}