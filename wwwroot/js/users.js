(function () {
    var form = document.getElementById('bulkForm');
    if (!form) {
        return;
    }

    var selectAll = document.getElementById('selectAll');
    var filter = document.getElementById('filter');

    var btnBlock = document.getElementById('btnBlock');
    var btnUnblock = document.getElementById('btnUnblock');
    var btnDelete = document.getElementById('btnDelete');
    var btnDeleteUnverified = document.getElementById('btnDeleteUnverified');

    function getRows() {
        return Array.prototype.slice.call(form.querySelectorAll('tbody tr[data-status]'));
    }

    function getChecks() {
        return Array.prototype.slice.call(form.querySelectorAll('tbody .row-check'));
    }

    function getSelectedRows() {
        return getRows().filter(function (row) {
            var check = row.querySelector('.row-check');
            return check && check.checked;
        });
    }

    function refreshButtons() {
        var selected = getSelectedRows();
        var statuses = selected.map(function (row) {
            return row.getAttribute('data-status');
        });

        var all = getChecks();
        var checkedCount = all.filter(function (c) { return c.checked; }).length;

        selectAll.checked = all.length > 0 && checkedCount === all.length;
        selectAll.indeterminate = checkedCount > 0 && checkedCount < all.length;

        btnBlock.disabled = !statuses.some(function (s) { return s !== 'Blocked'; });
        btnUnblock.disabled = !statuses.some(function (s) { return s === 'Blocked'; });
        btnDelete.disabled = selected.length === 0;
        btnDeleteUnverified.disabled = !statuses.some(function (s) { return s === 'Unverified'; });
    }

    selectAll.addEventListener('change', function () {
        getChecks().forEach(function (check) {
            check.checked = selectAll.checked;
        });
        refreshButtons();
    });

    form.addEventListener('change', function (e) {
        if (e.target.classList.contains('row-check')) {
            refreshButtons();
        }
    });

    if (filter) {
        filter.addEventListener('input', function () {
            var query = filter.value.trim().toLowerCase();

            getRows().forEach(function (row) {
                var matches = query === '' || row.textContent.toLowerCase().indexOf(query) !== -1;
                row.style.display = matches ? '' : 'none';

                if (!matches) {
                    var check = row.querySelector('.row-check');
                    if (check) {
                        check.checked = false;
                    }
                }
            });

            refreshButtons();
        });
    }

    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
        new bootstrap.Tooltip(el);
    });

    refreshButtons();
})();