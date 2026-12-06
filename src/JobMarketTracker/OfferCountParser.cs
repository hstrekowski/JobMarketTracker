using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace JobMarketTracker
{
    public static partial class OfferCountParser
    {
        public static bool TryParse(string html, out int count)
        {
            count = 0;

            var titleMatch = TitleRegex().Match(html);
            if (!titleMatch.Success)
            {
                return false;
            }

            var title = WebUtility.HtmlDecode(titleMatch.Groups[1].Value).Trim();

            var offers = OffersRegex().Match(title);
            if (offers.Success)
            {
                return int.TryParse(offers.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out count);
            }

            return ListingTitleRegex().IsMatch(title);
        }

        [GeneratedRegex(@"<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
        private static partial Regex TitleRegex();

        [GeneratedRegex(@"(\d+)\s+job\s+offers?\b", RegexOptions.IgnoreCase)]
        private static partial Regex OffersRegex();

        [GeneratedRegex(@"^(Remote\s+)?Jobs\b.*\|\s*Just Join IT$", RegexOptions.IgnoreCase)]
        private static partial Regex ListingTitleRegex();
    }
}
