# Airports AI

Ask questions about the world's airports in plain English, such as "airports in Finland",
"airports within 50 miles of me" or "the most northerly airport in the world", and get an
answer with a grid of results.

**Status: under construction.** The server currently returns a holding message.

## Planned shape

- **Front end:** Blazor WebAssembly chat page on GitHub Pages.
- **Back end:** one ASP.NET Core app on Render (free tier), with three roles:
  - `POST /ask`: the host. Runs the agent loop between the model and the tools.
  - `/mcp`: the MCP server. Offers the airport tools to any AI host.
  - `GET /airports...`: a plain REST API over the same airport logic.
- **Model:** Gemini free tier.

## Run locally

```powershell
dotnet run --project src/AirportsAi.Server
```

Or with Docker:

```powershell
docker build -t airports-ai .
```

```powershell
docker run --rm -p 8080:8080 airports-ai
```

Then open http://localhost:8080 and http://localhost:8080/health.
