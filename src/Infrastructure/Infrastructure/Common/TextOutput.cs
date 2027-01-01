using System.Text;

namespace VersionSidekick.Infrastructure.Common;

/// <summary>Collects text that Git prints. It can be read before the end, because a program that Git started can keep the output open.</summary>
/// <param name="maxLength">Reading stops after this many characters.</param>
/// <param name="progress">Receives each line. Git ends progress updates with a carriage return.</param>
public class TextOutput(int maxLength = int.MaxValue, IProgress<string>? progress = null)
{
    private readonly StringBuilder _all = new();
    private readonly StringBuilder _line = new();

    /// <summary>Whether there was more text than wanted.</summary>
    public bool IsCutOff { get; private set; }

    public async Task ReadAsync(StreamReader reader, CancellationToken ct)
    {
        var buffer = new char[4096];
        int count;
        while (!IsCutOff && (count = await reader.ReadAsync(buffer, ct)) > 0)
        {
            lock (_all) _all.Append(buffer, 0, count);
            IsCutOff = _all.Length > maxLength;
            if (progress is not null) Report(buffer.AsSpan(0, count), progress);
        }
    }

    public override string ToString()
    {
        lock (_all) return _all.ToString();
    }

    private void Report(ReadOnlySpan<char> text, IProgress<string> progress)
    {
        foreach (var c in text)
        {
            if (c is not ('\r' or '\n')) _line.Append(c);
            else if (_line.Length > 0)
            {
                progress.Report(_line.ToString().Trim());
                _line.Clear();
            }
        }
    }
}
