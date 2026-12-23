# Pet Breeds MCP - Specification

The single source of truth for this project. It is built under the dev-factory process: every
referenceable item carries an identifier (`RULE-*`, `INV-n`, `PHASE-n`, `L-n`, `Q-n`) and is cited
by it, never by position.

Status: accepted by the owner on 2026-12-22.

---

# Part A - What we build

## A1. The product

A small MCP server in C# that gives Claude (Claude Desktop, Claude Code) read access to a curated,
sourced list of dog and cat breeds. A person asks in plain words, "which small short-haired dogs
live longer than 14 years?" or "compare the Beagle and the Dachshund". Claude calls the server's
tools, takes every figure from the data and names its source.

The data comes from PetsCare, a separate private project of the owner. The server computes nothing
on PetsCare's behalf: life stages and care schedules stay there, because a second copy of those
rules in C# would drift from the first.

It is also a portfolio piece: "built an MCP server in C# exposing a curated, sourced dataset to
Claude via tools".

## A2. The worst failure mode

**A figure or a source that the data does not support, presented as a fact.** An invented life
expectancy, or a real one credited to the wrong source, looks exactly like a correct answer.
`RULE-DATA-ONLY` and `RULE-SOURCED` exist for this.

## A3. Scope

In v1: search by name, one breed, filtering, comparison, the lists and their sources as resources,
two prompts for common questions.

The server follows the structure that Anthropic's course "Introduction to Model Context Protocol"
teaches, as far as its public descriptions show it: tools (the model decides), resources, fixed and
templated (the application decides), prompts (the person decides), and the MCP Inspector for
checking by hand (owner's decision of 2026-12-22, `D-002`). The course uses Python; the set-up in C#
follows the C# part of the official guide,
<https://modelcontextprotocol.io/docs/develop/build-server>.

Not in v1: calculations (life stages, care plans), writing, network access, an HTTP transport,
Serbian names (`Q-3`), a random breed (`Q-2`), a cache, reloading the file while running.

## A4. The data

One JSON file with exactly two lists, `dogs` and `cats`. The list the owner accepted in PetsCare on
2026-12-22 holds 165 dogs and 50 cats
(SHA-256 `7518e01d0a78eafe517828194b3ae87288e7d8934b7974015951bf8b0c5329e0`).

| Field | Dogs | Cats | Values |
|---|---|---|---|
| `id` | yes | yes | `dog-` or `cat-`, then lower-case letters, digits and single hyphens |
| `name` | yes | yes | English, not empty, no space at either end; may hold accents (Šarplaninac) |
| `size` | yes | no | `small`, `medium`, `large`, or `null` |
| `lifeExpectancyYears` | yes | no | a number from 4 to 20, or `null` |
| `coat` | yes | yes | `short` or `long` |

What the values mean. Each of these is easy to misread, so each is stated in the tool descriptions
and in the results:

- **`coat: "long"` does not mean long hair.** It stands for every coat that has to be brushed,
  clipped or stripped: also a curly, a wiry or a thick double coat, and a breed of which only one
  variety has such a coat. The Dachshund is `long` for that reason. `short` is every other coat.
- **`size: null`** means the breed comes in several sizes (today only the Poodle). It is not a gap
  in the data.
- **`lifeExpectancyYears: null`** means there is no usable figure: the source gives none, or it
  counts fewer than 30 deaths. Today this holds for 21 dogs.
- **Cats have no size and no life expectancy** in this data at all.
- The life expectancy is a **median for a breed in the UK**, not a forecast for one dog.

## A5. Sources

The file carries neither a version nor its sources, so the server holds them itself, by field:

| Data | Source |
|---|---|
| dog `size`, `lifeExpectancyYears` | S1: McMillan et al. 2024, *Longevity of companion dog breeds: those at risk from early death*, Scientific Reports 14:531, <https://doi.org/10.1038/s41598-023-50458-w>, CC BY 4.0. Changes made: some breeds were renamed, and figures from fewer than 30 deaths are left out |
| the list of dog breeds | S1: Supplementary Table 5 names all 165. PetsCare selected the 155 breeds of Supplementary Table 3, which the study estimates a life expectancy for, and ten breeds of the Balkans, for which it gives none. Some were renamed. A name identifies a breed and is not a property that a result has to source |
| the list of cat breeds | S2: FIFe, *Breeds*, <https://fifeweb.org/cats/breeds/> |
| every `coat` | S3: set by the PetsCare project from general knowledge; no publication stands behind it (`NR-1`) |

S1 asks for attribution and for a note of the changes; both are part of the text above. Coats are
never credited to S1 or S2.

## A6. Resources

| URI | Content (`application/json`) |
|---|---|
| `breeds://dogs` | every dog with all its fields, what they mean, and the sources |
| `breeds://cats` | every cat with all its fields, what they mean, and the sources |
| `breeds://breed/{id}` | a template: one breed with all its fields, what they mean and its sources, as `get_breed` returns it |
| `breeds://sources` | the sources of A5 with the attribution text and the meanings of A4 |

## A7. Tools

All four are annotated read-only, idempotent and closed-world. Each returns structured content with
an output schema, and the same JSON as text for clients that read only text.

| Tool | Parameters | Returns |
|---|---|---|
| `search_breeds` | `query` (1 to 100 characters); `species`: `dog`, `cat` or `any` (default) | up to 10 breeds: id, name, species; `totalMatches` |
| `get_breed` | `id` | the breed with all its fields, what they mean, and its sources |
| `filter_breeds` | `species`: `dog` or `cat` (required); optional `size`, `coat`, `minLifeExpectancyYears`, `maxLifeExpectancyYears` | the breeds that meet every condition, by name, with all their fields; `totalMatches`; `excludedForMissingData`; what the fields mean; sources |
| `compare_breeds` | `ids`: 2 to 5 different ids | the breeds in the order asked, with all their fields, what they mean, and their sources; dogs and cats may be mixed |

### A7.1 Search

Case and accents are ignored; words are split at everything that is not a letter or a digit. A
breed matches at the first of these levels that holds, and results are ordered by level, then by
the number of edits, then by name:

1. The name begins with the query, also when both are written without spaces ("mainecoon").
2. Every word of the query begins a word of the name ("retriever lab").
3. Every word of the query is within the allowed number of edits (Levenshtein) of the beginning of
   a word of the name: none for words under 4 letters, 1 for 4 to 6, 2 for 7 and more
   ("labrodor", "german shepard").
4. Every word of the query has the same first letter and the same consonants after it as a word of
   the name, `y` counting as a vowel; a query with a word under 4 letters has no match at this level
   ("bigl" is the Beagle).

Level 4 exists because "bigl" is two edits from the beginning of "beagle", one more than level 3
allows it. Allowing two edits on four letters returned 26 breeds on the real list; the consonants
return one.

A query without a letter or a digit is an error, since it holds no word to look for.

A query that matches nothing returns an empty list, which is a result and not an error.

### A7.2 Filter

- Limits are inclusive: `minLifeExpectancyYears: 14` includes a breed at 14.0. "Longer than 14" is
  for the model to express, and the description says so.
- A breed whose value is `null` in a field that is filtered on never matches. If it meets every
  other condition it is counted in `excludedForMissingData`, by field, so that the model can say
  what the answer leaves out. For `size` the description says that such a breed comes in several
  sizes, not that its size is unknown.
- `size` or a life expectancy limit with `species: "cat"` is an error that says this data has none
  for cats. An empty list would read as "no such cat".
- A minimum above the maximum, or a limit outside 0 to 30, is an error.
- With no optional condition the whole species is returned. The list is not cut: the data has at
  most a few hundred breeds, and a cut list would be reported as complete.

### A7.3 Errors

Arguments are checked against the schema the tool declares before it runs: a missing one, a wrong
type or value, and one the tool does not know. The last matters most: a misspelt condition that is
passed over would give a wrong answer that looks right.

An error a caller can correct is a tool result with `isError: true` and a sentence that names the
parameter, what was wrong and what is allowed. An unknown id says to call `search_breeds`;
`compare_breeds` names every unknown id at once. Messages never hold a path or a stack trace
(`SEC-ERR-1`).

### A7.4 Descriptions

The descriptions are written for the model and are part of the product: what the tool does, when to
call it and when to call another, and what `null` and `long` mean. The server's `instructions` say:
take figures only from the tools, say "no data" for a life expectancy of `null` and for a breed that
is not found, name the source.

### A7.5 Prompts

A person starts these in the client, in Claude Code as a slash command. A prompt holds
instructions and no breed data, so it cannot carry a figure past the tools.

| Prompt | Arguments | What it asks of the model |
|---|---|---|
| `choose_breed` | `species`; `wishes`, in the person's own words | turn the wishes into conditions, call `filter_breeds`, say which wishes the data cannot answer and how many breeds were left out for missing data, name the sources |
| `compare_breeds_report` | `breeds`, names separated by commas | find each id with `search_breeds`, call `compare_breeds`, show a table with "no data" for `null`, name the sources |

Arguments are limited to 500 characters and are put into the text as quotations on one line, with
quotation marks and line breaks escaped, so that nothing in them reads as a step of the prompt. A
wrong argument is a protocol error that names it: a prompt has no other way to answer.

## A8. Honest limitations of v1

| ID | Limitation | Severity | Workaround |
|---|---|---|---|
| L-1 | Life expectancies are medians of UK dogs and may differ elsewhere | medium | the source text says so |
| L-2 | Coats come from no publication, and `long` covers every coat that needs grooming | medium | stated in descriptions and sources |
| L-3 | No size and no life expectancy for cats | medium | a clear error instead of an empty list |
| L-4 | 21 dog breeds have no life expectancy | low | counted in `excludedForMissingData` |
| L-5 | Names are English only | low | Claude translates; `Q-3` |
| L-6 | The bundled list is a copy and does not follow PetsCare by itself | low | `--data` points to another file; B4 describes the update |
| L-7 | The server cannot force the model to repeat a figure or a source faithfully | medium | instructions, sources in every result, the check of `PHASE-3` |
| L-8 | A line from the client that is not a valid JSON-RPC message leaves no line in the log, and gets no answer unless its id can be read (`D-004`) | low | Claude and other clients built on an SDK send valid JSON; the MCP Inspector shows the traffic |
| L-9 | A broken Unicode escape in an argument of a tool or a prompt, or `arguments` that are no object, get the general error of the SDK, which does not name the parameter, and a log line without the request id | low | the SDK fails before any code of the server runs; clients built on an SDK do not send such text |

---

# Part B - How we build it

## B1. Stack (fixed, do not substitute)

| What | Version | Note |
|---|---|---|
| .NET SDK | 10.0.404 | installed; pinned in `global.json`, roll-forward `latestPatch`. SDK 11 is installed too and must not be picked up |
| Target framework | `net10.0` | LTS |
| `ModelContextProtocol` | 2.5.0 | the official SDK; newest on 2026-12-22 |
| `Microsoft.Extensions.Hosting` | 11.0.1 | `ModelContextProtocol` 2.5.0 requires the 11.0.1 abstractions on `net10.0` as well, so 10.x would be a downgrade |
| `xunit.v3` | 4.0.4 | on Microsoft.Testing.Platform |
| `Shouldly` | 4.3.0 | assertions |

Versions live only in `Directory.Packages.props`. `PHASE-0` confirms that they restore together;
a change is recorded in `DECISIONS.md`.

Forbidden: FluentAssertions (use Shouldly); Moq (use a hand-written fake); Newtonsoft.Json (use
System.Text.Json); `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio` (the VSTest path; use
Microsoft.Testing.Platform); a fuzzy-search package (A7.1 is a few dozen lines);
`ModelContextProtocol.AspNetCore` (no HTTP in v1).

## B2. The stack declaration

`.dev-factory.json`, confirmed by the owner on 2026-12-22: build
`dotnet build --nologo`; test `dotnet test --no-build` (never with `--nologo`: under
Microsoft.Testing.Platform it reports zero tests and exits 5); package manager `dotnet`; dependency
file `Directory.Packages.props`; sources `.cs`, `.csproj`, `.props`, `.targets`, `.slnx`, `.json`,
`.editorconfig`, `.yml`.

## B3. Structure

```
PetBreedsMcp.slnx
global.json  Directory.Build.props  Directory.Packages.props
data/breeds.json                 the copy of the accepted list
src/PetBreedsMcp/                Program
  Server/                        the host, logging, the top-level handler
  Data/                          the breed types, the loader and its checks, the sources
  Search/                        A7.1
  Tools/  Resources/  Prompts/   A6, A7
tests/PetBreedsMcp.Tests/        unit tests, and the server through the SDK's client
```

One server project: the domain is too small to earn a library. Tools hold no logic of their own;
they check input, call plain classes and shape the result.

## B4. Loading the data

- The file is `--data <path>` when given, otherwise the copy of `data/breeds.json` beside the
  program. The path is resolved from the program's folder, never from the working directory, which
  the client chooses.
- It is read once, before the transport starts, and never written.
- The checks are strict: exactly the two lists, exactly the fields of A4 (an unknown or a repeated
  field is an error), the allowed values, at least one breed in each list, no id and no name (case
  ignored) twice in a list. A dog with neither size nor life expectancy is an error, as in PetsCare.
- With no version in the file, an unknown field is how a new format shows itself.
- Every problem is reported, up to 20, with the list and the breed. The server then exits with
  code 1 and nothing on stdout.
- A file over 5 MB is refused unread.
- To update the copy: replace the file with a list accepted in PetsCare, and change its hash and
  counts in A4 and in the test of `INV-2` in the same pull request.

## B5. Logging

- **Library**: `Microsoft.Extensions.Logging` with its console provider, configured once in
  `Program`.
- **Destination**: stderr for every level. stdout belongs to the protocol. Claude Desktop keeps the
  stderr of a server in its own log files; the server writes none, so retention is the client's.
- **Format**: one plain line per entry, UTC timestamp, level, category.
- **Levels**: `Information` for the start (version, which file, counts) and for each tool call (tool,
  outcome, duration); `Warning` for refused input; `Error` for an unexpected failure, with its stack;
  `Critical` for a server that cannot start. The SDK logs from `Warning` up; `L-8` is what that
  leaves out.
- **Correlation**: the request id of the MCP message on every line of a tool call.
- **Redaction**: the server holds no secrets and no personal data. The query text is the person's
  own words, so it is not logged, and neither is the reason of a refusal, which
  may repeat them. `D-005` names the one exception. The data path may hold a user name: the log says
  "bundled" or the file name, never the folder.
- **Alerting**: the person at the computer is the only operator. A failed start is shown by the
  client as a server that failed; a failed call reaches the chat as an error result.

## B6. Threat model and code rules

- **Entry points**: the command line, the data file, the messages on stdin.
- **Trust boundaries**: tool parameters, written by a model that may have read hostile text, and the
  data file. Both are checked where they enter (`SEC-INPUT-1`).
- **Data classes**: public breed data only.
- **Who may do what**: whoever can start the process may read everything in it; there are no roles.
- **The worst security failure**: a tool parameter that makes the server read another file or reach
  the network. No parameter is a path or an address; the path comes from the command line only.

| Rules | Apply |
|---|---|
| `OPS-LOG-1`, `OPS-LOG-2`, `OPS-LOG-3`, `OPS-LOG-4`, `OPS-LOG-5` | yes |
| `REL-ERR-1`, `REL-RES-1` | yes |
| `REL-PERF-2` | yes: limits on the length of a query and of a prompt argument, on the number of ids, on what an error repeats, and on the file size |
| `REL-CONC-1` | the data does not change after loading, so concurrent calls share nothing mutable |
| `REL-TIMEOUT-1`, `REL-RETRY-1`, `REL-PERF-1` | no: no remote calls; tests that start the process do set a timeout |
| `REL-TXN-1`, `REL-IDEM-1` | no: nothing is written |
| `SEC-INPUT-1`, `SEC-DESER-1`, `SEC-ERR-1`, `SEC-DEP-1`, `SEC-SECRET-1`, `SEC-CFG-1` | yes |
| `SEC-PATH-1` | no path is built from input; `--data` is the owner's own choice |
| `SEC-INJ-1`, `SEC-INJ-2`, `SEC-SSRF-1` | no: no commands, queries, markup or requests |
| `SEC-AUTHZ-1`, `SEC-AUTHZ-2`, `SEC-AUTHN-1`, `SEC-AUTHN-2`, `SEC-CRYPTO-1`, `SEC-DATA-1` | no: one local user, public data |

## B7. Invariants

Each has a test, and each validator a test with bad input.

| ID | Invariant |
|---|---|
| INV-1 | Everything the server process writes to stdout is a protocol message, also when a call fails and when the start fails |
| INV-2 | The bundled file passes the loader, and its hash and counts are those of A4 |
| INV-3 | Each kind of defect of B4 in a file stops the start with exit code 1 and a message naming it |
| INV-4 | Every breed returned by any tool or resource equals its entry in the file, `null` included |
| INV-5 | Every result of `get_breed`, `filter_breeds`, `compare_breeds` and every resource holds the source of every property it shows (`size`, `lifeExpectancyYears`, `coat`), and no coat is credited to S1 or S2 |
| INV-6 | For any filter, a breed is in the result exactly when it meets every condition, and `excludedForMissingData` counts exactly the breeds that A7.2 names |
| INV-7 | The server offers exactly the tools and prompts of A7 and the resources of A6, all tools annotated read-only; every tool a prompt names exists |
| INV-8 | The data file has the same bytes after every tool has been called |
| INV-9 | The descriptions of the tools that return breeds state what `long` and `null` mean |
| INV-10 | No forbidden package of B1 is in the resolved dependencies |

---

# Part C - How the work is done

## C1. Rules

These have priority over everything else.

| ID | Rule |
|---|---|
| RULE-DATA-ONLY | Every figure and every property of a breed comes from the data file. A missing value is reported as missing; it is never estimated, averaged or filled in, in code or in a description |
| RULE-SOURCED | Every result that shows a property of a breed names the source of that property (A5). A value without a publication behind it says so |
| RULE-STDOUT-PROTOCOL | Nothing but the MCP protocol is written to stdout. `Console.Out` and `Console.Write*` are not used |
| RULE-READ-ONLY | No tool writes a file, starts a process or opens a connection |
| RULE-TEST-FIRST | The loader's checks, the search and the filter are written test first, with the red run quoted in the pull request |
| RULE-INSTALLS | The agent installs packages into the project only. Anything that changes the machine goes to the owner as a checklist: program, exact version, command |
| RULE-GIT | `main` is the owner's. `dev` changes only through reviewed pull requests from short-lived work branches. No force push, no rewritten history, no bypassed hooks |
| RULE-DEPENDENCIES | Versions are exact and live only in `Directory.Packages.props`; `dotnet` is the only package manager; the pull request lists each new package with its version and reason |
| RULE-GREEN | A session never ends with a broken build or a red test |
| RULE-PHASE-GATE | A phase ends with a summary, the merged pull requests, the diff stat, what can be shown, the new decisions and the open questions, and then waits for the owner. Phases are never chained. A broken environment is reported, not designed around |
| RULE-REVIEW | Every commit and every gate is preceded by a review from a clean context that reads the diff and this document. A `BLOCK` stops the work until it is answered |
| RULE-ASK | A missing detail becomes one concrete question. A choice this document does not make is recorded in `DECISIONS.md`. A fact about breeds is never invented: it goes to `NEEDS_REVIEW.md` |
| RULE-NEGATIVE-TEST | Every validator has a test that shows it refusing bad input |
| RULE-MUTATION-PROOF | A guard test is finished when the line it is named for has been broken and the test was seen to fail, with the failure quoted |
| RULE-NO-MAGIC-NUMBERS | Every constant has a name, with its unit where it has one |
| RULE-BUILD-HYGIENE | Warnings are errors and `dotnet format` decides on style. Neither is weakened; a suppression carries its reason |
| RULE-BRIEF | Reports are the changed files and a short summary |
| RULE-ENGLISH-ONLY | Everything in the repository is in English: documents, comments, commits, branches. Localized content shipped as data is the one exception |
| RULE-LOGGING | The server logs from `PHASE-0` as B5 says. No failure passes in silence, except the one of `L-8`, and no secret or personal data reaches a log |

## C2. Protocol

- Conventional Commits, one logical change each. Before a phase: a short plan, then the owner's
  go-ahead.
- The repository is <https://github.com/OlgaAntonikova/pet-breeds-mcp>, public since
  2026-12-22 (`Q-1`).
- The list of breeds is changed only in PetsCare, through its own accept step. The agent never edits
  `data/breeds.json` by hand.

## C3. Phases

Estimates are the agent's work without the owner's reviews: about two days in all.

### PHASE-0 - An empty server that answers

- What: the solution, the build rules, the logger and a server without tools. Half a day.
- Deliverables: the files of B3 without data, search, tools and resources; `.dev-factory.json`; the
  logger and the top-level handler of B5; tests for `INV-1` and `INV-10`; a CI workflow (build,
  test, format) if the repository is on GitHub by then.
- Closed 2026-12-22: 27 tests, `spec-doctor` clean, the server connected in the MCP Inspector by the
  owner. There was no CI yet; the workflow came with `PHASE-1`.
- Gate: `dotnet build` and `dotnet test` end with exit code 0; `spec-doctor` reports no problem; a
  test starts the built program as a process and receives its name and version in answer to
  `initialize`; MCP Inspector, run by the owner, connects and shows the name.

### PHASE-1 - The data, one breed, search

- What: loading with every check, `get_breed`, `search_breeds`, the resources. Half a day.
- Closed 2026-12-22: 197 tests, CI green, merged as
  <https://github.com/OlgaAntonikova/pet-breeds-mcp/pull/1>, accepted by the owner.
- Deliverables: `data/breeds.json`; the loader; the sources; the search; two tools; three
  resources and the template; tests for `INV-2`, `INV-3`, `INV-4`, `INV-5` and `INV-8`, and the test
  of `INV-1` for a start that fails.
- Gate: through the SDK's client, "Beagle", "beagel" and "bigl" each return `dog-beagle` first and
  "sarpl" returns `dog-sarplaninac`; a file with each defect of B4 ends the start with exit code 1
  and its message; the server started from another working directory finds its data.

### PHASE-2 - Filter and comparison (key milestone)

- What: `filter_breeds`, `compare_breeds` and the two prompts. Half a day.
- Closed 2026-12-22: 253 tests, 27 mutants killed, CI green, merged as
  <https://github.com/OlgaAntonikova/pet-breeds-mcp/pull/2>, accepted by the owner.
- Deliverables: two tools; two prompts; tests for `INV-6`, `INV-7` and `INV-9`, with `INV-4`, `INV-5` and `INV-8`
  extended to the new tools; the mutation record of the guard tests.
- Gate: small, short-coated dogs from 14.1 years give exactly the Lancashire Heeler (15.4); a
  minimum of 14 includes the breeds at 14.0; a cat with a size gives an error that says why; every
  mutant in the record was killed.

### PHASE-3 - In Claude

- What: the server in Claude Desktop and Claude Code. Half a day, and the owner's time for the
  questions.
- Closed 2026-12-22: the owner asked the ten questions and reported that all passed. The server was
  not tried in Claude Desktop by the implementer; its set-up follows the documentation.
- Deliverables: a README with set-up for both clients, the attribution and the limitations; ten
  questions with the expected tool and answer. Among them: small short-haired dogs that live longer
  than 14 years; the Beagle against the Dachshund, whose `long` coat must not be told as long hair;
  the life expectancy of the Tibetan Mastiff, which is "no data"; a cat's life expectancy; a
  misspelt name.
- Gate: the owner asks the ten questions; for each, Claude calls the tool the README expects and
  every figure in the answer equals the file. The result is recorded in the README.

### PHASE-4 - Publication

- What: the server can be understood in seconds and installed with one command. Asked for by the
  owner on 2026-12-22, before the repository becomes public.
- Closed 2026-12-23: version 1.0.0 is on <https://www.nuget.org/packages/PetBreedsMcp/1.0.0>. The owner
  installed it with the command of the gate and reported that Claude answered through it. Merged as
  <https://github.com/OlgaAntonikova/pet-breeds-mcp/pull/7>, 254 tests, CI green.
- Deliverables: a picture of a real answer in the README; the package `PetBreedsMcp` for nuget.org, a
  .NET tool with the command `pet-breeds-mcp`, its own readme and the manifest `.mcp/server.json`; a
  test that the manifest names the package and the version that is built; a check in CI that the
  package does not name the folder it was built in (B5).
- The owner releases `dev` to `main` and makes the repository public, which the picture in the readme
  of the package needs, and then pushes the package. A version on nuget.org cannot be replaced.
- Gate: `dotnet tool install --global PetBreedsMcp` installs the server from nuget.org, and Claude
  answers a question through it.

### Later

Serbian names (`Q-3`), and tools about the owner's pets through the PetsCare server once it exists.
Each needs a change of this document first.

## C4. Open questions

| ID | Question | Recommendation | State |
|---|---|---|---|
| Q-1 | Is the project published, and does it hold a copy of the data? | A private repository first, public after `PHASE-3`. The copy is included with its attribution: PetsCare is private, so without it nobody else could run the server | closed 2026-12-22, recommendation accepted |
| Q-2 | A `random_breed` tool for demonstrations? | No: it adds nothing to the four | closed 2026-12-22, recommendation accepted |
| Q-3 | When do Serbian names come? | When the owner has accepted them in PetsCare; names are not translated there in its v1 | open, not needed for v1 |
