# Exception Lab

An interactive .NET 10 lab with 18 runnable examples across two projects. All demos run locally and use the .NET and ASP.NET Core shared frameworks.

| Project | Contents |
| --- | --- |
| ExceptionLab.CSharp | C# exception and task-handling examples, independent of ASP.NET Core |
| ExceptionLab.Web | ASP.NET Core endpoints, exception handlers, and the browser UI |

## Run locally

Install the .NET 10 SDK, then run this command from the solution directory.

```powershell
dotnet run --project ExceptionLab.Web
```

Open [Exception Lab](http://localhost:5265). Select a demo in the sidebar, choose an input where available, and click **Run demo**. The panels show the relevant C# excerpt and the actual HTTP status, content type, and response body. The HTML error page and developer exception page can also be opened in a separate tab.

## Coverage

| Area | Examples |
| --- | --- |
| C# fundamentals | Typed catch, multiple catch blocks, exception filters, finally and using, stack-preserving rethrow, custom and inner exceptions |
| Async and cancellation | Catch at await, multiple faults with Task.WhenAll, linked-token cancellation |
| ASP.NET Core | IExceptionHandler, unexpected errors with Problem Details and trace IDs, custom middleware, Minimal API endpoint filters, MVC exception filters |
| HTTP and diagnostics | Automatic model validation, status code pages, friendly HTML errors, Development-only developer exception page |

Handled C# examples return HTTP 200 with a timeline of what happened. Web-layer examples show how errors become 400, 404, 409, 500, or 504 responses. Automatic validation and status code pages illustrate how ASP.NET Core can produce error responses without an exception.

## Check Production behavior

Stop the Development process, then run the following in PowerShell.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Production'
dotnet run --project ExceptionLab.Web --no-launch-profile --urls http://localhost:5265
```

The developer exception page returns 404. The unexpected-error example still returns generic Problem Details with a trace ID. The server logs retain the simulated exception for diagnostics.

[Microsoft Learn: Handle errors in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0)

## Additional mastery labs

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). From this repository root:

```bash
dotnet build ExceptionLab.slnx
dotnet run --project EFCoreMasteryLab --urls http://localhost:5271
```

In a second terminal:

```bash
dotnet run --project MiddlewareMasteryLab --urls http://localhost:5272
```

Open the respective local addresses in your browser. Both apps serve Bootstrap 5 locally. See the project guides for the folder layouts and walkthroughs.

- [EF Core Mastery Lab](EFCoreMasteryLab/README.md)
- [Middleware Mastery Lab](MiddlewareMasteryLab/README.md)
