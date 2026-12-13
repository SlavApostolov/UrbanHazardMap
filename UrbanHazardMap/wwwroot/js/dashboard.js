
const defaultMapCenter = [42.6977, 23.3219];
const defaultMapZoom = 12;

const map = L.map('map').setView(
    defaultMapCenter,
    defaultMapZoom
);

const reportMarkers = [];

const markerGroups = L.markerClusterGroup({
    showCoverageOnHover: false,
    maxClusterRadius: 45,
    spiderfyOnMaxZoom: true
});

L.tileLayer(
    'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png',
    {
        attribution:
            '&copy; <a href="https://www.openstreetmap.org/copyright">' +
            'OpenStreetMap</a> contributors'
    }
).addTo(map);

markerGroups.addTo(map);

/* =========================================
   LOAD REPORTS
   ========================================= */

async function loadReports() {
    try {
        const response = await fetch('/api/reports');

        if (!response.ok) {
            throw new Error(
                'Request failed with status ' + response.status
            );
        }

        const reports = await response.json();

        if (!Array.isArray(reports)) {
            throw new Error('Invalid reports response.');
        }

        // Only public reports should appear on the map.
        const publicReports = reports.filter(report =>
            report.status === 'Approved' ||
            report.status === 'Resolved'
        );

        reportMarkers.length = 0;
        markerGroups.clearLayers();

        publicReports.forEach(report => {

            const latitude = Number(report.latitude);
            const longitude = Number(report.longitude);

            if (
                report.latitude == null ||
                report.longitude == null ||
                !Number.isFinite(latitude) ||
                !Number.isFinite(longitude) ||
                Math.abs(latitude) > 90 ||
                Math.abs(longitude) > 180
            ) {
                return;
            }

            const color =
                report.categories?.length > 0
                    ? report.categories[0].color || '#3388ff'
                    : '#3388ff';

            const isResolved = report.status === 'Resolved';

            const marker = L.circleMarker(
                [latitude, longitude],
                {
                    radius: 9,
                    color: color,
                    fillColor: color,
                    weight: 2,
                    opacity: isResolved ? 0.6 : 1,
                    fillOpacity: isResolved ? 0.25 : 0.85,
                    dashArray: isResolved ? '4,6' : null
                }
            );

            marker.bindPopup(
                buildReportPopup(report),
                {
                    maxWidth: 310,
                    minWidth: 210
                }
            );

            reportMarkers.push({
                report: report,
                marker: marker
            });

        });

        updateStatistics(publicReports);
        applyFilters();

    } catch (error) {

        console.error('Could not load reports:', error);

        const message = document.getElementById('reportsError');

        message.textContent =
            'Could not load reports. Please try again later.';

        message.hidden = false;

        document.getElementById(
            'visibleReportsCount'
        ).textContent = 'Reports unavailable';

    }
}

/* =========================================
   DASHBOARD STATISTICS
   ========================================= */

function updateStatistics(reports) {

    const total = reports.length;

    const open = reports.filter(report =>
        report.status === 'Approved'
    ).length;

    const resolved = reports.filter(report =>
        report.status === 'Resolved'
    ).length;

    document.getElementById(
        'totalReportsCount'
    ).textContent = total;

    document.getElementById(
        'openReportsCount'
    ).textContent = open;

    document.getElementById(
        'resolvedReportsCount'
    ).textContent = resolved;
}

/* =========================================
   MAP FILTERS
   ========================================= */

function applyFilters() {

    const checkedCategories = Array.from(
        document.querySelectorAll(
            '#dashboardFilters input[id^="category-"]:checked'
        )
    ).map(checkbox =>
        checkbox.id.replace('category-', '')
    );

    const checkedStatuses = Array.from(
        document.querySelectorAll(
            '#dashboardFilters #Approved:checked, ' +
            '#dashboardFilters #Resolved:checked'
        )
    ).map(checkbox => checkbox.id);

    markerGroups.clearLayers();

    let visibleCount = 0;

    reportMarkers.forEach(item => {

        const report = item.report;

        const matchesCategory =
            checkedCategories.length === 0 ||
            (report.categories || []).some(category =>
                checkedCategories.includes(
                    String(category.id)
                )
            );

        const matchesStatus =
            checkedStatuses.length === 0 ||
            checkedStatuses.includes(report.status);

        if (matchesCategory && matchesStatus) {

            markerGroups.addLayer(item.marker);
            visibleCount++;

        }
    });

    document.getElementById(
        'visibleReportsCount'
    ).textContent =
        visibleCount === 1
            ? '1 report visible'
            : visibleCount + ' reports visible';
}

/* =========================================
   RESET CONTROLS
   ========================================= */

function resetFilters() {

    document.querySelectorAll(
        '#dashboardFilters input[type="checkbox"]'
    ).forEach(checkbox => {
        checkbox.checked = false;
    });

    applyFilters();
}

function resetMapView() {

    map.setView(
        defaultMapCenter,
        defaultMapZoom
    );
}

/* =========================================
   BUILD REPORT POPUP
   ========================================= */

function buildReportPopup(report) {

    const popup = document.createElement('div');
    popup.className = 'dashboard-report-popup';

    // Report title

    const title = document.createElement('strong');
    title.className = 'popup-report-title';
    title.textContent = report.title;

    popup.appendChild(title);

    // Report status

    const status = document.createElement('span');

    const isResolved = report.status === 'Resolved';

    status.className = isResolved
        ? 'popup-status popup-status-resolved'
        : 'popup-status popup-status-open';

    const statusIcon = document.createElement('i');

    statusIcon.className = isResolved
        ? 'bi bi-check-circle'
        : 'bi bi-exclamation-circle';

    status.appendChild(statusIcon);

    status.appendChild(
        document.createTextNode(
            isResolved ? 'Resolved' : 'Open issue'
        )
    );

    popup.appendChild(status);

    // Report description

    const description = document.createElement('p');

    description.className = 'popup-description';
    description.textContent = report.description;

    popup.appendChild(description);

    // Creation date

    const created = document.createElement('p');
    created.className = 'popup-date';

    const reportDate = new Date(report.createdAt);

    created.textContent = Number.isNaN(reportDate.getTime())
        ? 'Date unavailable'
        : 'Reported on ' + reportDate.toLocaleDateString(
            'en-GB',
            {
                day: 'numeric',
                month: 'short',
                year: 'numeric'
            }
        );

    popup.appendChild(created);

    // Categories

    const categories = document.createElement('div');
    categories.className = 'popup-categories';

    (report.categories || []).forEach(category => {

        const categoryElement =
            document.createElement('span');

        categoryElement.className = 'popup-category';

        const dot = document.createElement('span');

        dot.className = 'popup-category-dot';
        dot.style.backgroundColor = category.color;

        const name = document.createElement('span');
        name.textContent = category.title;

        categoryElement.appendChild(dot);
        categoryElement.appendChild(name);

        categories.appendChild(categoryElement);

    });

    if (categories.childElementCount > 0) {
        popup.appendChild(categories);
    }

    // Community confirmations

    if (report.confirmationCount > 0) {

        const confirmations =
            document.createElement('p');

        confirmations.className = 'popup-confirmations';

        const confirmationIcon =
            document.createElement('i');

        confirmationIcon.className =
            'bi bi-people me-1';

        confirmations.appendChild(confirmationIcon);

        const confirmationText =
            report.confirmationCount === 1
                ? '1 person confirmed this problem'
                : report.confirmationCount +
                  ' people confirmed this problem';

        confirmations.appendChild(
            document.createTextNode(confirmationText)
        );

        popup.appendChild(confirmations);

    }

    // Planned volunteer events

    if (report.upcomingEventCount > 0) {

        const events = document.createElement('p');

        events.className = 'popup-events';

        const eventIcon = document.createElement('i');

        eventIcon.className = 'bi bi-calendar-event me-1';

        events.appendChild(eventIcon);

        const eventText =
            report.upcomingEventCount === 1
                ? '1 event planned'
                : report.upcomingEventCount + ' events planned';

        events.appendChild(document.createTextNode(eventText));

        popup.appendChild(events);

    }

    // Uploaded photo

    if (report.photoPath) {

        const image = document.createElement('img');

        image.className = 'popup-report-image';
        image.src = report.photoPath;
        image.alt = 'Photo of the reported hazard';
        image.loading = 'lazy';

        popup.appendChild(image);

    }

    // Report details link

    const detailsLink = document.createElement('a');

    detailsLink.className = 'popup-details-link';

    detailsLink.href =
        '/IssueReport/Details/' +
        encodeURIComponent(report.id);

    detailsLink.textContent = 'View report details';

    const arrow = document.createElement('i');
    arrow.className = 'bi bi-arrow-right';

    detailsLink.appendChild(arrow);
    popup.appendChild(detailsLink);

    return popup;
}

/* =========================================
   INITIALIZE DASHBOARD
   ========================================= */

loadReports();
