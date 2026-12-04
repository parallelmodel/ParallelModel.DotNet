using Microsoft.VisualBasic.FileIO;
using ParallelModel.Sdk.ML.Pipeline.Models;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace ParallelModel.Sdk.ML.Pipeline.Internal;

/// <summary>Inspects dataset contents to determine file metadata and feature schema.</summary>
internal static class PipelineDatasetInspector
{
    /// <summary>Inspects the downloaded dataset to determine its schema and file metadata.</summary>
    /// <param name="bytes">The downloaded dataset bytes.</param>
    /// <param name="fileName">The name of the requested file in the artifact.</param>
    /// <param name="options">The configuration options for the operation.</param>
    /// <param name="generatedFeatures">Feature column names reported by dataset generation, if available.</param>
    /// <param name="generatedTargets">Target column names reported by dataset generation, if available.</param>
    /// <param name="token">The cancellation token for the operation.</param>
    /// <returns>The resulting pipeline dataset metadata.</returns>
    internal static PipelineDatasetMetadata Inspect(byte[] bytes, string? fileName,
        PipelineDatasetInspectionOptions options, IReadOnlyList<string>? generatedFeatures,
        IReadOnlyList<string>? generatedTargets, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (bytes.Length == 0) throw new InvalidDataException("Dataset is empty.");
        string? name = string.IsNullOrWhiteSpace(fileName) ? null : PipelineArtifactResolver.FileName(fileName);
        string? extension = name is null ? null : Path.GetExtension(name);
        string? format = options.FileFormat?.Trim().TrimStart('.').ToLowerInvariant();
        string? nameFormat = string.IsNullOrEmpty(extension) ? null : extension.TrimStart('.').ToLowerInvariant();
        if (format is not null && (nameFormat is "csv" or "tsv") && format != nameFormat)
            throw new InvalidDataException("Configured dataset format conflicts with the file extension.");
        format ??= nameFormat;
        if (format is not null && format is not ("csv" or "tsv"))
            throw new NotSupportedException($"Dataset inspection supports CSV and TSV, not '{format}'.");
        // Decode text strictly (including BOM-aware UTF-8/UTF-16). Reject binary content.
        using var reader = new StreamReader(new MemoryStream(bytes, writable: false),
            new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
        string text = reader.ReadToEnd();
        if (text.IndexOf('\0') >= 0) throw new InvalidDataException("Dataset is not a supported text table.");
        token.ThrowIfCancellationRequested();
        if (format is null)
        {
            int csvColumns = HeaderWidth(text, ",");
            int tsvColumns = HeaderWidth(text, "\t");
            if (csvColumns > 1 && tsvColumns <= 1) format = "csv";
            else if (tsvColumns > 1 && csvColumns <= 1) format = "tsv";
            else throw new InvalidDataException("Dataset format is ambiguous. Specify csv or tsv in DatasetInspection.FileFormat.");
        }
        using var parser = CreateParser(text, format == "csv" ? "," : "\t");
        string[] columns = parser.ReadFields() ?? throw new InvalidDataException("Dataset header is missing.");
        if (columns.Length < 2 || columns.Any(string.IsNullOrWhiteSpace) || columns.Distinct(StringComparer.Ordinal).Count() != columns.Length)
            throw new InvalidDataException("Dataset must have at least two uniquely named, nonempty columns.");
        string? target = options.TargetColumn;
        if (target is null && generatedTargets is { Count: 1 }) target = generatedTargets[0];
        if (string.IsNullOrWhiteSpace(target))
            throw new InvalidDataException("Specify DatasetInspection.TargetColumn when the dataset does not declare a single target.");
        if (!columns.Contains(target, StringComparer.Ordinal))
            throw new InvalidDataException($"Target column '{target}' was not found in the dataset.");
        var excluded = new HashSet<string>(options.ExcludedColumns, StringComparer.Ordinal) { target };
        if (generatedTargets is not null) excluded.UnionWith(generatedTargets);
        var allowed = generatedFeatures is { Count: > 0 } ? new HashSet<string>(generatedFeatures, StringComparer.Ordinal) : null;
        if (allowed is not null && allowed.Any(column => !columns.Contains(column, StringComparer.Ordinal)))
            throw new InvalidDataException("Dataset metadata refers to features absent from the downloaded header.");
        string[] features = columns.Where(column => !excluded.Contains(column) && (allowed is null || allowed.Contains(column))).ToArray();
        if (features.Length == 0) throw new InvalidDataException("No feature columns remain after inspection.");
        var observed = new bool[columns.Length];
        var numeric = Enumerable.Repeat(true, columns.Length).ToArray();
        var boolean = Enumerable.Repeat(true, columns.Length).ToArray();
        long rowCount = 0;
        while (!parser.EndOfData)
        {
            token.ThrowIfCancellationRequested();
            string[]? fields = parser.ReadFields();
            if (fields is null) break;
            if (fields.Length != columns.Length)
                throw new InvalidDataException($"Dataset row {rowCount + 2} has {fields.Length} fields; expected {columns.Length}.");
            rowCount++;
            for (int i = 0; i < fields.Length; i++)
            {
                string value = fields[i].Trim();
                if (value.Length == 0 || value is "NA" or "NaN" or "nan" or "null" or "?") continue;
                observed[i] = true;
                numeric[i] &= double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number);
                boolean[i] &= bool.TryParse(value, out _);
            }
        }
        if (rowCount == 0) throw new InvalidDataException("Dataset contains no data rows.");
        var types = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < columns.Length; i++)
            types.Add(columns[i], !observed[i] ? "unknown" : numeric[i] ? "numeric" : boolean[i] ? "boolean" : "string");
        var featureTypes = features.Select(column => types[column]).Where(type => type != "unknown").Distinct().ToArray();
        // Text vs categorical strings cannot be established from the file alone; allow an explicit override.
        PipelineDataKind kind = options.DataKind ?? (featureTypes.Length == 1 ? featureTypes[0] switch
        {
            "numeric" => PipelineDataKind.Numeric,
            "boolean" => PipelineDataKind.Categorical,
            _ => PipelineDataKind.Text
        } : PipelineDataKind.Mixed);
        return new(name, string.IsNullOrEmpty(extension) ? "." + format : extension, format, kind, RunContext.Freeze(columns), RunContext.Freeze(features), target,
            new ReadOnlyDictionary<string, string>(types), rowCount, columns.Length, bytes.LongLength);
    }

    /// <summary>Creates a delimited text parser for the supplied content.</summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="delimiter">The field delimiter.</param>
    /// <returns>The resulting text field parser.</returns>
    private static TextFieldParser CreateParser(string text, string delimiter)
    {
        var parser = new TextFieldParser(new StringReader(text))
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(delimiter);
        return parser;
    }

    /// <summary>Determines the number of fields in the dataset header.</summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="delimiter">The field delimiter.</param>
    /// <returns>The number of fields in the header.</returns>
    private static int HeaderWidth(string text, string delimiter)
    {
        try { using var parser = CreateParser(text, delimiter); return parser.ReadFields()?.Length ?? 0; }
        catch (MalformedLineException) { return 0; }
    }
}
