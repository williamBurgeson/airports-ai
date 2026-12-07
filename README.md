# Airports AI

Ask questions about the world's airports in plain English, such as "airports in Finland",
"airports within 50 miles of me" or "the most northerly airport in the world", and get an
answer with a grid of results.

**Status:** the back end is live (REST API, MCP server and the AI host behind `POST /api/ask`),
and two apps, one in native XAML and one in Blazor, ask it questions on Windows and Android.

## Try it

- **In the browser:** [williamburgeson.github.io/airports-ai](https://williamburgeson.github.io/airports-ai/),
  the Blazor UI running in WebAssembly. Nothing to install.
- **The apps:** Windows and Android downloads on the
  [Releases page](https://github.com/williamBurgeson/airports-ai/releases). They are unsigned
  demo builds: Windows SmartScreen asks you to confirm ("More info", then "Run anyway"), and
  Android needs installing apps from unknown sources allowed.
- **The API:** [Swagger UI](https://airports-ai.onrender.com/swagger) or
  [Scalar](https://airports-ai.onrender.com/scalar). Get a token from `POST /api/demo/token`,
  then try `POST /api/ask` or the airport searches.
- **The MCP server:** connect any MCP client to `https://airports-ai.onrender.com/mcp`, as
  described under [MCP server](#mcp-server).

The API runs on a free tier that sleeps when idle, so the first request can take up to a minute,
and the AI has a small free daily allowance shared by everyone.

## Shape

- **Front end:** two .NET MAUI apps for Windows and Android, one with a native XAML UI and one
  with a Blazor UI, sharing everything beneath the UI, and the same Blazor UI in the browser on
  GitHub Pages. See [The apps](#the-apps).
- **Back end:** one ASP.NET Core app on Render (free tier), with three roles:
  - `POST /api/ask`: the AI host. Runs the loop between the model and the MCP tools.
    `POST /api/ask/stream` does the same and sends each step as it happens.
  - `/mcp`: the MCP server. Offers the airport tools to any AI host.
  - `GET /api/...`: a plain REST API, the only part that reads the airport data.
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
| `AirportsAi.Contracts` | nothing; the wire types the API and its clients share |
| `AirportsAi.Client` | Contracts only; the app's API client and logic, shared by its UIs |
| `AirportsAi.Presentation` | Application, Contracts, Domain |
| `AirportsAi.Api` | all of the above; the ASP.NET Core app that is deployed |

`AirportsAi.Contracts` holds the request, response and event types a client needs, starting with
signing in and asking questions. The app references it rather than copying the types. Changes to
it are additive only (new types, new optional fields), because an installed app keeps the
contracts it was built with.

Each project has a test project under `test/`, apart from Contracts, whose types are exercised by
the API's tests and the client's. Package versions are managed centrally in
`Directory.Packages.props`.

## Data

- **Source:** airports, territories and continents from three JSON files, embedded in
  `AirportsAi.Infrastructure`.
- **Store:** EF Core on an in-memory SQLite database. At startup the schema is built from the
  model with `EnsureCreated()` and filled from the JSON, so bad data stops the app before it
  serves a request. Nothing is written to disk; the data is rebuilt on every start.
- **No migrations yet.** Migrations change a database that already holds data; this one is new
  on every start. They come with a persistent database, generated for its provider.
- **Read repositories** return DTOs. Filtering, sorting and paging run in the database, so only
  the requested page is loaded. Searches by distance narrow the airports to a box around the
  centre in the database, then work out exact distances in memory on what is left.
- **Name searches** ignore case and accents, using search columns filled when the data is loaded.
- **Seeing the SQL:** off by default.
  - In the app, set the log level of `Microsoft.EntityFrameworkCore.Database.Command` to
    `Information`, in `appsettings` or as the environment variable
    `Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command`. Startup then logs the
    seeding inserts too.
  - In the repository tests, set the environment variable `AIRPORTSAI_LOG_SQL` to `true`; each
    test's SQL appears in its own output.
- **Known data quirk:** 14 airport codes are shared by two different airports in the source
  data, so looking up a code can return two airports.

## Queries

- **One MediatR query per read operation**, in `AirportsAi.Application/Queries`, each with its
  handler and a FluentValidation validator.
- **Validation runs before every handler**, as a MediatR pipeline behaviour. A request that fails
  never reaches the repository.
- **Handlers return FluentResults `Result<T>`** rather than throwing for expected failures,
  such as a `ValidationError` listing each problem against its property.
- **Looking up an unknown code is not an error.** It succeeds with an empty list (airports) or
  null (territories, continents); each caller decides what absence means, for example a 404 from
  the REST API. `NotFoundError` is kept for cases where something must exist.
- **MediatR licence:** MediatR 15 needs a licence key (the community licence is free). Put it in
  user secrets as `MediatR:LicenseKey`, or in the environment variable `MediatR__LicenseKey` or
  `MEDIATR_LICENSE_KEY`. Without one it still runs, but logs a licence warning.

## REST API

Controllers in `AirportsAi.Presentation`, each sending a query through MediatR. The OpenAPI
document is at `/openapi/v1.json`, with two browsable references reading it: Swagger UI at
`/swagger` and Scalar at `/scalar`.

| Route | Returns |
|---|---|
| `GET /api/airports` | Airports matching `code`, `territory`, `continent`, a box (`minLat`, `maxLat`, `minLon`, `maxLon`) and `name` |
| `GET /api/airports/near?lat=&lon=` | Airports nearest the point first, optionally within `radius` in `unit` (`kilometres`, `miles`, `nauticalMiles`) |
| `GET /api/airports/{code}` | The airports with the code, or 404 |
| `GET /api/territories` | Territories matching `code`, `continent`, `parent` and `name` |
| `GET /api/territories/{code}` | The territory, or 404 |
| `GET /api/continents` | All continents |
| `GET /api/continents/intersecting?minLat=&maxLat=&minLon=&maxLon=` | Continents overlapping the box |
| `GET /api/continents/{code}` | The continent, or 404 |

- **Lists repeat the parameter:** `?territory=FI&territory=SE`.
- **Sorting:** `sort=territoryName,-name`; a minus sign sorts descending.
- **Paging:** `pageIndex` (from 0) and `pageSize` (1 to 500, default 50). Paged responses include
  `totalCount`, `pageNumber` and `totalPages`.
- **Errors** are ProblemDetails. A 400 lists each problem against the query parameter it concerns,
  for example `territory[1]`.

## MCP server

At `/mcp`, using the official C# SDK over streamable HTTP. It needs a bearer token issued for the
MCP server (audience `mcp`). Each tool calls the REST API over HTTP, as an MCP server in front of an
existing API would, with a token made by exchanging the caller's: the same user and role, so an AI
assistant can never see or do more than its user could.

| Tool | For |
|---|---|
| `find_territories` | Codes for countries and territories by name, continent or parent territory |
| `search_airports` | Airports by territory, continent, name or city, or a box, with sorting and paging |
| `airports_near` | Airports nearest a point, optionally within a radius, with distances |
| `extreme_airports` | The most northerly, southerly, easterly or westerly airports |
| `get_airport` | An airport by its three-letter code |
| `list_continents` | The continent codes the other tools take |

All the tools are read-only. A request the API rejects comes back as a tool error the assistant
can read, for example a territory code with three letters.

### Trying the live MCP server

The only thing to install is [Node.js](https://nodejs.org), on your own computer: the Inspector
runs there and connects out to the server. The server itself needs nothing extra. Its address is
`https://airports-ai.onrender.com/mcp`.

1. **Wake the server and get a token.** Open
   [airports-ai.onrender.com/swagger](https://airports-ai.onrender.com/swagger). It runs on a free
   tier that sleeps when idle, so the first page can take up to a minute. Call
   `POST /api/demo/token` with `{ "user": "alice", "audience": "mcp" }` and copy the `accessToken`.
   The `mcp` audience matters: a token for the REST API is refused by the MCP server. Tokens last
   an hour.
2. **Connect the MCP Inspector**, the MCP equivalent of Swagger UI:
   1. Run `npx @modelcontextprotocol/inspector`. It opens in the browser with some example servers.
   2. **Clone** the `example-server-default` card, which already uses Streamable HTTP, then **Edit**
      it: name it `airports-ai` and set the URL to `https://airports-ai.onrender.com/mcp`.
   3. In the card's **Settings**, add the header `Authorization` with the value `Bearer <token>`.
   4. Turn the card's switch on. It shows **Connected**, with the server name `airports-ai`.
3. **Call the tools.** Open **Tools** in the top bar, pick a tool, fill in its form and run it:
   - `extreme_airports` with direction `north` gives Alert (YLT), in Canada;
   - `airports_near` with point `51.5`, `-0.13`, radius `50` and unit `miles` lists London's airports;
   - `search_airports` with territory `FIN` gives a tool error saying codes have two letters, the
     message an AI would read and correct.

   The **Protocol** and **Network** tabs show the raw MCP messages.
4. **Or chat with an AI that uses the tools**, if you have [Claude Code](https://claude.com/claude-code):
   `claude mcp add --transport http airports-ai https://airports-ai.onrender.com/mcp --header "Authorization: Bearer <token>"`,
   then start a new Claude Code session in the same folder and ask, for example, "what's the most
   northerly airport in Finland?". When the token expires, `claude mcp remove airports-ai` and add
   it again with a new one.

If the Inspector reports 401, the token has expired or was pasted with a second `Bearer`. If it
cannot connect at all, the server may still be waking: open the Swagger page again and retry.

Running the app locally instead, the server is `http://localhost:59940/mcp`.

Clients that only support the full MCP OAuth sign-in, rather than a token or header, cannot connect
yet: the demo token issuer is not a full OAuth server.

## Asking in plain English: `POST /api/ask`

The app's own AI host. It needs a token like the rest of the API.

```json
{ "question": "Which airports are within 30 miles of me?", "location": { "latitude": 51.5, "longitude": -0.13 } }
```

1. The host exchanges the user's token for one issued for the MCP server, connects to it as the
   user, and lists the tools.
2. It sends the model (Gemini) the question, short instructions, the user's location if given, and
   the tools' descriptions and schemas. The model never sees the token.
3. The model asks for tool calls; the host runs them on the MCP server, which calls the REST API,
   and sends the results back. This repeats, up to five rounds, until the model answers.
4. The response holds the model's short answer and every tool call with the data it returned, so
   a page can show the full results as a table. The answer is light Markdown (bold, italics and
   short lists, never headings or tables), which the app renders natively:

```json
{ "answer": "There are 15 within 30 miles; the nearest is London City.",
  "toolCalls": [ { "tool": "airports_near", "arguments": { ... }, "isError": false, "result": { "items": [ ... ] } } ] }
```

**Watching it happen: `POST /api/ask/stream`.** The same question, answered as server-sent events,
so a page can show what is going on instead of a spinner:

| Event | When | Data |
|---|---|---|
| `askingModel` | a try at calling the model starts | `{ "attempt": 1, "attempts": 5 }` |
| `retryingModel` | a try failed; another follows after a pause | `{ "attempt": 1, "attempts": 5, "pauseSeconds": 1.4, "reason": "..." }` |
| `callingTool` | the model has asked for a tool | `{ "tool": "airports_near", "arguments": { ... } }` |
| `toolResult` | the tool has answered | one entry of `toolCalls`, as above |
| `answer` | last, when all went well | the same as `POST /api/ask` returns |
| `failed` | last, when the AI could not answer | problem details, as `POST /api/ask`'s 503 |

The last event is not called `error`, because browsers' `EventSource` keeps that name for its own
connection errors. Since `EventSource` only sends GETs, a page reads this POST with `fetch`.
A streamed question may take 3 minutes in all (`Ask:StreamDeadlineSeconds`), against 90 seconds for
`POST /api/ask`: someone who can see each step and retry can wait longer, and give up when they
like. The model client is shared by every request, so it reports its tries and retries through
`IAiProgress`, which finds the streamed request they belong to.

**Keeping the free AI allowance safe.** Each question takes two to four calls to the model, from
Gemini's free daily allowance, so:

- each client address may ask 5 questions a minute (`Ask:QuestionsPerMinute`), with 429 past
  that. The limit is per address, not per user, because every visitor can sign in as the same demo
  user. Behind Render's proxy the address comes from `X-Forwarded-For`;
- each client address may ask 90 questions a day (`Ask:QuestionsPerDay`), counted from its first
  question. That is about 60% of the day's AI allowance, so no one visitor can use all of it;
- two models share the work: Gemini 3.5 Flash-Lite (`Gemini:Model`) answers, and when it is over
  a limit, the call goes to Gemini 3.1 Flash-Lite (`Gemini:FallbackModel`), which has free-tier
  limits of its own. That makes about 1,000 calls a day and 30 a minute instead of 500 and 15,
  with answers from the newer model whenever it can take them;
- the app stops calling a model after 450 calls a day (`Ai:DailyCallBudget`, for each model),
  below the free limit of 500, and answers 503 with a plain message once both are spent. Days run
  midnight to midnight Pacific time, as Google's free-tier days do;
- when Google refuses a call for going over a limit, it says how long to wait. The main model
  hands such a call straight to the fallback rather than waiting; the fallback waits out a short
  wait, as for the per-minute limit, and tries again. A daily limit is never waited out: the app
  stops calling that model for the rest of the day, even if its own count, which starts again
  after a restart, thought there were calls left. After a restart, the first call to a model whose
  day is over costs one quick refusal, then the app remembers again;
- a busy model is tried 5 times in all (`Gemini:RetryAttempts`), pausing about 1, 2, 4 and 8
  seconds, each with up to a second added at random: Google's own defaults. Google's client would
  do the same retrying itself, but out of sight and with no timeout, so its retries are turned off
  and the app does them, logging each one. Each try counts against the daily budget;
- each try may take 30 seconds (`Gemini:TimeoutSeconds`); Google's client has no timeout of its own;
- a whole question may take 90 seconds, tool calls and retries included (`Ask:DeadlineSeconds`).
  After that the answer is 503, so nobody is left waiting on a busy model. Raise it locally to step
  through a question in the debugger;
- a busy or refusing model also gives a 503 with the reason, never a raw error;
- without `GEMINI_API_KEY` the app still runs, and `/api/ask` says the AI is not configured.

These counts are held in memory, so they start again whenever the app restarts, including each
time Render's free tier wakes it from sleep after 15 quiet minutes. An active visitor keeps the app
awake, so their counts hold while they use it. Keeping counts across restarts would need an
outside store such as Redis, which is more than a demo needs. Google's own free-tier quota is the
final limit: past it, Gemini refuses and `/api/ask` answers 503. With no card on the account,
nothing can be billed.

The model sits behind `IChatClient` (Microsoft.Extensions.AI), registered in the Infrastructure
layer. Switching to Claude or another provider changes that one registration.

**Testing without spending quota.** The tests replace the model with a scripted fake. The real
tool-calling loop, MCP server and REST API all run around it, so the tests prove the whole chain
without calling Gemini.

## Permissions

Every `/api` endpoint except the token endpoint needs a JWT; without one the API answers 401.

- **Issuing:** `POST /api/demo/token` with `{ "user": "alice" }` or `{ "user": "bob" }` returns a
  token signed with HMAC-SHA256, valid for an hour. It stands in for an identity provider and
  authenticates nobody.
  - Alice is a `booker`; Bob is a `viewer`. Both can read everything.
  - The role travels in the token's `role` claim, ready for the write side: booking a charter
    flight will need `[Authorize(Roles = "booker")]`, so Bob, or an AI acting for him, gets a 403.
  - `GET /api/demo/me` shows who a token belongs to. `GET /api/demo/booker-check` is protected
    as booking will be: Alice gets 200, Bob 403. It goes when booking arrives.
  - Tokens are for one audience: `api` (the default: the REST API and `/api/ask`) or `mcp` (the
    MCP server), chosen with `"audience"` in the request. Each service refuses the other's tokens.
- **Checking:** standard ASP.NET Core JWT bearer authentication: signature, issuer, audience and
  expiry. The signing key comes from `appsettings.Development.json` locally and from the
  environment variable `DemoAuth__SigningKey` on the server; the app refuses to start without one.
- **Where it lives:** in the API layer only, as attributes on the controllers. The application
  handlers never see a user.
- **On-behalf-of token exchange, never passthrough.** A service calling another never forwards
  the token it was given. It exchanges it (OAuth token exchange, RFC 8693) for a short-lived token
  issued for the next service, carrying the same user and role, with itself recorded in the `act`
  claim:

  ```
  user ──api token──▶ /api/ask ──exchange──▶ mcp token ──▶ /mcp ──exchange──▶ api token ──▶ REST API
                       act: airports-ai-host                    act: airports-ai-mcp-server (and the host inside it)
  ```

  So a leaked token works only at the one service it was issued for, and the API can tell a
  call made through the AI from one made by the user directly. Here the demo issuer does the
  exchange in the same app; with a real identity provider it would be a call to its token
  endpoint, with each service proving who it is. Tokens never go to the model.

## The apps

Two apps ask the same questions in two UI technologies, over one shared library. They have the
same features: anything added to one is added to the other, and where something cannot be done
in one of them, this section says so.

```
AirportsAi.App.Maui (XAML)          AirportsAi.App.Hybrid (MAUI + BlazorWebView)
          \                                    |
           \                       AirportsAi.App.Components (Razor, MudBlazor)
            \                                 /
             AirportsAi.Client (API client, view models, Markdown)
                          |
             AirportsAi.Contracts (the API's wire types)
```

| XAML (`AirportsAi.App.Maui`) | Blazor (`AirportsAi.App.Hybrid`) |
|---|---|
| ![The XAML app answering](docs/images/app-xaml-windows.png) | ![The Blazor app answering](docs/images/app-blazor-windows.png) |

- **`AirportsAi.Client`** holds everything that is not drawing, so both apps share it and its
  tests run without a device:
  - the API client: signing in for a demo token, and the ask stream read as typed events;
  - `ChatViewModel` (CommunityToolkit.Mvvm): the messages, a live status while each answer comes
    ("The AI is busy. Trying again in 2 s…", "Searching airports…"), stopping, and plain messages
    for refusals (sign in again, slow down, unreachable);
  - answers' Markdown read into a small document model, which each UI draws natively: spans in
    XAML, elements in Blazor. HTML in an answer is shown as text, and only web links are kept;
  - the airports in each answer's tool data, read out as cards with their distances.
- **The XAML app** binds pages to the view models: a Shell with a flyout menu, the chat page,
  and a Markdown view built from labels and spans.
- **The Blazor UI** is a Razor class library with MudBlazor, hosted twice: by the MAUI Blazor
  Hybrid app, and by a Blazor WebAssembly app (`AirportsAi.App.Web`) in the browser. The web app
  is the same UI with the same features, so it needs no work of its own beyond its host.
- The MAUI apps keep the demo token in the device's secure storage, signed in as Alice for now;
  the web app keeps it for as long as the page is open.
- **Hosting the web app:** a GitHub Actions workflow (`.github/workflows/web-app.yml`) runs the
  tests and publishes the web app to GitHub Pages on every push to `main`, as Render deploys the
  API. The API allows browsers to call it from that address only (`Cors:AllowedOrigins`), and
  the client asks the browser to hand over the answer's events as they arrive.
- **Look:** the green, header bar and side menu of the earlier
  [charter-flights-react](https://github.com/williamBurgeson/charter-flights-react) app, as a
  Material 3 palette from its green.
- **Contracts:** the app uses the API's own request, response and event types from
  `AirportsAi.Contracts`. Changes to them stay additive, and the client skips stream events it
  does not know, so an installed app keeps working as the API grows.

To run an app, open the solution in Visual Studio with the .NET MAUI workload, choose
`AirportsAi.App.Maui` or `AirportsAi.App.Hybrid`, and the **Windows Machine** target or an
Android emulator. The apps use the live API on Render; the first question after it has slept
takes up to a minute.

Without the MAUI workload, build and test everything else through the solution filter:

```powershell
dotnet test AirportsAi.Server.slnf
```

## Build order

Built from the back:

1. Airport logic and its tests.
2. REST API.
3. Demo token issuer and permissions.
4. MCP server, calling the REST API.
5. `/api/ask` host with Gemini.
6. Shared client library: API client, view models and Markdown, with tests.
7. The two apps: native XAML, and Blazor (MudBlazor) in a MAUI Hybrid host.
8. The web app on GitHub Pages, built, tested and deployed by GitHub Actions.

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
