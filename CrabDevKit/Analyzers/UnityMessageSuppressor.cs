using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace CrabDevKit.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnityMessageSuppressor : DiagnosticSuppressor
{
    private const string MonoBehaviour = "UnityEngine.MonoBehaviour";


    private static readonly SuppressionDescriptor UnusedMember = new("CRAB0003", "IDE0051", "Unity calls its message methods by name");
    private static readonly HashSet<string> Messages =
    [
        "Awake", "Start", "OnEnable", "OnDisable", "OnDestroy", "Reset", "OnValidate",
        "Update", "LateUpdate", "FixedUpdate", "OnGUI", "OnDrawGizmos", "OnDrawGizmosSelected",
        "OnApplicationFocus", "OnApplicationPause", "OnApplicationQuit",
        "OnBecameVisible", "OnBecameInvisible", "OnWillRenderObject", "OnRenderObject",
        "OnPreCull", "OnPreRender", "OnPostRender", "OnRenderImage",
        "OnCollisionEnter", "OnCollisionStay", "OnCollisionExit", "OnCollisionEnter2D", "OnCollisionStay2D", "OnCollisionExit2D",
        "OnTriggerEnter", "OnTriggerStay", "OnTriggerExit", "OnTriggerEnter2D", "OnTriggerStay2D", "OnTriggerExit2D",
        "OnControllerColliderHit", "OnJointBreak", "OnJointBreak2D",
        "OnMouseDown", "OnMouseDrag", "OnMouseEnter", "OnMouseExit", "OnMouseOver", "OnMouseUp", "OnMouseUpAsButton",
        "OnParticleCollision", "OnParticleSystemStopped", "OnParticleTrigger", "OnParticleUpdateJobScheduled",
        "OnAnimatorIK", "OnAnimatorMove", "OnAudioFilterRead",
        "OnTransformChildrenChanged", "OnTransformParentChanged", "OnBeforeTransformParentChanged",
        "OnRectTransformDimensionsChange", "OnCanvasGroupChanged", "OnCanvasHierarchyChanged", "OnDidApplyAnimationProperties",
    ];


    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions { get; } = [UnusedMember];


    public override void ReportSuppressions(SuppressionAnalysisContext context)
    {
        INamedTypeSymbol monoBehaviour = context.Compilation.GetTypeByMetadataName(MonoBehaviour);
        if (monoBehaviour == null)
            return;

        foreach (Diagnostic diagnostic in context.ReportedDiagnostics)
            if (DiagnosticSymbols.Find(context, diagnostic) is IMethodSymbol method && IsMessage(method, monoBehaviour))
                context.ReportSuppression(Suppression.Create(UnusedMember, diagnostic));
    }


    private static bool IsMessage(IMethodSymbol method, INamedTypeSymbol monoBehaviour)
        => !method.IsStatic && Messages.Contains(method.Name) && Inherits(method.ContainingType, monoBehaviour);

    private static bool Inherits(INamedTypeSymbol type, INamedTypeSymbol ancestor)
    {
        for (INamedTypeSymbol current = type.BaseType; current != null; current = current.BaseType)
            if (SymbolEqualityComparer.Default.Equals(current, ancestor))
                return true;

        return false;
    }
}