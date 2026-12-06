const TECHNOLOGIES = [
    { slug: 'net', name: '.NET', color: '--tech-net' },
    { slug: 'java', name: 'Java', color: '--tech-java' },
    { slug: 'python', name: 'Python', color: '--tech-python' },
];

const MARKET = { slug: 'all', name: 'Cały rynek IT', color: '--tech-all' };

const SERIES = [...TECHNOLOGIES, MARKET];

const LOCATIONS = [
    { slug: 'all-locations', name: 'Cała Polska' },
    { slug: 'remote', name: 'Zdalnie' },
    { slug: 'gdansk', name: 'Gdańsk' },
    { slug: 'poznan', name: 'Poznań' },
    { slug: 'warszawa', name: 'Warszawa' },
    { slug: 'bydgoszcz', name: 'Bydgoszcz' },
];

const EXPERIENCE_LEVELS = [
    { slug: 'all', name: 'Wszystkie' },
    { slug: 'internship', name: 'Intern' },
    { slug: 'junior', name: 'Junior' },
    { slug: 'mid', name: 'Mid' },
    { slug: 'senior', name: 'Senior' },
    { slug: 'team-leader-manager', name: 'Team Leader' },
    { slug: 'c-level', name: 'C-level' },
];

const RANGES = [
    { value: '7', name: '7 dni' },
    { value: '30', name: '30 dni' },
    { value: '90', name: '90 dni' },
    { value: 'all', name: 'Całość' },
];

const ALL_LOCATIONS = 'all-locations';
const ALL_LEVELS = 'all';
const FILTERS_KEY = 'job-market-tracker-filters';
const THEME_KEY = 'job-market-tracker-theme';

const numberFormat = new Intl.NumberFormat('pl-PL');
const percentFormat = new Intl.NumberFormat('pl-PL', { style: 'percent', maximumFractionDigits: 0 });
const shortDateFormat = new Intl.DateTimeFormat('pl-PL', { day: '2-digit', month: '2-digit' });
const longDateFormat = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'long', year: 'numeric' });
const updatedFormat = new Intl.DateTimeFormat('pl-PL', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    timeZone: 'Europe/Warsaw',
});

const state = loadFilters();
const hiddenTechnologies = new Set([MARKET.slug]);
const charts = {};
let dataset = null;
let updatedAt = null;

async function init() {
    setupThemeToggle();

    const updatedAtRequest = loadUpdatedAt();

    try {
        const response = await fetch('data/offers.csv', { cache: 'no-cache' });
        if (!response.ok) {
            throw new Error(`HTTP ${response.status}`);
        }

        dataset = createDataset(parseCsv(await response.text()));
        if (dataset.dates.length === 0) {
            throw new Error('Plik z danymi jest pusty');
        }
    } catch (error) {
        showError(error);
        return;
    }

    updatedAt = await updatedAtRequest;
    renderFilters();
    render();
}

async function loadUpdatedAt() {
    try {
        const response = await fetch('data/updated.json', { cache: 'no-cache' });
        if (!response.ok) {
            return null;
        }

        const date = new Date((await response.json()).updatedAt);
        return Number.isNaN(date.getTime()) ? null : date;
    } catch (error) {
        return null;
    }
}

function parseCsv(text) {
    return text
        .trim()
        .split('\n')
        .slice(1)
        .map(line => line.trim())
        .filter(line => line.length > 0)
        .map(line => {
            const parts = line.split(',');
            return parts.length === 4
                ? { date: parts[0], technology: parts[1], location: parts[2], experience: ALL_LEVELS, offers: Number(parts[3]) }
                : { date: parts[0], technology: parts[1], location: parts[2], experience: parts[3], offers: Number(parts[4]) };
        });
}

function createDataset(rows) {
    const values = new Map();
    rows.forEach(row => values.set(valueKey(row.date, row.technology, row.location, row.experience), row.offers));

    const dates = [...new Set(rows.map(row => row.date))].sort();

    return {
        dates,
        latestDate: dates[dates.length - 1],
        get(date, technology, location, experience) {
            const value = values.get(valueKey(date, technology, location, experience));
            return value === undefined ? null : value;
        },
    };
}

function valueKey(...parts) {
    return parts.join('|');
}

function loadFilters() {
    const defaults = { location: ALL_LOCATIONS, experience: ALL_LEVELS, range: '30' };

    try {
        const saved = JSON.parse(localStorage.getItem(FILTERS_KEY) ?? '{}');
        return {
            location: LOCATIONS.some(item => item.slug === saved.location) ? saved.location : defaults.location,
            experience: EXPERIENCE_LEVELS.some(item => item.slug === saved.experience) ? saved.experience : defaults.experience,
            range: RANGES.some(item => item.value === saved.range) ? saved.range : defaults.range,
        };
    } catch (error) {
        return defaults;
    }
}

function saveFilters() {
    try {
        localStorage.setItem(FILTERS_KEY, JSON.stringify(state));
    } catch (error) {
    }
}

function renderFilters() {
    setupSegmented('location-filter', LOCATIONS.map(item => ({ value: item.slug, label: item.name })), 'location');
    setupSegmented('experience-filter', EXPERIENCE_LEVELS.map(item => ({ value: item.slug, label: item.name })), 'experience');
    setupSegmented('range-filter', RANGES.map(item => ({ value: item.value, label: item.name })), 'range');
}

function setupSegmented(containerId, options, stateKey) {
    const container = document.getElementById(containerId);

    container.innerHTML = options
        .map(option => `<button type="button" class="segmented__option" data-value="${option.value}">${option.label}</button>`)
        .join('');

    const sync = () => container.querySelectorAll('button').forEach(button => {
        button.setAttribute('aria-pressed', String(button.dataset.value === state[stateKey]));
    });

    container.addEventListener('click', event => {
        const button = event.target.closest('button');
        if (!button || button.dataset.value === state[stateKey]) {
            return;
        }

        state[stateKey] = button.dataset.value;
        saveFilters();
        sync();
        render();
    });

    sync();
}

function render() {
    applyChartDefaults();
    renderUpdated();
    renderKpis();
    renderTrend();
    renderHeatmap();
    renderStructure();
}

function renderUpdated() {
    const text = updatedAt ? updatedFormat.format(updatedAt) : formatLongDate(dataset.latestDate);
    document.getElementById('updated').textContent = `Ostatnia aktualizacja: ${text}`;
}

function renderKpis() {
    const latest = dataset.latestDate;
    const previous = dataset.dates.length > 1 ? dataset.dates[dataset.dates.length - 2] : null;
    const weekAgo = findDateOnOrBefore(shiftIsoDate(latest, -7));

    document.getElementById('kpis').innerHTML = SERIES.map(technology => {
        const current = dataset.get(latest, technology.slug, state.location, state.experience);
        const previousValue = previous ? dataset.get(previous, technology.slug, state.location, state.experience) : null;
        const weekAgoValue = weekAgo ? dataset.get(weekAgo, technology.slug, state.location, state.experience) : null;

        return `
            <article class="kpi" style="--series: var(${technology.color})">
                <div class="kpi__name"><span class="kpi__dot"></span>${technology.name}</div>
                <div class="kpi__value">${formatValue(current)}</div>
                <div class="kpi__share">${describeShare(technology, current)}</div>
                <div class="kpi__deltas">
                    ${renderDelta(current, previousValue, 'vs poprzedni dzień')}
                    ${renderDelta(current, weekAgoValue, 'vs tydzień temu')}
                </div>
            </article>`;
    }).join('');
}

function describeShare(technology, current) {
    if (current === null) {
        return 'brak danych';
    }

    if (state.location !== ALL_LOCATIONS) {
        const total = dataset.get(dataset.latestDate, technology.slug, ALL_LOCATIONS, state.experience);
        return total ? `${formatShare(current / total)} ofert z całej Polski` : '&nbsp;';
    }

    if (state.experience !== ALL_LEVELS) {
        const total = dataset.get(dataset.latestDate, technology.slug, state.location, ALL_LEVELS);
        return total ? `${formatShare(current / total)} wszystkich ofert` : '&nbsp;';
    }

    if (technology.slug !== MARKET.slug) {
        const market = dataset.get(dataset.latestDate, MARKET.slug, state.location, state.experience);
        return market ? `${formatShare(current / market)} całego rynku IT` : 'wszystkie oferty w Polsce';
    }

    return 'wszystkie oferty w Polsce';
}

function renderDelta(current, past, label) {
    if (current === null || past === null) {
        return `<span class="delta delta--none">— <small>${label}</small></span>`;
    }

    const difference = current - past;
    const direction = difference > 0 ? 'up' : difference < 0 ? 'down' : 'flat';
    const icon = difference > 0 ? '▲' : difference < 0 ? '▼' : '●';
    const sign = difference > 0 ? '+' : difference < 0 ? '−' : '';
    const percent = past > 0 && difference !== 0
        ? ` (${sign}${formatShare(Math.abs(difference) / past)})`
        : '';

    return `<span class="delta delta--${direction}">${icon} ${sign}${numberFormat.format(Math.abs(difference))}${percent} <small>${label}</small></span>`;
}

function renderTrend() {
    const dates = visibleDates();
    const surface = cssVar('--surface');

    document.getElementById('trend-hint').textContent =
        `${locationName(state.location)} · ${experienceName(state.experience)} · kliknij legendę, aby pokazać lub ukryć serię`;

    const datasets = SERIES.map(technology => {
        const color = cssVar(technology.color);
        return {
            label: technology.name,
            data: dates.map(date => dataset.get(date, technology.slug, state.location, state.experience)),
            borderColor: color,
            backgroundColor: color,
            pointBackgroundColor: color,
            pointBorderColor: surface,
            pointBorderWidth: 2,
            pointRadius: dates.length > 31 ? 0 : 4,
            pointHoverRadius: 6,
            pointHoverBorderColor: surface,
            pointHoverBorderWidth: 2,
            borderWidth: 2,
            tension: 0.25,
            hidden: hiddenTechnologies.has(technology.slug),
        };
    });

    replaceChart('trend', 'trend-chart', {
        type: 'line',
        data: { labels: dates.map(formatShortDate), datasets },
        options: {
            maintainAspectRatio: false,
            animation: { duration: 300 },
            interaction: { mode: 'index', intersect: false },
            layout: { padding: { right: 64, top: 4 } },
            scales: {
                x: {
                    grid: { display: false },
                    border: { color: cssVar('--axis') },
                    ticks: { maxRotation: 0, autoSkip: true, maxTicksLimit: 8 },
                },
                y: {
                    grace: '10%',
                    beginAtZero: false,
                    border: { display: false },
                    grid: { color: cssVar('--grid') },
                    ticks: { maxTicksLimit: 6, precision: 0, callback: value => numberFormat.format(value) },
                },
            },
            plugins: {
                legend: {
                    ...legendOptions(),
                    onClick: (event, item) => {
                        const slug = SERIES[item.datasetIndex].slug;
                        if (hiddenTechnologies.has(slug)) {
                            hiddenTechnologies.delete(slug);
                        } else {
                            hiddenTechnologies.add(slug);
                        }
                        renderTrend();
                    },
                },
                tooltip: {
                    ...tooltipOptions(),
                    filter: item => item.raw !== null,
                    callbacks: {
                        title: items => formatLongDate(dates[items[0].dataIndex]),
                        label: item => ` ${item.dataset.label}: ${formatValue(item.raw)}`,
                    },
                },
            },
        },
        plugins: [crosshairPlugin, endLabelsPlugin],
    });
}

function renderHeatmap() {
    const latest = dataset.latestDate;
    const cities = LOCATIONS.filter(location => location.slug !== ALL_LOCATIONS);
    const cityValues = TECHNOLOGIES.flatMap(technology =>
        cities.map(city => dataset.get(latest, technology.slug, city.slug, state.experience) ?? 0));
    const max = Math.max(1, ...cityValues);

    document.getElementById('heatmap-hint').textContent =
        `${experienceName(state.experience)} · ${formatLongDate(latest)} · kliknij komórkę, aby otworzyć oferty`;

    const head = `
        <thead>
            <tr>
                <th scope="col"><span class="visually-hidden">Technologia</span></th>
                ${LOCATIONS.map(location => `<th scope="col" class="${location.slug === state.location ? 'is-selected' : ''}">${location.name}</th>`).join('')}
            </tr>
        </thead>`;

    const rows = SERIES.map(technology => {
        const total = dataset.get(latest, technology.slug, ALL_LOCATIONS, state.experience);
        const isMarket = technology.slug === MARKET.slug;

        const cells = LOCATIONS.map(location => {
            const value = dataset.get(latest, technology.slug, location.slug, state.experience);
            const isTotal = isMarket || location.slug === ALL_LOCATIONS;
            const intensity = isTotal || value === null ? 0 : value / max;
            const classes = [
                'heatmap__cell',
                isTotal ? 'heatmap__cell--total' : '',
                intensity > 0.55 ? 'heatmap__cell--strong' : '',
                location.slug === state.location ? 'is-selected' : '',
            ].filter(Boolean).join(' ');
            const share = location.slug !== ALL_LOCATIONS && value !== null && total
                ? `<span class="heatmap__share">${formatShare(value / total)} PL</span>`
                : '<span class="heatmap__share">&nbsp;</span>';
            const title = `${technology.name}, ${location.name}, ${experienceName(state.experience)}: ${formatValue(value)} ofert. Otwórz na justjoin.it`;

            return `
                <td class="${classes}" style="--intensity: ${(intensity * 85).toFixed(1)}%">
                    <a href="${offersUrl(technology.slug, location.slug, state.experience)}" target="_blank" rel="noopener" title="${title}">
                        <span class="heatmap__value">${formatValue(value)}</span>
                        ${share}
                    </a>
                </td>`;
        }).join('');

        return `<tr class="${isMarket ? 'heatmap__row--market' : ''}"><th scope="row">${technology.name}</th>${cells}</tr>`;
    }).join('');

    document.getElementById('heatmap').innerHTML = `${head}<tbody>${rows}</tbody>`;
}

function renderStructure() {
    const latest = dataset.latestDate;
    const levels = EXPERIENCE_LEVELS.filter(level => level.slug !== ALL_LEVELS);
    const counts = SERIES.map(technology =>
        levels.map(level => dataset.get(latest, technology.slug, state.location, level.slug) ?? 0));
    const totals = counts.map(row => row.reduce((sum, value) => sum + value, 0));
    const surface = cssVar('--surface');

    document.getElementById('structure-hint').textContent =
        `${locationName(state.location)} · ${formatLongDate(latest)} · udział poziomów w ofertach`;

    const datasets = levels.map((level, index) => ({
        label: level.name,
        data: counts.map((row, technologyIndex) => totals[technologyIndex] > 0 ? (row[index] / totals[technologyIndex]) * 100 : 0),
        counts: counts.map(row => row[index]),
        inkColor: cssVar(`--level-${index + 1}-ink`),
        backgroundColor: cssVar(`--level-${index + 1}`),
        borderColor: surface,
        borderWidth: 1,
        borderSkipped: false,
        borderRadius: 4,
        maxBarThickness: 32,
    }));

    replaceChart('structure', 'structure-chart', {
        type: 'bar',
        data: { labels: SERIES.map(technology => technology.name), datasets },
        options: {
            indexAxis: 'y',
            maintainAspectRatio: false,
            animation: { duration: 300 },
            scales: {
                x: {
                    stacked: true,
                    min: 0,
                    max: 100,
                    border: { display: false },
                    grid: { color: cssVar('--grid') },
                    ticks: { stepSize: 25, callback: value => `${value}%` },
                },
                y: {
                    stacked: true,
                    border: { display: false },
                    grid: { display: false },
                    ticks: { color: cssVar('--text-primary'), font: { weight: 600 } },
                },
            },
            plugins: {
                legend: legendOptions(),
                tooltip: {
                    ...tooltipOptions(),
                    callbacks: {
                        label: item => ` ${item.dataset.label}: ${formatValue(item.dataset.counts[item.dataIndex])} (${formatShare(item.raw / 100)})`,
                    },
                },
            },
        },
        plugins: [segmentLabelsPlugin],
    });
}

const crosshairPlugin = {
    id: 'crosshair',
    beforeDatasetsDraw(chart) {
        const active = chart.tooltip?.getActiveElements() ?? [];
        if (active.length === 0) {
            return;
        }

        const { ctx, chartArea } = chart;
        const x = active[0].element.x;

        ctx.save();
        ctx.strokeStyle = cssVar('--axis');
        ctx.lineWidth = 1;
        ctx.beginPath();
        ctx.moveTo(x, chartArea.top);
        ctx.lineTo(x, chartArea.bottom);
        ctx.stroke();
        ctx.restore();
    },
};

const endLabelsPlugin = {
    id: 'endLabels',
    afterDatasetsDraw(chart) {
        const labels = [];

        chart.data.datasets.forEach((item, index) => {
            if (!chart.isDatasetVisible(index)) {
                return;
            }

            const meta = chart.getDatasetMeta(index);
            for (let pointIndex = item.data.length - 1; pointIndex >= 0; pointIndex--) {
                if (item.data[pointIndex] !== null) {
                    const point = meta.data[pointIndex];
                    labels.push({ text: item.label, x: point.x + 10, y: point.y });
                    break;
                }
            }
        });

        labels.sort((first, second) => first.y - second.y);
        for (let index = 1; index < labels.length; index++) {
            labels[index].y = Math.max(labels[index].y, labels[index - 1].y + 16);
        }

        const { ctx } = chart;
        ctx.save();
        ctx.font = `600 12px ${cssVar('--font')}`;
        ctx.fillStyle = cssVar('--text-primary');
        ctx.textBaseline = 'middle';
        labels.forEach(label => ctx.fillText(label.text, label.x, label.y));
        ctx.restore();
    },
};

const segmentLabelsPlugin = {
    id: 'segmentLabels',
    afterDatasetsDraw(chart) {
        const { ctx } = chart;
        ctx.save();
        ctx.font = `600 11px ${cssVar('--font')}`;
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';

        chart.data.datasets.forEach((item, index) => {
            if (!chart.isDatasetVisible(index)) {
                return;
            }

            chart.getDatasetMeta(index).data.forEach((bar, barIndex) => {
                const value = item.data[barIndex];
                const { x, y, base } = bar.getProps(['x', 'y', 'base'], true);
                if (value <= 0 || Math.abs(x - base) < 34) {
                    return;
                }

                ctx.fillStyle = item.inkColor;
                ctx.fillText(percentFormat.format(value / 100), (x + base) / 2, y);
            });
        });

        ctx.restore();
    },
};

function replaceChart(name, canvasId, config) {
    charts[name]?.destroy();
    charts[name] = new Chart(document.getElementById(canvasId), config);
}

function applyChartDefaults() {
    Chart.defaults.font.family = cssVar('--font');
    Chart.defaults.font.size = 12;
    Chart.defaults.color = cssVar('--text-secondary');
    Chart.defaults.borderColor = cssVar('--grid');
}

function legendOptions() {
    return {
        position: 'top',
        align: 'start',
        labels: {
            usePointStyle: true,
            pointStyle: 'circle',
            boxWidth: 8,
            boxHeight: 8,
            padding: 16,
            color: cssVar('--text-secondary'),
        },
    };
}

function tooltipOptions() {
    return {
        backgroundColor: cssVar('--surface'),
        borderColor: cssVar('--border'),
        borderWidth: 1,
        titleColor: cssVar('--text-primary'),
        bodyColor: cssVar('--text-primary'),
        padding: 10,
        cornerRadius: 8,
        usePointStyle: true,
        boxWidth: 8,
        boxHeight: 8,
        boxPadding: 4,
    };
}

function setupThemeToggle() {
    const button = document.getElementById('theme-toggle');
    const media = window.matchMedia('(prefers-color-scheme: dark)');

    const updateIcon = () => {
        const isDark = currentTheme() === 'dark';
        button.innerHTML = isDark ? sunIcon() : moonIcon();
        button.setAttribute('aria-label', isDark ? 'Włącz jasny motyw' : 'Włącz ciemny motyw');
    };

    button.addEventListener('click', () => {
        const next = currentTheme() === 'dark' ? 'light' : 'dark';
        document.documentElement.dataset.theme = next;
        try {
            localStorage.setItem(THEME_KEY, next);
        } catch (error) {
        }
        updateIcon();
        if (dataset) {
            render();
        }
    });

    media.addEventListener('change', () => {
        if (!document.documentElement.dataset.theme && dataset) {
            render();
        }
        updateIcon();
    });

    updateIcon();
}

function currentTheme() {
    const explicit = document.documentElement.dataset.theme;
    if (explicit) {
        return explicit;
    }

    return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
}

function moonIcon() {
    return '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M21 12.8A9 9 0 1 1 11.2 3a7 7 0 0 0 9.8 9.8z"/></svg>';
}

function sunIcon() {
    return '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"/></svg>';
}

function showError(error) {
    document.getElementById('updated').textContent = 'Brak danych';
    document.querySelector('.main').innerHTML =
        `<section class="card"><p class="message">Nie udało się wczytać danych (${error.message}).</p></section>`;
}

function visibleDates() {
    if (state.range === 'all') {
        return dataset.dates;
    }

    const from = shiftIsoDate(dataset.latestDate, -(Number(state.range) - 1));
    return dataset.dates.filter(date => date >= from);
}

function findDateOnOrBefore(isoDate) {
    for (let index = dataset.dates.length - 1; index >= 0; index--) {
        if (dataset.dates[index] <= isoDate) {
            return dataset.dates[index];
        }
    }

    return null;
}

function offersUrl(technology, location, experience) {
    const base = technology === MARKET.slug
        ? `https://justjoin.it/job-offers/${location}`
        : `https://justjoin.it/job-offers/${location}/${technology}`;
    return experience === ALL_LEVELS ? base : `${base}?experience-levels=${experience}`;
}

function locationName(slug) {
    return LOCATIONS.find(location => location.slug === slug)?.name ?? slug;
}

function experienceName(slug) {
    return slug === ALL_LEVELS
        ? 'wszystkie poziomy'
        : EXPERIENCE_LEVELS.find(level => level.slug === slug)?.name ?? slug;
}

function formatShare(ratio) {
    return ratio > 0 && ratio < 0.01 ? '<1%' : percentFormat.format(ratio);
}

function formatValue(value) {
    return value === null || value === undefined ? '—' : numberFormat.format(value);
}

function parseIsoDate(isoDate) {
    const [year, month, day] = isoDate.split('-').map(Number);
    return new Date(year, month - 1, day);
}

function toIsoDate(date) {
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${date.getFullYear()}-${month}-${day}`;
}

function shiftIsoDate(isoDate, days) {
    const date = parseIsoDate(isoDate);
    date.setDate(date.getDate() + days);
    return toIsoDate(date);
}

function formatShortDate(isoDate) {
    return shortDateFormat.format(parseIsoDate(isoDate));
}

function formatLongDate(isoDate) {
    return longDateFormat.format(parseIsoDate(isoDate));
}

function cssVar(name) {
    return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
}

init();
