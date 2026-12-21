
namespace Filin.Generators.Tests;

public sealed class GenerationOptionsGeneratorTests
{
    [Fact]
    public void GenerationOptions_CustomNames_UsesConfiguredRootNamespaceAndClassNames()
    {
        const string source = """
            using Filin;

            namespace Sample.Options;

            [EventType("CustomEvent")]
            public sealed partial record CustomEvent([EventTag("custom")] Guid Id);

            public sealed partial record CustomCommand([EventTag("custom")] Guid Id) : ICommand<object>;
            """;

        var buildProperties = new Dictionary<string, string>
        {
            ["RootNamespace"] = "Custom.Root",
            ["FilinEventTypeExtensionsClass"] = "CustomEventTypeExtensions",
            ["FilinEventTypeToDcbEventExtensionsClass"] = "CustomDcbExtensions",
            ["FilinTagExtensionsClass"] = "CustomTagExtensions",
        };

        var result = GeneratorTestHelper.RunAndAssertCompiles(source, buildProperties);

        GeneratorTestHelper.VerifySources(result);
    }
}
