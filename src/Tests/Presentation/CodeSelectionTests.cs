using VersionSidekick.Presentation.Diffs;

namespace VersionSidekick.Tests.Presentation;

public class CodeSelectionTests
{
    private static readonly DiffLineViewModel[] Lines =
    [
        new(null, "@@ heading", DiffLineKind.Heading, []),
        new(1, "\tvar name = 1;", DiffLineKind.Context, []),
        new(2, "", DiffLineKind.Context, []),
        DiffLineViewModel.CreateBlank(),
        new(3, "return a_b;", DiffLineKind.Added, []),
    ];

    [Theory]
    [InlineData(1, 8, 1, 12, "name")]
    [InlineData(1, 12, 1, 8, "name")] // Selected backwards.
    [InlineData(1, 0, 1, 7, "\tvar")] // A tab stays a tab.
    [InlineData(1, 15, 2, 0, "1;|")]
    [InlineData(1, 15, 4, 6, "1;||return")] // Without the padding.
    [InlineData(4, 6, 0, 0, "\tvar name = 1;||return")] // Without the heading.
    [InlineData(1, 5, 1, 5, null)]
    [InlineData(0, 0, 0, 5, null)]
    [InlineData(3, 0, 4, 0, null)]
    public void Copies_exactly_the_selected_code(int fromLine, int fromColumn, int toLine, int toColumn, string? expected) =>
        Assert.Equal(expected?.Replace("|", Environment.NewLine), new CodeSelection(Lines, new(fromLine, fromColumn), new(toLine, toColumn)).GetText());

    [Fact]
    public void Gives_the_selected_part_of_each_line()
    {
        var selection = new CodeSelection(Lines, new(4, 6), new(1, 8));
        Assert.Equal([null, new CodeRange(8, 17, true), new CodeRange(0, 0, true), null, new CodeRange(0, 6, false)],
            Enumerable.Range(0, Lines.Length).Select(selection.GetRange));
    }

    [Theory]
    [InlineData(1, 9, "name")]
    [InlineData(1, 12, "name")] // Just after the word.
    [InlineData(1, 13, "=")]
    [InlineData(1, 1, "\t")]
    [InlineData(4, 8, "a_b")]
    [InlineData(4, 11, ";")]
    [InlineData(2, 0, null)]
    public void Selects_the_word_at_a_position(int line, int column, string? expected) =>
        Assert.Equal(expected, CodeSelection.Word(Lines, new(line, column)).GetText());

    [Theory]
    [InlineData(1, 2, "\tvar name = 1;|")]
    [InlineData(2, 1, "\tvar name = 1;|")]
    [InlineData(4, 4, "return a_b;")]
    public void Selects_whole_lines_in_both_directions(int from, int to, string expected) =>
        Assert.Equal(expected.Replace("|", Environment.NewLine), CodeSelection.Lines(Lines, from, to).GetText());

    [Fact]
    public void Tabs_and_characters_stored_as_several_are_not_split()
    {
        const string Source = "a\t😀e\u0301b"; // Shown in columns 0, 1 to 4, 5 to 6, 7 to 8 and 9.
        var columns = new CodeColumns(Source);
        Assert.Equal([0, 1, 1, 5, 5, 5, 7, 7, 9, 9, 10, 10], Enumerable.Range(0, 12).Select(columns.Snap));
        Assert.Equal([1, 5, 7, 9, 10, 10], new[] { 0, 1, 5, 7, 9, 10 }.Select(columns.Next));
        Assert.Equal([0, 0, 1, 5, 7, 9], new[] { 0, 1, 5, 7, 9, 10 }.Select(columns.Previous));
        Assert.Equal("😀", CodeSelection.Word([new(1, Source, DiffLineKind.Context, [])], new(0, 6)).GetText());
        Assert.Equal("e\u0301b", CodeSelection.Word([new(1, Source, DiffLineKind.Context, [])], new(0, 9)).GetText());
    }
}
