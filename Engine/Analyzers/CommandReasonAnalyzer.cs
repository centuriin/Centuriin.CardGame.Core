using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Centuriin.CardGame.Core.Engine.Analyzers;

/// <summary>
/// Checks command reason declarations and reservations at compilation time.
/// </summary>
#pragma warning disable RS1004 // Command reason analysis is specified for C# modules.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1004
public sealed class CommandReasonAnalyzer : DiagnosticAnalyzer
{
    private const string COMMANDS_NAMESPACE =
        "Centuriin.CardGame.Core.Engine.Models.Commands.";

    private const int FIRST_GAME_CODE = 1000;

    private static readonly DiagnosticDescriptor s_invalidDeclaration = new(
        "CCG001",
        "Invalid command reason declaration",
        "{0}",
        "CommandReasons",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [s_invalidDeclaration];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(
            GeneratedCodeAnalysisFlags.Analyze
            | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static compilation =>
        {
            var root = compilation.Compilation.GetTypeByMetadataName(
                COMMANDS_NAMESPACE + "CommandReason");
            var range = compilation.Compilation.GetTypeByMetadataName(
                COMMANDS_NAMESPACE + "ReasonRangeAttribute");
            var reservation = compilation.Compilation.GetTypeByMetadataName(
                COMMANDS_NAMESPACE + "ReservedReasonAttribute");

            if (root is not null && range is not null && reservation is not null)
            {
                compilation.RegisterSymbolAction(
                    context => Analyze(context, root, range, reservation),
                    SymbolKind.NamedType);
            }
        });
    }

    private static void Analyze(
        SymbolAnalysisContext context,
        INamedTypeSymbol root,
        INamedTypeSymbol rangeAttribute,
        INamedTypeSymbol reservationAttribute)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (!IsReasonType(type, root))
        {
            return;
        }

        var isEngine = SymbolEqualityComparer.Default.Equals(type, root);
        var allowed = isEngine
            ? new CodeInterval(0, FIRST_GAME_CODE - 1)
            : new CodeInterval(FIRST_GAME_CODE, int.MaxValue);
        var claims = new List<(CodeInterval Codes, string Source)>();

        for (var ancestor = type.BaseType;
            !isEngine && ancestor is not null;
            ancestor = ancestor.BaseType)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            foreach (var (_, codes) in ReadRanges(ancestor, rangeAttribute))
            {
                claims.Add((codes, $"ReasonRange on '{ancestor}'"));
            }

            foreach (var (_, codes) in ReadRanges(ancestor, reservationAttribute))
            {
                claims.Add((codes, $"ReservedReason on '{ancestor}'"));
            }

            foreach (var (field, code) in ReadFields(ancestor))
            {
                claims.Add((new CodeInterval(code, code), $"field '{field}'"));
            }

            if (SymbolEqualityComparer.Default.Equals(ancestor, root))
            {
                break;
            }
        }

        CodeInterval? ownRange = null;
        foreach (var (attribute, codes) in ReadRanges(type, rangeAttribute))
        {
            var problem = ownRange is not null
                ? $"duplicates ReasonRange {ownRange} on '{type}'"
                : GetDeclarationProblem(codes, allowed, ownRange: null, claims);

            if (problem is not null)
            {
                ReportAttribute(context, attribute, $"ReasonRange {codes} {problem}.");
            }

            ownRange ??= codes;
        }

        foreach (var (attribute, codes) in ReadRanges(type, reservationAttribute))
        {
            var problem = GetDeclarationProblem(codes, allowed, ownRange, claims)
                ?? (codes.First == 0
                    ? "includes zero reserved for CommandReason.NONE"
                    : null);

            if (problem is not null)
            {
                ReportAttribute(context, attribute, $"ReservedReason {codes} {problem}.");
            }

            if (codes.IsValid)
            {
                claims.Add((codes, $"ReservedReason on '{type}'"));
            }
        }

        foreach (var (field, code) in ReadFields(type))
        {
            var codes = new CodeInterval(code, code);
            var problem = GetDeclarationProblem(codes, allowed, ownRange, claims)
                ?? (code == 0 && !(isEngine && field.Name == "NONE")
                    ? "is reserved for CommandReason.NONE"
                    : null);

            if (problem is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    s_invalidDeclaration,
                    field.Locations[0],
                    $"Reason code {code} {problem}."));
            }

            claims.Add((codes, $"field '{field}'"));
        }
    }

    private static bool IsReasonType(INamedTypeSymbol type, INamedTypeSymbol root)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, root))
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<(AttributeData Attribute, CodeInterval Codes)> ReadRanges(
        INamedTypeSymbol type,
        INamedTypeSymbol attributeType)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(
                    attribute.AttributeClass,
                    attributeType)
                || attribute.ConstructorArguments.IsDefaultOrEmpty
                || attribute.ConstructorArguments[0].Value is not int first)
            {
                continue;
            }

            if (attribute.ConstructorArguments.Length == 1)
            {
                yield return (attribute, new CodeInterval(first, first));
            }
            else if (attribute.ConstructorArguments[1].Value is int last)
            {
                yield return (attribute, new CodeInterval(first, last));
            }
        }
    }

    private static IEnumerable<(IFieldSymbol Field, int Code)> ReadFields(
        INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol
                {
                    IsConst: true,
                    DeclaredAccessibility: Accessibility.Public,
                    Type.SpecialType: SpecialType.System_Int32,
                    ConstantValue: int code
                } field)
            {
                yield return (field, code);
            }
        }
    }

    private static string? GetDeclarationProblem(
        CodeInterval codes,
        CodeInterval allowed,
        CodeInterval? ownRange,
        List<(CodeInterval Codes, string Source)> claims)
    {
        if (!codes.IsValid)
        {
            return "has a negative or reversed interval";
        }

        return FindConflict(codes, claims)
            ?? GetBoundsProblem(codes, allowed, allowed.First == 0 ? "engine" : "game")
            ?? (ownRange is { IsValid: true } range
                ? GetBoundsProblem(codes, range, "local ReasonRange")
                : null);
    }

    private static string? GetBoundsProblem(
        CodeInterval codes,
        CodeInterval allowed,
        string source) =>
        allowed.Contains(codes) ? null : $"is outside the {source} range {allowed}";

    private static string? FindConflict(
        CodeInterval codes,
        List<(CodeInterval Codes, string Source)> claims)
    {
        foreach (var (claimed, source) in claims)
        {
            if (claimed.IsValid && codes.Overlaps(claimed))
            {
                return $"conflicts with {source} {claimed}";
            }
        }

        return null;
    }

    private static void ReportAttribute(
        SymbolAnalysisContext context,
        AttributeData attribute,
        string message)
    {
        if (attribute.ApplicationSyntaxReference is { } syntax)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                s_invalidDeclaration,
                syntax.GetSyntax(context.CancellationToken).GetLocation(),
                message));
        }
    }

    private readonly struct CodeInterval
    {
        public int First { get; }

        private int Last { get; }

        public bool IsValid => First >= 0 && Last >= First;

        public CodeInterval(int first, int last)
        {
            First = first;
            Last = last;
        }

        public bool Contains(CodeInterval other) =>
            First <= other.First && other.Last <= Last;

        public bool Overlaps(CodeInterval other) =>
            First <= other.Last && other.First <= Last;

        public override string ToString() =>
            First == Last ? $"[{First}]" : $"[{First}, {Last}]";
    }
}
