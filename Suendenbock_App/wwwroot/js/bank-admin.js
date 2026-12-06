/* KKB – Bank-Verwaltung für die Spielleitung (Rolle „Gott“).
   Website: /Bank/Verwaltung (breit). App: Schnellzugriff im Bank-Tab (compact).
   Daten und Aktionen über /api/bank/admin/* (BankApiController). */
(function () {
    'use strict';

    var tokenEl = document.querySelector('#kkbToken input[name="__RequestVerificationToken"]');
    var TOKEN = tokenEl ? tokenEl.value : '';
    var ICONS = {
        cal: '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M3 10h18M8 3v4M16 3v4"/>',
        mail: '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="m3 7 9 6 9-6"/>',
        lock: '<rect x="5" y="10" width="14" height="10" rx="2"/><path d="M8 10V7a4 4 0 0 1 8 0v3"/>'
    };
    function ic(n) { return '<svg class="i" viewBox="0 0 24 24" aria-hidden="true">' + ICONS[n] + '</svg>'; }
    function esc(v) { return String(v == null ? '' : v).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }
    function fmt(n) { return Number(n || 0).toLocaleString('de-DE', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }
    function num(s) { return parseFloat(String(s || '').trim().replace(/\./g, '').replace(',', '.')); }

    function api(url, body) {
        var opt = { method: body === undefined ? 'GET' : 'POST', credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest', 'RequestVerificationToken': TOKEN } };
        if (body !== undefined) { opt.headers['Content-Type'] = 'application/json'; opt.body = JSON.stringify(body); }
        return fetch(url, opt).then(function (r) {
            return r.text().then(function (t) {
                var j = null; try { j = t ? JSON.parse(t) : null; } catch (e) { }
                if (r.status === 401 || r.status === 403) throw new Error('Nur für die Spielleitung.');
                if (!r.ok) throw new Error((j && (j.fehler || j.title)) || 'Das hat nicht geklappt. Bitte noch einmal versuchen.');
                return j;
            });
        });
    }

    // Pop-up und Hinweis: aus bank.js übernehmen, sonst selbst anlegen (Website)
    function ui() {
        if (window.KKBUI) return window.KKBUI;
        var el = document.createElement('div');
        el.className = 'kkb-ui';
        el.innerHTML = '<div class="kkb-sheet" id="kkbSheet" role="dialog" aria-modal="true" aria-labelledby="kkbShT" hidden><div><div class="grab"></div><h2 id="kkbShT"></h2><div id="kkbShB"></div></div></div><div class="kkb-toast" id="kkbToast" role="status"></div>';
        document.body.appendChild(el);
        var $ = function (id) { return document.getElementById(id); };
        var toast = function (t) { var x = $('kkbToast'); x.textContent = t; x.classList.add('on'); clearTimeout(toast.t); toast.t = setTimeout(function () { x.classList.remove('on'); }, 2600); };
        var closeSheet = function () { $('kkbSheet').hidden = true; };
        var sheet = function (title, html, bind) { $('kkbShT').textContent = title; $('kkbShB').innerHTML = html; $('kkbSheet').hidden = false; if (bind) bind($('kkbShB')); var f = $('kkbShB').querySelector('input,select,textarea,button'); if (f) f.focus(); };
        $('kkbSheet').addEventListener('click', function (e) { if (e.target.id === 'kkbSheet') closeSheet(); });
        document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && !$('kkbSheet').hidden) closeSheet(); });
        window.KKBUI = { sheet: sheet, closeSheet: closeSheet, toast: toast };
        return window.KKBUI;
    }

    var ARTEN = ['Dienstkonto', 'Ehekonto', 'Familienkonto'];

    function mount(root, opts) {
        opts = opts || {};
        var U = ui(), A = null, jFilter = '', jQ = '';
        var compact = !!opts.compact;

        function load() { return api('/api/bank/admin/zustand').then(function (a) { A = a; }); }
        function again() { return load().then(function () { render(); if (opts.onChange) opts.onChange(); }); }
        function act(btn, fn, okText, errEl) {
            if (btn) btn.disabled = true;
            return Promise.resolve().then(fn).then(function (r) {
                if (okText) U.toast(typeof okText === 'function' ? okText(r) : okText);
                if (errEl) errEl.hidden = true;
                return again();
            }).catch(function (e) { if (errEl) { errEl.textContent = e.message; errEl.hidden = false; } else U.toast(e.message); })
                .then(function () { if (btn) btn.disabled = false; });
        }
        function kontoName(id) { var k = A.konten.find(function (x) { return x.id === id; }); return k ? k.name : '?'; }
        function offen() { return A.konten.filter(function (k) { return !k.geschlossen; }); }
        function accOpts(sel) { return offen().map(function (k) { return '<option value="' + k.id + '"' + (k.id === sel ? ' selected' : '') + '>' + esc(k.name) + ' · ' + esc(k.nr) + '</option>'; }).join(''); }
        function charOpts() { return A.charaktere.map(function (c) { return '<option value="' + c.id + '">' + esc(c.name) + '</option>'; }).join(''); }
        function bal(k) { return k.saldo - k.spar - k.reserviert; }
        function dstr() { return A.datum.d + '.' + A.datum.m + '.' + A.datum.y; }

        function kpis() {
            var tot = offen().reduce(function (t, k) { return t + bal(k); }, 0), g = A.konten.find(function (k) { return k.art === 'Gildenkonto'; });
            return '<div class="kpis"><div><small>Alle Konten zusammen</small><b>' + fmt(tot) + ' Th</b></div>' +
                '<div><small>Gildenkonto</small><b>' + (g ? fmt(bal(g)) : '–') + ' Th</b></div>' +
                '<div><small>Offene Freigaben</small><b>' + A.antraege.length + '</b></div>' +
                '<div><small>Spieldatum</small><b>' + dstr() + '</b></div></div>';
        }
        function reqs() {
            if (!A.antraege.length) return '<section class="kcard"><span class="lbl">Offene Freigaben</span><p class="kmuted" style="margin:6px 0 0">Keine offenen Anträge.</p></section>';
            return '<section class="kcard req"><span class="lbl">Offene Freigaben · ' + A.antraege.length + '</span>' + A.antraege.map(function (r) {
                return '<div class="rq"><p><b>' + esc(r.von) + '</b> möchte: ' + esc(r.text) + ' <span class="kmuted">(' + esc(kontoName(r.konto)) + ')</span></p>' +
                    '<div class="krow"><button class="kbtn danger" data-rn="' + r.id + '">Ablehnen</button><button class="kbtn gold" data-ry="' + r.id + '">Bestätigen</button></div></div>';
            }).join('') + '</section>';
        }
        function runBox() {
            return '<section class="kcard"><h3 class="h3">Daueraufträge ausführen</h3><p style="margin:0 0 10px;font-size:14px">Fällig am <b>' + dstr() + '</b>: ' + A.faellig.anzahl + ' Auftr' + (A.faellig.anzahl === 1 ? 'ag' : 'äge') + ' über ' + fmt(A.faellig.summe) + ' Th. Danach springt das Spieldatum einen Monat weiter.</p><button class="kbtn gold" data-run>' + ic('cal') + 'Jetzt buchen</button></section>';
        }
        function fBook() {
            return '<section class="kcard"><form class="af" data-af="book" novalidate><h3>Buchung erfassen</h3>' +
                '<div class="f"><label for="ab-k">Konto</label><select id="ab-k">' + accOpts() + '</select></div>' +
                '<div class="pills" role="radiogroup" aria-label="Art"><button type="button" data-art="1" aria-pressed="true">Einnahme</button><button type="button" data-art="0" aria-pressed="false">Ausgabe</button></div>' +
                '<div class="krow"><div class="f" style="flex:1"><label for="ab-b">Betrag in Thaler</label><input id="ab-b" inputmode="decimal"></div><div class="f" style="flex:2"><label for="ab-t">Buchungstext</label><input id="ab-t" placeholder="z. B. Gildenamt Preisgeld"></div></div>' +
                '<p class="err" hidden></p><button class="kbtn gold">Buchen</button></form></section>';
        }
        function fMove() {
            var o = offen();
            return '<section class="kcard"><form class="af" data-af="move" novalidate><h3>Überweisung zwischen Konten</h3><p class="kmuted" style="margin:-4px 0 10px;font-size:13px">Als Spielleitung ohne Bestätigung.</p>' +
                '<div class="f"><label for="am-v">Von</label><select id="am-v">' + accOpts(o[0] && o[0].id) + '</select></div>' +
                '<div class="f"><label for="am-a">An</label><select id="am-a">' + accOpts(o[1] && o[1].id) + '</select></div>' +
                '<div class="krow"><div class="f" style="flex:1"><label for="am-b">Betrag</label><input id="am-b" inputmode="decimal"></div><div class="f" style="flex:2"><label for="am-t">Verwendungszweck</label><input id="am-t"></div></div>' +
                '<p class="err" hidden></p><button class="kbtn dark">Überweisen</button></form></section>';
        }
        function fOpen() {
            return '<section class="kcard"><form class="af" data-af="open" novalidate><h3>Konto eröffnen</h3>' +
                '<div class="krow"><div class="f" style="flex:1"><label for="ao-t">Art</label><select id="ao-t">' + ARTEN.map(function (a) { return '<option>' + a + '</option>'; }).join('') + '</select></div>' +
                '<div class="f" style="flex:1"><label for="ao-i">Innung</label><select id="ao-i">' + Object.keys(A.innungen).map(function (k) { return '<option value="' + k + '">' + k + ' · ' + esc(A.innungen[k]) + '</option>'; }).join('') + '</select></div></div>' +
                '<div class="f"><label for="ao-h">Inhaber</label><select id="ao-h">' + charOpts() + '</select></div>' +
                '<div class="f"><label for="ao-h2">Zweiter Inhaber (Ehekonto)</label><select id="ao-h2"><option value="">– keiner –</option>' + charOpts() + '</select></div>' +
                '<div class="krow"><div class="f" style="flex:2"><label for="ao-a">Anmerkung</label><input id="ao-a" placeholder="z. B. 1. Infanterie KH"></div><div class="f" style="flex:1"><label for="ao-b">Anfangsbestand</label><input id="ao-b" inputmode="decimal" placeholder="0"></div></div>' +
                '<p class="err" hidden></p><button class="kbtn">Konto eröffnen</button></form></section>';
        }
        function fMsg() {
            return '<form class="af" data-af="msg" novalidate><h3>Brief ins Bank-Postfach</h3>' +
                '<div class="f"><label for="ax-an">An</label><select id="ax-an"><option value="alle">Alle Kontoinhaber und Gildenmitglieder</option>' + charOpts() + '</select></div>' +
                '<div class="f"><label for="ax-t">Betreff</label><input id="ax-t"></div><div class="f"><label for="ax-x">Text</label><textarea id="ax-x" rows="5"></textarea></div>' +
                '<p class="err" hidden></p><button class="kbtn">Senden</button></form>';
        }
        function accTable() {
            return '<div class="scroll"><table class="ktab"><thead><tr><th>Konto</th><th>Inhaber</th><th>Kontonr.</th><th>Innung</th><th class="r">Aufträge</th><th class="r">Stand</th><th></th></tr></thead><tbody>' +
                A.konten.map(function (k) {
                    return '<tr' + (k.geschlossen ? ' style="opacity:.55"' : '') + '><td><b>' + esc(k.art) + '</b>' + (k.geschlossen ? '<br><small class="kmuted">geschlossen</small>' : '') + '</td>' +
                        '<td>' + esc(k.inhaberName) + (k.hinweis ? '<br><small style="color:var(--red)">nicht zugeordnet · laut Blatt: ' + esc(k.hinweis) + '</small>' : '') + '</td>' +
                        '<td class="nw">' + esc(k.nr) + '</td><td>' + esc(k.anm || '') + '</td><td class="r">' + k.dauerauftraege.length + '</td>' +
                        '<td class="r nw"><b>' + fmt(k.saldo) + ' Th</b>' + (k.spar ? '<br><small class="kmuted">davon ' + fmt(k.spar) + ' gespart</small>' : '') + '</td>' +
                        '<td class="r" style="min-width:150px"><button class="lnk" data-jf="' + k.id + '">Buchungen</button>' + (k.art !== 'Gildenkonto' ? ' · <button class="lnk" data-inh="' + k.id + '">Inhaber</button>' : '') +
                        ' · <button class="lnk" data-zu="' + k.id + '">' + (k.geschlossen ? 'Öffnen' : 'Schließen') + '</button></td></tr>';
                }).join('') + '</tbody></table></div>';
        }
        function journal() {
            var q = jQ.toLowerCase();
            var rows = A.journal.filter(function (b) { return (!jFilter || b.konto === +jFilter) && (!q || b.t.toLowerCase().indexOf(q) >= 0); }).slice(0, 80);
            return '<div class="kfilter"><select id="jf" aria-label="Konto filtern" style="flex:1;min-width:180px"><option value="">Alle Konten</option>' +
                A.konten.map(function (k) { return '<option value="' + k.id + '"' + (String(k.id) === String(jFilter) ? ' selected' : '') + '>' + esc(k.name) + '</option>'; }).join('') + '</select>' +
                '<input id="jq" type="search" placeholder="Buchungstext suchen …" aria-label="Buchung suchen" value="' + esc(jQ) + '" style="flex:2;min-width:180px"></div>' +
                '<div class="scroll"><table class="ktab"><thead><tr><th>Konto</th><th>Buchungstext</th><th class="r">Betrag</th><th></th></tr></thead><tbody>' +
                (rows.map(function (r) {
                    return '<tr' + (r.storniert ? ' style="opacity:.55"' : '') + '><td class="nw">' + esc(r.kontoName) + '</td><td>' + esc(r.t) + (r.datum ? '<br><small class="kmuted">' + esc(r.datum) + '</small>' : '') + '</td>' +
                        '<td class="r nw" style="color:' + (r.e ? 'var(--green)' : 'var(--ink)') + '">' + (r.e ? '+' : '−') + fmt(r.b) + '</td>' +
                        '<td class="r">' + (r.storno ? '' : r.storniert ? '<small class="kmuted">storniert</small>' : '<button class="lnk" data-st="' + r.id + '">Stornieren</button>') + '</td></tr>';
                }).join('') || '<tr><td colspan="4" class="kmuted">Keine Buchungen.</td></tr>') +
                '</tbody></table></div><p class="kmuted" style="font-size:12.5px">Neueste zuerst, höchstens 80 Zeilen. Stornieren bucht eine Gegenbuchung, gelöscht wird nichts.</p>';
        }
        function daTable() {
            var rows = [];
            A.konten.forEach(function (k) { k.dauerauftraege.forEach(function (d) { rows.push({ k: k, d: d }); }); });
            return '<div class="scroll"><table class="ktab"><thead><tr><th>Konto</th><th>Empfänger</th><th>Intervall</th><th class="r">Betrag</th><th></th></tr></thead><tbody>' +
                (rows.map(function (x) {
                    return '<tr><td class="nw">' + esc(x.k.name) + '</td><td>' + esc(x.d.e) + '<br><small class="kmuted">' + esc(x.d.ref || '') + '</small></td><td class="nw">' + (x.d.iv === 'M' ? '1x im Monat' : '1x im Jahr') + ' · ' + x.d.tag + '.</td>' +
                        '<td class="r nw">' + fmt(x.d.b) + '</td><td class="r"><button class="lnk" data-dd="' + x.d.id + '" style="color:var(--red)">Löschen</button></td></tr>';
                }).join('') || '<tr><td colspan="5" class="kmuted">Keine Daueraufträge.</td></tr>') + '</tbody></table></div>';
        }

        function render() {
            if (compact) {
                root.innerHTML = kpis() + reqs() + runBox() + fBook() + fMove() +
                    '<h2 class="sec">Konten</h2><section class="kcard" style="padding:0 14px">' + offen().map(function (k) {
                        return '<div class="bk"><span class="n"><b style="font-weight:600">' + esc(k.name) + '</b><small>' + esc(k.nr) + (k.hinweis ? ' · nicht zugeordnet' : '') + '</small></span><b>' + fmt(bal(k)) + ' Th</b></div>';
                    }).join('') + '</section>' +
                    '<button class="kbtn" id="msgb">' + ic('mail') + 'Brief ins Bank-Postfach</button>' +
                    '<p class="kmuted" style="font-size:12.5px;text-align:center;margin-top:14px">Journal, Stornos, Inhaber und Konto eröffnen: <a class="lnk" href="/Bank/Verwaltung">Bank-Verwaltung auf der Website</a></p>';
            } else {
                root.innerHTML = kpis() + '<div class="wgrid"><div>' + reqs() + runBox() + fBook() + fMove() + fOpen() + '<section class="kcard">' + fMsg() + '</section></div>' +
                    '<div><section class="kcard"><h3 class="h3">Konten</h3>' + accTable() + '</section>' +
                    '<section class="kcard" id="journal"><h3 class="h3">Journal</h3>' + journal() + '</section>' +
                    '<section class="kcard"><h3 class="h3">Alle Daueraufträge</h3>' + daTable() + '</section></div></div>';
            }
            bind(root);
        }

        function bind(el) {
            el.querySelectorAll('[data-ry],[data-rn]').forEach(function (b) {
                var ok = b.hasAttribute('data-ry'), id = b.dataset.ry || b.dataset.rn;
                b.onclick = function () { act(b, function () { return api('/api/bank/antrag/' + id + '/entscheiden', { ok: ok }); }, ok ? 'Bestätigt und ausgeführt' : 'Abgelehnt'); };
            });
            el.querySelectorAll('[data-art]').forEach(function (b) { b.onclick = function () { b.parentNode.querySelectorAll('button').forEach(function (x) { x.setAttribute('aria-pressed', x === b); }); }; });
            el.querySelectorAll('form.af').forEach(function (f) { bindForm(f, null); });
            el.querySelectorAll('[data-run]').forEach(function (b) {
                b.onclick = function () {
                    U.sheet('Daueraufträge ausführen?', '<p>' + A.faellig.anzahl + ' Aufträge über ' + fmt(A.faellig.summe) + ' Th werden für den ' + dstr() + ' gebucht. Danach springt das Spieldatum einen Monat weiter.</p><div class="krow"><button class="kbtn" id="no">Abbrechen</button><button class="kbtn gold" id="yes">Buchen</button></div>', function (s) {
                        s.querySelector('#no').onclick = U.closeSheet;
                        s.querySelector('#yes').onclick = function (e) { act(e.currentTarget, function () { return api('/api/bank/admin/ausfuehren', {}).then(function (r) { U.closeSheet(); return r; }); }, function (r) { return r.anzahl + ' Daueraufträge gebucht'; }); };
                    });
                };
            });
            el.querySelectorAll('[data-st]').forEach(function (b) {
                b.onclick = function () { act(b, function () { return api('/api/bank/admin/storno/' + b.dataset.st, {}); }, 'Storniert'); };
            });
            el.querySelectorAll('[data-dd]').forEach(function (b) {
                b.onclick = function () {
                    U.sheet('Dauerauftrag löschen?', '<p>Der Dauerauftrag wird sofort gelöscht.</p><div class="krow"><button class="kbtn" id="no">Abbrechen</button><button class="kbtn danger" id="yes">Löschen</button></div>', function (s) {
                        s.querySelector('#no').onclick = U.closeSheet;
                        s.querySelector('#yes').onclick = function (e) { act(e.currentTarget, function () { return api('/api/bank/admin/dauerauftrag/' + b.dataset.dd + '/loeschen', {}).then(U.closeSheet); }, 'Dauerauftrag gelöscht'); };
                    });
                };
            });
            el.querySelectorAll('[data-jf]').forEach(function (b) {
                b.onclick = function () { jFilter = b.dataset.jf; render(); var j = root.querySelector('#journal'); if (j) j.scrollIntoView({ behavior: 'smooth' }); };
            });
            el.querySelectorAll('[data-zu]').forEach(function (b) {
                b.onclick = function () {
                    var k = A.konten.find(function (x) { return x.id === +b.dataset.zu; });
                    act(b, function () { return api('/api/bank/admin/konto/' + k.id + '/schliessen', { geschlossen: !k.geschlossen }); }, k.geschlossen ? 'Konto geöffnet' : 'Konto geschlossen');
                };
            });
            el.querySelectorAll('[data-inh]').forEach(function (b) { b.onclick = function () { inhaberSheet(+b.dataset.inh); }; });
            var jf = el.querySelector('#jf'); if (jf) jf.onchange = function () { jFilter = jf.value; render(); };
            var jq = el.querySelector('#jq');
            if (jq) jq.addEventListener('input', function () { jQ = jq.value; var p = jq.selectionStart; render(); var n = root.querySelector('#jq'); n.focus(); n.setSelectionRange(p, p); });
            var mb = el.querySelector('#msgb');
            if (mb) mb.onclick = function () { U.sheet('Brief senden', fMsg(), function (s) { bindForm(s.querySelector('form'), U.closeSheet); }); };
        }

        function bindForm(f, after) {
            f.addEventListener('submit', function (e) {
                e.preventDefault();
                var q = function (s) { return f.querySelector(s); }, er = q('.err');
                var fail = function (t) { er.textContent = t; er.hidden = false; };
                var t = f.dataset.af, call = null, ok = '';
                if (t === 'book') {
                    var v = num(q('#ab-b').value), tx = q('#ab-t').value.trim(), ein = f.querySelector('[data-art][aria-pressed=true]').dataset.art === '1';
                    if (!(v > 0)) return fail('Bitte einen Betrag größer als 0 angeben.');
                    if (!tx) return fail('Bitte einen Buchungstext angeben.');
                    call = function () { return api('/api/bank/admin/buchung', { kontoId: +q('#ab-k').value, ein: ein, betrag: v, text: tx }); }; ok = 'Gebucht';
                }
                if (t === 'move') {
                    var a = +q('#am-v').value, z = +q('#am-a').value, b = num(q('#am-b').value);
                    if (a === z) return fail('Bitte zwei verschiedene Konten wählen.');
                    if (!(b > 0)) return fail('Bitte einen Betrag größer als 0 angeben.');
                    call = function () { return api('/api/bank/admin/ueberweisung', { von: a, an: z, betrag: b, text: q('#am-t').value }); }; ok = 'Überwiesen';
                }
                if (t === 'open') {
                    var h1 = +q('#ao-h').value, h2 = q('#ao-h2').value ? +q('#ao-h2').value : null, an = num(q('#ao-b').value || '0');
                    if (h2 && h2 === h1) return fail('Bitte zwei verschiedene Inhaber wählen.');
                    if (isNaN(an) || an < 0) return fail('Anfangsbestand bitte als Zahl.');
                    call = function () { return api('/api/bank/admin/konto', { art: q('#ao-t').value, innung: q('#ao-i').value, inhaber: h2 ? [h1, h2] : [h1], anmerkung: q('#ao-a').value, anfang: an }); };
                    ok = function (r) { return 'Konto ' + r.nr + ' eröffnet'; };
                }
                if (t === 'msg') {
                    var bt = q('#ax-t').value.trim(), x = q('#ax-x').value.trim();
                    if (!bt || !x) return fail('Bitte Betreff und Text angeben.');
                    call = function () { return api('/api/bank/admin/brief', { an: q('#ax-an').value, betreff: bt, text: x }); };
                    ok = function (r) { return 'Brief an ' + r.anzahl + ' Charakter' + (r.anzahl === 1 ? '' : 'e') + ' verschickt'; };
                }
                if (call) act(e.submitter, function () { return call().then(function (r) { if (after) after(); return r; }); }, ok, er);
            });
        }

        function inhaberSheet(id) {
            var k = A.konten.find(function (x) { return x.id === id; }), set = {};
            k.inhaber.forEach(function (c) { set[c] = true; });
            U.sheet('Inhaber: ' + k.name, '<p class="kmuted" style="margin:0 0 8px;font-size:13.5px">' + esc(k.nr) + (k.hinweis ? ' · laut Bank-Blatt: ' + esc(k.hinweis) : '') + '. Wer hier angehakt ist, sieht das Konto in seiner App.</p>' +
                '<input class="search" id="cs" type="search" placeholder="Charakter suchen …" aria-label="Charakter suchen">' +
                '<form id="if" novalidate><div class="clist">' + A.charaktere.map(function (c) {
                    return '<label data-name="' + esc(c.name.toLowerCase()) + '"><input type="checkbox" value="' + c.id + '"' + (set[c.id] ? ' checked' : '') + '>' + esc(c.name) + (c.mitSpieler ? '' : ' <small class="kmuted">(kein Spieler)</small>') + '</label>';
                }).join('') + '</div><p class="err" hidden></p><div class="krow"><button type="button" class="kbtn" id="ic">Abbrechen</button><button class="kbtn gold">Speichern</button></div></form>',
                function (s) {
                    s.querySelector('#ic').onclick = U.closeSheet;
                    s.querySelector('#cs').addEventListener('input', function (e) {
                        var q = e.target.value.toLowerCase();
                        s.querySelectorAll('.clist label').forEach(function (l) { l.hidden = q && l.dataset.name.indexOf(q) < 0; });
                    });
                    s.querySelector('#if').addEventListener('submit', function (e) {
                        e.preventDefault();
                        var ids = Array.prototype.map.call(s.querySelectorAll('.clist input:checked'), function (x) { return +x.value; });
                        act(e.submitter, function () { return api('/api/bank/admin/konto/' + id + '/inhaber', { inhaber: ids }).then(U.closeSheet); }, 'Inhaber gespeichert', s.querySelector('.err'));
                    });
                });
        }

        root.innerHTML = '<p class="kempty">Lade die Bank-Verwaltung …</p>';
        load().then(render).catch(function (e) { root.innerHTML = '<section class="kcard"><p class="kempty">' + esc(e.message) + '</p></section>'; });
    }

    window.KKBAdmin = { mount: mount };

    var web = document.getElementById('kkbAdminWeb');
    if (web) mount(web, { compact: false });
})();
