const demos = [
  [
    "C# fundamentals",
    "catch",
    "Try and catch",
    "Handle a specific exception close to the operation and return a useful result.",
    "try\n{\n    return new([$\"42 / {divisor} = {42 / divisor}\"]);\n}\ncatch (DivideByZeroException ex)\n{\n    return new([$\"Caught {ex.GetType().Name}\", \"Recovered locally.\"]);\n}",
    "divisor",
    [
      "0",
      "7"
    ]
  ],
  [
    "C# fundamentals",
    "multiple",
    "Multiple catch blocks",
    "A single try block can recover differently from invalid text, numeric overflow, and out-of-range input.",
    "try\n{\n    int count = int.Parse(input);\n    ArgumentOutOfRangeException.ThrowIfNegative(count);\n}\ncatch (FormatException) { /* Invalid number */ }\ncatch (OverflowException) { /* Outside Int32 range */ }\ncatch (ArgumentOutOfRangeException) { /* Negative number */ }",
    "input",
    [
      "abc",
      "999999999999",
      "-1",
      "12"
    ]
  ],
  [
    "C# fundamentals",
    "filter",
    "Exception filters",
    "A catch clause with when runs only when its predicate is true. The next catch handles the other case.",
    "catch (DemoDependencyException ex) when (ex.Retryable)\n{\n    return new([\"The when filter matched.\", \"The caller can try again.\"]);\n}\ncatch (DemoDependencyException)\n{\n    return new([\"The when filter declined.\", \"The following catch handled the failure.\"]);\n}",
    "retryable",
    [
      "true",
      "false"
    ]
  ],
  [
    "C# fundamentals",
    "cleanup",
    "Finally and using",
    "Follow the order of Dispose, catch, and finally when an exception leaves a using scope.",
    "try\n{\n    using var resource = new DemoResource(steps);\n    throw new IOException(\"Simulated read failure.\");\n}\ncatch (IOException) { steps.Add(\"IOException caught.\"); }\nfinally { steps.Add(\"Outer finally executed.\"); }"
  ],
  [
    "C# fundamentals",
    "rethrow",
    "Rethrow and stack traces",
    "Bare throw preserves the origin of the exception. The outer catch checks whether the original method is still in the stack trace.",
    "try\n{\n    ReadRecord();\n}\ncatch (IOException)\n{\n    throw;\n}"
  ],
  [
    "C# fundamentals",
    "wrap",
    "Custom and inner exceptions",
    "Translate a low-level failure into a domain-specific exception while preserving its cause through InnerException.",
    "catch (FormatException ex)\n{\n    throw new SettingsException(\"Settings could not be loaded.\", ex);\n}\n\nsealed class SettingsException(string message, Exception inner)\n    : Exception(message, inner);"
  ],
  [
    "Async and cancellation",
    "async",
    "Catch at await",
    "The async method throws after yielding. The caller observes the fault at await.",
    "try\n{\n    await FailAfterYield();\n}\ncatch (InvalidOperationException)\n{\n    // Handle the fault observed at await.\n}"
  ],
  [
    "Async and cancellation",
    "parallel",
    "Task.WhenAll faults",
    "Await surfaces one exception. The combined task retains all faults in its AggregateException.",
    "Task combined = Task.WhenAll(firstTask, secondTask);\ntry\n{\n    await combined;\n}\ncatch (Exception ex)\n{\n    // Inspect ex and combined.Exception!.InnerExceptions.\n}"
  ],
  [
    "Async and cancellation",
    "cancel",
    "Cooperative cancellation",
    "The demo cancels a linked token. Its catch filter handles local cancellation and lets request-abort cancellation propagate.",
    "using var source = CancellationTokenSource.CreateLinkedTokenSource(requestAborted);\nsource.Cancel();\ntry\n{\n    await Task.Delay(TimeSpan.FromSeconds(1), source.Token);\n}\ncatch (OperationCanceledException) when (source.IsCancellationRequested\n    && !requestAborted.IsCancellationRequested)\n{\n    // Handle cancellation initiated by the demo.\n}"
  ],
  [
    "ASP.NET Core pipeline",
    "order-conflict",
    "Global exception handler",
    "IExceptionHandler maps a domain exception to HTTP 409 with a client-safe Problem Details response.",
    "builder.Services.AddExceptionHandler<OrderExceptionHandler>();\nbuilder.Services.AddProblemDetails();\napp.UseExceptionHandler();\n\n// Inside TryHandleAsync:\nif (exception is not OrderConflictException) return false;\nawait Results.Problem(statusCode: 409, title: \"Order already exists.\")\n    .ExecuteAsync(context);\nreturn true;"
  ],
  [
    "ASP.NET Core pipeline",
    "unexpected",
    "Unexpected errors",
    "When the custom handler declines the exception, the global middleware returns generic HTTP 500 Problem Details. The trace ID helps find the server log.",
    "builder.Services.AddProblemDetails();\napp.UseExceptionHandler();\n\napp.MapGet(\"/demo/unexpected\", IResult () =>\n    throw new InvalidOperationException(\"Simulated unexpected failure.\"));"
  ],
  [
    "ASP.NET Core pipeline",
    "custom-middleware",
    "Custom middleware",
    "A middleware catches a dependency timeout and writes HTTP 504 when the response can still be changed.",
    "try\n{\n    await next(context);\n}\ncatch (TimeoutException ex) when (!context.Response.HasStarted)\n{\n    logger.LogWarning(ex, \"Demo dependency timed out.\");\n    context.Response.Clear();\n    await Results.Problem(title: \"A dependency timed out.\", statusCode: 504)\n        .ExecuteAsync(context);\n}"
  ],
  [
    "ASP.NET Core pipeline",
    "endpoint-filter",
    "Minimal API endpoint filter",
    "A filter around one endpoint can translate a known exception into a response for that endpoint.",
    ".AddEndpointFilter(async (context, next) =>\n{\n    try { return await next(context); }\n    catch (TimeoutException)\n    {\n        return Results.Problem(title: \"The endpoint timed out.\", statusCode: 504);\n    }\n});"
  ],
  [
    "ASP.NET Core pipeline",
    "controller/filter",
    "MVC exception filter",
    "An MVC exception filter scoped to one action turns a FormatException into HTTP 400.",
    "[TypeFilter(typeof(DemoExceptionFilter))]\npublic IActionResult FilterExample() =>\n    throw new FormatException(\"Simulated format error.\");\n\n// Inside OnException:\ncontext.Result = new ObjectResult(problemDetails) { StatusCode = 400 };\ncontext.ExceptionHandled = true;"
  ],
  [
    "ASP.NET Core pipeline",
    "controller/validation",
    "Automatic model validation",
    "The API controller rejects a request with a missing required field before calling its action. The response contains field-level validation errors.",
    "[ApiController]\n[Route(\"demo/controller\")]\npublic sealed class DemoController : ControllerBase\n{\n    [HttpPost(\"validation\")]\n    public IActionResult Validate(CreateOrder input) => Ok(input);\n}\n\npublic sealed record CreateOrder([Required] string? Reference);"
  ],
  [
    "ASP.NET Core pipeline",
    "status",
    "HTTP status code pages",
    "Status code pages fill in an empty HTTP 404 response from an endpoint that returns NotFound.",
    "builder.Services.AddProblemDetails();\napp.UseStatusCodePages();\napp.MapGet(\"/demo/status\", () => Results.NotFound());"
  ],
  [
    "ASP.NET Core pipeline",
    "error-page",
    "Friendly HTML error page",
    "UseExceptionHandler runs an alternate pipeline that sends a user-facing HTML page with HTTP 500.",
    "branch.UseExceptionHandler(error => error.Run(async context =>\n{\n    context.Response.ContentType = \"text/html; charset=utf-8\";\n    await context.Response.WriteAsync(errorPageHtml);\n}));"
  ],
  [
    "ASP.NET Core pipeline",
    "developer",
    "Developer exception page",
    "In Development, the diagnostics middleware shows the exception and stack trace. Open the page to view the HTML version.",
    "if (app.Environment.IsDevelopment())\n{\n    branch.UseDeveloperExceptionPage();\n    branch.Run(_ => throw new InvalidOperationException(\n        \"Developer-only diagnostic example.\"));\n}"
  ]
];

const byId = id => document.getElementById(id);
const catalog = byId("catalog");
const scenario = byId("scenario");
const status = byId("status");
const output = byId("output");
const contentType = byId("contentType");
const run = byId("run");
const openPage = byId("openPage");
let current;
let pending;

function requestPath() {
    const [, route, , , , parameter] = current;
    const query = parameter ? "?" + new URLSearchParams([[parameter, scenario.value]]) : "";
    return "/demo/" + route + query;
}

function method() {
    return current[1] === "controller/validation" ? "POST" : "GET";
}

function resetResponse() {
    pending?.abort();
    pending = undefined;
    status.textContent = "Ready";
    status.dataset.error = "false";
    contentType.textContent = "";
    output.textContent = "Run the demo to inspect its response.";
    run.disabled = false;
    byId("request").textContent = method() + " " + requestPath() + (method() === "POST" ? "  {}" : "");
    openPage.href = requestPath();
}

function selectDemo(demo, button) {
    current = demo;
    const [category, route, title, description, snippet, parameter, options] = demo;
    catalog.querySelector("[aria-current]")?.removeAttribute("aria-current");
    button.setAttribute("aria-current", "true");
    byId("category").textContent = category;
    byId("lessonTitle").textContent = title;
    byId("description").textContent = description;
    byId("snippet").textContent = snippet;
    byId("inputArea").hidden = !parameter;
    byId("inputLabel").textContent = parameter === "retryable" ? "Retryable failure" :
        parameter === "divisor" ? "Divisor" : "Input value";
    scenario.replaceChildren(...(options ?? []).map(value => new Option(value, value)));
    openPage.hidden = route !== "developer" && route !== "error-page";
    resetResponse();
}

let group;
for (const demo of demos) {
    if (group !== demo[0]) {
        group = demo[0];
        const heading = document.createElement("h2");
        heading.textContent = group;
        catalog.append(heading);
    }
    const button = document.createElement("button");
    button.type = "button";
    button.textContent = demo[2];
    button.addEventListener("click", () => selectDemo(demo, button));
    catalog.append(button);
    if (!current) selectDemo(demo, button);
}

scenario.addEventListener("change", resetResponse);
byId("runForm").addEventListener("submit", async event => {
    event.preventDefault();
    resetResponse();
    const controller = new AbortController();
    pending = controller;
    run.disabled = true;
    status.textContent = "Running…";
    output.textContent = "";

    const requestMethod = method();
    const headers = { Accept: current[1] === "developer" ? "text/plain" : "application/json" };
    if (requestMethod === "POST") headers["Content-Type"] = "application/json";

    try {
        const response = await fetch(requestPath(), {
            method: requestMethod, headers, signal: controller.signal,
            body: requestMethod === "POST" ? "{}" : undefined
        });
        const body = await response.text();
        if (pending !== controller) return;
        const type = response.headers.get("content-type") ?? "";
        status.textContent = [response.status, response.statusText].filter(Boolean).join(" ");
        status.dataset.error = String(!response.ok);
        contentType.textContent = type;
        output.textContent = type.includes("json") && body
            ? JSON.stringify(JSON.parse(body), null, 2)
            : body || "(Empty response body)";
    } catch (error) {
        if (pending !== controller) return;
        status.textContent = "Request failed";
        status.dataset.error = "true";
        output.textContent = error.message;
    } finally {
        if (pending === controller) run.disabled = false;
    }
});
