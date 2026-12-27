using VersionSidekick.Presentation.Diffs;

namespace VersionSidekick.Tests.Presentation;

public class DiffParserTests
{
    [Fact]
    public void Changed_lines_sit_side_by_side_and_the_shorter_side_is_padded()
    {
        var diff = DiffParser.Parse("--- a/x\n+++ b/x\n@@ -10,3 +10,4 @@ class X\n same\n-old\n+new\n+more\n end\n", "x.cs");

        Assert.Equal((2, 1), (diff.Added, diff.Removed));
        Assert.Equal([DiffLineKind.Heading, DiffLineKind.Context, DiffLineKind.Removed, DiffLineKind.Blank, DiffLineKind.Context], diff.Left.Select(l => l.Kind));
        Assert.Equal([DiffLineKind.Heading, DiffLineKind.Context, DiffLineKind.Added, DiffLineKind.Added, DiffLineKind.Context], diff.Right.Select(l => l.Kind));
        Assert.Equal([null, 10, 11, null, 12], diff.Left.Select(l => l.Number));
        Assert.Equal([null, 10, 11, 12, 13], diff.Right.Select(l => l.Number));
        Assert.Equal(6, diff.Unified.Count);
    }

    [Fact]
    public void Changed_lines_that_look_like_headers_are_still_content()
    {
        var diff = DiffParser.Parse("--- a/x\n+++ b/x\n@@ -1,2 +1,2 @@\n--- old title\n-@@ -1 +1 @@\n+++ new title\n+x\n\\ No newline at end of file\n", "x.cs");
        Assert.Equal((2, 2), (diff.Added, diff.Removed));
        Assert.Contains(diff.Left, l => l.Text == "-- old title");
        Assert.Contains(diff.Right, l => l.Text == "++ new title");
    }

    [Fact]
    public void Several_files_binary_files_and_conflicts_are_readable()
    {
        var files = DiffParser.Parse("diff --git a/a b/a\n--- a/a\n+++ b/a\n@@ -1 +1 @@\n-1\n+2\ndiff --git a/b b/b\n--- a/b\n+++ b/b\n@@ -0,0 +1 @@\n+3\n", "x.cs", showFileNames: true);
        Assert.Equal((2, 1), (files.Added, files.Removed));
        Assert.Equal(["a", "b"], files.Unified.Where(l => l.Kind == DiffLineKind.Heading && !l.Text.StartsWith("@@")).Select(l => l.Text));

        Assert.StartsWith("Binary", Assert.Single(DiffParser.Parse("Binary files a/x and b/x differ\n", "x.cs").Unified).Text);

        var conflict = DiffParser.Parse("diff --cc x\n--- a/x\n+++ b/x\n@@@ -1,1 -1,1 +1,5 @@@\n++<<<<<<< HEAD\n +ours\n++=======\n+ theirs\n++>>>>>>> other\n", "x.cs");
        Assert.Equal(5, conflict.Added);
        Assert.Equal(1, conflict.Right[1].Number);
    }

    [Fact]
    public void File_headings_show_the_exact_name()
    {
        var diff = DiffParser.Parse("--- a/lib/a b.cs\t\n+++ b/lib/a b.cs\t\n@@ -1 +1 @@\n-1\n+2\n--- a/old.cs\n+++ /dev/null\n@@ -1 +0,0 @@\n-1\n", "Stash", showFileNames: true);
        Assert.Equal(["lib/a b.cs", "old.cs"], diff.Unified.Where(l => l.Kind == DiffLineKind.Heading && !l.Text.StartsWith("@@")).Select(l => l.Text));
    }

    [Fact]
    public void Every_line_can_be_selected_on_its_own_and_keeps_its_tabs()
    {
        var diff = DiffParser.Parse("@@ -1,1 +1,4 @@\n same\n+\ta\n+b\n+c\n", "x.cs");
        Assert.Equal(diff.Left.Count, diff.Left.Distinct().Count());
        Assert.Equal(("\ta", "    a"), (diff.Right[2].Source, diff.Right[2].Text));
    }

    [Fact]
    public void Empty_diff_has_no_lines() => Assert.Empty(DiffParser.Parse("", "x.cs").Unified);
}
