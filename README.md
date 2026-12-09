# Job Market Tracker

Daily tracker of .NET, Java and Python job offers on [justjoin.it](https://justjoin.it), broken down by city, remote work and experience level, compared with the whole IT market.

**Live dashboard: [hstrekowski.github.io/JobMarketTracker](https://hstrekowski.github.io/JobMarketTracker/)**

## About

Every day a GitHub Actions workflow runs a C# scraper that collects the number of job offers for each combination of:

| Dimension | Values |
|---|---|
| Technology | .NET, Java, Python, all technologies (whole IT market) |
| Location | All of Poland, Remote, Gdańsk, Poznań, Warszawa, Bydgoszcz |
| Experience level | All, Intern, Junior, Mid, Senior, Team Leader / Manager, C-level |

That gives 168 measurements per day. The results are appended to a CSV file in this repository and published to GitHub Pages, where a static dashboard shows current numbers, day-over-day and week-over-week changes, trends over time, a technology × location heatmap and the experience level structure of the market. The collected data can be downloaded as CSV directly from the dashboard.

The whole pipeline runs without any manual work: scraping, committing the data and deploying the site.

## How it works

```
GitHub Actions (scheduled every 2 hours from 23:17 to 13:17 UTC)
  |
  +-- check job
  |     skips scheduled runs once today's data is already collected
  |
  +-- scrape job (.NET 10)
  |     JustJoinClient       fetches 168 listing pages
  |     OfferCountParser     reads the offer count from the page <title>
  |     OfferCountValidator  checks that experience levels add up to the total
  |     CsvOfferStore        upserts today's rows into data/offers.csv
  |     DailyReport          builds an HTML summary with day-over-day changes
  |     -> commit by github-actions[bot] to main
  |
  +-- deploy job (reusable workflow)
  |     site/ + data/offers.csv -> GitHub Pages
  |                                    |
  |                 dashboard loads the CSV and renders charts in the browser
  |
  +-- notify job
        emails the daily summary with a link to the dashboard
```

### Data source

Each justjoin.it listing page contains the offer count in its title, for example:

```
https://justjoin.it/job-offers/gdansk/net?experience-levels=junior
<title>Jobs Net Gdańsk - 4 job offers | Just Join IT</title>
```

### Reliability

- Network errors are retried with an increasing delay, with a 2 second pause between requests
- A page without a recognizable offer count fails the run, so a change in the page format is noticed immediately
- justjoin.it silently ignores unknown filters, so the experience level counts are validated against the total; inconsistent rows are not saved and the run fails
- Successful results are saved even if some requests fail
- Running the scraper more than once a day overwrites that day's rows instead of duplicating them
- GitHub often delays scheduled workflows by many hours, so the workflow is scheduled several times a day; the first run that gets through collects the data and the later ones skip themselves. Manual runs always scrape
- A failed run turns the workflow red and GitHub sends an email notification
- A successful run sends an email with the offer counts per technology and location, the change since the previous measurement and a link to the dashboard

## Tech stack

| Area | Technologies |
|---|---|
| Scraper | C#, .NET 10, HttpClient, source-generated regular expressions |
| Data | CSV stored in the repository |
| Automation | GitHub Actions: scheduled workflow, reusable workflow, job dependencies, concurrency control, scoped permissions |
| Hosting | GitHub Pages deployed from GitHub Actions |
| Frontend | HTML, CSS, vanilla JavaScript, Chart.js, dark theme, responsive layout |

## Data format

`data/offers.csv`

```
date,technology,location,experience,offers
2026-12-06,net,gdansk,all,59
2026-12-06,net,gdansk,junior,4
2026-12-06,net,gdansk,mid,21
```

| Column | Description |
|---|---|
| `date` | Day of the measurement (Europe/Warsaw time zone) |
| `technology` | justjoin.it category slug: `net`, `java`, `python`, or `all` for the whole IT market |
| `location` | justjoin.it location slug, `all-locations` for the whole country, `remote` for remote offers |
| `experience` | `all` for the unfiltered count, otherwise the justjoin.it experience level slug |
| `offers` | Number of offers |

## Project structure

```
src/JobMarketTracker/       C# console app (scraper)
data/offers.csv             collected data
data/updated.json           time of the last successful scrape
site/                       dashboard (index.html, style.css, app.js)
.github/workflows/
  scrape.yml                daily scrape, data commit, deploy and email report
  pages.yml                 GitHub Pages deployment
```

## Email report

The notify job sends the report through Gmail SMTP and needs two repository secrets:

| Secret | Value |
|---|---|
| `MAIL_USERNAME` | Gmail address used as the sender and the recipient |
| `MAIL_PASSWORD` | Google app password for that account |

## Running locally

Requires the .NET 10 SDK. Run from the repository root:

```
dotnet run --project src/JobMarketTracker
```

The results are written to `data/offers.csv`. A different output path can be passed as the first argument:

```
dotnet run --project src/JobMarketTracker -- path/to/offers.csv
```

An optional second argument writes the HTML email report to the given file:

```
dotnet run --project src/JobMarketTracker -- data/offers.csv report.html
```

Tracked technologies, locations and experience levels are configured in `src/JobMarketTracker/TrackedSearches.cs`.
