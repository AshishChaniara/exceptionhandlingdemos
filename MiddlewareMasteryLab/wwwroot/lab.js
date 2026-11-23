const statusLine = document.querySelector("#status");
const requests = document.querySelector("#requests");
const traceList = document.querySelector("#trace");
const headersPanel = document.querySelector("#headers");
const bodyPanel = document.querySelector("#body");
const buttons = [...document.querySelectorAll("[data-scenario]")];
let results = [];

async function observe(path, options = {}) {
    const response = await fetch(path, { ...options, cache: "no-store" });
    const body = await response.text();
    const id = response.headers.get("X-Pipeline-Trace");
    let trace = [];
    if (id) {
        for (let attempt = 0; attempt < 10; attempt++) {
            const reply = await fetch("/trace/" + encodeURIComponent(id), { cache: "no-store" });
            if (reply.ok) {
                trace = await reply.json();
                break;
            }
            await new Promise(resolve => setTimeout(resolve, 40));
        }
    }
    return { path, status: response.status, headers: [...response.headers.entries()], body, trace };
}

function render(result) {
    statusLine.textContent = `HTTP ${result.status} · ${result.path}`;
    headersPanel.textContent = result.headers.map(([key, value]) => `${key}: ${value}`).join("\n");
    bodyPanel.textContent = result.body;
    traceList.replaceChildren();
    for (const step of result.trace) {
        const row = document.createElement("li");
        const stage = document.createElement("strong");
        stage.textContent = step.stage;
        const time = document.createElement("time");
        time.dateTime = step.at;
        time.textContent = new Date(step.at).toISOString().slice(11, 23) + " UTC";
        row.append(stage, " ", time, document.createElement("br"), step.detail);
        traceList.append(row);
    }
    if (!result.trace.length) {
        const row = document.createElement("li");
        row.textContent = "The completed trace was unavailable.";
        traceList.append(row);
    }
}

function run(scenario) {
    switch (scenario) {
        case "normal": return observe("/test/normal");
        case "terminal": return observe("/test/terminal");
        case "feature":
            return observe("/test/feature", { headers: { "X-Lab-Feature": document.querySelector("#feature-option").checked ? "on" : "off" } });
        case "map": return observe("/branch-demo/example");
        case "maintenance":
            return observe(document.querySelector("#maintenance-option").checked ? "/test/normal?maintenance=1" : "/test/normal");
        case "decorate": {
            const option = document.querySelector("#decorate-option").value;
            if (option === "query") return observe("/test/normal?decorate=1");
            if (option === "header") return observe("/test/normal", { headers: { "X-Lab-Decorate": "on" } });
            return observe("/test/normal");
        }
        case "stream":
            return observe("/test/stream", { method: "POST", headers: { "Content-Type": "text/plain" }, body: document.querySelector("#stream-option").value });
        case "error": return observe("/test/error");
    }
}

for (const button of buttons) {
    button.addEventListener("click", async () => {
        for (const item of buttons) item.disabled = true;
        requests.disabled = true;
        statusLine.textContent = "Running…";
        try {
            const scenario = button.dataset.scenario;
            results = scenario === "rate"
                ? await Promise.all(Array.from({ length: 6 }, () => observe("/test/rate")))
                : [await run(scenario)];
            requests.replaceChildren(...results.map((result, index) =>
                new Option(`Request ${index + 1} · HTTP ${result.status} · ${result.path}`, index)));
            requests.selectedIndex = Math.max(0, results.findIndex(result => result.status === 429));
            requests.disabled = false;
            render(results[requests.selectedIndex]);
        } catch (error) {
            requests.replaceChildren();
            traceList.replaceChildren();
            headersPanel.textContent = "";
            bodyPanel.textContent = "";
            statusLine.textContent = `Request failed. ${error.message}`;
        } finally {
            for (const item of buttons) item.disabled = false;
        }
    });
}
requests.addEventListener("change", () => render(results[requests.selectedIndex]));
