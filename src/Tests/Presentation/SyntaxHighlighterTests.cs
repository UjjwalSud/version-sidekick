using VersionSidekick.Presentation.Diffs;

namespace VersionSidekick.Tests.Presentation;

public class SyntaxHighlighterTests
{
    [Theory]
    [InlineData("a.cs", "var x = Get(\"a // b\"); // done", "Keyword:var Name:x Method:Get Text:\"a // b\" Comment:// done")]
    [InlineData("a.cs", "List<string> items = 12;", "Type:List Keyword:string Name:items Number:12")]
    [InlineData("a.tsx", "<FormInput label={UiText.adverts}>", "Bracket:< Type:FormInput Attribute:label Type:UiText Name:adverts Bracket:>")]
    [InlineData("a.tsx", "<div className=\"md:col-span-4\">", "Bracket:< Tag:div Attribute:className Text:\"md:col-span-4\" Bracket:>")]
    [InlineData("a.tsx", "</div>", "Bracket:</ Tag:div Bracket:>")]
    [InlineData("a.tsx", ".map((i) => (", "Method:map Name:i")]
    [InlineData("a.tsx", "if (a < b && c > d) don't", "Keyword:if Name:a Name:b Name:c Name:d Name:don Name:t")]
    [InlineData("a.xaml", "<TextBlock x:Name=\"A\" /> it's for you", "Bracket:< Type:TextBlock Attribute:x:Name Text:\"A\" Bracket:/>")]
    [InlineData("a.json", "\"Timeout\": 30, \"On\": true", "Attribute:\"Timeout\" Number:30 Attribute:\"On\" Keyword:true")]
    [InlineData("a.sql", "SELECT Id FROM Cases -- all", "Keyword:SELECT Type:Id Keyword:FROM Type:Cases Comment:-- all")]
    [InlineData("a.md", "for the \"reader\"", "")]
    public void Code_is_split_into_coloured_pieces(string path, string line, string expected) =>
        Assert.Equal(expected, Describe(new SyntaxHighlighter(path), line));

    [Fact]
    public void Comments_and_tags_can_span_lines()
    {
        var code = new SyntaxHighlighter("a.tsx");
        Assert.Equal("Comment:/* one", Describe(code, "/* one"));
        Assert.Equal("Comment:two */ Keyword:return", Describe(code, "two */ return"));
        Assert.Equal("Bracket:< Tag:input", Describe(code, "<input"));
        Assert.Equal("Attribute:value Name:a Method:go Name:a Bracket:/>", Describe(code, "value={a => go(a)} />"));
    }

    [Fact]
    public void Every_character_is_covered_whatever_the_input()
    {
        const string Characters = "<>/{}()'\"`\\ ab.C1*-:#=&!?@$_";
        var random = new Random(1);
        foreach (var path in new[] { "a.cs", "a.tsx", "a.xaml", "a.css", "a.json", "a.sql", "a.py", "a.yml", "a" })
        {
            var code = new SyntaxHighlighter(path);
            for (var i = 0; i < 2000; i++)
            {
                var line = string.Concat(Enumerable.Range(0, random.Next(30)).Select(_ => Characters[random.Next(Characters.Length)]));
                var end = 0;
                foreach (var token in code.Highlight(line))
                {
                    Assert.Equal(end, token.Start);
                    end += token.Length;
                }
                Assert.Equal(line.Length, end);
            }
        }
    }

    [Fact]
    public void Indent_guides_continue_through_empty_lines()
    {
        var diff = DiffParser.Parse("@@ -1,3 +1,3 @@\n         a\n \n     b\n", "x.cs");
        Assert.Equal([0, 8, 4, 4], diff.Right.Select(l => l.Indent));
    }

    private static string Describe(SyntaxHighlighter code, string line) => string.Join(' ', code.Highlight(line)
        .Where(t => t.Kind != TokenKind.Plain).Select(t => $"{t.Kind}:{line.Substring(t.Start, t.Length)}"));
}
