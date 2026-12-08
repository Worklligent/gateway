namespace Worklligent.Gateway.ArchitectureTests;

public class ProtobufContractBoundaryTests
{
    private static readonly HashSet<string> ExcludedDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".vs", "bin", "obj", ".nuget", "nuget-cache", "packages", "artifacts", "TestResults"
    };

    [Fact]
    public void GatewayProjectsDoNotContainLocalProtoFiles()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Worklligent.Gateway.slnx")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);

        var projectDirectories = SourceDirectories(root)
            .Where(directory => directory.EnumerateFiles("*.csproj").Any())
            .ToArray();

        Assert.NotEmpty(projectDirectories);

        var localContracts = projectDirectories
            .SelectMany(SourceDirectories)
            .SelectMany(directory => directory.EnumerateFiles("*.proto"))
            .Select(file => Path.GetRelativePath(root.FullName, file.FullName))
            .Distinct()
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        Assert.True(localContracts.Length == 0,
            "Gateway projects must use Worklligent.Protobuf.Contracts. Local .proto files:"
            + Environment.NewLine + string.Join(Environment.NewLine, localContracts));
    }

    private static IEnumerable<DirectoryInfo> SourceDirectories(DirectoryInfo directory)
    {
        yield return directory;

        foreach (var child in directory.EnumerateDirectories())
        {
            if (ExcludedDirectories.Contains(child.Name) || child.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                continue;
            }

            foreach (var descendant in SourceDirectories(child))
            {
                yield return descendant;
            }
        }
    }
}
