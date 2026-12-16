using System.Collections.Immutable;
using System.Reflection;

using Centuriin.CardGame.Core.Engine.Models.Commands;

using FluentAssertions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

using Xunit;

namespace Centuriin.CardGame.Core.Engine.Analyzers.Tests;

public sealed class CommandReasonAnalyzerTests
{
    private const string COMMANDS_USING =
        "using Centuriin.CardGame.Core.Engine.Models.Commands;\n";

    private static readonly MetadataReference[] s_references =
    [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
        MetadataReference.CreateFromFile(typeof(CommandReason).Assembly.Location)
    ];

    [Fact(DisplayName = "Can create an analyzer for invalid reason declarations.")]
    [Trait("Category", "Unit")]
    public void CanBeCreated()
    {
        // Act
        var analyzer = new CommandReasonAnalyzer();

        // Assert
        var diagnostic = analyzer.SupportedDiagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("CCG001");
        diagnostic.DefaultSeverity.Should().Be(DiagnosticSeverity.Error);
    }

    [Fact(DisplayName = "Accepts own ranges and reason codes shared by sibling games.")]
    [Trait("Category", "Unit")]
    public async Task AcceptsValidReasonTypesAsync()
    {
        // Arrange
        const string SOURCE = """
            [ReasonRange(1000, 1002)]
            [ReservedReason(1001, 1002)]
            public abstract class FirstGame : CommandReason
            {
                public const int FirstCode = 1_000;
            }

            public abstract class SecondGame : CommandReason
            {
                public const int AlsoFirstCode = 1_000;
                public const int LastCode = int.MaxValue;
            }

            public abstract class ChildGame : FirstGame
            {
                public const int Available = FirstCode + 3;
                protected const int Ignored = FirstCode;
                public const long Wide = FirstCode;
                public static readonly int ReadOnly = FirstCode;
            }

            [ReasonRange(0, 0)]
            [ReservedReason(-1)]
            public class Unrelated
            {
                public const int A = -1;
                public const int B = -1;
            }
            """;

        var compilation = CreateCompilation("ValidGames", SOURCE);

        // Act
        var (compilerDiagnostics, diagnostics) = await AnalyzeAsync(
            compilation,
            TestContext.Current.CancellationToken);

        // Assert
        compilerDiagnostics.Should()
            .NotContain(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        diagnostics.Should().BeEmpty();
    }

    [Theory(DisplayName = "Reports a reason conflict at the affected declaration.")]
    [MemberData(nameof(InvalidDeclarations))]
    [Trait("Category", "Unit")]
    public async Task ReportsInvalidDeclarationAsync(
        string members,
        string codeOrRange,
        string reason)
    {
        // Arrange
        var (source, span) = RemoveMarker(members);
        var compilation = CreateCompilation("InvalidGame", source);

        // Act
        var (compilerDiagnostics, diagnostics) = await AnalyzeAsync(
            compilation,
            TestContext.Current.CancellationToken);

        // Assert
        compilerDiagnostics.Should()
            .NotContain(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("CCG001");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceSpan.Should().Be(span);
        diagnostic.GetMessage().Should().Contain(codeOrRange).And.Contain(reason);
    }

    [Theory(DisplayName = "Checks inherited claims from referenced assemblies.")]
    [MemberData(nameof(MetadataConflicts))]
    [Trait("Category", "Unit")]
    public async Task ReportsConflictWithMetadataAncestorAsync(
        string declaration,
        string codeOrRange,
        string reason)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        const string PARENT = """
            [ReasonRange(1010, 1015)]
            public abstract class RegionalGame : CommandReason;

            [ReservedReason(1020)]
            public abstract class ParentGame : RegionalGame
            {
                public const int Published = 1021;
            }
            """;

        using var parent = new MemoryStream();
        var (source, span) = RemoveMarker(
            "public abstract class IntermediateGame : ParentGame;\n" + declaration);

        // Act
        var emit = CreateCompilation("ParentAssembly", PARENT)
            .Emit(parent, cancellationToken: token);
        var (compilerDiagnostics, diagnostics) = await AnalyzeAsync(
            CreateCompilation(
                "GameAssembly",
                source,
                MetadataReference.CreateFromImage(parent.ToArray())),
            token);

        // Assert
        emit.Success.Should().BeTrue();
        compilerDiagnostics.Should()
            .NotContain(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("CCG001");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.Location.SourceSpan.Should().Be(span);
        diagnostic.GetMessage().Should().Contain(codeOrRange).And.Contain(reason);
    }

    [Fact(DisplayName = "Accepts zero for NONE on the command reason root.")]
    [Trait("Category", "Unit")]
    public async Task AcceptsZeroForRootNoneAsync()
    {
        // Arrange
        const string SOURCE = """
            namespace Centuriin.CardGame.Core.Engine.Models.Commands;

            [ReasonRange(0, 999)]
            public abstract class CommandReason
            {
                public const int NONE = 0;
            }
            """;

        var compilation = CreateCompilation("ValidRoot", SOURCE);

        // Act
        var (compilerDiagnostics, diagnostics) = await AnalyzeAsync(
            compilation,
            TestContext.Current.CancellationToken);

        // Assert
        compilerDiagnostics.Should()
            .NotContain(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        diagnostics.Should().BeEmpty();
    }

    public static TheoryData<string, string, string> InvalidDeclarations => new()
    {
        {
            """
            namespace Centuriin.CardGame.Core.Engine.Models.Commands;

            [ReasonRange(0, 999)]
            public abstract class CommandReason
            {
                public const int [|WRONG_NAME|] = 0;
            }
            """,
            "0",
            "reserved for CommandReason.NONE"
        },
        { "class Game : CommandReason { public const int [|Code|] = 0; }",
            "0", "CommandReason" },
        { "class Game : CommandReason { public const int [|Code|] = 999; }",
            "999", "CommandReason" },
        { "class Game : CommandReason { public const int [|Code|] = -1; }",
            "-1", "negative" },
        {
            """
            public abstract class Game : CommandReason
            {
                public const int First = 1000;
                public const int [|Second|] = First + 0;
            }
            """,
            "1000",
            "Game.First"
        },
        {
            """
            [ReasonRange(1000, 1010)]
            public abstract class Game : CommandReason
            {
                public const int [|Code|] = 1011;
            }
            """,
            "1011",
            "local ReasonRange"
        },
        {
            """
            [ReasonRange(1000, 1010)]
            [[|ReservedReason(1011)|]]
            public abstract class Game : CommandReason;
            """,
            "1011",
            "local ReasonRange"
        },
        {
            """
            [ReservedReason(1003, 1005)]
            public abstract class Game : CommandReason
            {
                public const int [|Code|] = 1005;
            }
            """,
            "1005",
            "ReservedReason on 'Game'"
        },
        {
            """
            [ReservedReason(1003)]
            [[|ReservedReason(1003, 1007)|]]
            public abstract class Game : CommandReason;
            """,
            "1003, 1007",
            "ReservedReason on 'Game'"
        },
        {
            """
            [[|ReservedReason(-1)|]]
            public abstract class Game : CommandReason;
            """,
            "-1",
            "negative"
        },
        {
            """
            [[|ReservedReason(1002, 1001)|]]
            public abstract class Game : CommandReason;
            """,
            "1002, 1001",
            "reversed"
        },
        {
            """
            [[|ReasonRange(1002, 1001)|]]
            public abstract class Game : CommandReason;
            """,
            "1002, 1001",
            "reversed"
        },
        {
            """
            [[|ReasonRange(-1, 1000)|]]
            public abstract class Game : CommandReason;
            """,
            "-1, 1000",
            "negative"
        },
        {
            """
            [[|ReasonRange(999, 1001)|]]
            public abstract class Game : CommandReason;
            """,
            "999, 1001",
            "ReasonRange on"
        },
        {
            """
            public abstract class Parent : CommandReason
            {
                public const int Used = 1005;
            }

            [[|ReasonRange(1003, 1005)|]]
            public abstract class Game : Parent;
            """,
            "1003, 1005",
            "Parent.Used"
        },
        {
            """
            [ReservedReason(1003, 1005)]
            public abstract class Parent : CommandReason;

            [[|ReservedReason(1005)|]]
            public abstract class Game : Parent;
            """,
            "1005",
            "ReservedReason on 'Parent'"
        }
    };

    public static TheoryData<string, string, string> MetadataConflicts => new()
    {
        {
            """
            public abstract class ChildGame : IntermediateGame
            {
                public const int [|Code|] = 1021;
            }
            """,
            "1021",
            "ParentGame.Published"
        },
        {
            """
            public abstract class ChildGame : IntermediateGame
            {
                public const int [|Code|] = 1020;
            }
            """,
            "1020",
            "ReservedReason on 'ParentGame'"
        },
        {
            """
            [[|ReservedReason(1009, 1010)|]]
            public abstract class ChildGame : IntermediateGame;
            """,
            "1009, 1010",
            "ReasonRange on 'RegionalGame'"
        }
    };

    private static (string Source, TextSpan Span) RemoveMarker(string code)
    {
        var start = code.IndexOf("[|", StringComparison.Ordinal);
        var end = code.IndexOf("|]", start, StringComparison.Ordinal);

        return (
            code.Remove(end, 2).Remove(start, 2),
            new TextSpan(COMMANDS_USING.Length + start, end - start - 2));
    }

    private static CSharpCompilation CreateCompilation(
        string name,
        string source,
        params MetadataReference[] references) =>
        CSharpCompilation.Create(
            name,
            [CSharpSyntaxTree.ParseText(COMMANDS_USING + source)],
            [.. s_references, .. references],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    private static async Task<(
        ImmutableArray<Diagnostic> CompilerDiagnostics,
        ImmutableArray<Diagnostic> AnalyzerDiagnostics)> AnalyzeAsync(
            CSharpCompilation compilation,
            CancellationToken token)
    {
        var compilerDiagnostics = compilation.GetDiagnostics(token);
        var analyzerDiagnostics = await compilation
            .WithAnalyzers([new CommandReasonAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(token);

        return (compilerDiagnostics, analyzerDiagnostics);
    }
}
