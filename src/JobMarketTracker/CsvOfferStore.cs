using System.Globalization;
using System.Text;

namespace JobMarketTracker
{
    public sealed class CsvOfferStore
    {
        private const string Header = "date,technology,location,offers";
        private const string DateFormat = "yyyy-MM-dd";

        private readonly string _path;

        public CsvOfferStore(string path)
        {
            _path = path;
        }

        public async Task UpsertAsync(IEnumerable<OfferRecord> records, CancellationToken cancellationToken = default)
        {
            var rows = (await LoadAsync(cancellationToken))
                .ToDictionary(record => (record.Date, record.Technology, record.Location));

            foreach (var record in records)
            {
                rows[(record.Date, record.Technology, record.Location)] = record;
            }

            await SaveAsync(rows.Values, cancellationToken);
        }

        private async Task<IReadOnlyList<OfferRecord>> LoadAsync(CancellationToken cancellationToken)
        {
            if (!File.Exists(_path))
            {
                return [];
            }

            var lines = await File.ReadAllLinesAsync(_path, cancellationToken);

            return lines
                .Skip(1)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(Parse)
                .ToList();
        }

        private async Task SaveAsync(IEnumerable<OfferRecord> records, CancellationToken cancellationToken)
        {
            var builder = new StringBuilder();
            builder.Append(Header).Append('\n');

            var ordered = records
                .OrderBy(record => record.Date)
                .ThenBy(record => record.Technology, StringComparer.Ordinal)
                .ThenBy(record => record.Location, StringComparer.Ordinal);

            foreach (var record in ordered)
            {
                builder.Append(Format(record)).Append('\n');
            }

            var directory = Path.GetDirectoryName(Path.GetFullPath(_path));
            if (directory is not null)
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(_path, builder.ToString(), new UTF8Encoding(false), cancellationToken);
        }

        private static OfferRecord Parse(string line)
        {
            var parts = line.Split(',');
            if (parts.Length != 4)
            {
                throw new InvalidDataException($"Invalid CSV line: {line}");
            }

            return new OfferRecord(
                DateOnly.ParseExact(parts[0], DateFormat, CultureInfo.InvariantCulture),
                parts[1],
                parts[2],
                int.Parse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture));
        }

        private static string Format(OfferRecord record)
        {
            return string.Join(
                ',',
                record.Date.ToString(DateFormat, CultureInfo.InvariantCulture),
                record.Technology,
                record.Location,
                record.Offers.ToString(CultureInfo.InvariantCulture));
        }
    }
}
