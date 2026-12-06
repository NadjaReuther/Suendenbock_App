/* KKB – Kaiserliche Kronenbank: Bank-Tab der App (/App/Bank).
   Daten und alle Aktionen laufen über /api/bank (BankApiController). */
(function () {
    'use strict';
    var root = document.getElementById('kkb');
    if (!root) return;

    var tokenEl = document.querySelector('#kkbToken input[name="__RequestVerificationToken"]');
    var TOKEN = tokenEl ? tokenEl.value : '';

    var IC = {
        crown: '<path d="M3 19h18M4 16 3 7l5 4 4-6 4 6 5-4-1 9z"/>',
        rep: '<path d="M4 12a8 8 0 0 1 14-5.3M20 12a8 8 0 0 1-14 5.3"/><path d="M18 3v4h-4M6 21v-4h4"/>',
        chart: '<path d="M4 20V10M10 20V4M16 20v-7M22 20H2"/>',
        mail: '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="m3 7 9 6 9-6"/>',
        pin: '<path d="M12 21s-7-6.2-7-11a7 7 0 0 1 14 0c0 4.8-7 11-7 11z"/><circle cx="12" cy="10" r="2.5"/>',
        plus: '<path d="M12 5v14M5 12h14"/>', chev: '<path d="m9 6 6 6-6 6"/>', back: '<path d="m15 6-6 6 6 6"/>',
        lock: '<rect x="5" y="10" width="14" height="10" rx="2"/><path d="M8 10V7a4 4 0 0 1 8 0v3"/>',
        star: '<path d="m12 3 2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1-4.4-4.3 6.1-.9z"/>',
        safe: '<rect x="3" y="4" width="18" height="16" rx="2"/><circle cx="12" cy="12" r="3.5"/><path d="M12 8.5V7M7 20v1M17 20v1"/>',
        cal: '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M3 10h18M8 3v4M16 3v4"/>',
        check: '<path d="m5 12 5 5 9-10"/>', swap: '<path d="M4 8h14l-4-4M20 16H6l4 4"/>',
        bell: '<path d="M6 8a6 6 0 0 1 12 0c0 7 3 8 3 8H3s3-1 3-8M10 20a2 2 0 0 0 4 0"/>'
    };
    function ic(n, s) { return '<svg class="i" viewBox="0 0 24 24" aria-hidden="true" ' + (s || '') + '>' + IC[n] + '</svg>'; }
    function esc(v) { return String(v == null ? '' : v).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }
    function fmt(n) { return Number(n || 0).toLocaleString('de-DE', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }
    function num(s) { return parseFloat(String(s || '').trim().replace(/\./g, '').replace(',', '.')); }
    function sum(a) { return a.reduce(function (t, x) { return t + x[1]; }, 0); }
    function pct(a, b) { return b ? Math.round(a / b * 100) : 0; }
    var store = {
        get: function (k, d) { try { var v = localStorage.getItem(k); return v == null ? d : v; } catch (e) { return d; } },
        set: function (k, v) { try { localStorage.setItem(k, v); } catch (e) { } }
    };

    function api(url, body) {
        var opt = { method: body === undefined ? 'GET' : 'POST', credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest', 'RequestVerificationToken': TOKEN } };
        if (body !== undefined) { opt.headers['Content-Type'] = 'application/json'; opt.body = JSON.stringify(body); }
        return fetch(url, opt).then(function (r) {
            return r.text().then(function (t) {
                var j = null; try { j = t ? JSON.parse(t) : null; } catch (e) { }
                if (!r.ok) throw new Error((j && (j.fehler || j.title)) || 'Das hat nicht geklappt. Bitte noch einmal versuchen.');
                return j;
            });
        });
    }

    // ---------- Pop-up und Hinweis ----------
    var ui = document.createElement('div');
    ui.className = 'kkb-ui';
    ui.innerHTML = '<div class="kkb-sheet" id="kkbSheet" role="dialog" aria-modal="true" aria-labelledby="kkbShT" hidden><div><div class="grab"></div><h2 id="kkbShT"></h2><div id="kkbShB"></div></div></div><div class="kkb-toast" id="kkbToast" role="status"></div>';
    document.body.appendChild(ui);
    var $ = function (id) { return document.getElementById(id); };
    var lastFocus = null;
    function toast(t) { var el = $('kkbToast'); el.textContent = t; el.classList.add('on'); clearTimeout(toast.t); toast.t = setTimeout(function () { el.classList.remove('on'); }, 2600); }
    function sheet(title, html, bind) {
        lastFocus = document.activeElement;
        $('kkbShT').textContent = title; $('kkbShB').innerHTML = html; $('kkbSheet').hidden = false;
        if (bind) bind($('kkbShB'));
        var f = $('kkbShB').querySelector('input,select,textarea,button'); if (f) f.focus();
    }
    function closeSheet() { $('kkbSheet').hidden = true; if (lastFocus && lastFocus.focus) lastFocus.focus(); }
    $('kkbSheet').addEventListener('click', function (e) { if (e.target.id === 'kkbSheet') closeSheet(); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && !$('kkbSheet').hidden) closeSheet(); });
    window.KKBUI = { sheet: sheet, closeSheet: closeSheet, toast: toast, api: api, esc: esc, fmt: fmt, num: num, ic: ic };

    /** Knopf sperren, Aktion ausführen, neu laden; Fehler im Formular oder als Hinweis zeigen */
    function act(btn, fn, okText, errEl) {
        if (btn) btn.disabled = true;
        return Promise.resolve().then(fn).then(function (r) {
            if (okText) toast(typeof okText === 'function' ? okText(r) : okText);
            return reload();
        }).catch(function (e) {
            if (errEl) { errEl.textContent = e.message; errEl.hidden = false; } else toast(e.message);
        }).then(function () { if (btn) btn.disabled = false; });
    }

    // ---------- Feste Texte aus dem Sheet „KKB App“ ----------
    var POST = [
        { id: 'willkommen', t: 'Willkommen', body: 'Herzlich willkommen bei der Kaiserlichen Kronenbank\nIhrer Bank für Tradition und Moderne!\n\nLiebe Kundin, lieber Kunde,\n\nwir freuen uns, Sie in der KKB-App begrüßen zu dürfen!\nMit uns haben Sie Ihre Finanzen stets sicher und komfortabel im Blick – ob unterwegs oder zu Hause.\n\nEntdecken Sie die vielfältigen Möglichkeiten:\n🔹 Schnelle Überweisungen & Zahlungen\n🔹 Übersichtliche Kontoverwaltung\n🔹 Sichere Kommunikation mit Ihrer Bank\n\nIhre Zufriedenheit steht bei uns an erster Stelle. Bei Fragen oder Anliegen sind wir jederzeit für Sie da.\n\nVielen Dank, dass Sie uns vertrauen.\nIhre Kaiserliche Kronenbank\n\nTradition bewahren. Zukunft gestalten.' },
        { id: 'gebuehren', t: 'Kontoführungsgebühren', body: 'Liebe Kundin, lieber Kunde,\n\nWir freuen uns, dass Sie ihr Konto so intensiv nutzen. Für nur 5 KR im Monat können wir Ihnen ein spannendes Pro-Abo anbieten. Dadurch stehen Ihnen mehrere neue Funktionen zur Verfügung:\n🔹 Sehen Sie ein, welche Abbuchungen und Einzahlungen zukünftig eingehen\n🔹 Sie erhalten ein Sparkonto - sollten Sie einmal ins Minus geraten, bleibt dieser Betrag sicher.\n🔹 Ihre Daten werden besonders geschützt. Sie können ein Individuelles Passwort festlegen, um zu regulieren wer Ihr Gildenkonto nutzen kann.\n\nIhre Zufriedenheit steht bei uns an erster Stelle. Bei Fragen oder Anliegen sind wir jederzeit für Sie da.\n\nVielen Dank, dass Sie uns vertrauen.\nIhre Kaiserliche Kronenbank\n\nTradition bewahren. Zukunft gestalten.' }
    ];
    var HUCH = 'Huch! Gar kein 11. Dauerauftrag!\n\nWarum sind derzeit nur maximal 10 Daueraufträge möglich?\n\nIhre Sicherheit und ein reibungsloser Service haben für uns höchste Priorität. Die vorübergehende Begrenzung auf 10 Daueraufträge dient dazu, unsere Systeme während einer organisatorischen Optimierung besonders stabil zu halten. So stellen wir sicher, dass alle Ihre Aufträge zuverlässig und pünktlich ausgeführt werden.\n\nWir arbeiten bereits daran, diese Einschränkung bald wieder aufzuheben. Vielen Dank für Ihr Verständnis!\n\nBei Fragen helfen wir Ihnen gerne weiter.\n\nIhre Kaiserliche Kronenbank\nVerlässlichkeit, die trägt.';
    var FIL = [['Burg Mildenstein', 'Finanzstube'], ['Leisnig Markt', ''], ['Leisnig KKB-Filiale', '']];
    var TYPBG = { Gildenkonto: '#2D241E', Dienstkonto: '#23324a', Ehekonto: '#1f3a2e', Familienkonto: '#3a2a1f' };

    // ---------- Zustand ----------
    var Z = null, K = null;
    var route = 'konto', openDa = -1, finTab = 'out', finQ = '', finMode = 'list', finCat = '';
    var mode = store.get('kkb-mode', 'konten');

    function load() {
        var als = store.get('kkb-als', '');
        return api('/api/bank/zustand' + (als ? '?als=' + encodeURIComponent(als) : '')).then(function (z) {
            Z = z;
            Z.konten.forEach(function (k) {
                k.inc = k.buchungen.filter(function (b) { return b.e; }).map(function (b) { return [b.t, b.b]; });
                k.out = k.buchungen.filter(function (b) { return !b.e; }).map(function (b) { return [b.t, b.b]; });
                k.hist = k.buchungen.map(function (b) { return [b.t, b.b, b.e ? 1 : 0]; });
                k.da = k.dauerauftraege || [];
                k.cat = k.kat || {};
            });
            var cur = +store.get('kkb-konto', '0');
            if (!Z.konten.some(function (k) { return k.id === cur; })) cur = Z.konten.length ? Z.konten[0].id : 0;
            setCur(cur);
        });
    }
    function reload() { return load().then(render); }
    function setCur(id) { store.set('kkb-konto', String(id)); K = Z.konten.find(function (k) { return k.id === id; }) || null; }
    function byId(id) { return Z.konten.find(function (k) { return k.id === id; }); }

    function balOf(k) { return Math.round((k.saldo - k.spar - k.reserviert) * 100) / 100; }
    function verf() { return balOf(K); }
    function EIN() { return sum(K.inc); }
    function AUS() { return sum(K.out); }
    function SALDO() { return K.saldo; }
    function pending() { return K.da.reduce(function (t, d) { return t + d.b; }, 0); }
    function ivTxt(iv) { return iv === 'M' ? '1x im Monat' : '1x im Jahr'; }
    function briefGelesen(id) { return id === 'willkommen' || Z.briefeGelesen.indexOf(id) >= 0; }
    function toDecide() { return Z.ich.mitglied ? Z.antraege.filter(function (a) { return !a.mein; }) : []; }
    function unread() {
        return POST.filter(function (p) { return !briefGelesen(p.id); }).length +
            Z.nachrichten.filter(function (n) { return !n.gelesen; }).length + toDecide().length;
    }
    function als() { return Z.ich.als; }

    var view = root;
    var TITLES = { konto: 'Bank', da: 'Daueraufträge', post: 'Postfach', fin: 'Finanzübersicht', fil: 'Filialen', pro: 'Pro-Abo' };
    function go(r) { route = r; openDa = -1; render(); window.scrollTo(0, 0); }

    function head() {
        var u = unread();
        var mb = Z.ich.admin ? '<div class="modebar" role="group" aria-label="Ansicht"><button data-mode="konten" aria-pressed="' + (mode !== 'verwaltung') + '">Konten</button><button data-mode="verwaltung" aria-pressed="' + (mode === 'verwaltung') + '">Verwaltung</button></div>' : '';
        if (mode === 'verwaltung') return mb;
        return mb + '<div class="khead">' + (route !== 'konto' ? '<button class="ib" data-back aria-label="Zurück">' + ic('back') + '</button>' : '') +
            '<h2>' + TITLES[route] + '</h2><button class="ib" data-go="post" aria-label="Postfach' + (u ? ', ' + u + ' neu' : '') + '">' + ic('bell') + (u ? '<span class="dot">' + u + '</span>' : '') + '</button></div>';
    }

    function render() {
        if (!Z) return;
        var h = head();
        if (Z.ich.admin && mode === 'verwaltung' && window.KKBAdmin) {
            view.innerHTML = h + '<div id="kkbAdmin"></div>';
            bindHead();
            window.KKBAdmin.mount(document.getElementById('kkbAdmin'), { compact: true, onChange: function () { return load(); } });
            return;
        }
        if (!K) {
            view.innerHTML = h + '<section class="kcard"><p class="kempty">' + ic('safe', 'style="width:32px;height:32px;color:var(--gold)"') +
                '<br>Für deine Charaktere gibt es noch kein Konto bei der Kaiserlichen Kronenbank.<br>Die Spielleitung legt Konten an.</p></section>';
            bindHead(); return;
        }
        if (K.gesperrt) { lockView(h); bindHead(); return; }
        ({ konto: konto, da: daView, post: postView, fin: finView, fil: filView, pro: proView })[route](h);
        bindHead();
    }
    function bindHead() {
        view.querySelectorAll('[data-mode]').forEach(function (b) { b.onclick = function () { mode = b.dataset.mode; store.set('kkb-mode', mode); route = 'konto'; render(); }; });
        var bk = view.querySelector('[data-back]'); if (bk) bk.onclick = function () { go('konto'); };
        view.querySelectorAll('.khead [data-go]').forEach(function (b) { b.onclick = function () { go(b.dataset.go); }; });
        view.querySelectorAll('[data-accbar]').forEach(function (b) { b.onclick = accSheet; });
    }

    function lockView(h) {
        view.innerHTML = h + '<div class="lock"><div class="seal">' + ic('lock', 'style="width:30px;height:30px"') + '</div>' +
            '<p class="khello">' + esc(K.name) + ' gesperrt</p><p class="ksub">Bitte das Passwort für „' + esc(K.voll) + '“ eingeben.</p>' +
            (Z.konten.length > 1 ? '<button class="lnk" data-accbar>Anderes Konto wählen</button>' : '') +
            '<form id="lf" style="max-width:320px;margin:0 auto;text-align:left"><div class="f"><label for="lpw">Passwort</label><input id="lpw" type="password" autocomplete="current-password"></div>' +
            '<p class="err" id="lerr" hidden></p><button class="kbtn dark">Entsperren</button></form></div>';
        $('lf').addEventListener('submit', function (e) {
            e.preventDefault();
            act(e.submitter, function () { return api('/api/bank/entsperren', { kontoId: K.id, passwort: $('lpw').value }); }, null, $('lerr'));
        });
    }

    function accBar() { return '<button class="accbar" data-accbar><span><b>' + esc(K.voll) + '</b>' + (K.voll !== K.name ? ' · ' + esc(K.name) : '') + '</span><span>wechseln ›</span></button>'; }
    function accSheet() {
        sheet('Konto wählen', '<div class="cg" style="grid-template-columns:1fr">' + Z.konten.map(function (k) {
            return '<button data-a="' + k.id + '" aria-pressed="' + (k.id === K.id) + '"><span style="flex:1"><b>' + esc(k.voll) + '</b><br><small class="kmuted">' + esc(k.name) + ' · ' + esc(k.nr) + '</small></span>' + (k.hatPw ? ic('lock') : '') + '</button>';
        }).join('') + '</div>', function (b) {
            b.querySelectorAll('[data-a]').forEach(function (x) { x.onclick = function () { setCur(+x.dataset.a); closeSheet(); go('konto'); }; });
        });
    }

    // ---------- Freigaben ----------
    function reqCard(list, compact) {
        if (!list.length) return '';
        return '<section class="kcard req">' + (compact ? '' : '<span class="lbl">Offene Freigaben · ' + list.length + '</span>') + list.map(function (r) {
            return '<div class="rq"><p><b>' + esc(r.von) + '</b> möchte: ' + esc(r.text) + '</p>' +
                (r.mein ? '<div class="krow"><span class="kchip">Wartet auf Bestätigung</span><button class="kbtn" data-rz="' + r.id + '" style="min-height:38px;width:auto">Zurückziehen</button></div>'
                    : '<div class="krow"><button class="kbtn danger" data-rn="' + r.id + '">Ablehnen</button><button class="kbtn gold" data-ry="' + r.id + '">Bestätigen</button></div>') + '</div>';
        }).join('') + '</section>';
    }
    function bindReq(rootEl) {
        rootEl.querySelectorAll('[data-ry],[data-rn]').forEach(function (b) {
            var ok = b.hasAttribute('data-ry'), id = b.dataset.ry || b.dataset.rn;
            b.onclick = function () { act(b, function () { return api('/api/bank/antrag/' + id + '/entscheiden', { ok: ok, als: als() }); }, ok ? 'Bestätigt und ausgeführt' : 'Abgelehnt'); };
        });
        rootEl.querySelectorAll('[data-rz]').forEach(function (b) {
            b.onclick = function () { act(b, function () { return api('/api/bank/antrag/' + b.dataset.rz + '/zurueckziehen', {}); }, 'Antrag zurückgezogen'); };
        });
    }
    function reqFor(kontoId) { return Z.antraege.filter(function (a) { return a.konto === kontoId && (Z.ich.mitglied || a.mein); }); }

    // ---------- Start ----------
    function ansage() {
        var bc = byCat('out', false), arr = bc.arr, tot = bc.tot, t = tips()[1];
        return '<section class="kcard"><div style="display:flex;justify-content:space-between;align-items:baseline"><span class="lbl">Ansage der Bank</span><button class="lnk" data-go="fin" data-m="tipps">Alle Spartipps ›</button></div>' +
            '<div class="sum" style="margin-top:4px" aria-hidden="true">' + arr.map(function (x) { return '<span style="flex:' + x.sum + ';background:' + x.c[2] + '"></span>'; }).join('') + '</div>' +
            '<p style="margin:8px 0 0;font-size:13px;color:var(--muted)">' + arr.slice(0, 3).map(function (x) { return '<span style="white-space:nowrap"><span class="sw" style="background:' + x.c[2] + ';margin-right:4px;vertical-align:-1px"></span>' + esc(x.c[1]) + ' ' + pct(x.sum, tot) + ' %</span>'; }).join(' · ') + '</p>' +
            '<p style="margin:8px 0 0;font-size:14px"><b>' + esc(t.t) + '.</b> ' + esc(t.d) + '</p></section>';
    }

    function konto(h) {
        var u = unread(), g = K.gilde;
        var last = K.hist.slice(-6).reverse().map(function (x) {
            var n = x[0], v = x[1], inc = x[2];
            return '<div class="bk"><span class="s" style="background:var(--' + (inc ? 'green' : 'red') + '-bg);color:var(--' + (inc ? 'green' : 'red') + ')">' + (inc ? '+' : '−') + '</span><span class="n">' + esc(n) + '<small>' + (inc ? 'Einnahme' : 'Ausgabe') + '</small></span><b style="color:' + (inc ? 'var(--green)' : 'var(--ink)') + '">' + (inc ? '+' : '−') + fmt(v) + '</b></div>';
        }).join('') || '<p class="kempty">Noch keine Buchungen.</p>';
        var chars = Z.ich.charaktere;
        view.innerHTML = h +
            '<p class="khello">Herzlich willkommen, ' + esc(g ? K.voll.replace(/ Gilde$/, '') : Z.ich.vorname) + '!</p>' +
            '<p class="ksub">Angemeldet als ' + esc(Z.ich.name) + (Z.ich.mitglied ? '' : ' · kein Gildenmitglied') +
            (chars.length > 1 ? ' · <button class="lnk" id="who" style="min-height:0">Charakter wechseln</button>' : '') + '</p>' +
            (Z.konten.length > 1 ? '<div class="accs" role="tablist" aria-label="Konto wählen">' + Z.konten.map(function (k) {
                return '<button role="tab" aria-selected="' + (k.id === K.id) + '" data-acc="' + k.id + '"><small>' + esc(k.name === k.voll ? 'Gildenkonto' : k.name) + '</small><b>' + (k.gesperrt ? '🔒' : fmt(balOf(k)) + ' Th') + '</b></button>';
            }).join('') + '</div>' : '') +
            '<section class="kk" aria-label="Kontokarte" style="background:' + (TYPBG[K.art] || TYPBG.Gildenkonto) + '"><div class="brand">' + ic('crown') + 'KAISERLICHE KRONENBANK<span class="typ">' + esc(K.art) + '</span></div>' +
            '<p class="cap">Aktueller Kontostand</p><p class="bal">' + fmt(verf()) + ' <span>Th</span></p>' +
            '<div class="meta"><span><small>Inhaber</small>' + esc(K.inhaber) + '</span><span style="text-align:right"><small>Kontonummer</small>' + esc(K.nr) + '</span></div>' +
            '<div class="spar"><span>Innung ' + esc(K.innung) + (K.innungName && K.innungName !== K.anm ? ' · ' + esc(K.innungName) : '') + '</span><b>' + esc(K.anm || '') + '</b></div>' +
            (K.reserviert ? '<div class="spar"><span>Reserviert für offene Auszahlungen</span><b>' + fmt(K.reserviert) + ' Th</b></div>' : '') +
            (K.pro ? '<div class="spar"><span>Sparkonto (gesichert)</span><b>' + fmt(K.spar) + ' Th</b></div>' : '') + '</section>' +
            '<div class="tiles" style="grid-template-columns:repeat(' + (g ? 5 : 4) + ',minmax(0,1fr))">' +
            '<button class="tile" data-go="da">' + ic('rep') + 'Aufträge</button>' +
            '<button class="tile" data-go="fin">' + ic('chart') + 'Finanzen</button>' +
            '<button class="tile" data-go="post">' + ic('mail') + 'Postfach' + (u ? '<span class="dot">' + u + '</span>' : '') + '</button>' +
            (g ? '<button class="tile" id="pay">' + ic('swap') + 'Auszahlen</button><button class="tile" data-go="fil">' + ic('pin') + 'Filialen</button>'
                : '<button class="tile" id="umb">' + ic('swap') + 'Umbuchen</button>') + '</div>' +
            (g ? reqCard(reqFor(K.id)) : '') +
            '<div class="ie"><button data-go="fin" data-t="in" style="background:var(--green-bg)"><span class="lbl" style="color:var(--green)">Einnahmen</span><b style="color:#14532d">' + fmt(EIN()) + ' Th</b></button>' +
            '<button data-go="fin" data-t="out" style="background:var(--red-bg)"><span class="lbl" style="color:var(--red)">Ausgaben</span><b style="color:#7f1d1d">' + fmt(AUS()) + ' Th</b></button></div>' +
            '<div class="kcard" style="margin-top:12px"><div class="pend"><span>Ausstehende Zahlungen<br><small class="kmuted">aus ' + K.da.length + ' Dauerauftr' + (K.da.length === 1 ? 'ag' : 'ägen') + '</small></span><span class="kchip">' + fmt(pending()) + ' Th</span></div></div>' +
            ansage() +
            (K.pro ? '<h2 class="sec">Pro-Funktionen</h2><div class="krow"><button class="kbtn" data-go="pro">' + ic('cal') + 'Vorschau</button><button class="kbtn" data-go="pro">' + ic('safe') + 'Sparkonto</button><button class="kbtn" data-go="pro">' + ic('lock') + 'Passwort</button></div>'
                : '<button class="pro" data-go="pro" style="margin-top:4px">' + ic('star', 'style="color:var(--gold-d)"') + '<span style="flex:1"><b style="font-size:14px">Pro-Abo für 5 KR im Monat</b><br><small class="kmuted">Vorschau, Sparkonto und Passwort-Schutz</small></span>' + ic('chev') + '</button>') +
            '<h2 class="sec">Letzte Buchungen <small><button class="lnk" data-go="fin" style="min-height:44px">Alle ansehen</button></small></h2>' +
            '<section class="kcard" style="padding:2px 14px">' + last + '</section>';
        view.querySelectorAll('[data-acc]').forEach(function (b) { b.onclick = function () { setCur(+b.dataset.acc); render(); }; });
        var umb = $('umb'); if (umb) umb.onclick = umbSheet;
        var pay = $('pay'); if (pay) pay.onclick = paySheet;
        var who = $('who'); if (who) who.onclick = whoSheet;
        bindReq(view);
        view.querySelectorAll('[data-go]').forEach(function (b) {
            if (b.closest('.khead')) return;
            b.addEventListener('click', function () {
                if (b.dataset.t) { finTab = b.dataset.t; finMode = 'list'; finCat = ''; }
                if (b.dataset.m) finMode = b.dataset.m;
                go(b.dataset.go);
            });
        });
    }

    function whoSheet() {
        sheet('Charakter wechseln', '<p class="kmuted" style="margin:0 0 10px;font-size:13.5px">Du siehst die Konten aller deiner Charaktere. Hier wählst du, in wessen Namen du Anträge stellst und bestätigst.</p><div class="cg" style="grid-template-columns:1fr">' +
            Z.ich.charaktere.map(function (c) { return '<button data-w="' + c.id + '" aria-pressed="' + (c.id === Z.ich.als) + '"><b>' + esc(c.name) + '</b></button>'; }).join('') + '</div>',
            function (b) { b.querySelectorAll('[data-w]').forEach(function (x) { x.onclick = function () { store.set('kkb-als', x.dataset.w); closeSheet(); reload(); }; }); });
    }

    function umbSheet() {
        var from = K, targets = Z.konten.filter(function (k) { return k.id !== from.id && !k.gesperrt; });
        if (!targets.length) { toast('Du hast kein weiteres Konto.'); return; }
        sheet('Geld umbuchen', '<form id="uf" novalidate><p style="margin:0 0 10px">Von <b>' + esc(from.voll) + '</b> (verfügbar ' + fmt(balOf(from)) + ' Th)</p>' +
            '<div class="f"><label for="ut">An</label><select id="ut">' + targets.map(function (k) { return '<option value="' + k.id + '">' + esc(k.voll) + (k.gilde ? ' (Einzahlung)' : '') + '</option>'; }).join('') + '</select></div>' +
            '<div class="f"><label for="ub">Betrag in Thaler</label><input id="ub" inputmode="decimal"></div>' +
            '<p class="err" id="uerr" hidden></p><div class="krow"><button type="button" class="kbtn" id="uc">Abbrechen</button><button class="kbtn gold">Umbuchen</button></div></form>',
            function (b) {
                b.querySelector('#uc').onclick = closeSheet;
                b.querySelector('#uf').addEventListener('submit', function (e) {
                    e.preventDefault();
                    var x = num(b.querySelector('#ub').value), err = b.querySelector('#uerr');
                    if (!(x > 0)) { err.textContent = 'Bitte einen Betrag größer als 0 angeben.'; err.hidden = false; return; }
                    act(e.submitter, function () { return api('/api/bank/umbuchen', { von: from.id, an: +b.querySelector('#ut').value, betrag: x, als: als() }).then(closeSheet); }, fmt(x) + ' Th umgebucht', err);
                });
            });
    }

    function paySheet() {
        var g = K;
        sheet('Auszahlung beantragen', '<form id="pf2" novalidate><p class="note">' + ic('lock') + '<span>Geld verlässt das Gildenkonto erst, wenn ein anderes Mitglied bestätigt. Alle anderen bekommen dazu eine Nachricht in ihrer Bank.</span></p>' +
            '<p style="margin:0 0 10px">Verfügbar: <b>' + fmt(balOf(g)) + ' Th</b></p>' +
            '<div class="f"><label for="pt">An</label><select id="pt">' + Z.ziele.map(function (z) { return '<option value="' + z.id + '">' + esc(z.name) + '</option>'; }).join('') + '<option value="ext">Externer Empfänger …</option></select></div>' +
            '<div id="pext"' + (Z.ziele.length ? ' hidden' : '') + '><div class="f"><label for="pn">Empfänger</label><input id="pn"></div><div class="f"><label for="pi">Empfänger-IBAN</label><input id="pi" inputmode="numeric"></div></div>' +
            '<div class="f"><label for="pb">Betrag in Thaler</label><input id="pb" inputmode="decimal"></div>' +
            '<div class="f"><label for="pz">Verwendungszweck</label><input id="pz" placeholder="z. B. Material für den Pavillon"></div>' +
            '<p class="err" id="perr2" hidden></p><div class="krow"><button type="button" class="kbtn" id="pc">Abbrechen</button><button class="kbtn gold">Zur Bestätigung senden</button></div></form>',
            function (b) {
                var q = function (s) { return b.querySelector(s); };
                q('#pc').onclick = closeSheet;
                q('#pt').onchange = function () { q('#pext').hidden = q('#pt').value !== 'ext'; };
                q('#pf2').addEventListener('submit', function (e) {
                    e.preventDefault();
                    var to = q('#pt').value, x = num(q('#pb').value), err = q('#perr2');
                    if (!(x > 0)) { err.textContent = 'Bitte einen Betrag größer als 0 angeben.'; err.hidden = false; return; }
                    var body = { kontoId: g.id, ziel: to === 'ext' ? null : +to, name: q('#pn').value, iban: q('#pi').value, betrag: x, zweck: q('#pz').value, als: als() };
                    act(e.submitter, function () { return api('/api/bank/auszahlung', body).then(closeSheet); }, 'Wartet auf Bestätigung durch ein anderes Mitglied', err);
                });
            });
    }

    // ---------- Daueraufträge ----------
    function daView(h) {
        var n = K.da.length, monat = K.da.filter(function (d) { return d.iv === 'M'; }).reduce(function (t, d) { return t + d.b; }, 0);
        var o = K.gilde ? reqFor(K.id).filter(function (a) { return a.art !== 'Auszahlung'; }) : [];
        var s = h + accBar() + (K.gilde ? '<p class="note">' + ic('lock') + '<span>Änderungen an Daueraufträgen des Gildenkontos muss ein anderes Mitglied bestätigen.</span></p>' + reqCard(o) : '') +
            '<section class="kcard"><div style="display:flex;justify-content:space-between;font-size:13.5px"><b>' + n + ' von ' + Z.max + ' Plätzen belegt</b><span class="kmuted">' + fmt(monat) + ' Th / Monat</span></div>' +
            '<div class="slots">' + Array.from({ length: Z.max }, function (_, i) { return '<span class="' + (i < n ? 'f' : '') + '"></span>'; }).join('') + '</div></section>';
        K.da.forEach(function (d, i) {
            var op = openDa === i;
            s += '<article class="da"><button aria-expanded="' + op + '" data-o="' + i + '"><span class="nr">' + (i + 1) + '</span><span class="t"><b>' + esc(d.e) + '</b><small>' + ivTxt(d.iv) + ' · am ' + d.tag + '.</small></span><span class="amt">' + fmt(d.b) + ' Th</span></button>' +
                (op ? '<dl><div><dt>Empfänger-IBAN</dt><dd>' + esc(d.iban) + '</dd></div><div><dt>Überweisungsdatum</dt><dd>' + esc(d.dat || '–') + '</dd></div><div class="w"><dt>Referenzgrund</dt><dd>' + (esc(d.ref) || '–') + '</dd></div>' +
                    '<div class="w krow"><button class="kbtn" data-e="' + i + '">Bearbeiten</button><button class="kbtn danger" data-d="' + i + '">Löschen</button></div></dl>' : '') + '</article>';
        });
        for (var i = n; i < Z.max; i++) s += '<div class="free"><span class="nr">' + (i + 1) + '</span>Freier Platz</div>';
        s += '<button class="kbtn gold" id="neu" style="margin-top:6px">' + ic('plus') + 'Neuer Dauerauftrag</button>';
        view.innerHTML = s;
        bindReq(view);
        view.querySelectorAll('[data-o]').forEach(function (b) { b.onclick = function () { var i = +b.dataset.o; openDa = openDa === i ? -1 : i; render(); }; });
        view.querySelectorAll('[data-e]').forEach(function (b) { b.onclick = function () { daForm(+b.dataset.e); }; });
        view.querySelectorAll('[data-d]').forEach(function (b) {
            b.onclick = function () {
                var d = K.da[+b.dataset.d];
                sheet('Dauerauftrag löschen?', '<p>Dauerauftrag an <b>' + esc(d.e) + '</b> über ' + fmt(d.b) + ' Th ' + (K.gilde ? 'soll gelöscht werden. Ein anderes Mitglied muss das bestätigen.' : 'wird gelöscht.') + '</p><div class="krow"><button class="kbtn" id="no">Abbrechen</button><button class="kbtn danger" id="yes">Löschen</button></div>',
                    function (s2) {
                        s2.querySelector('#no').onclick = closeSheet;
                        s2.querySelector('#yes').onclick = function (e) {
                            act(e.currentTarget, function () { return api('/api/bank/dauerauftrag/' + d.id + '/loeschen', { als: als() }).then(function (r) { closeSheet(); openDa = -1; return r; }); },
                                function (r) { return r && r.antrag ? 'Wartet auf Bestätigung durch ein anderes Mitglied' : 'Dauerauftrag gelöscht'; });
                        };
                    });
            };
        });
        $('neu').onclick = function () {
            if (K.da.length >= Z.max) { sheet('Dauerauftrag ' + (Z.max + 1), '<p class="letter">' + esc(HUCH) + '</p><button class="kbtn dark" id="ok">Verstanden</button>', function (b) { b.querySelector('#ok').onclick = closeSheet; }); return; }
            daForm(-1);
        };
    }

    function daForm(i) {
        var dd = Z.datum;
        var d = i >= 0 ? K.da[i] : { e: '', iban: '', b: '', dat: ('0' + dd.d).slice(-2) + '.' + ('0' + dd.m).slice(-2) + '.' + dd.y, ref: '', iv: 'M', tag: 1 };
        sheet(i >= 0 ? 'Dauerauftrag ' + (i + 1) + ' bearbeiten' : 'Dauerauftrag ' + (K.da.length + 1) + ' erstellen', '<form id="df" novalidate>' +
            (K.gilde ? '<p class="note">' + ic('lock') + '<span>Wird erst gültig, wenn ein anderes Mitglied bestätigt.</span></p>' : '') +
            '<div class="f"><label for="fe">Empfänger</label><input id="fe" value="' + esc(d.e) + '" required></div>' +
            '<div class="f"><label for="fi">Empfänger-IBAN</label><input id="fi" value="' + esc(d.iban) + '" inputmode="numeric" required></div>' +
            '<div class="krow"><div class="f" style="flex:1"><label for="fb">Betrag in Thaler</label><input id="fb" value="' + (d.b === '' ? '' : esc(String(d.b).replace('.', ','))) + '" inputmode="decimal" required></div>' +
            '<div class="f" style="flex:1"><label for="fd">Überweisungsdatum</label><input id="fd" value="' + esc(d.dat) + '" placeholder="TT.MM.JJJJ"></div></div>' +
            '<div class="f"><label for="fr">Referenzgrund</label><input id="fr" value="' + esc(d.ref) + '"></div>' +
            '<div class="krow"><div class="f" style="flex:1"><label for="fv">Intervall</label><select id="fv"><option value="M"' + (d.iv === 'M' ? ' selected' : '') + '>1x im Monat</option><option value="J"' + (d.iv === 'J' ? ' selected' : '') + '>1x im Jahr</option></select></div>' +
            '<div class="f" style="flex:1"><label for="ft">Überweisungstag</label><select id="ft">' + Array.from({ length: 28 }, function (_, k) { return '<option' + (d.tag === k + 1 ? ' selected' : '') + ' value="' + (k + 1) + '">' + (k + 1) + '.</option>'; }).join('') + '</select></div></div>' +
            '<p class="err" id="ferr" hidden></p><div class="krow"><button type="button" class="kbtn" id="fc">Abbrechen</button><button class="kbtn gold">' + (K.gilde ? 'Zur Bestätigung senden' : 'Speichern') + '</button></div></form>',
            function (b) {
                b.querySelector('#fc').onclick = closeSheet;
                b.querySelector('#df').addEventListener('submit', function (e) {
                    e.preventDefault();
                    var v = function (id) { return b.querySelector(id).value.trim(); }, betrag = num(v('#fb')), p = b.querySelector('#ferr');
                    var err = !v('#fe') ? 'Bitte einen Empfänger angeben.' : !v('#fi') ? 'Bitte die Empfänger-IBAN angeben.' : !(betrag > 0) ? 'Bitte einen Betrag größer als 0 angeben.'
                        : v('#fd') && !/^\d{1,2}\.\d{1,2}\.\d{2,4}$/.test(v('#fd')) ? 'Datum bitte als TT.MM.JJJJ.' : '';
                    if (err) { p.textContent = err; p.hidden = false; return; }
                    var body = { kontoId: K.id, id: i >= 0 ? d.id : null, e: v('#fe'), iban: v('#fi'), b: betrag, dat: v('#fd'), ref: v('#fr'), iv: v('#fv'), tag: +v('#ft'), als: als() };
                    act(e.submitter, function () { return api('/api/bank/dauerauftrag', body).then(function (r) { closeSheet(); if (i < 0 && !r.antrag) openDa = K.da.length; return r; }); },
                        function (r) { return r && r.antrag ? 'Wartet auf Bestätigung durch ein anderes Mitglied' : 'Dauerauftrag gespeichert'; }, p);
                });
            });
    }

    // ---------- Postfach ----------
    function postView(h) {
        var td = toDecide(), mm = Z.nachrichten;
        view.innerHTML = h + (td.length ? '<h2 class="sec" style="margin-top:0">Freigaben für das Gildenkonto</h2>' + reqCard(td, true) : '') +
            (mm.length ? '<h2 class="sec">Benachrichtigungen</h2><section class="kcard" style="padding:0">' + mm.map(function (m) {
                return '<button class="kpost" data-m2="' + m.id + '">' + ic(m.ok ? 'check' : 'mail', 'style="color:var(--gold-d)"') + '<span class="t"><b style="font-weight:' + (m.gelesen ? 500 : 700) + '">' + esc(m.t) + '</b><small>' + esc(m.text.length > 90 ? m.text.slice(0, 90) + ' …' : m.text) + '</small></span>' + (m.gelesen ? '' : '<span class="u" aria-label="ungelesen"></span>') + '</button>';
            }).join('') + '</section>' : '') +
            '<h2 class="sec">Briefe der Bank</h2><section class="kcard" style="padding:0">' + POST.map(function (p) {
                var u = !briefGelesen(p.id);
                return '<button class="kpost" data-p="' + p.id + '">' + ic('mail', 'style="color:var(--gold-d)"') + '<span class="t"><b style="font-weight:' + (u ? 700 : 500) + '">' + esc(p.t) + '</b><small>Kaiserliche Kronenbank' + (u ? ' · neu' : '') + '</small></span>' + (u ? '<span class="u" aria-label="ungelesen"></span>' : '') + '</button>';
            }).join('') + '</section>';
        bindReq(view);
        view.querySelectorAll('[data-p]').forEach(function (b) {
            b.onclick = function () {
                var p = POST.find(function (x) { return x.id === b.dataset.p; });
                if (!briefGelesen(p.id)) { Z.briefeGelesen.push(p.id); api('/api/bank/gelesen', { brief: p.id }).catch(function () { }); }
                sheet(p.t, '<p class="letter">' + esc(p.body) + '</p>' + (p.id === 'gebuehren' ? (K.pro ? '<p><span class="kchip">Pro-Abo ist für „' + esc(K.voll) + '“ aktiv</span></p>' : '<button class="kbtn gold" id="abo">' + ic('star') + 'Pro-Abo für „' + esc(K.voll) + '“ abschließen</button>') : '') + '<button class="kbtn" id="cl" style="margin-top:8px">Schließen</button>',
                    function (s) {
                        s.querySelector('#cl').onclick = closeSheet;
                        var a = s.querySelector('#abo');
                        if (a) a.onclick = function () { act(a, function () { return api('/api/bank/konto/' + K.id + '/pro', { aktiv: true }).then(function () { closeSheet(); route = 'pro'; }); }, 'Pro-Abo aktiviert'); };
                    });
                render();
            };
        });
        view.querySelectorAll('[data-m2]').forEach(function (b) {
            b.onclick = function () {
                var m = Z.nachrichten.find(function (x) { return x.id === +b.dataset.m2; });
                if (!m.gelesen) { m.gelesen = true; api('/api/bank/gelesen', { nachricht: m.id }).catch(function () { }); }
                sheet(m.t, '<p class="letter">' + esc(m.text) + '</p><button class="kbtn" id="cl">Schließen</button>', function (s) { s.querySelector('#cl').onclick = closeSheet; });
                render();
            };
        });
    }

    // ---------- Themen ----------
    var CATS = {
        out: [['lohn', 'Löhne & Personal', '#2f5d8a', /^(dvorak|katlizek|pokorny|popovic|novak|urban|vankova|katinka)/i],
        ['schuld', 'Schulden & Raten', '#8b1e1e', /ratenzahlung/i],
        ['abgabe', 'Steuern & Abgaben', '#7a6538', /steuer|antrittsgeb|jahresbeitrag|d00m|aktenzeichen|1618-42/i],
        ['rechnung', 'Rechnungen & Dienste', '#6b4c9a', /rechnung/i],
        ['einkauf', 'Einkauf & Lieferung', '#c2410c', /marktbestellung|lieferrung|haare|marktstand|schneiderei|material|wirtshaus|badestube/i],
        ['gilde', 'Gildenbeiträge', '#b45309', /(ba|bar)einza(h)?lung/i],
        ['pacht', 'Pacht & Miete', '#0f766e', /gebruiksterm|pacht|miete/i],
        ['anlage', 'Anlagen & Aktien', '#15803d', /aktien/i],
        ['privat', 'Familie & Privat', '#be185d', /heloise|helmke/i],
        ['umbuch', 'Umbuchung / Anfangsbestand', '#a8a29e', /kanzleimiete|umbuchung|anfangsbestand|storno/i],
        ['sonst', 'Sonstiges', '#78716c', /.*/]],
        in: [['beitrag', 'Mitgliedsbeiträge', '#2f5d8a', /(ba|bar)einza(h)?lung|mitgliedsnummer/i],
        ['geschaeft', 'Geschäft & Verkauf', '#c2410c', /pavillion|verkauf|ausrüstung/i],
        ['schuld', 'Schuldenrückzahlung', '#8b1e1e', /schuldenbegleichung/i],
        ['preis', 'Preisgelder', '#7a6538', /preisgeld/i],
        ['kapital', 'Kapital & Glück', '#15803d', /divi|loto/i],
        ['rente', 'Renten & Erstattungen', '#6b4c9a', /witwenrente|rückerstattung/i],
        ['arbeit', 'Arbeit & Aufträge', '#0f766e', /arbeiten|auftrag|sold|auszahlung/i],
        ['umbuch', 'Umbuchung / Anfangsbestand', '#a8a29e', /kanzleimiete|umbuchung|anfangsbestand|storno/i],
        ['sonst', 'Sonstiges', '#78716c', /.*/]]
    };
    function catOf(side, name) {
        var o = K.cat[side + '|' + name];
        return CATS[side].find(function (c) { return o ? c[0] === o : c[3].test(name); }) || CATS[side][CATS[side].length - 1];
    }
    function byCat(side, inclUm) {
        var src = side === 'in' ? K.inc : K.out, m = {};
        src.forEach(function (x) {
            var c = catOf(side, x[0]); if (c[0] === 'umbuch' && !inclUm) return;
            (m[c[0]] = m[c[0]] || { c: c, sum: 0, cnt: 0 }).sum += x[1]; m[c[0]].cnt++;
        });
        var arr = Object.keys(m).map(function (k) { return m[k]; }).sort(function (a, b) { return b.sum - a.sum; });
        return { arr: arr, tot: arr.reduce(function (t, x) { return t + x.sum; }, 0) };
    }
    function donut(arr, tot) {
        var off = 25;
        var segs = arr.map(function (x) {
            var p = x.sum / tot * 100, q = Math.max(p - .4, 0);
            var s = '<circle r="15.915" cx="21" cy="21" fill="none" stroke="' + x.c[2] + '" stroke-width="6" stroke-dasharray="' + q + ' ' + (100 - q) + '" stroke-dashoffset="' + off + '"/>';
            off -= p; return s;
        }).join('');
        return '<svg viewBox="0 0 42 42" style="width:150px;height:150px;flex:none" role="img" aria-label="Verteilung nach Themen">' + segs +
            '<text x="21" y="20" text-anchor="middle" style="font:700 4.2px Inter,sans-serif;fill:#2D241E">' + fmt(Math.round(tot)) + '</text><text x="21" y="25" text-anchor="middle" style="font:3px Inter,sans-serif;fill:#6f6253">Thaler</text></svg>';
    }

    // ---------- Spartipps (aus den Buchungen berechnet) ----------
    function tips() {
        var T = [], out = byCat('out', false);
        var leer = { k: 'chart', t: 'Noch zu wenig Buchungen', d: 'Sobald Geld ein- und ausgeht, zeigen wir hier Verteilung und Spartipps.' };
        var incReal = K.inc.filter(function (x) { return catOf('in', x[0])[0] !== 'umbuch'; });
        if (!incReal.length || !out.arr.length) return [leer, leer];
        var a = out.arr[0], nx = out.arr.slice(1, 3).map(function (x) { return x.c[1] + ' (' + pct(x.sum, out.tot) + ' %)'; });
        T.push({ k: 'chart', t: 'So verteilt sich dein Geld', d: 'Der größte Ausgabenposten ist ' + a.c[1] + ' mit ' + pct(a.sum, out.tot) + ' % (' + fmt(a.sum) + ' Th).' + (nx.length ? ' Danach ' + (nx.length > 1 ? 'folgen ' : 'folgt ') + nx.join(' und ') + '.' : ''), go: 'themen' });
        var ein = EIN(), aus = AUS();
        var big = incReal.reduce(function (m, x) { return x[1] > m[1] ? x : m; }, incReal[0]), ohne = ein - big[1];
        if (ein < aus) T.push({ k: 'safe', t: 'Es geht mehr raus als rein', d: 'Die Ausgaben liegen ' + fmt(aus - ein) + ' Th über den Einnahmen. Schau dir die größten Themen an und prüfe, was sich verschieben oder kürzen lässt.', warn: true, go: 'themen' });
        else T.push({
            k: 'safe', t: 'Du behältst ' + pct(ein - aus, ein) + ' % deiner Einnahmen', warn: big[1] > ein * .25,
            d: big[1] > ein * .25 && ohne > aus ? 'Aber: ' + pct(big[1], ein) + ' % der Einnahmen stammen aus einer einzigen Buchung („' + big[0] + '“, ' + fmt(big[1]) + ' Th). Ohne sie blieben nur ' + fmt(ohne - aus) + ' Th übrig, also ' + pct(ohne - aus, ohne) + ' %.'
                : big[1] > ein * .25 ? 'Achtung: ' + pct(big[1], ein) + ' % der Einnahmen stammen aus einer einzigen Buchung („' + big[0] + '“). Ohne sie wäre das Konto im Minus.' : 'Weiter so.'
        });
        var seen = {}, up = [];
        K.out.forEach(function (x) { if (seen[x[0]] !== undefined && x[1] > seen[x[0]]) up.push([x[0], x[1] - seen[x[0]]]); seen[x[0]] = x[1]; });
        if (up.length) {
            var s = up.reduce(function (t, x) { return t + x[1]; }, 0), gleich = up.every(function (x) { return x[1] === up[0][1]; });
            T.push({ k: 'chart', t: up.length + ' Zahlung' + (up.length > 1 ? 'en sind' : ' ist') + ' teurer geworden', d: up.map(function (x) { return x[0]; }).join(', ') + ' kost' + (up.length > 1 ? 'en' : 'et') + ' jetzt zusammen ' + fmt(s) + ' Th mehr als beim letzten Mal' + (gleich && up.length > 1 ? ' (je +' + fmt(up[0][1]) + ' Th)' : '') + '. Prüfe, ob die Erhöhung so gewollt war.', warn: true });
        }
        var cnt = {}; K.out.forEach(function (x) { var k = x[0] + '|' + x[1]; cnt[k] = (cnt[k] || 0) + 1; });
        var refs = K.da.map(function (d) { return (d.ref || '').toLowerCase(); });
        var rep = Object.keys(cnt).filter(function (k) { return cnt[k] > 1; }).map(function (k) { var i = k.lastIndexOf('|'); return [k.slice(0, i), +k.slice(i + 1)]; })
            .filter(function (x) { return refs.indexOf(x[0].toLowerCase()) < 0 && catOf('out', x[0])[0] !== 'umbuch'; }).sort(function (x, y) { return y[1] - x[1]; });
        if (rep.length) T.push({ k: 'rep', t: 'Wiederkehrende Ausgaben ohne Dauerauftrag', d: rep.slice(0, 3).map(function (x) { return x[0] + ' (' + fmt(x[1]) + ' Th)'; }).join(', ') + (rep.length > 3 ? ' und ' + (rep.length - 3) + ' weitere' : '') + ' tauchen mehrmals in gleicher Höhe auf. Als Dauerauftrag vergisst du sie nicht, und bei Händlern lohnt sich Nachverhandeln.', go: 'da' });
        var jw = function (d) { return d.iv === 'M' ? d.b * 12 : d.b; };
        var jahr = K.da.reduce(function (t, d) { return t + jw(d); }, 0), top = K.da.slice().sort(function (x, y) { return jw(y) - jw(x); })[0];
        if (top) T.push({ k: 'cal', t: 'Daueraufträge binden ' + fmt(jahr) + ' Th im Jahr', d: 'Allein ' + top.e + ' macht ' + fmt(jw(top)) + ' Th davon aus. Das sind ' + pct(jahr, ohne) + ' % der regulären Einnahmen.', go: 'da' });
        var umL = K.out.filter(function (x) { return catOf('out', x[0])[0] === 'umbuch'; }), um = sum(umL);
        if (um) T.push({ k: 'rep', t: 'Umbuchungen werden herausgerechnet', d: fmt(um) + ' Th gingen an eigene Konten (z. B. ' + umL[0][0] + '). In Verteilung und Tipps zählt das deshalb nicht mit.' });
        var vor = Math.max(0, Math.round((ein - aus) * .1));
        T.push({ k: 'safe', t: 'Ein Polster anlegen', d: (K.pro ? 'Im Sparkonto liegen ' + fmt(K.spar) + ' Th.' : 'Mit dem Pro-Abo bekommst du ein Sparkonto.') + ' Tipp: 10 % vom Überschuss (' + fmt(vor) + ' Th) zurücklegen, dann bist du gegen ein Minus geschützt.', go: 'pro' });
        return T;
    }

    // ---------- Finanzen ----------
    function finView(h) {
        var ein = EIN(), aus = AUS();
        var head2 = '<section class="kcard"><span class="lbl">Ausgleich</span><p style="margin:2px 0 0;font-family:Cinzel,serif;font-weight:700;font-size:28px;white-space:nowrap">' + fmt(SALDO()) + ' <span style="font-size:15px;color:var(--gold-d)">Thaler</span></p>' +
            '<div class="sum" aria-hidden="true"><span style="flex:' + (ein || 1) + ';background:var(--green)"></span><span style="flex:' + (aus || 0) + ';background:#c2410c"></span></div>' +
            '<div style="display:flex;justify-content:space-between;flex-wrap:wrap;gap:4px 12px;margin-top:8px;font-size:13px"><span>Einnahmen <b>' + fmt(ein) + '</b></span><span>Ausgaben <b>' + fmt(aus) + '</b></span></div></section>' +
            '<div class="seg" role="tablist" aria-label="Ansicht">' + [['list', 'Buchungen'], ['themen', 'Themen'], ['tipps', 'Spartipps']].map(function (x) { return '<button role="tab" aria-selected="' + (finMode === x[0]) + '" data-m="' + x[0] + '">' + x[1] + '</button>'; }).join('') + '</div>';
        var io = '<div class="pills">' + [['out', 'Ausgaben'], ['in', 'Einnahmen']].map(function (x) { return '<button aria-pressed="' + (finTab === x[0]) + '" data-t="' + x[0] + '">' + x[1] + '</button>'; }).join('') + '</div>';
        var body = '';
        if (finMode === 'list') {
            var list = (finTab === 'in' ? K.inc : K.out).slice().reverse().filter(function (x) {
                var c = catOf(finTab, x[0]);
                return (x[0] + ' ' + c[1]).toLowerCase().indexOf(finQ.toLowerCase()) >= 0 && (!finCat || c[0] === finCat);
            });
            var fc = finCat && CATS[finTab].find(function (c) { return c[0] === finCat; });
            body = io + '<input class="search" id="fq" type="search" placeholder="Buchung oder Thema suchen …" aria-label="Buchung suchen" value="' + esc(finQ) + '">' +
                (fc ? '<button class="kfchip" id="fcx" style="--c:' + fc[2] + '">Thema: ' + esc(fc[1]) + ' <span aria-hidden="true">✕</span></button>' : '') +
                '<section class="kcard" style="padding:0 14px">' + (list.length ? list.map(function (x) {
                    var c = catOf(finTab, x[0]);
                    return '<button class="fr" data-n="' + esc(x[0]) + '"><span>' + esc(x[0]) + '<small class="tag" style="--c:' + c[2] + '">' + esc(c[1]) + '</small></span><b style="color:' + (finTab === 'in' ? 'var(--green)' : 'var(--ink)') + '">' + (finTab === 'in' ? '+' : '−') + fmt(x[1]) + '</b></button>';
                }).join('') : '<p class="kempty">Keine Buchung gefunden.</p>') + '</section>' +
                '<p class="kmuted" style="font-size:12.5px;text-align:center">Summe der Auswahl: ' + fmt(sum(list)) + ' Th · Thema antippen zum Ändern</p>';
        } else if (finMode === 'themen') {
            var bc = byCat(finTab, false), arr = bc.arr, tot = bc.tot;
            body = !arr.length ? io + '<p class="kempty">Noch keine Buchungen in diesem Konto.</p>' : io + '<section class="kcard"><div class="dn">' + donut(arr, tot) +
                '<p style="margin:0;font-size:14px">' + (finTab === 'out' ? 'Am meisten geht für' : 'Das meiste kommt aus') + ' <b>' + esc(arr[0].c[1]) + '</b>' + (finTab === 'out' ? ' drauf' : '') + ': ' + pct(arr[0].sum, tot) + ' % aller ' + (finTab === 'out' ? 'Ausgaben' : 'Einnahmen') + '.</p></div>' +
                arr.map(function (x) { return '<button class="cr" data-c="' + x.c[0] + '"><span class="sw" style="background:' + x.c[2] + '"></span><span class="t"><b>' + esc(x.c[1]) + '</b><small>' + x.cnt + ' Buchung' + (x.cnt > 1 ? 'en' : '') + '</small><span class="bar"><span style="width:' + pct(x.sum, arr[0].sum) + '%;background:' + x.c[2] + '"></span></span></span><span class="v"><b>' + fmt(x.sum) + '</b><small>' + pct(x.sum, tot) + ' %</small></span></button>'; }).join('') +
                '</section><p class="kmuted" style="font-size:12.5px;text-align:center">Umbuchungen und Anfangsbestand sind herausgerechnet.</p>';
        } else {
            body = tips().map(function (t) {
                return '<section class="kcard tip' + (t.warn ? ' warn' : '') + '">' + ic(t.k) + '<div><b>' + esc(t.t) + '</b><p>' + esc(t.d) + '</p>' + (t.go ? '<button class="lnk" data-g="' + t.go + '">' + (t.go === 'da' ? 'Zu den Daueraufträgen' : t.go === 'pro' ? 'Zum Sparkonto' : 'Verteilung ansehen') + ' ›</button>' : '') + '</div></section>';
            }).join('') + '<p class="kmuted" style="font-size:12.5px;text-align:center">Die Tipps werden aus euren Buchungen berechnet.</p>';
        }
        view.innerHTML = h + accBar() + head2 + body;
        view.querySelectorAll('[data-m]').forEach(function (b) { b.onclick = function () { finMode = b.dataset.m; finCat = ''; render(); }; });
        view.querySelectorAll('[data-t]').forEach(function (b) { b.onclick = function () { finTab = b.dataset.t; finCat = ''; render(); }; });
        view.querySelectorAll('[data-c]').forEach(function (b) { b.onclick = function () { finCat = b.dataset.c; finMode = 'list'; finQ = ''; render(); }; });
        view.querySelectorAll('[data-g]').forEach(function (b) { b.onclick = function () { if (b.dataset.g === 'themen') { finMode = 'themen'; finTab = 'out'; render(); } else go(b.dataset.g); }; });
        view.querySelectorAll('[data-n]').forEach(function (b) { b.onclick = function () { catSheet(finTab, b.dataset.n); }; });
        var fcx = $('fcx'); if (fcx) fcx.onclick = function () { finCat = ''; render(); };
        var fq = $('fq');
        if (fq) fq.addEventListener('input', function (e) { finQ = e.target.value; var pos = e.target.selectionStart; render(); var q = $('fq'); q.focus(); q.setSelectionRange(pos, pos); });
    }

    function catSheet(side, name) {
        var cur = catOf(side, name)[0], n = (side === 'in' ? K.inc : K.out).filter(function (x) { return x[0] === name; }).length, eigen = !!K.cat[side + '|' + name];
        var send = function (btn, kat, txt) { act(btn, function () { return api('/api/bank/kategorie', { kontoId: K.id, ein: side === 'in', text: name, kategorie: kat }).then(closeSheet); }, txt); };
        sheet('Thema wählen', '<p style="margin:0 0 10px">„' + esc(name) + '“' + (n > 1 ? ' · gilt für alle ' + n + ' Buchungen mit diesem Namen' : '') + '</p>' +
            '<div class="cg">' + CATS[side].map(function (c) { return '<button data-k="' + c[0] + '" aria-pressed="' + (c[0] === cur) + '"><span class="sw" style="background:' + c[2] + '"></span>' + esc(c[1]) + '</button>'; }).join('') + '</div>' +
            (eigen ? '<button class="kbtn" id="cauto" style="margin-top:10px">Automatisch zuordnen</button>' : ''),
            function (b) {
                b.querySelectorAll('[data-k]').forEach(function (x) { x.onclick = function () { send(x, x.dataset.k, 'Thema geändert'); }; });
                var a = b.querySelector('#cauto'); if (a) a.onclick = function () { send(a, null, 'Wieder automatisch'); };
            });
    }

    function filView(h) {
        view.innerHTML = h + '<p class="ksub" style="margin-top:0">Überweisungsmöglichkeiten in deiner Nähe</p><section class="kcard" style="padding:0 14px">' +
            FIL.map(function (x) { return '<div class="place">' + ic('pin') + '<span><b style="font-weight:600">' + esc(x[0]) + '</b>' + (x[1] ? '<br><small class="kmuted">' + esc(x[1]) + '</small>' : '') + '</span></div>'; }).join('') + '</section>';
    }

    // ---------- Pro-Abo ----------
    function nextRuns() {
        var out = [], m = Z.datum.m, y = Z.datum.y;
        for (var k = 0; k < 12; k++) {
            K.da.forEach(function (d) { var dm = +((d.dat || '').split('.')[1] || 0); if (d.iv === 'M' || dm === m) out.push({ d: d.tag, m: m, y: y, e: d.e, b: d.b }); });
            m++; if (m > 12) { m = 1; y++; }
        }
        return out.sort(function (a, b) { return (a.y - b.y) || (a.m - b.m) || (a.d - b.d); });
    }

    function proView(h) {
        if (!K.pro) {
            view.innerHTML = h + accBar() + '<section class="kcard"><p class="khello" style="font-size:18px">Pro-Abo · 5 KR im Monat</p>' +
                '<div class="feat">' + ic('cal', 'style="color:var(--gold-d)"') + '<span>Sehen Sie ein, welche Abbuchungen und Einzahlungen zukünftig eingehen</span></div>' +
                '<div class="feat">' + ic('safe', 'style="color:var(--gold-d)"') + '<span>Ein Sparkonto – sollten Sie einmal ins Minus geraten, bleibt dieser Betrag sicher</span></div>' +
                '<div class="feat">' + ic('lock', 'style="color:var(--gold-d)"') + '<span>Ein individuelles Passwort für dieses Konto</span></div>' +
                '<button class="kbtn gold" id="abo" style="margin-top:10px">Pro-Abo abschließen</button></section>';
            $('abo').onclick = function (e) { act(e.currentTarget, function () { return api('/api/bank/konto/' + K.id + '/pro', { aktiv: true }); }, 'Pro-Abo aktiviert'); };
            return;
        }
        var runs = nextRuns().slice(0, 8), dd = Z.datum;
        view.innerHTML = h + accBar() + '<h2 class="sec" style="margin-top:0">Künftige Abbuchungen <small>ab ' + dd.d + '.' + dd.m + '.' + dd.y + '</small></h2>' +
            '<section class="kcard" style="padding:2px 14px">' + (runs.length ? runs.map(function (r) { return '<div class="bk"><span class="s" style="background:#F1E9D6;color:var(--gold-d);font-size:11px;width:44px;border-radius:10px">' + r.d + '.' + r.m + '.</span><span class="n">' + esc(r.e) + '<small>' + r.y + '</small></span><b>−' + fmt(r.b) + '</b></div>'; }).join('') : '<p class="kempty">Keine Daueraufträge angelegt.</p>') + '</section>' +
            '<h2 class="sec">Sparkonto</h2><section class="kcard"><div class="pend"><span>Gesichert</span><b style="font-family:Cinzel,serif;font-size:20px">' + fmt(K.spar) + ' Th</b></div>' +
            '<form id="sf" style="margin-top:12px" novalidate><div class="f"><label for="sb">Betrag in Thaler</label><input id="sb" inputmode="decimal" placeholder="z. B. 500"></div>' +
            '<p class="err" id="serr" hidden></p><div class="krow"><button class="kbtn" data-a="aus" type="button">Auszahlen</button><button class="kbtn gold" data-a="ein" type="button">Einzahlen</button></div></form></section>' +
            '<h2 class="sec">Passwort</h2><section class="kcard"><p style="margin:0 0 10px;font-size:14px">' + (K.hatPw ? '„' + esc(K.voll) + '“ ist mit einem Passwort geschützt.' : 'Legen Sie fest, wer „' + esc(K.voll) + '“ nutzen kann.') + '</p>' +
            '<form id="pf" novalidate><div class="f"><label for="p1">' + (K.hatPw ? 'Neues Passwort' : 'Passwort') + '</label><input id="p1" type="password" autocomplete="new-password"></div>' +
            '<p class="err" id="perr" hidden></p><div class="krow">' + (K.hatPw ? '<button class="kbtn danger" type="button" id="prm">Entfernen</button>' : '') + '<button class="kbtn dark">Speichern</button></div></form></section>' +
            '<button class="kbtn danger" id="kuend" style="margin-top:6px">Pro-Abo kündigen</button>';
        view.querySelectorAll('[data-a]').forEach(function (b) {
            b.onclick = function () {
                var x = num($('sb').value), err = $('serr');
                if (!(x > 0)) { err.textContent = 'Bitte einen Betrag größer als 0 angeben.'; err.hidden = false; return; }
                var ein = b.dataset.a === 'ein';
                act(b, function () { return api('/api/bank/konto/' + K.id + '/spar', { betrag: x, ein: ein }); }, ein ? 'Ins Sparkonto gelegt' : 'Aus dem Sparkonto genommen', err);
            };
        });
        $('pf').addEventListener('submit', function (e) {
            e.preventDefault();
            var v = $('p1').value, err = $('perr');
            if (v.length < 4) { err.textContent = 'Mindestens 4 Zeichen.'; err.hidden = false; return; }
            act(e.submitter, function () { return api('/api/bank/konto/' + K.id + '/passwort', { passwort: v }); }, 'Passwort gespeichert', err);
        });
        var prm = $('prm'); if (prm) prm.onclick = function () { act(prm, function () { return api('/api/bank/konto/' + K.id + '/passwort', { passwort: null }); }, 'Passwort entfernt'); };
        $('kuend').onclick = function () {
            sheet('Pro-Abo kündigen?', '<p>Das Sparkonto-Guthaben geht zurück aufs Konto, das Passwort wird entfernt.</p><div class="krow"><button class="kbtn" id="no">Behalten</button><button class="kbtn danger" id="yes">Kündigen</button></div>', function (b) {
                b.querySelector('#no').onclick = closeSheet;
                b.querySelector('#yes').onclick = function (e) { act(e.currentTarget, function () { return api('/api/bank/konto/' + K.id + '/pro', { aktiv: false }).then(function () { closeSheet(); route = 'konto'; }); }, 'Pro-Abo gekündigt'); };
            });
        };
    }

    // ---------- Start ----------
    view.innerHTML = '<p class="kempty">Die Bank öffnet …</p>';
    load().then(render).catch(function (e) {
        view.innerHTML = '<section class="kcard"><p class="kempty">Die Bank ist gerade nicht erreichbar.<br>' + esc(e.message) + '</p><button class="kbtn" onclick="location.reload()">Neu laden</button></section>';
    });
})();
