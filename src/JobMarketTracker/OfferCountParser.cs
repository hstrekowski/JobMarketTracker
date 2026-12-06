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

            var title = TitleRegex().Match(html);
            if (!title.Success)
            {
                return false;
            }

            var offers = OffersRegex().Match(WebUtility.HtmlDecode(title.Groups[1].Value));
            return offers.Success && int.TryParse(offers.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out count);
        }

        [GeneratedRegex(@"<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
        private static partial Regex TitleRegex();

        [GeneratedRegex(@"(\d+)\s+job\s+offers?\b", RegexOptions.IgnoreCase)]
        private static partial Regex OffersRegex();
    }
}
