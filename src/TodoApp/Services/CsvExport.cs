namespace TodoApp.Services;

/// <summary>The finished CSV file: its name and its bytes (UTF-8 with a byte-order mark).</summary>
public sealed record CsvExport(string FileName, byte[] Content);
