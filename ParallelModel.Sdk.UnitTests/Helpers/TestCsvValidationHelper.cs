using Microsoft.VisualBasic.FileIO;
using System.Globalization;
using System.Text;
using System.Text.Json;
using static ParallelModel.Sdk.UnitTests.Helpers.TestCacheHelper;

namespace ParallelModel.Sdk.UnitTests.Helpers
{
    internal static class TestCsvValidationHelper
    {
        internal sealed record CsvTable(string[] Headers, List<string[]> Rows);
        internal static CsvTable NormalizeTarget(CsvTable csvTable, string targetColumn)
        {
            string[] headers = csvTable.Headers.Select(column => column == targetColumn ? "target" : column).ToArray();
            return new CsvTable(headers, csvTable.Rows);
        }

        internal static void ValidatePartition(CsvTable csvTable, string partition)
        {
            int partitionIndex = Array.FindIndex(csvTable.Headers, column => Same(column, "partition"));
            if (partitionIndex >= 0 && csvTable.Rows.Any(row => !Same(row[partitionIndex].Trim(), partition)))
                throw new FormatException($"Unexpected partition value in '{partition}' source CSV.");
        }

        internal static (CsvTable Table, string MatchMethod) AttachTarget(CsvTable childTable, CsvTable parentTable, bool isProjection)
        {
            if (childTable.Rows.Count == 0 || childTable.Rows.Count != parentTable.Rows.Count)
                throw new FormatException("Cannot restore target: upstream and downstream row counts differ.");
            int targetIndex = Array.IndexOf(parentTable.Headers, "target");
            string[] commonColumns = GetFeatures(childTable, null)
                .Where(column => parentTable.Headers.Contains(column, StringComparer.Ordinal)).ToArray();
            if (isProjection && (commonColumns.Length == 0 || commonColumns.Length != GetFeatures(childTable, null).Length))
                throw new FormatException("Cannot verify selected features against their preprocessing source.");
            int[] childIndices = commonColumns.Select(column => Array.IndexOf(childTable.Headers, column)).ToArray();
            int[] parentIndices = commonColumns.Select(column => Array.IndexOf(parentTable.Headers, column)).ToArray();
            int childRowIndex = Array.FindIndex(childTable.Headers, column => Same(column, "row_index"));
            int parentRowIndex = Array.FindIndex(parentTable.Headers, column => Same(column, "row_index"));
            int[]? matchedRows = null;
            string matchMethod = "unique-common-feature-values";
            // Prefer matching unchanged feature values whenever possible. This also
            // handles selectors that remove row_index, and detects reordered rows.
            if (commonColumns.Length > 0)
            {
                matchedRows = TryMatchRows(childTable, parentTable,
                    row => RowKey(row, childIndices), row => RowKey(row, parentIndices));
                if (matchedRows is null && childTable.Rows.Count <= 5000)
                {
                    matchMethod = "unique-common-feature-values-tolerant";
                    matchedRows = TryMatchNumericRows(childTable, parentTable, childIndices, parentIndices);
                }
            }
            // Transformations may change feature values, so use preserved row IDs
            // if available. Projection must still agree with the original features.
            if (matchedRows is null && childRowIndex >= 0 && parentRowIndex >= 0)
            {
                matchMethod = "row_index";
                matchedRows = TryMatchRows(childTable, parentTable,
                    row => CanonicalCell(row[childRowIndex]), row => CanonicalCell(row[parentRowIndex]));
                if (isProjection && matchedRows is not null && Enumerable.Range(0, matchedRows.Length).Any(index =>
                    !MatchingFeatures(childTable.Rows[index], parentTable.Rows[matchedRows[index]], childIndices, parentIndices)))
                    matchedRows = null;
            }
            if (matchedRows is null)
                throw new FormatException("Cannot safely align target rows: no matching unique row_index or unchanged feature keys. " +
                    "Preserve the original row_index and target throughout upstream transformations; positional joining is disabled.");
            List<string[]> restoredRows = new(childTable.Rows.Count);
            for (int index = 0; index < childTable.Rows.Count; index++)
                restoredRows.Add(childTable.Rows[index].Append(parentTable.Rows[matchedRows[index]][targetIndex]).ToArray());
            return (new CsvTable(childTable.Headers.Append("target").ToArray(), restoredRows), matchMethod);
        }

        internal static int[]? TryMatchRows(CsvTable childTable, CsvTable parentTable,
            Func<string[], string> childKey, Func<string[], string> parentKey)
        {
            Dictionary<string, int> parentRowsByKey = new(StringComparer.Ordinal);
            for (int index = 0; index < parentTable.Rows.Count; index++)
            {
                string key = parentKey(parentTable.Rows[index]);
                if (string.IsNullOrWhiteSpace(key) || !parentRowsByKey.TryAdd(key, index))
                    return null;
            }
            HashSet<string> usedKeys = new(StringComparer.Ordinal);
            int[] matchedRows = new int[childTable.Rows.Count];
            for (int index = 0; index < childTable.Rows.Count; index++)
            {
                string key = childKey(childTable.Rows[index]);
                if (!usedKeys.Add(key) || !parentRowsByKey.TryGetValue(key, out int parentIndex))
                    return null;
                matchedRows[index] = parentIndex;
            }
            return matchedRows;
        }

        internal static int[]? TryMatchNumericRows(CsvTable childTable, CsvTable parentTable,
            int[] childIndices, int[] parentIndices)
        {
            HashSet<int> usedParentRows = new();
            int[] matchedRows = new int[childTable.Rows.Count];
            for (int childIndex = 0; childIndex < childTable.Rows.Count; childIndex++)
            {
                int matchingParentIndex = -1;
                for (int parentIndex = 0; parentIndex < parentTable.Rows.Count; parentIndex++)
                {
                    if (!MatchingFeatures(childTable.Rows[childIndex], parentTable.Rows[parentIndex], childIndices, parentIndices))
                        continue;
                    if (matchingParentIndex >= 0)
                        return null;
                    matchingParentIndex = parentIndex;
                }
                if (matchingParentIndex < 0 || !usedParentRows.Add(matchingParentIndex))
                    return null;
                matchedRows[childIndex] = matchingParentIndex;
            }
            return matchedRows;
        }

        internal static bool MatchingFeatures(string[] childRow, string[] parentRow, int[] childIndices, int[] parentIndices)
        {
            for (int index = 0; index < childIndices.Length; index++)
            {
                string childValue = childRow[childIndices[index]];
                string parentValue = parentRow[parentIndices[index]];
                if (CanonicalCell(childValue) == CanonicalCell(parentValue))
                    continue;
                if (!double.TryParse(childValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double childNumber) ||
                    !double.TryParse(parentValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double parentNumber) ||
                    !double.IsFinite(childNumber) || !double.IsFinite(parentNumber) ||
                    Math.Abs(childNumber - parentNumber) > 1e-12 * Math.Max(1.0, Math.Max(Math.Abs(childNumber), Math.Abs(parentNumber))))
                    return false;
            }
            return true;
        }

        internal static string CanonicalCell(string value) =>
            double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number)
                ? (number == 0 ? "0" : number.ToString("R", CultureInfo.InvariantCulture)) : value.Trim();

        internal static string RowKey(string[] row, int[] indices) =>
            JsonSerializer.Serialize(indices.Select(index => CanonicalCell(row[index])).ToArray());

        internal static CsvTable ProjectColumns(CsvTable csvTable, string[] columns)
        {
            int[] indices = columns.Select(column => Array.IndexOf(csvTable.Headers, column)).ToArray();
            string[] missingColumns = columns.Where((column, index) => indices[index] < 0).ToArray();
            if (missingColumns.Length > 0)
                throw new FormatException($"CSV is missing required columns: {string.Join(", ", missingColumns)}.");
            return new CsvTable(columns, csvTable.Rows.Select(row => indices.Select(index => row[index]).ToArray()).ToList());
        }

        internal static (CsvTable Table, string Method) AlignTestFromPreprocessing(CsvTable selectedTestTable,
            CsvTable preprocessingTable, string[] featureColumns, string? targetColumn)
        {
            ValidatePartition(preprocessingTable, "test");
            if (selectedTestTable.Rows.Count == 0 || selectedTestTable.Rows.Count != preprocessingTable.Rows.Count)
                throw new FormatException("Cannot align test features: selected and preprocessing test row counts differ.");
            CsvTable projectedTable = ProjectColumns(preprocessingTable, featureColumns);
            if (targetColumn is null)
                return (projectedTable, "project-preprocessing-test-blob");

            // When the preprocessing artifact contains its own target, retain features and
            // labels together from that same source; no positional join is required.
            string? preprocessingTarget = FindTarget(preprocessingTable);
            if (preprocessingTarget is not null)
            {
                CsvTable labelledTable = ProjectTrainingTable(preprocessingTable, featureColumns, preprocessingTarget);
                string[] headers = featureColumns.Append(targetColumn).ToArray();
                return (new CsvTable(headers, labelledTable.Rows), "project-preprocessing-test-blob-with-target");
            }

            // Otherwise preserve recovered test labels by matching unchanged selected
            // values (or verified row IDs), not by assuming identical row positions.
            string[] selectedFeatures = GetFeatures(selectedTestTable, targetColumn);
            if (selectedFeatures.Length == 0 || selectedFeatures.Any(column => !preprocessingTable.Headers.Contains(column, StringComparer.Ordinal)))
                throw new FormatException("Cannot verify selected test rows against preprocessing source.");
            int[] selectedIndices = selectedFeatures.Select(column => Array.IndexOf(selectedTestTable.Headers, column)).ToArray();
            int[] preprocessingIndices = selectedFeatures.Select(column => Array.IndexOf(preprocessingTable.Headers, column)).ToArray();
            int[]? matchedRows = TryMatchRows(selectedTestTable, preprocessingTable,
                row => RowKey(row, selectedIndices), row => RowKey(row, preprocessingIndices));
            string matchMethod = "unique-common-feature-values";
            if (matchedRows is null && selectedTestTable.Rows.Count <= 5000)
            {
                matchedRows = TryMatchNumericRows(selectedTestTable, preprocessingTable, selectedIndices, preprocessingIndices);
                matchMethod = "unique-common-feature-values-tolerant";
            }
            int selectedRowIndex = Array.FindIndex(selectedTestTable.Headers, column => Same(column, "row_index"));
            int preprocessingRowIndex = Array.FindIndex(preprocessingTable.Headers, column => Same(column, "row_index"));
            if (matchedRows is null && selectedRowIndex >= 0 && preprocessingRowIndex >= 0)
            {
                matchedRows = TryMatchRows(selectedTestTable, preprocessingTable,
                    row => CanonicalCell(row[selectedRowIndex]), row => CanonicalCell(row[preprocessingRowIndex]));
                if (matchedRows is not null && Enumerable.Range(0, matchedRows.Length).Any(index =>
                    !MatchingFeatures(selectedTestTable.Rows[index], preprocessingTable.Rows[matchedRows[index]], selectedIndices, preprocessingIndices)))
                    matchedRows = null;
                matchMethod = "verified-row-index";
            }
            if (matchedRows is null)
                throw new FormatException("Cannot safely align test labels to the preprocessing rows. Preserve target or unique row_index upstream.");
            int targetIndex = Array.IndexOf(selectedTestTable.Headers, targetColumn);
            if (targetIndex < 0)
                throw new FormatException("Aligned test input is missing its original target.");
            List<string[]> alignedRows = new(selectedTestTable.Rows.Count);
            for (int index = 0; index < matchedRows.Length; index++)
                alignedRows.Add(projectedTable.Rows[matchedRows[index]].Append(selectedTestTable.Rows[index][targetIndex]).ToArray());
            return (new CsvTable(featureColumns.Append(targetColumn).ToArray(), alignedRows), matchMethod);
        }

        internal static CsvTable ProjectTrainingTable(CsvTable csvTable, string[] featureColumns, string targetColumn)
        {
            string[] headers = featureColumns.Append(targetColumn).ToArray();
            int[] indices = headers.Select(column => Array.IndexOf(csvTable.Headers, column)).ToArray();
            if (indices.Any(index => index < 0))
                throw new FormatException("Prepared training input is missing a required column.");
            return new CsvTable(headers, csvTable.Rows.Select(row => indices.Select(index => row[index]).ToArray()).ToList());
        }

        internal static string? FindTarget(CsvTable csvTable)
        {
            string[] targetColumns = csvTable.Headers.Where(column => Same(column, "target") || Same(column, "label")).ToArray();
            if (targetColumns.Length > 1)
                throw new FormatException("Ambiguous target/label columns in selected_dataset.csv.");
            return targetColumns.SingleOrDefault();
        }

        internal static string[] GetFeatures(CsvTable csvTable, string? targetColumn) => csvTable.Headers.Where(column =>
            !Same(column, targetColumn) && !Same(column, "target") && !Same(column, "label") && !Same(column, "partition") && !Same(column, "row_index") &&
            !Same(column, "index") && !Same(column, "Unnamed: 0")).ToArray();

        internal static double ParseFinite(string value, string column)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) || !double.IsFinite(number))
                throw new FormatException($"Non-numeric or non-finite value in '{column}'.");
            return number;
        }

        internal static void ValidateNumericFeatures(CsvTable csvTable, string[] featureColumns)
        {
            if (csvTable.Rows.Count == 0)
                throw new FormatException("selected_dataset.csv contains no rows.");
            foreach (string featureColumn in featureColumns)
            {
                int columnIndex = Array.IndexOf(csvTable.Headers, featureColumn);
                foreach (string[] row in csvTable.Rows)
                    ParseFinite(row[columnIndex], featureColumn);
            }
        }

        internal static void ValidateTargets(CsvTable trainTable, CsvTable testTable, string targetColumn, bool isRegression)
        {
            int trainTargetIndex = Array.IndexOf(trainTable.Headers, targetColumn);
            int testTargetIndex = Array.IndexOf(testTable.Headers, targetColumn);
            if (isRegression)
            {
                foreach (string[] row in trainTable.Rows)
                    ParseFinite(row[trainTargetIndex], targetColumn);
                foreach (string[] row in testTable.Rows)
                    ParseFinite(row[testTargetIndex], targetColumn);
            }
            else
            {
                HashSet<string> trainLabels = trainTable.Rows.Select(row => row[trainTargetIndex]).ToHashSet(StringComparer.Ordinal);
                if (trainLabels.Count < 2 || trainLabels.Any(string.IsNullOrWhiteSpace) ||
                    testTable.Rows.Any(row => !trainLabels.Contains(row[testTargetIndex])))
                    throw new FormatException("Classification requires at least two training classes and known, nonempty test labels.");
                foreach (string label in trainLabels)
                    if (double.TryParse(label, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) &&
                        (!double.IsFinite(number) || number != Math.Truncate(number)))
                        throw new FormatException("Classifiers cannot use continuous numeric targets.");
            }
        }

        internal static CsvTable ParseCsv(byte[] bytes)
        {
            using MemoryStream stream = new(bytes, writable: false);
            using StreamReader reader = new(stream, new UTF8Encoding(false, true),
                detectEncodingFromByteOrderMarks: true);
            using TextFieldParser parser = new(reader)
            {
                HasFieldsEnclosedInQuotes = true,
                TrimWhiteSpace = false
            };
            parser.SetDelimiters(",");
            string[] columns = parser.ReadFields()
                ?? throw new FormatException("CSV is missing a header.");
            columns = columns.Select(x => x.Trim().TrimStart('\uFEFF')).ToArray();
            if (columns.Any(string.IsNullOrWhiteSpace) || columns.Distinct(StringComparer.OrdinalIgnoreCase).Count() != columns.Length)
                throw new FormatException("CSV headers are empty or duplicated.");
            List<string[]> rows = new();
            while (!parser.EndOfData)
            {
                string[] values = parser.ReadFields()
                    ?? throw new FormatException("CSV has unreadable rows.");
                if (values.Length != columns.Length)
                    throw new FormatException("CSV row width differs from header.");
                rows.Add(values);
            }
            return new CsvTable(columns, rows);
        }

        internal static byte[] EncodeCsv(CsvTable table)
        {
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.AppendLine(string.Join(',', table.Headers.Select(EscapeCsv)));
            foreach (string[] row in table.Rows)
                stringBuilder.AppendLine(string.Join(',', row.Select(EscapeCsv)));
            return new UTF8Encoding(false).GetBytes(stringBuilder.ToString());
        }

        internal static string EscapeCsv(string value) =>
            value.IndexOfAny([',', '"', '\r', '\n']) >= 0
                ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;


    }
}
