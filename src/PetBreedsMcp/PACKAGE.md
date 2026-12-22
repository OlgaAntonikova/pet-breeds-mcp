# Pet Breeds MCP

An MCP server that gives Claude and other MCP clients read access to a curated, sourced list of 165
dog breeds and 50 cat breeds. It works offline, and it says "no data" where it has none.

![Claude answers a question about small, short-haired dogs with the server](https://raw.githubusercontent.com/OlgaAntonikova/pet-breeds-mcp/main/docs/images/claude-answer.png)

*A real question, tool call and answer from Claude Code, laid out for this page.*

## Install

Needs the .NET 10 SDK.

```
dotnet tool install --global PetBreedsMcp
claude mcp add --scope user pet-breeds -- pet-breeds-mcp
```

For Claude Desktop, add this to `claude_desktop_config.json` and restart the app:

```json
{
  "mcpServers": {
    "pet-breeds": {
      "command": "pet-breeds-mcp"
    }
  }
}
```

If the app does not find the command, give its full path: it is in `.dotnet/tools` in your home folder.

Then ask: "Which small, short-haired dogs live longer than 14 years?"

## What it offers

| | |
|---|---|
| Tools | `search_breeds`, `get_breed`, `filter_breeds`, `compare_breeds` |
| Resources | `breeds://dogs`, `breeds://cats`, `breeds://sources`, `breeds://breed/{id}` |
| Prompts | `choose_breed`, `compare_breeds_report` |

The limitations, the tests and the source are in the
[repository](https://github.com/OlgaAntonikova/pet-breeds-mcp).

## Data and licenses

The code is under the MIT License, which does not cover the bundled list of breeds. The size and the
life expectancy of dog breeds, and the list of dog breeds except ten that the PetsCare project added,
are taken from McMillan et al. 2024, *Longevity of companion dog breeds: those at risk from early
death*, Scientific Reports 14:531, <https://doi.org/10.1038/s41598-023-50458-w>, licensed under
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Some breeds were renamed, and figures from
fewer than 30 deaths are left out. The list of cat breeds is that of
[FIFe](https://fifeweb.org/cats/breeds/), for which no licence is stated. The coats come from no
publication.

The package contains the libraries `ModelContextProtocol` (Apache-2.0), `Microsoft.Extensions.*` and
`System.*` (MIT).
