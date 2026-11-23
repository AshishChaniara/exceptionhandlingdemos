# Middleware Mastery Lab

An ASP.NET Core Razor Pages teaching app targeting .NET 10. From the repository root, run:

```bash
dotnet run --project MiddlewareMasteryLab --urls http://localhost:5272
```

Open http://localhost:5272 and run a request from the test bench. The inspector displays the HTTP status, headers, body, and timestamped trace. Use the request selector to compare individual results after a rate-limit burst. The app retains up to 256 completed traces in memory.

- Run a normal request to see the inbound and outbound order, security headers, and the shared scoped identity used by convention-based and factory-based middleware.
- Compare the terminal `Run`, path-based `Map`, and query-based `MapWhen` branches with `UseWhen`, which resumes the main pipeline.
- Turn the feature flag on or off to see the scoped `IMiddleware` allow or reject a request.
- Send a small body to see the request rewound for the endpoint and the response stream wrapped with a footer.
- Trigger the error endpoint to see the global handler return an HTML diagnostic page with the trace ID.
- Fire a burst to see the three-request, ten-second fixed window return HTTP 429. Wait for the next window to repeat.

`X-Pipeline-Trace` correlates the response with its stored trace. `X-Execution-Time-Ms` is available when response headers begin. The outbound trace captures elapsed time after `await next()`, including any work done after headers were sent.

```text
MiddlewareMasteryLab/
├── MiddlewareMasteryLab.csproj
├── Program.cs
├── Pages/Index.cshtml
├── Pipeline/
│   ├── BodyInspectionMiddleware.cs
│   ├── DiagnosticError.html
│   ├── DiagnosticExceptionMiddleware.cs
│   ├── FeatureFlagMiddleware.cs
│   ├── PipelineExtensions.cs
│   ├── RequestAnalyticsMiddleware.cs
│   └── TraceStore.cs
└── wwwroot/
    ├── bootstrap.LICENSE.txt
    ├── bootstrap.min.css
    ├── lab.css
    └── lab.js
```
