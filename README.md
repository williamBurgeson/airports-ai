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
  - `GET /airports...`: a plain REST API, the only part that reads the airport data.
- **Model:** Gemini free tier.

The MCP server calls the REST API over HTTP, as it would call an existing API in a real
product.

## Solution structure

Onion architecture. Each layer is its own project, and the architecture tests check which
layers may reference which.

| Project | Depends on |
|---|---|
| `AirportsAi.Domain` | nothing |
| `AirportsAi.Application` | Domain |
| `AirportsAi.Infrastructure` | Application, Domain |
| `AirportsAi.Presentation` | Application, Domain |
| `AirportsAi.Api` | all of the above; the ASP.NET Core app that is deployed |

Each project has a test project under `test/`. Package versions are managed centrally in
`Directory.Packages.props`.

## Permissions (planned)

The REST API is the only place permissions are decided. The MCP server acts on the user's
behalf, so the AI can never see more than the user could.

- **Validation** uses standard ASP.NET Core JWT bearer authentication on the REST API.
- **Issuing** uses a demo issuer, `POST /demo/token`, standing in for an SSO provider. It
  authenticates nobody. The chat page has a "sign in as" dropdown, for example:
  - Alice: sees all airports;
  - Bob: Europe only;
  - Anonymous: no token, so the API refuses.
- **No token passthrough.** In production the MCP server would exchange the token it was
  given for one issued for the API (OAuth token exchange), rather than forwarding the user's
  own token. Tokens never go to the model.

## Build order

Built from the back:

1. Airport logic and its tests.
2. REST API.
3. MCP server, calling the REST API.
4. `/ask` host with Gemini.
5. Demo token issuer and permissions.
6. Blazor chat page on GitHub Pages.
7. CI/CD.

## Run locally

```powershell
dotnet run --project src/AirportsAi.Api
```

Or with Docker:

```powershell
docker build -t airports-ai .
```

```powershell
docker run --rm -p 8080:8080 airports-ai
```

Then open http://localhost:8080 and http://localhost:8080/health.
