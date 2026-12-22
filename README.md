# Pet Breeds MCP

An MCP server in C# that gives Claude read access to a curated, sourced list of dog and cat breeds.

Status: `PHASE-2`. Claude can find a breed by name, read its card, filter breeds by size, coat and
life expectancy, and compare them. Trying it in Claude comes next. The whole plan is in [docs/SPEC.md](docs/SPEC.md).

| | |
|---|---|
| Tools | `search_breeds`, `get_breed`, `filter_breeds`, `compare_breeds` |
| Resources | `breeds://dogs`, `breeds://cats`, `breeds://sources`, `breeds://breed/{id}` |
| Prompts | `choose_breed`, `compare_breeds_report` |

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

The log goes to stderr, because stdout belongs to the protocol. While a client has the server open,
its files are locked on Windows and a build fails: close the client first.

The server reads its own copy of the breed list. `--data <path>` makes it read another file of the
same form; a relative path is taken from the folder of the program.

## Data

The size and the life expectancy of dog breeds are taken from McMillan et al. 2024, *Longevity of
companion dog breeds: those at risk from early death*, Scientific Reports 14:531,
<https://doi.org/10.1038/s41598-023-50458-w>, licensed under
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Some breeds were renamed, and figures from
fewer than 30 deaths are left out. The cat breeds are those [FIFe](https://fifeweb.org/cats/breeds/)
recognises. The coats come from no publication.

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
| L-8 | A line from the client that is not a valid JSON-RPC message leaves no line in the log, and gets no answer unless its id can be read |
| L-9 | A broken Unicode escape in an argument of a tool or a prompt, or `arguments` that are no object, get the general error of the SDK, which does not name the parameter, and a log line without the request id |
