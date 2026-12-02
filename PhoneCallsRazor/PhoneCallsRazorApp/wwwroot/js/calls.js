// Сторінка «Розмови»: усі операції CRUD виконуються через Web API (/api/calls).
(() => {
    'use strict';

    const $ = id => document.getElementById(id);
    const modal = bootstrap.Modal.getOrCreateInstance($('callModal'));
    const fields = ['subscriberId', 'cityId', 'callDate', 'durationMin'];

    // ---------- Робота з API ----------

    async function api(method, url, body) {
        $('lastRequest').textContent = `${method} ${url}`;
        const response = await fetch(url, {
            method,
            headers: { 'Accept': 'application/json', 'Content-Type': 'application/json' },
            body: body === undefined ? undefined : JSON.stringify(body),
        });
        $('lastRequest').textContent = `${method} ${url} → ${response.status}`;

        const isJson = (response.headers.get('content-type') || '').includes('json');
        const data = response.status === 204 || !isJson ? null : await response.json();
        if (!response.ok) {
            const error = new Error(data?.title || `Помилка ${response.status}`);
            error.status = response.status;
            error.data = data;
            throw error;
        }
        return data;
    }

    // ---------- Форматування ----------

    const pad = n => String(n).padStart(2, '0');
    const formatDate = iso => {
        const d = new Date(iso);
        return `${pad(d.getDate())}.${pad(d.getMonth() + 1)}.${d.getFullYear()} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
    };
    const toInputDate = d =>
        `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
    const money = v => Number(v).toFixed(2);

    function cell(text, className) {
        const td = document.createElement('td');
        td.textContent = text;
        if (className) td.className = className;
        return td;
    }

    function fillSelect(select, items, getValue, getText) {
        const first = select.options[0];
        select.replaceChildren(first);
        for (const item of items) select.add(new Option(getText(item), getValue(item)));
    }

    function showMessage(text, type = 'success') {
        const div = document.createElement('div');
        div.className = `alert alert-${type} alert-dismissible fade show`;
        div.setAttribute('role', 'alert');
        div.textContent = text;
        const close = document.createElement('button');
        close.type = 'button';
        close.className = 'btn-close';
        close.setAttribute('data-bs-dismiss', 'alert');
        close.setAttribute('aria-label', 'Закрити');
        div.append(close);
        $('message').replaceChildren(div);
    }

    // ---------- Завантаження даних ----------

    async function loadLookups() {
        const [subscribers, cities] = await Promise.all([
            api('GET', '/api/subscribers'),
            api('GET', '/api/cities'),
        ]);
        const subscriberText = s => `${s.lastName} ${s.firstName} (${s.phoneNumber})`;
        const cityText = c => `${c.cityName} (${c.phoneCode})`;

        fillSelect($('filterSubscriber'), subscribers, s => s.subscriberId, subscriberText);
        fillSelect($('subscriberId'), subscribers, s => s.subscriberId, subscriberText);
        fillSelect($('filterCity'), cities, c => c.cityId, cityText);
        fillSelect($('cityId'), cities, c => c.cityId, cityText);
    }

    async function loadCalls() {
        const params = new URLSearchParams();
        if ($('filterSubscriber').value) params.set('subscriberId', $('filterSubscriber').value);
        if ($('filterCity').value) params.set('cityId', $('filterCity').value);
        const query = params.toString();

        const calls = await api('GET', '/api/calls' + (query ? '?' + query : ''));
        renderCalls(calls);
    }

    function renderCalls(calls) {
        const rows = calls.map(c => {
            const tr = document.createElement('tr');
            tr.append(
                cell(formatDate(c.callDate), 'text-nowrap'),
                cell(c.subscriber),
                cell(c.subscriberPhone),
                cell(`${c.city} (${c.phoneCode})`),
                cell(c.durationMin, 'text-end'),
                cell(money(c.tariffPerMinute), 'text-end'),
                cell(money(c.cost), 'text-end'),
            );

            const actions = cell('', 'text-end text-nowrap');
            const edit = document.createElement('button');
            edit.type = 'button';
            edit.className = 'btn btn-sm btn-outline-primary me-1';
            edit.textContent = 'Редагувати';
            edit.addEventListener('click', () => openForm(c));

            const del = document.createElement('button');
            del.type = 'button';
            del.className = 'btn btn-sm btn-outline-danger';
            del.textContent = 'Видалити';
            del.addEventListener('click', () => deleteCall(c));

            actions.append(edit, del);
            tr.append(actions);
            return tr;
        });

        if (rows.length === 0) {
            const tr = document.createElement('tr');
            const td = cell('Розмов не знайдено.', 'text-muted');
            td.colSpan = 8;
            tr.append(td);
            rows.push(tr);
        }
        $('callsBody').replaceChildren(...rows);

        const minutes = calls.reduce((sum, c) => sum + c.durationMin, 0);
        const total = calls.reduce((sum, c) => sum + c.cost, 0);
        $('totals').textContent = `Розмов: ${calls.length} · Хвилин: ${minutes} · Сума: ${money(total)} грн`;
    }

    // ---------- Форма ----------

    function clearErrors() {
        $('formError').classList.add('d-none');
        for (const f of fields) $(f).classList.remove('is-invalid');
        document.querySelectorAll('#callForm .invalid-feedback').forEach(e => (e.textContent = ''));
    }

    function showErrors(error) {
        const errors = error.data?.errors;
        if (!errors) {
            $('formError').textContent = error.message;
            $('formError').classList.remove('d-none');
            return;
        }
        const general = [];
        for (const [key, messages] of Object.entries(errors)) {
            // Ключі можуть бути "DurationMin", "durationMin" або "$.durationMin"
            const name = key.replace(/^\$\./, '').toLowerCase();
            const feedback = document.querySelector(`#callForm .invalid-feedback[data-for="${name}"]`);
            if (feedback) {
                feedback.textContent = messages.join(' ');
                feedback.previousElementSibling.classList.add('is-invalid');
            } else {
                general.push(...messages);
            }
        }
        if (general.length) {
            $('formError').textContent = general.join(' ');
            $('formError').classList.remove('d-none');
        }
    }

    function openForm(call) {
        clearErrors();
        $('callModalTitle').textContent = call ? 'Редагування розмови' : 'Нова розмова';
        $('callId').value = call?.callId ?? '';
        $('subscriberId').value = call?.subscriberId ?? $('filterSubscriber').value;
        $('cityId').value = call?.cityId ?? $('filterCity').value;
        $('callDate').value = toInputDate(call ? new Date(call.callDate) : new Date());
        $('durationMin').value = call?.durationMin ?? 1;
        modal.show();
    }

    async function saveCall(event) {
        event.preventDefault();
        clearErrors();

        const id = $('callId').value;
        const date = $('callDate').value;
        const body = {
            subscriberId: Number($('subscriberId').value) || 0,
            cityId: Number($('cityId').value) || 0,
            callDate: date ? (date.length === 16 ? date + ':00' : date) : null,
            durationMin: Number($('durationMin').value) || 0,
        };

        $('btnSave').disabled = true;
        try {
            if (id) {
                await api('PUT', `/api/calls/${id}`, body);
                showMessage('Розмову збережено.');
            } else {
                await api('POST', '/api/calls', body);
                showMessage('Розмову додано.');
            }
            modal.hide();
            await loadCalls();
        } catch (error) {
            showErrors(error);
        } finally {
            $('btnSave').disabled = false;
        }
    }

    async function deleteCall(call) {
        const text = `Видалити розмову «${call.subscriber} → ${call.city}» від ${formatDate(call.callDate)}?`;
        if (!confirm(text)) return;
        try {
            await api('DELETE', `/api/calls/${call.callId}`);
            showMessage('Розмову видалено.');
            await loadCalls();
        } catch (error) {
            showMessage(error.message, 'danger');
        }
    }

    // ---------- Ініціалізація ----------

    async function init() {
        try {
            await loadLookups();
            const filters = $('filters').dataset;
            $('filterSubscriber').value = filters.subscriberId || '';
            $('filterCity').value = filters.cityId || '';
            await loadCalls();
        } catch (error) {
            showMessage('Не вдалося завантажити дані: ' + error.message, 'danger');
        }
    }

    const reload = () => loadCalls().catch(e => showMessage(e.message, 'danger'));
    $('filterSubscriber').addEventListener('change', reload);
    $('filterCity').addEventListener('change', reload);
    $('btnReset').addEventListener('click', () => {
        $('filterSubscriber').value = '';
        $('filterCity').value = '';
        reload();
    });
    $('btnAdd').addEventListener('click', () => openForm(null));
    $('callForm').addEventListener('submit', saveCall);

    init();
})();
