namespace AgentLearn.Infrastructure;

internal static class SampleDataPaths
{
    public static string Resolve(string fileName)
    {
        foreach (var root in GetCandidateRoots())
        {
            var path = Path.Combine(root, "samples", fileName);
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException($"Sample file '{fileName}' not found.", fileName);
    }

    private static IEnumerable<string> GetCandidateRoots()
    {
        yield return AppContext.BaseDirectory;

        var current = Directory.GetCurrentDirectory();
        yield return current;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            yield return dir.FullName;
            dir = dir.Parent;
        }
    }
}
