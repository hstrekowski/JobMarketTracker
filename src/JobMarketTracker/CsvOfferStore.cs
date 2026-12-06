using System.Globalization;
using System.Text;

namespace JobMarketTracker
{
    public sealed class CsvOfferStore
    {
        private const string Header = "date,technology,location,experience,offers";
        private const string DateFormat = "yyyy-MM-dd";

        private readonly string _path;

        public CsvOfferStore(string path)
        {
            _path = path;
        }

        public async Task UpsertAsync(IEnumerable<OfferRecord> records, CancellationToken cancellationToken = default)
        {
            var rows = (await LoadAsync(cancellationToken))
                .ToDictionary(record => (record.Date, record.Technology, record.Location, record.Experience));

            foreach (var record in records)
            {
                rows[(record.Date, record.Technology, record.Location, record.Experience)] = record;
            }

            await SaveAsync(rows.Values, cancellationToken);
        }

        public async Task<IReadOnlyList<OfferRecord>> LoadAsync(CancellationToken cancellationToken = default)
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
                .ThenBy(record => record.Location, StringComparer.Ordinal)
                .ThenBy(record => record.Experience, StringComparer.Ordinal);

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

            return parts.Length switch
            {
                4 => CreateRecord(parts[0], parts[1], parts[2], ExperienceLevel.All.Slug, parts[3]),
                5 => CreateRecord(parts[0], parts[1], parts[2], parts[3], parts[4]),
                _ => throw new InvalidDataException($"Invalid CSV line: {line}"),
            };
        }

        private static OfferRecord CreateRecord(string date, string technology, string location, string experience, string offers)
        {
            return new OfferRecord(
                DateOnly.ParseExact(date, DateFormat, CultureInfo.InvariantCulture),
                technology,
                location,
                experience,
                int.Parse(offers, NumberStyles.None, CultureInfo.InvariantCulture));
        }

        private static string Format(OfferRecord record)
        {
            return string.Join(
                ',',
                record.Date.ToString(DateFormat, CultureInfo.InvariantCulture),
                record.Technology,
                record.Location,
                record.Experience,
                record.Offers.ToString(CultureInfo.InvariantCulture));
        }
    }
}
