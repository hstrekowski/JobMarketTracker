using System.Globalization;
using System.Net;
using System.Text;

namespace JobMarketTracker
{
    public static class DailyReport
    {
        private const string DashboardUrl = "https://hstrekowski.github.io/JobMarketTracker/";
        private const string SourceUrl = "https://justjoin.it";
        private const string MarketHeader = "Cały<br>rynek IT";
        private const string PageColor = "#0b0b0b";
        private const string SurfaceColor = "#191919";
        private const string DividerColor = "#2e2e2e";
        private const string TextPrimaryColor = "#efefef";
        private const string TextSecondaryColor = "#9c9c9c";
        private const string ButtonColor = "#e6e6e6";
        private const string ButtonTextColor = "#111111";
        private const string IncreaseColor = "#39c63e";
        private const string DecreaseColor = "#e72323";
        private const string NeutralColor = "#808080";
        private const string FontFamily = "system-ui,-apple-system,'Segoe UI',Roboto,Arial,sans-serif";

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
            AppendHead(builder);

            builder.Append($"<body class=\"body\" style=\"margin:0;padding:0;{Fill(PageColor)}\">");
            builder.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" bgcolor=\"{PageColor}\" style=\"{Fill(PageColor)}\">");
            builder.Append("<tr><td align=\"center\" style=\"padding:16px 8px;\">");
            builder.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" bgcolor=\"{SurfaceColor}\" style=\"max-width:560px;border-radius:12px;{Fill(SurfaceColor)}\">");

            builder.Append("<tr><td style=\"padding:20px 14px 4px;\">");
            builder.Append(Protect($"<div style=\"font-size:22px;font-weight:700;line-height:1.2;color:{TextPrimaryColor};\">Job Market Tracker</div>"));
            builder.Append(Protect(
                $"<div style=\"margin-top:6px;font-size:13px;line-height:1.5;color:{TextSecondaryColor};\">" +
                $"Dane z {Encode(FormatDate(date))} · {measurements} pomiarów z " +
                $"<a href=\"{SourceUrl}\" style=\"color:{TextSecondaryColor};text-decoration:underline;\">justjoin.it</a></div>"));
            builder.Append("</td></tr>");

            builder.Append("<tr><td style=\"padding:12px 8px 4px;\">");
            builder.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"border-collapse:collapse;font-family:{FontFamily};font-variant-numeric:tabular-nums;\">");
            AppendHeaderRow(builder);

            foreach (var location in TrackedSearches.Locations)
            {
                AppendDivider(builder);
                AppendLocationRow(builder, location, current, previous);
            }

            builder.Append("</table>");
            builder.Append("</td></tr>");

            builder.Append("<tr><td style=\"padding:8px 14px 0;\">");
            builder.Append(Protect(
                $"<div style=\"font-size:12px;line-height:1.5;color:{TextSecondaryColor};\">" +
                (previousDate is null
                    ? "Wszystkie poziomy doświadczenia. Brak wcześniejszych danych do porównania."
                    : $"Wszystkie poziomy doświadczenia. Zmiana względem {Encode(FormatDate(previousDate.Value))}.") +
                "</div>"));
            builder.Append("</td></tr>");

            builder.Append("<tr><td style=\"padding:20px 14px 22px;\">");
            builder.Append(Protect(
                $"<a href=\"{DashboardUrl}\" style=\"display:inline-block;padding:10px 18px;border-radius:10px;" +
                $"background-color:{ButtonColor};color:{ButtonTextColor};font-size:14px;font-weight:600;text-decoration:none;\">Otwórz dashboard</a>"));
            builder.Append("</td></tr>");

            builder.Append("</table>");
            builder.Append("</td></tr></table>");
            builder.Append("</body></html>");

            return builder.ToString();
        }

        private static void AppendHead(StringBuilder builder)
        {
            builder.Append("<!DOCTYPE html><html lang=\"pl\"><head>");
            builder.Append("<meta charset=\"utf-8\">");
            builder.Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
            builder.Append("<meta name=\"color-scheme\" content=\"dark\">");
            builder.Append("<meta name=\"supported-color-schemes\" content=\"dark\">");
            builder.Append("<style>");
            builder.Append(":root{color-scheme:dark;supported-color-schemes:dark;}");
            builder.Append($"body{{margin:0;padding:0;background-color:{PageColor};font-family:{FontFamily};}}");
            builder.Append("u + .body .gmail-screen{background:#000;mix-blend-mode:screen;}");
            builder.Append("u + .body .gmail-difference{background:#000;mix-blend-mode:difference;}");
            builder.Append("</style>");
            builder.Append("</head>");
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
            builder.Append("<th align=\"left\" valign=\"bottom\" style=\"padding:0 6px 8px;white-space:nowrap;\">");
            builder.Append(Protect(HeaderText("Lokalizacja")));
            builder.Append("</th>");

            foreach (var technology in TrackedSearches.Technologies)
            {
                var label = technology.IsAll ? MarketHeader : Encode(technology.Name);

                builder.Append("<th align=\"right\" valign=\"bottom\" style=\"padding:0 6px 8px;white-space:nowrap;\">");
                builder.Append(Protect(HeaderText(label)));
                builder.Append("</th>");
            }

            builder.Append("</tr>");
        }

        private static void AppendDivider(StringBuilder builder)
        {
            builder.Append($"<tr><td colspan=\"{TrackedSearches.Technologies.Count + 1}\" height=\"1\" style=\"height:1px;padding:0;font-size:0;line-height:0;{Fill(DividerColor)}\">&nbsp;</td></tr>");
        }

        private static void AppendLocationRow(
            StringBuilder builder,
            Location location,
            IReadOnlyDictionary<(string Technology, string Location), int> current,
            IReadOnlyDictionary<(string Technology, string Location), int> previous)
        {
            builder.Append("<tr>");
            builder.Append("<td valign=\"top\" style=\"padding:10px 6px;white-space:nowrap;\">");
            builder.Append(Protect($"<div style=\"font-size:14px;line-height:1.3;color:{TextPrimaryColor};\">{Encode(location.Name)}</div>"));
            builder.Append("</td>");

            foreach (var technology in TrackedSearches.Technologies)
            {
                var key = (technology.Slug, location.Slug);

                builder.Append("<td align=\"right\" valign=\"top\" style=\"padding:10px 6px;white-space:nowrap;\">");

                if (current.TryGetValue(key, out var offers))
                {
                    builder.Append(Protect($"<div style=\"font-size:14px;font-weight:700;line-height:1.3;color:{TextPrimaryColor};\">{FormatNumber(offers)}</div>"));

                    if (previous.TryGetValue(key, out var previousOffers))
                    {
                        AppendDelta(builder, offers - previousOffers);
                    }
                }
                else
                {
                    builder.Append($"<div style=\"font-size:14px;line-height:1.3;color:{NeutralColor};\">—</div>");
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

            builder.Append($"<div style=\"margin-top:2px;font-size:12px;font-weight:600;line-height:1.3;color:{color};\">{text}</div>");
        }

        private static string HeaderText(string html)
        {
            return $"<div style=\"font-size:12px;font-weight:600;line-height:1.3;color:{TextSecondaryColor};\">{html}</div>";
        }

        private static string Protect(string html)
        {
            return $"<div class=\"gmail-screen\"><div class=\"gmail-difference\">{html}</div></div>";
        }

        private static string Fill(string color)
        {
            return $"background-color:{color};background-image:linear-gradient({color},{color});";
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
