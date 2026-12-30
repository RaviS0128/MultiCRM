// Fill name, SAC and rate when a service is selected
document.addEventListener("change", function (e) {
    var t = e.target;
    if (t.tagName !== "SELECT" || !t.parentNode.classList.contains("item")) return;
    var box = t.closest(".items"), hidden = box.querySelector("input[type=hidden]");
    var s = JSON.parse(hidden.value || "{}")[t.value];
    if (!s) return;
    var row = t.parentNode;
    row.querySelector(".desc").value = s.name;
    row.querySelector(".sac").value = s.sac;
    row.querySelector(".rate").value = s.rate;
    var qty = row.querySelector(".qty");
    if (!qty.value) qty.value = "1";
});

// Keep the chat at the bottom, unless the user is reading older messages
window.addEventListener("load", function () {
    function chat() { return document.querySelector(".chat"); }
    function bottom() { var c = chat(); if (c) c.scrollTop = c.scrollHeight; }
    bottom();
    if (!window.Sys) return;
    var prm = Sys.WebForms.PageRequestManager.getInstance(), atEnd = true, top = 0;
    prm.add_beginRequest(function () {
        var c = chat();
        if (!c) return;
        top = c.scrollTop;
        atEnd = c.scrollHeight - c.scrollTop - c.clientHeight < 40;
    });
    prm.add_endRequest(function () {
        var c = chat();
        if (c) { if (atEnd) bottom(); else c.scrollTop = top; }
    });
});

// "Select all" on the Conversion list
document.addEventListener("change", function (e) {
    if (!e.target.classList.contains("all")) return;
    e.target.closest("table").querySelectorAll(".pick input").forEach(function (c) { c.checked = e.target.checked; });
});

// Put the quick reply text into the reply box
document.addEventListener("change", function (e) {
    if (!e.target.classList.contains("quick") || !e.target.value) return;
    var box = e.target.parentNode.querySelector("input[type=text]");
    if (box) { box.value = e.target.value; box.focus(); }
});

// Sidebar: highlight the current page and open or close it on small screens
(function () {
    var parents = { "lead.aspx": "default.aspx", "invoice.aspx": "invoices.aspx", "invoicenew.aspx": "invoices.aspx",
                    "quote.aspx": "quotes.aspx", "ticket.aspx": "tickets.aspx" };
    document.addEventListener("DOMContentLoaded", function () {
        var page = location.pathname.split("/").pop().toLowerCase() || "default.aspx";
        page = parents[page] || page;
        document.querySelectorAll(".sidebar .nav").forEach(function (a) {
            if ((a.getAttribute("href") || "").split("/").pop().toLowerCase() === page) a.classList.add("active");
        });
    });
    document.addEventListener("click", function (e) {
        if (e.target.classList.contains("menu-toggle")) document.body.classList.toggle("menu-open");
        else if (e.target.classList.contains("backdrop")) document.body.classList.remove("menu-open");
    });
})();

// Coloured labels for the Stage, Status, Priority and Source columns
(function () {
    var colours = {
        "new": "blue", "contacted": "cyan", "qualified": "violet", "proposal sent": "amber", "negotiation": "pink",
        "won": "green", "lost": "red", "hot": "red", "normal": "blue", "cold": "cyan",
        "paid": "green", "unpaid": "red", "partial": "amber", "cancelled": "red",
        "draft": "", "sent": "blue", "accepted": "green", "rejected": "red",
        "open": "blue", "in progress": "amber", "resolved": "green", "closed": "",
        "high": "red", "medium": "amber", "low": "cyan",
        "delivered": "green", "read": "green", "failed": "red", "pending": "amber",
        "facebook": "blue", "leadad": "violet", "instagram": "pink", "whatsapp": "green", "manual": "", "import": "cyan"
    };
    function paint() {
        document.querySelectorAll("main table").forEach(function (table) {
            if (!table.rows.length) return;
            var wanted = [];
            Array.prototype.forEach.call(table.rows[0].cells, function (th, i) {
                if (/^(stage|status|priority|source)$/i.test(th.textContent.trim())) wanted.push(i);
            });
            Array.prototype.slice.call(table.rows, 1).forEach(function (row) {
                wanted.forEach(function (i) {
                    var cell = row.cells[i];
                    if (!cell || cell.children.length) return;
                    var text = cell.textContent.trim(), key = text.toLowerCase();
                    if (!colours.hasOwnProperty(key)) return;
                    var label = document.createElement("span");
                    label.className = "pill " + colours[key];
                    label.textContent = text;
                    cell.textContent = "";
                    cell.appendChild(label);
                });
            });
        });
    }
    window.addEventListener("load", function () {
        paint();
        if (window.Sys) Sys.WebForms.PageRequestManager.getInstance().add_endRequest(paint);
    });
})();
