# Pet Breeds MCP

An MCP server in C# that gives Claude read access to a curated, sourced list of dog and cat breeds.

Status: `PHASE-0`. The server starts and tells a client its name; it has no tools yet. What it will
do is in [docs/SPEC.md](docs/SPEC.md).

## Build and test

Needs the .NET SDK 10.0.4xx, 10.0.404 or newer.

```
dotnet build
dotnet test --no-build
```

`dotnet format --verify-no-changes` has to pass as well.

## Run

A client starts the server itself and talks to it over the standard streams. To look at it by hand,
use the MCP Inspector (needs Node.js), after a build and from the root of the repository:

```
npx @modelcontextprotocol/inspector dotnet src/PetBreedsMcp/bin/Debug/net10.0/PetBreedsMcp.dll
```

The log goes to stderr, because stdout belongs to the protocol.

## Known limitations

| ID | Limitation |
|---|---|
| L-1 | Life expectancies are medians of UK dogs and may differ elsewhere |
| L-2 | Coats come from no publication, and `long` covers every coat that needs grooming |
| L-3 | No size and no life expectancy for cats |
| L-4 | 21 dog breeds have no life expectancy |
| L-5 | Names are English only |
| L-6 | The bundled list is a copy and does not follow PetsCare by itself |
| L-7 | The server cannot force the model to repeat a figure or a source faithfully |
| L-8 | A line from the client that is not JSON is dropped without an answer and without a line in the log |
