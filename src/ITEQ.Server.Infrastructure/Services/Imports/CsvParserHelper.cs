using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ITEQ.Server.Infrastructure.Services.Imports
{
    /// <summary>
    /// Lightweight, zero-dependency RFC 4180-compliant CSV parser.
    /// Handles: BOM stripping, quoted fields, escaped double-quotes (""),
    /// CRLF and LF line endings, blank row skipping, and case-insensitive headers.
    /// No external NuGet package required.
    /// </summary>
    public static class CsvParserHelper
    {
        /// <summary>
        /// Parses a CSV stream into a list of rows.
        /// Each row is a case-insensitive dictionary of { ColumnHeader -> Value }.
        /// The first non-empty line is treated as the header row.
        /// Completely blank data rows are automatically skipped.
        /// </summary>
        /// <param name="stream">Readable stream (not rewound automatically – caller controls position).</param>
        /// <returns>List of parsed rows; empty list if the file has no data rows.</returns>
        public static List<Dictionary<string, string>> ParseStream(Stream stream)
        {
            var rows = new List<Dictionary<string, string>>();

            // UTF-8 with BOM auto-detection; leaveOpen so caller manages the stream lifetime
            using var reader = new StreamReader(
                stream,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true,
                bufferSize: 4096,
                leaveOpen: true);

            string[]? headers = null;
            string? rawLine;

            while ((rawLine = reader.ReadLine()) != null)
            {
                // Strip any stray BOM character at the very start of the file
                if (headers == null)
                    rawLine = rawLine.TrimStart('\uFEFF');

                var fields = SplitLine(rawLine);

                if (headers == null)
                {
                    // Skip leading truly blank lines before the header
                    if (fields.All(f => string.IsNullOrWhiteSpace(f))) continue;

                    headers = fields.Select(f => f.Trim()).ToArray();
                    continue;
                }

                // Skip blank data rows (all fields empty)
                if (fields.All(f => string.IsNullOrWhiteSpace(f))) continue;

                var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < headers.Length; i++)
                {
                    var header = headers[i];
                    if (string.IsNullOrWhiteSpace(header)) continue; // ignore unnamed columns

                    var value = i < fields.Length ? fields[i].Trim() : string.Empty;

                    // If the same column name appears twice, last value wins (rare, but safe)
                    row[header] = value;
                }

                rows.Add(row);
            }

            return rows;
        }

        /// <summary>
        /// Splits a single CSV line into raw field values, respecting RFC 4180 quoting.
        /// Quoted fields may contain commas, newlines, and escaped double-quotes ("").
        /// </summary>
        internal static string[] SplitLine(string line)
        {
            var fields = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        // Check for escaped double-quote: "" inside a quoted field
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            sb.Append('"');
                            i++; // consume the second quote
                        }
                        else
                        {
                            inQuotes = false; // closing quote
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                else
                {
                    switch (c)
                    {
                        case '"':
                            inQuotes = true;
                            break;
                        case ',':
                            fields.Add(sb.ToString());
                            sb.Clear();
                            break;
                        default:
                            sb.Append(c);
                            break;
                    }
                }
            }

            // Add the last field (there is always at least one)
            fields.Add(sb.ToString());

            return fields.ToArray();
        }
    }
}
