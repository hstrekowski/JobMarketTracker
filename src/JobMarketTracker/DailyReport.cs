using System.Globalization;
using System.Net;
using System.Text;

namespace JobMarketTracker
{
    public static class DailyReport
    {
        private const string DashboardUrl = "https://hstrekowski.github.io/JobMarketTracker/";
        private const string MarketName = "Cały rynek IT";
        private const string IncreaseColor = "#1a7f37";
        private const string DecreaseColor = "#cf222e";
        private const string NeutralColor = "#59636e";
        private const string BorderColor = "#d1d9e0";

        private static readonly CultureInfo PolishCulture = CultureInfo.GetCultureInfo("pl-PL");

        public static string BuildHtml(IReadOnlyList<OfferRecord> records, DateOnly date)
        {
            var totals = records
                .Where(record => record.Experience == ExperienceLevel.All.Slug)
                .ToList();

            var previousDate = totals
                .Where(record => record.Date < date)
                .Select(record => (DateOnly?)record.Date)
                .Max();

            var current = GetOffersByKey(totals, date);
            var previous = previousDate is null
                ? new Dictionary<(string Technology, string Location), int>()
                : GetOffersByKey(totals, previousDate.Value);

            var measurements = records.Count(record => record.Date == date);

            var builder = new StringBuilder();
            builder.Append("<!DOCTYPE html><html lang=\"pl\"><head><meta charset=\"utf-8\"></head>");
            builder.Append("<body style=\"margin:0;padding:24px;background:#f4f5f7;font-family:'Segoe UI',Arial,sans-serif;color:#1f2328;\">");
            builder.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"max-width:680px;margin:0 auto;background:#ffffff;border-radius:8px;\">");

            builder.Append("<tr><td style=\"padding:24px 24px 8px;\">");
            builder.Append("<h1 style=\"margin:0;font-size:20px;\">Job Market Tracker</h1>");
            builder.Append($"<p style=\"margin:4px 0 0;font-size:14px;color:{NeutralColor};\">");
            builder.Append($"Dane z {Encode(FormatDate(date))} · pobrano {measurements} pomiarów z justjoin.it</p>");
            builder.Append("</td></tr>");

            builder.Append("<tr><td style=\"padding:16px 24px 8px;\">");
            builder.Append("<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"border-collapse:collapse;font-size:14px;\">");
            AppendHeaderRow(builder);

            foreach (var location in TrackedSearches.Locations)
            {
                AppendLocationRow(builder, location, current, previous);
            }

            builder.Append("</table>");
            builder.Append($"<p style=\"margin:12px 0 0;font-size:12px;color:{NeutralColor};\">");
            builder.Append(previousDate is null
                ? "Wszystkie poziomy doświadczenia. Brak wcześniejszych danych do porównania."
                : $"Wszystkie poziomy doświadczenia. Zmiana względem {Encode(FormatDate(previousDate.Value))}.");
            builder.Append("</p>");
            builder.Append("</td></tr>");

            builder.Append("<tr><td style=\"padding:16px 24px 24px;\">");
            builder.Append($"<a href=\"{DashboardUrl}\" style=\"display:inline-block;padding:10px 16px;border-radius:6px;background:#257de0;color:#ffffff;font-weight:600;text-decoration:none;\">Otwórz dashboard</a>");
            builder.Append("</td></tr>");

            builder.Append("</table></body></html>");

            return builder.ToString();
        }

        private static Dictionary<(string Technology, string Location), int> GetOffersByKey(
            IEnumerable<OfferRecord> records,
            DateOnly date)
        {
            return records
                .Where(record => record.Date == date)
                .ToDictionary(record => (record.Technology, record.Location), record => record.Offers);
        }

        private static void AppendHeaderRow(StringBuilder builder)
        {
            builder.Append("<tr>");
            builder.Append($"<th align=\"left\" style=\"padding:8px;border-bottom:2px solid {BorderColor};\">Lokalizacja</th>");

            foreach (var technology in TrackedSearches.Technologies)
            {
                builder.Append($"<th align=\"right\" style=\"padding:8px;border-bottom:2px solid {BorderColor};{GetMarketBorder(technology)}\">");
                builder.Append(Encode(GetTechnologyName(technology)));
                builder.Append("</th>");
            }

            builder.Append("</tr>");
        }

        private static void AppendLocationRow(
            StringBuilder builder,
            Location location,
            IReadOnlyDictionary<(string Technology, string Location), int> current,
            IReadOnlyDictionary<(string Technology, string Location), int> previous)
        {
            builder.Append("<tr>");
            builder.Append($"<td style=\"padding:8px;border-bottom:1px solid {BorderColor};\">{Encode(location.Name)}</td>");

            foreach (var technology in TrackedSearches.Technologies)
            {
                var key = (technology.Slug, location.Slug);

                builder.Append($"<td align=\"right\" style=\"padding:8px;border-bottom:1px solid {BorderColor};{GetMarketBorder(technology)}\">");

                if (current.TryGetValue(key, out var offers))
                {
                    builder.Append($"<div style=\"font-weight:600;\">{FormatNumber(offers)}</div>");

                    if (previous.TryGetValue(key, out var previousOffers))
                    {
                        AppendDelta(builder, offers - previousOffers);
                    }
                }
                else
                {
                    builder.Append($"<div style=\"color:{NeutralColor};\">—</div>");
                }

                builder.Append("</td>");
            }

            builder.Append("</tr>");
        }

        private static void AppendDelta(StringBuilder builder, int delta)
        {
            var (color, text) = delta switch
            {
                > 0 => (IncreaseColor, $"+{FormatNumber(delta)}"),
                < 0 => (DecreaseColor, $"−{FormatNumber(-delta)}"),
                _ => (NeutralColor, "0"),
            };

            builder.Append($"<div style=\"font-size:12px;color:{color};\">{text}</div>");
        }

        private static string GetTechnologyName(Technology technology)
        {
            return technology.IsAll ? MarketName : technology.Name;
        }

        private static string GetMarketBorder(Technology technology)
        {
            return technology.IsAll ? $"border-left:1px solid {BorderColor};" : string.Empty;
        }

        private static string FormatNumber(int value)
        {
            return value.ToString("N0", PolishCulture);
        }

        private static string FormatDate(DateOnly date)
        {
            return date.ToString("d MMMM yyyy", PolishCulture);
        }

        private static string Encode(string value)
        {
            return WebUtility.HtmlEncode(value);
        }
    }
}
