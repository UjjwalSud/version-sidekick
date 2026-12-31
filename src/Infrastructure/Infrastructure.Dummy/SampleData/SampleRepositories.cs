using System.Security.Cryptography;
using System.Text;

namespace VersionSidekick.Infrastructure.Dummy.SampleData;

/// <summary>The sample repositories. Each one demonstrates a situation the UI must handle.</summary>
public static class SampleRepositories
{
    public const string Folder = @"C:\Samples\";
    public const string DefaultPath = Folder + "shop-api";
    public const string UserName = "Sample User";

    /// <summary>In the list but cannot be opened.</summary>
    public const string MissingPath = Folder + "moved-away";

    /// <summary>The repository list at the start. The samples that are not in it can be found with "Find".</summary>
    public static IReadOnlyList<RegisteredRepository> Registered { get; } =
    [
        new(DefaultPath, "Contoso", IsFavourite: true, IsPinned: true),
        new(Folder + "clean", "Contoso"),
        new(Folder + "brand-new"),
        new(Folder + "merge-conflict", "Fabrikam", IsFavourite: true),
        new(Folder + "large-history", "Fabrikam"),
        new(Folder + "failing-remote", "Contoso"),
        new(Folder + "notes"),
        new(MissingPath, "Fabrikam"),
    ];

    public static Dictionary<string, SampleRepository> Create() => new(StringComparer.OrdinalIgnoreCase)
    {
        [Folder + "shop-api"] = Shop(),
        [Folder + "clean"] = Clean(),
        [Folder + "brand-new"] = Empty(),
        [Folder + "merge-conflict"] = Conflict(),
        [Folder + "large-history"] = Large(),
        [Folder + "failing-remote"] = Clean(new GitException(GitErrorKind.Authentication,
            "fatal: Authentication failed for 'https://example.com/failing-remote.git/'")),
        [Folder + "notes"] = Notes(),
        [Folder + "shop-web"] = Behind(),
        [Folder + "shop-tools"] = Clean(),
    };

    public static SampleRepository Empty()
    {
        var main = new SampleBranch("main", []);
        return new SampleRepository { Current = main, Locals = { main }, HasRemote = false };
    }

    /// <summary>Has commits, but no remote.</summary>
    private static SampleRepository Notes()
    {
        var main = new SampleBranch("main", History());
        return new SampleRepository { Current = main, Locals = { main }, HasRemote = false, Files = { File("ideas.md", ChangeKind.Modified), File("old-ideas.md", ChangeKind.Deleted) } };
    }

    /// <summary>Has a new commit on the server that the next fetch brings in.</summary>
    private static SampleRepository Behind()
    {
        var repo = Clean();
        repo.NotFetched.Add(Commit("Add the checkout page", "Priya S.", Ago(0.01), [File("src/pages/Checkout.tsx", ChangeKind.Added)]));
        return repo;
    }

    public static SampleRepository Clean(GitException? remoteError = null)
    {
        var commits = History();
        var main = new SampleBranch("main", commits, "origin/main");
        return new SampleRepository
        {
            Current = main,
            Locals = { main },
            Remotes = { new SampleBranch("origin/main", commits) },
            RemoteError = remoteError,
        };
    }

    public static SampleCommit Commit(string subject, string author, DateTimeOffset date, IReadOnlyList<SampleFile> files,
        string body = "", params IReadOnlyList<string> parents)
    {
        var hash = Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(subject + date.Ticks)));
        return new SampleCommit(new Commit(hash, hash[..7], parents, author,
            author.Split(' ')[0].ToLowerInvariant() + "@example.com", date, subject, body), files);
    }

    public static SampleFile File(string path, ChangeKind kind, bool staged = false)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        return File(path, kind,
            kind is ChangeKind.Added or ChangeKind.Untracked ? [] : [name, "{", $"    // Old {name} code", "}"],
            kind is ChangeKind.Deleted ? [] : [name, "{", $"    // New {name} code", "    // that does a little more", "}"], staged: staged);
    }

    /// <summary>Builds a file with a unified diff of the old and new lines.</summary>
    public static SampleFile File(string path, ChangeKind kind, string[] before, string[] after, int line = 1, bool staged = false)
    {
        var prefix = before.Zip(after).TakeWhile(p => p.First == p.Second).Count();
        var suffix = before.Skip(prefix).Reverse().Zip(after.Skip(prefix).Reverse()).TakeWhile(p => p.First == p.Second).Count();
        IEnumerable<string> lines =
        [
            $"--- a/{path}", $"+++ b/{path}",
            $"@@ -{(before.Length == 0 ? 0 : line)},{before.Length} +{(after.Length == 0 ? 0 : line)},{after.Length} @@",
            .. before.Take(prefix).Select(l => " " + l),
            .. before[prefix..^suffix].Select(l => "-" + l),
            .. after[prefix..^suffix].Select(l => "+" + l),
            .. after[^suffix..].Select(l => " " + l),
        ];
        return new SampleFile(new FileChange(path, kind), string.Join('\n', lines) + "\n", staged);
    }

    private static SampleRepository Shop()
    {
        var shared = History();
        string[] save = ["namespace VersionSidekick.Demo.Services;", "", "public sealed class OrderService", "{", "    private readonly IOrderRepository repository;", "",
            "    public OrderService(IOrderRepository repository)", "    {", "        this.repository = repository;", "    }", "",
            "    public void Save(OrderModel model)", "    {", "        repository.Save(model);", "    }", "",
            "    public OrderModel GetById(Guid id)", "    {", "        return repository.GetById(id);", "    }", "}"];
        string[] validated = [.. save[..13], "        if (!model.IsValid())", "            throw new ValidationException();", "", .. save[13..]];

        string[] filters = ["export function OrderFilters({ statuses, value, onChange }) {", "    return (", "        <label>", "            Status",
            "            <select value={value} onChange={onChange}>", "                <option value=\"\">All</option>", "                {statuses.map((status) => (",
            "                    <option key={status}>{status}</option>", "                ))}", "            </select>", "        </label>", "    );", "}"];
        string[] sorted = [.. filters[..6], "                {[...statuses]", "                    .sort() // Alphabetical is easier to scan",
            "                    .map((status) => (", .. filters[7..]];

        SampleCommit[] incoming =
        [
            Commit("Add validation for required fields", "Priya S.", Ago(0.01),
            [
                File("src/Services/OrderService.cs", ChangeKind.Modified, save, validated),
                File("src/Validation/OrderValidator.cs", ChangeKind.Added, [],
                    ["public class OrderValidator", "{", "    public bool IsValid(OrderModel model)", "        => !string.IsNullOrWhiteSpace(model.Title);", "}"]),
                File("tests/Services/OrderServiceTests.cs", ChangeKind.Modified,
                    ["    public void SaveOrder()", "    {", "        service.Save(model);", "    }"],
                    ["    public void SaveOrder()", "    {", "        Assert.True(model.IsValid());", "        service.Save(model);", "    }"], 18),
            ]),
            Commit("Improve order list performance", "Rahul K.", Ago(0.05), [File("src/Data/OrderRepository.cs", ChangeKind.Modified,
                ["    return db.Orders.ToList();"], ["    return db.Orders.AsNoTracking()", "        .Take(100).ToList();"], 35)]),
            Commit("Update application configuration", "Priya S.", Ago(0.09), [File("src/App/appsettings.json", ChangeKind.Modified,
                ["  \"Timeout\": 30"], ["  \"Timeout\": 60"], 7),
                File("src/Views/OrderFilters.tsx", ChangeKind.Modified, filters, sorted)]),
        ];
        var details = File("src/Views/OrderDetails.xaml", ChangeKind.Modified, ["<TextBlock Text=\"{Binding Name}\"/>"], ["<TextBlock Text=\"{Binding Title}\"/>"], 14);
        var outgoing = Commit("Fix order title display", UserName, Ago(0.005), [details]);
        var qa = Commit("Add QA environment settings", "Rahul K.", Ago(1), [File("src/App/appsettings.QA.json", ChangeKind.Added)]);
        var gitUi = Commit("Start Git UI", "Priya S.", Ago(2), [File("src/Views/GitView.xaml", ChangeKind.Added)]);

        var main = new SampleBranch("main", [outgoing, .. shared], "origin/main");
        return new SampleRepository
        {
            Current = main,
            Locals =
            {
                main,
                new SampleBranch("dev", shared, "origin/dev"),
                new SampleBranch("qa", shared.Skip(1), "origin/qa"),
                new SampleBranch("feature/qa-environment", [qa, .. shared]),
                new SampleBranch("fix/order-validation", shared, "origin/fix/order-validation") { ClashesWithChanges = true },
            },
            Remotes =
            {
                new SampleBranch("origin/main", [.. incoming, .. shared]),
                new SampleBranch("origin/dev", shared),
                new SampleBranch("origin/qa", shared.Skip(1)),
                new SampleBranch("origin/feature/git-ui", [gitUi, .. shared]),
                new SampleBranch("origin/fix/order-validation", shared),
            },
            NotFetched = { Commit("Add order export", "Rahul K.", Ago(0.001), [File("src/Services/OrderExport.cs", ChangeKind.Added)]) },
            Files =
            {
                File("src/ViewModels/OrderViewModel.cs", ChangeKind.Modified,
                    ["public string Title { get; set; }"], ["public string Title { get; set; } = string.Empty;"], 16, staged: true),
                File("src/Services/OrderService.cs", ChangeKind.Modified, ["    repository.Save(model);"], ["    await repository.SaveAsync(model);"], 44),
                details,
                File("docs/README.md", ChangeKind.Untracked, [], ["# Order workflow", "Run the application in demo mode."]),
            },
            Stashes = { new SampleStash("WIP on main", Ago(1), [File("src/Views/OrderList.xaml", ChangeKind.Modified)]) },
        };
    }

    private static SampleRepository Conflict()
    {
        var repository = Clean();
        const string path = "src/Models/OrderStatus.cs";
        repository.MergeInProgress = true;
        repository.Files.Add(new SampleFile(new FileChange(path, ChangeKind.Conflicted),
            $"--- a/{path}\n+++ b/{path}\n@@@ -1,3 -1,3 +1,7 @@@\n  OrderStatus\n++<<<<<<< HEAD\n +    Status = OrderStatus.Open;\n++=======\n+     Status = settings.DefaultStatus;\n++>>>>>>> feature/default-status\n"));
        repository.Files.Add(new SampleFile(new FileChange("src/Models/OrderPriority.cs", ChangeKind.Conflicted), "@@@ -1 -1 +1,5 @@@\n++<<<<<<< HEAD\n +Low, High\n++=======\n+ Low, Normal, High\n++>>>>>>> feature/default-status\n"));
        repository.Files.Add(File("src/Settings.cs", ChangeKind.Modified, staged: true));
        return repository;
    }

    private static SampleRepository Large()
    {
        var commits = Enumerable.Range(0, 5000)
            .Select(i => Commit($"Change number {5000 - i}", i % 3 == 0 ? "Priya S." : "Rahul K.", Ago(i / 4.0), [File($"src/File{i % 50}.cs", ChangeKind.Modified)]))
            .ToList();
        var main = new SampleBranch("main", commits, "origin/main");
        var repository = new SampleRepository { Current = main, Locals = { main }, Remotes = { new SampleBranch("origin/main", commits) } };
        repository.Files.Add(new SampleFile(new FileChange("data/large.csv", ChangeKind.Modified),
            "@@ -0,0 +1,20000 @@\n" + string.Concat(Enumerable.Range(1, 20000).Select(i => $"+{i},sample value {i}\n"))));
        repository.Files.AddRange(Enumerable.Range(1, 1500).Select(i => File($"generated/Item{i:0000}.cs", ChangeKind.Untracked)));
        return repository;
    }

    private static List<SampleCommit> History() =>
    [
        Commit("Return orders by id", "Rahul K.", Ago(3), [File("src/Services/OrderService.cs", ChangeKind.Modified), File("src/Services/OrderCache.cs", ChangeKind.Deleted)]),
        Commit("Add order service", "Priya S.", Ago(6), [File("src/Services/OrderService.cs", ChangeKind.Added), File("src/Data/OrderRepository.cs", ChangeKind.Added),
            new SampleFile(new FileChange("assets/logo.png", ChangeKind.Modified), "", Images: new ImageVersions(SampleImages.OldLogo, SampleImages.NewLogo))]),
        Commit("Add order models", "Priya S.", Ago(9), [File("src/Models/OrderModel.cs", ChangeKind.Added), File("src/Models/OrderStatus.cs", ChangeKind.Added)]),
        Commit("Initial commit", "Rahul K.", Ago(10), [File("README.md", ChangeKind.Added)]),
    ];

    private static DateTimeOffset Ago(double days) => DateTimeOffset.Now.AddDays(-days);
}
