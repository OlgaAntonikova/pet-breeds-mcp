# Decisions

Choices the specification did not dictate, with the reasoning. Identifiers are never reused.

| ID | Date | Decision | Why |
|---|---|---|---|
| D-001 | 2026-12-22 | The project lives in the owner's folder `AI Projects/PetBreedsMcp`, whose path holds a space | The owner's decision. Every script, test and client configuration has to quote paths |
| D-002 | 2026-12-22 | The server offers all three kinds of the protocol: tools, resources with one template, and prompts | The owner wants the structure Anthropic's MCP course teaches. The lessons could not be read (the site refuses automated reading), so its public descriptions and the official guide were used. The course also builds a client; here Claude is the client, and the tests use the client of the SDK |
| D-003 | 2026-12-22 | The host is made with `Host.CreateEmptyApplicationBuilder` | The official C# guide asks for it with stdio: the default builder logs to stdout and also reads settings from the working directory, which the client chooses |
| D-004 | 2026-12-22 | A line on stdin that is not JSON leaves no line in the log (`L-8`) | The SDK drops such a line and logs it at Information, with the raw text in the exception. Showing that would put the words of a person into the log, against B5 and OPS-LOG-3. Rewriting the entry would tie the server to an internal event of the SDK, for a fault that only a broken client can cause |
