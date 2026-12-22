# Decisions

Choices the specification did not dictate, with the reasoning. Identifiers are never reused.

| ID | Date | Decision | Why |
|---|---|---|---|
| D-001 | 2026-12-22 | The project lives in the owner's folder `AI Projects/PetBreedsMcp`, whose path holds a space | The owner's decision. Every script, test and client configuration has to quote paths |
| D-002 | 2026-12-22 | The server offers all three kinds of the protocol: tools, resources with one template, and prompts | The owner wants the structure Anthropic's MCP course teaches. The lessons could not be read (the site refuses automated reading), so its public descriptions and the official guide were used. The course also builds a client; here Claude is the client, and the tests use the client of the SDK |
| D-003 | 2026-12-22 | The host is made with `Host.CreateEmptyApplicationBuilder` | The official C# guide asks for it with stdio: the default builder logs to stdout and also reads settings from the working directory, which the client chooses |
| D-004 | 2026-12-22 | A line on stdin that is not a valid JSON-RPC message leaves no line in the log (`L-8`) | The SDK drops such a line and logs it at Information, with the raw text in the exception. Showing that would put the words of a person into the log, against B5 and OPS-LOG-3. Rewriting the entry would tie the server to an internal event of the SDK, for a fault that only a broken client can cause |
| D-005 | 2026-12-22 | A resource that does not exist is logged by the SDK, at Error and with its URI, and not by the server at Warning | A resource can only be refused with an exception, and the SDK logs that itself whatever the server does, so a line of the server would be a second one. The URI is written by the application or the model and normally holds only an id; were a client to put a person's words there, they would reach the log |
| D-006 | 2026-12-22 | The first commit, `f1530a9`, holds the specification and the code of `PHASE-0` under a title that names only the first | A blocked command was followed by the commit it should have prepared. The content is what was reviewed; history is not rewritten (RULE-GIT) |
| D-007 | 2026-12-22 | A prompt with a wrong argument is refused with a protocol error, which the SDK logs twice, at Error and at Warning; the message repeats nothing the caller wrote | A prompt has no error result as a tool has, and the log must not hold the words of a person (B5) |
| D-008 | 2026-12-22 | The code is under the MIT License, which does not cover `data/breeds.json` | The owner's decision for the code. The list of dog breeds, their sizes and their life expectancies come from a source under CC BY 4.0, and no licence is stated for the list of cat breeds, so the file cannot be offered under MIT as a whole |
