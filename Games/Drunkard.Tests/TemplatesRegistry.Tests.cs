using FluentAssertions;

using Xunit;

namespace Centuriin.CardGame.Core.Drunkard.Tests;

public sealed class TemplatesRegistryTests
{
    [Fact(DisplayName = "Registers card and zone templates with distinct IDs.")]
    [Trait("Category", "Unit")]
    public void CanRegisterTemplatesWithDistinctIds()
    {
        // Act
        var templateIds = TemplatesRegistry.GetTemplates()
            .Select(template => template.Id)
            .ToArray();

        // Assert
        templateIds.Should().HaveCount(56).And.OnlyHaveUniqueItems();
    }
}
