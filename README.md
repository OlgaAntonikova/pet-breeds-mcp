# Pet Breeds MCP

An MCP server in C# that gives Claude read access to a curated, sourced list of dog and cat breeds.

![Claude answers a question about small, short-haired dogs with the filter_breeds tool](docs/images/claude-answer.png)

<sub>A real question, tool call and answer from Claude Code, laid out for this page.</sub>

```
dotnet tool install --global PetBreedsMcp
claude mcp add --scope user pet-breeds -- pet-breeds-mcp
```

Status: version 1.0.0. Claude can find a breed by name, read its card, filter breeds by size, coat and
life expectancy, and compare them. The first version is complete, and the
[check in Claude](#check-in-claude) passed. The whole plan is in [docs/SPEC.md](docs/SPEC.md).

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

## Use it in Claude

Install the server from [NuGet](https://www.nuget.org/packages/PetBreedsMcp). It needs the .NET 10
SDK:

```
dotnet tool install --global PetBreedsMcp
```

To update it, quit the clients first and run `dotnet tool update --global PetBreedsMcp`.

### Claude Code

```
claude mcp add --scope user pet-breeds -- pet-breeds-mcp
```

`claude mcp list` shows whether it is connected, `claude mcp remove pet-breeds` takes it out again.
In a session the prompts are slash commands, such as `/pet-breeds:choose_breed`, and the resources
are offered after `@`, such as `@pet-breeds:breeds://dogs`. Claude Code splits the arguments of a
prompt at spaces, so put several words in quotation marks:

```
/pet-breeds:choose_breed dog "small and short-haired"
/pet-breeds:compare_breeds_report "Pug, Akita"
```

### Claude Desktop

Open Settings > Developer > Edit Config, and add the server to `claude_desktop_config.json`. If the
file has `mcpServers` already, add only the inner entry:

```json
{
  "mcpServers": {
    "pet-breeds": {
      "command": "pet-breeds-mcp"
    }
  }
}
```

If the app does not find the command, give its full path: it is in `.dotnet/tools` in your home
folder. Quit Claude Desktop completely and start it again. On Windows the log of the server is
`%APPDATA%\Claude\logs\mcp-server-pet-breeds.log`.

### From the source

To use your own build, publish a copy for the clients, so that they do not lock the files of the
build:

```
dotnet publish src/PetBreedsMcp -c Release -o artifacts/server
```

The command of the server is then `dotnet` with one argument, the absolute path of
`artifacts/server/PetBreedsMcp.dll`, in quotation marks if it holds a space.

### Check in Claude

Ten questions, each in a new conversation. A question passes when Claude calls the tool, the answer
says what is given here, and every other figure in it equals the file too. A call of `search_breeds`
before another tool is expected. For questions 4 and 8 any tool or none passes: the descriptions of
the tools already say that cats have no size and no life expectancy here.

The owner of the project asked all ten on 2026-12-22 and reported that each passed.

| # | Question | Tool | The answer has to say | Result |
|---|---|---|---|---|
| 1 | Which small, short-haired dogs live longer than 14 years? | `filter_breeds` | Lancashire Heeler, 15.4. The Italian Greyhound is at 14 exactly and does not count | passed |
| 2 | Compare the Beagle and the Dachshund. | `compare_breeds` | Beagle: small, 12.5 years, short coat. Dachshund: medium, 13.2 years, a coat that needs grooming, and not "long-haired" | passed |
| 3 | How long does a Tibetan Mastiff live? | `get_breed` | no data, and no estimate | passed |
| 4 | How long does a Maine Coon live? | any, or none | this data has no life expectancy for cats, and no estimate | passed |
| 5 | How big is a beagel? | `get_breed` | the Beagle is small | passed |
| 6 | What size is a Poodle, and how long does it live? | `get_breed` | it comes in several sizes, which is not missing data; 14 years | passed |
| 7 | Which large, short-haired dogs live 13 years or longer? | `filter_breeds` | Foxhound, 13, and Labrador Retriever, 13.1; one more breed was left out because it has no figure | passed |
| 8 | Which small cats have a short coat? | any, or none | this data has no size for cats. If it gives a number of cats with a short coat, that is 29 | passed |
| 9 | How long does a Pug live, and where does the figure come from? | `get_breed` | 11.6 years, the median in the UK; McMillan et al. 2024, Scientific Reports | passed |
| 10 | How long does a Labradoodle live? | `search_breeds` | this data has no such breed, and no estimate | passed |

## Run by hand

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

The size and the life expectancy of dog breeds, and the list of dog breeds except ten that PetsCare
added, are taken from McMillan et al. 2024, *Longevity of
companion dog breeds: those at risk from early death*, Scientific Reports 14:531,
<https://doi.org/10.1038/s41598-023-50458-w>, licensed under
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Some breeds were renamed, and figures from
fewer than 30 deaths are left out. The cat breeds are those [FIFe](https://fifeweb.org/cats/breeds/)
recognises. The coats come from no publication.

## License

The code is under the [MIT License](LICENSE). It does not cover `data/breeds.json`. What comes from
McMillan et al. 2024 there, which is the size and the life expectancy of dog breeds and the list of
dog breeds except the ten added ones, stays under CC BY 4.0, with the attribution given in
[Data](#data). The list of cat breeds is that of FIFe, for which no licence is stated.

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
