# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and the project follows [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
Each release tracks the Canton .NET SDK version it showcases; a demo-only fix
after a release takes a fourth identifier, for example `0.6.0-preview.3.1`.

## [Unreleased]

## [0.8.2] — 2026-12-04

### Fixed

- **A mistyped argument no longer turns the PQS gate off silently** — the demo now accepts only `--require-pqs`; any other argument, such as `--require-pq` or `--require-pqs=true`, stops it before it touches the ledger with `Unknown argument: …`, the usage, and exit `78`. `make run` now adds `--require-pqs` only for `REQUIRE_PQS=1`, `true` or `yes`: `0`, `false`, `no` or empty leave it off, and any other value stops `make` with an error.
- **An unreachable or misconfigured PQS is no longer reported as lagging** — a PQS host that does not resolve or cannot be reached, a connect timeout, and a login Postgres rejects (SQLSTATE class `28`, such as a wrong password) now count as PQS not available. Section 6 names the fix (`Could not reach Postgres at <host>:<port>`, check the host and port; or `Postgres at <host>:<port> rejected the login`, check the username and password), and under `--require-pqs` the exit `69` report names the same fix instead of telling you to wait for the read model. The troubleshooting guide and the code walkthrough match.
- **A Canton request timeout is no longer reported as an unresponsive LocalNet** — a gRPC `DEADLINE_EXCEEDED` that carries a Canton error code, such as `REQUEST_TIME_OUT`, now prints the ledger failure report with `state      unknown: the command may have committed; look its command id up before resubmitting` and exits `1`. Exit `75` with its restart advice is kept for client-side timeouts that carry no error code.
- **A command that committed is no longer reported as a ledger fault** — when a write commits but returns no result, several results, or a result the demo cannot decode, the report now says `state      committed: do not resubmit this command`, shows the update id when the ledger sent one, and the demo exits `65` instead of `1`.
- **The `CONTRACT_NOT_FOUND` hint covers an archived contract** — the hint used to say only that the submitter may not see the contract and to attach it as a disclosed contract, which cannot help when another command already consumed it. It now says the contract is archived or not visible, and to attach it with `WithDisclosedContracts` only once it is confirmed active. The troubleshooting guide matches.
- **The failure report no longer suggests resubmitting a command that may have committed** — when the ledger cannot tell whether a write committed, the report prints its `state      unknown` line and no hint, so it no longer shows the `The ledger answered but did not complete the operation` hint or, for a `DUPLICATE_COMMAND`, the `Submit with a fresh command id` hint. That `DUPLICATE_COMMAND` hint is gone: the SDK reports that code as committed or unknown, and both states already print their own `state` line.
- **The PQS hints name the slots `make up PQS=true` starts** — since LocalNet `v0.10.1-1` it starts PQS on `a-validator-1`, `b-validator-1` and `c-validator-1`. Section 6 and the `--require-pqs` report now say so, offer `make up PQS=true` for b and c, and keep `make up PQS_SLOTS=sv` for `sv-validator-1`; the quickstart details and the troubleshooting guide match.

### Changed

- **Canton .NET SDK `0.8.2`** — every `Daml.*` and `Canton.Ledger.*` package and the `Daml.Codegen.CSharp.MSBuild` package (whose `Dpm` mode pins the `dpm-codegen-cs` component `0.8.2`) move from `0.8.1` to `0.8.2`. The demo needs no code change. The REST client now needs `Refit` 17, which arrives through the package. Regenerate the bindings once after pulling it by deleting `src/MiniDemo.Contracts/obj/` so the MSBuild codegen re-emits them.
- **LocalNet `v0.10.3-1`** — the LocalNet testing package (`0.10.3.1`) and the CI LocalNet pin move to `v0.10.3-1`, which carries Splice 0.10.3 (Canton 3.7.4, protocol version 37). The demo needs no code change.
- **The tested LocalNet release is linked** — the README and the quickstart details now link `v0.10.3-1` to its release page instead of the `canton-localnet` repository root, whose default branch moves on.
- **The demo no longer references `Canton.Ledger.Kernel` directly** — no Kernel type is used; the package still arrives through the ledger clients. The adoption steps, the README, the architecture diagram and the pinned-versions table no longer list it.
- **Warnings fail CI builds** — with `CI=true` (set by GitHub Actions), `TreatWarningsAsErrors` turns every compiler and analyzer warning in the demo, its bindings and its tests into an error. A local build without `CI` still only warns.
- **Code excerpts carry their source** — each C#, Daml and diff excerpt in the README and the guides now has a hidden `<!-- excerpt: <path> -->` marker naming the file it is copied from, and the two condensed `return` lines in the code walkthrough now read as in `MiniDemoRunner.cs`.
- **The startup token prefetch is gone** — the clients fetch a token on every call, so `Program.cs` no longer asks for one before building them.
- **The token-refresh test checks the wire** — a unit test now drives the REST client through a stub HTTP handler and checks that consecutive calls carry a freshly fetched token, with the provider registered before or after the client; the code walkthrough no longer claims the registration order matters.

## [0.8.1] — 2026-11-21

### Added

- **`CANTON_LOCALNET_<SLOT>_PQS_PORT`** — a port-only setting for the PQS Postgres connection, for a LocalNet whose Postgres is published on another host port (for example `5433` because a local Postgres already holds `5432`). Without it the demo connects to `5432`. The slot keys the name like the connection-string variable (`CANTON_LOCALNET_A_VALIDATOR_1_PQS_PORT`), and `CANTON_LOCALNET_<SLOT>_PQS_CONNECTION_STRING` still takes precedence when both are set. A value that is not a TCP port (1-65535) stops the demo before it touches the ledger and exits `78`. When PQS cannot be reached because Postgres refuses the connection, section 6 now names the host and port it tried and points at the setting.
- **A `Done in <N>s` line ends every run that gets past the configuration check** — the demo prints how long the run took after its last line, on success and on failure alike. A configuration failure (exit `78`) prints no timing line.

### Fixed

- **A Daml rejection no longer ends with "not a known LocalNet reachability issue"** — when the ledger is reachable and rejects a command (for example `DAML_FAILURE` from a failed `require`, or `CONTRACT_NOT_FOUND`), the demo now prints a short block instead of the reachability text: `✗ <step> failed over <transport>: <template>.<choice>` (for example `✗ propose failed over gRPC: TransferFactory.TransferFactory_Transfer`), then the `code` with its category, the `message` pulled out of Canton's long interpretation-error string (the full text when it does not match), the `command id` when the failure carries one, and a one-line `hint` for the codes it knows. An unknown code prints no `hint` line, and a failure with no error code is reported by its transport status with a pointer to the LocalNet logs. The reachability guidance still appears only for real connection problems, and exit codes are unchanged.

- **The PQS timeout hint no longer prints the Postgres password** — the `psql` line shown when PQS does not project a contract now ends at `user=...`, so the password (the LocalNet default or the one in `CANTON_LOCALNET_<SLOT>_PQS_CONNECTION_STRING`) no longer reaches stdout or CI logs. `psql` prompts for it, or reads `PGPASSWORD`.

### Changed

- **The demo's source is grouped by concern, and the README says where to start** — `src/MiniDemo/` keeps `Program.cs` (the entry point) and `MiniDemoRunner.cs` (the code that calls the SDK) at its root and moves the helper files into `Config/`, `Preflight/`, `Ledger/`, `Pqs/`, `Errors/` and `Reporting/`; the unit tests mirror those folders. The README names the two files to read first, and the layout and code-walkthrough guides follow the new paths. Namespaces, behaviour and exit codes are unchanged.
- **The .NET SDK requirement reads as a major version** — the README, the quickstart prerequisites and the troubleshooting guide now say the demo needs .NET SDK major version 11 (`11.0.100` or a later `11.x`) and that `global.json` refuses any other major, newer ones included. A new "Get the .NET 11 SDK" section shows how to install it next to the SDK a package manager provides (`dotnet-install.sh --channel 11.0`) and why `rollForward` stays `latestMinor`.
- **.NET 11** — the demo, its bindings project and its tests now target `net11.0` and build with .NET SDK `11.0.100` (C# 15, the compiler default; no `LangVersion` is set). Building and running the demo needs the .NET 11 SDK, and CI installs it from `global.json`. `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Logging.Console` move to `11.0.0`. The Canton .NET SDK packages move to `0.8.1`, whose libraries target `net10.0` and run unchanged in a `net11.0` app, and the bundled Daml codegen runs on the .NET 11 runtime. The bindings under `obj/<Configuration>/` now sit in a `net11.0` folder. The pinned-versions table also reads the current `OpenTelemetry.Exporter.OpenTelemetryProtocol` pin.
- **Canton .NET SDK `0.8.1`** — every `Daml.*` and `Canton.Ledger.*` package and the `Daml.Codegen.CSharp.MSBuild` package (whose `Dpm` mode pins the `dpm-codegen-cs` component `0.8.1`) move from `0.8.0` to `0.8.1`. The demo needs no code change. Regenerate the bindings once after pulling it by deleting `src/MiniDemo.Contracts/obj/` so the MSBuild codegen re-emits them.
- **LocalNet `v0.10.2-1`** — the LocalNet testing package (`0.10.2.1`) and the CI LocalNet pin move to `v0.10.2-1`, which carries Splice 0.10.2 (Canton 3.7.3, protocol version 37). A LocalNet stack created on `v0.10.1-2` can log scan ERROR lines about the rewards reference store until `canton-localnet down --volumes` recreates it; a fresh stack does not.
- **Splice `holding-v2` and `transfer-instruction-v2` bindings `1.0.0.22`** — the Splice `holding-v2` and `transfer-instruction-v2` C# bindings move from `1.0.0.21` to `1.0.0.22`. The demo needs no code change.

## [0.8.0] — 2026-11-10

### Changed

- **Canton .NET SDK `0.8.0`, Splice `0.10.0` bindings and Daml SDK `3.7.1`** — every `Daml.*` and `Canton.Ledger.*` package, the `Daml.Codegen.CSharp.MSBuild` package (whose `Dpm` mode pins the `dpm-codegen-cs` component `0.8.0` by digest) and the Splice `holding-v2` and `transfer-instruction-v2` C# bindings (`1.0.0.21`, generated from Splice 0.10.0) move together. The Daml build moves from SDK `3.6.0` to `3.7.1` (still `--target=2.3`), so the package name and id change. The `3.7.1` installer lands the `dpm` launcher `1.1.1-snapshot-20261102.208.0.v13b5087`, which CI now pins; the floor stays `dpm` `>= 1.0.20`. `OneOrThrow`, `OneOrThrowAsync` and the excerpts that show them no longer pass an operation name. A successful run prints the same output; a failure message now names the template and choice that produced it, for example `Instrument.Create`, instead of the method name.
- **LocalNet `v0.10.0-1`** — the LocalNet testing package (`0.10.0.1`) and the CI LocalNet pin move to `v0.10.0-1`, which carries Splice 0.10.0 (Canton 3.7.1, protocol version 37). The README now states that the demo is tested against this LocalNet or later. A LocalNet stack created before `v0.10.0-1` needs `canton-localnet down --volumes` before it moves to protocol version 37.
- **Pinned-versions table matches the props files** — the table in the project-layout guide listed `OpenTelemetry.Exporter.OpenTelemetryProtocol` `1.20.0` and `Microsoft.Extensions.*` `10.0.13` after the props had moved to `1.20.1` and `10.0.14`. The three rows now read the pinned values.
- **One license header form** — the `Makefile`, the two Daml sources and the repository scripts now carry the two-line header the C# files use, `Copyright 2026 Peaceful Studio OÜ` and `SPDX-License-Identifier: Apache-2.0`, instead of a line ending in "All rights reserved" next to the Apache-2.0 identifier. The Daml package name in `daml/daml.yaml` is refreshed with them.

### Fixed

- **A stalled gRPC call exits 75** — a gRPC call that exceeds its deadline now exits 75 ("LocalNet is not responding") like the same stall over REST, instead of exit 1.
- **Package name ignores stray files** — `make package-name` now hashes only the `.daml` sources, so a macOS `.DS_Store` or an editor swap file under `daml/daml/` no longer changes the name that CI checks.
- **Long runs keep their token** — both ledger clients now ask a refreshing token provider for a token on every call instead of holding one fixed token, so a run that outlasts the token lifetime no longer fails with an authentication error.
- **Public docs match the code** — the guides now say the demo picks the first `.dar` beside the assembly, that `make up PQS_SLOTS=b,c,sv` starts PQS for the other slots, and that `dotnet build` writes gitignored output such as `daml/.daml/`. The PQS hint the demo prints for `b-validator-1`, `c-validator-1` and `sv-validator-1` names `make up PQS_SLOTS=<slot>`, and for `d-validator-1` it says the slot has no PQS database.
- **Update-stream faults exit 1** — a transport fault on the update stream, such as an HTTP 503 or a gRPC `Unavailable`, now exits 1 like the same fault on the ACS read, instead of exit 65 ("the ledger did not match").
- **Daml rejections exit 1 everywhere** — a Daml rejection read through the demo's own outcome helper aborted the process unhandled instead of exiting 1 like the same rejection over REST. Every call site now uses the SDK's `OneOrThrow`, so both result styles exit 1.

## [0.7.1] — 2026-10-29

### Added

- **Two ways to generate the bindings** — `dotnet build` now generates the C# bindings through the `Daml.Codegen.CSharp.MSBuild` package, and `dotnet build -p:DamlCodegenMode=Dpm` (`make build-dpm`) runs `dpm codegen-cs` instead. The default `Standalone` mode uses the decoder and emitter bundled in the package and needs no JDK; `Dpm` needs `dpm` `>= 1.0.20` and a JDK on `PATH`, and is the choice for a DAR `Standalone` cannot read, such as Daml-LF 1.x. Both modes generate the same bindings, and CI builds both. The README and the how-it-works guide show both commands. 🛠️
- **One trace for the whole run** — with `OTEL_EXPORTER_OTLP_ENDPOINT` set, the demo exports its traces over OTLP: service `mini-demo`, the SDK's gRPC, JSON API and PQS spans, and one `mini-demo run` parent so they land in a single trace. With the variable unset nothing changes: same output, same exit codes. 🔭

### Changed

- **Bindings are generated at build time** — `src/MiniDemo.Contracts/Generated/`, `scripts/codegen.sh`, `scripts/codegen.ps1`, `codegen/daml.yaml` and `make codegen` are gone. `dotnet build` compiles `daml/` into a DAR with `dpm build` and emits the bindings under `obj/`, so a clean clone builds and runs with no JDK and no separate codegen step. The built `.dar` is copied next to the demo assembly, which is where `dotnet run` finds it. `make package-name` rewrites the content-addressed package name in `daml/daml.yaml`, and CI fails when the committed name is stale. The demo's behavior and console output are unchanged. 🧹
- **Canton .NET SDK `0.7.1`** — every `Daml.*` and `Canton.Ledger.*` package, the `Daml.Codegen.CSharp.MSBuild` package (whose `Dpm` mode pins the `dpm-codegen-cs` component by digest) and the Splice `holding-v2` and `transfer-instruction-v2` C# bindings (`1.0.0.20`) move to the `0.7.1` line together. The demo's behavior and console output are unchanged. ⬆️
- **LocalNet `v0.9.4-1`** — the LocalNet testing package (`0.9.4.1`) and the CI LocalNet pin move to `v0.9.4-1`, which carries Splice 0.9.4 (Canton 3.6.4, protocol version 36) and publishes the OTLP collector ports to the host. The README now states that the demo is tested against this LocalNet or later. A LocalNet stack created before `v0.9.3-1` needs `canton-localnet down --volumes` before it moves to protocol version 36.

## [0.7.0] — 2026-10-14

**The stable release on Canton 3.6**, on the **Canton .NET SDK 0.7.0**. The demo's behavior and console output are unchanged from `0.7.0-preview.1`. The packages, the `dpm-codegen-cs` component and the Splice token-standard bindings move to their stable versions.

**TL;DR** — the same zero-config `dotnet run` still issues a keyed `GOLD` instrument, mints 42 GOLD to **alice**, has **alice** propose a transfer to **bob** over **gRPC** and **bob** accept it over **JSON/REST** with the locked holding **disclosed**, then observes it on the update stream over both transports. Built on the **Canton .NET SDK 0.7.0** (every `Daml.*` / `Canton.Ledger.*` package and the `dpm-codegen-cs` component) and the Splice **1.0.0.19** token-standard bindings, with Daml SDK **3.6.0** targeting Daml-LF **2.3**, against **LocalNet `v0.9.1-1`** (Canton 3.6.1, Splice 0.9.1) or later. 🎉

### 🎯 What changed

- **Canton .NET SDK 0.7.0** — every `Daml.*` and `Canton.Ledger.*` package, the `dpm-codegen-cs` component (still pinned by digest) and the Splice `holding-v2` and `transfer-instruction-v2` C# bindings (`1.0.0.19`) move to their stable versions together. The regenerated bindings are byte-identical to the last preview's. ⬆️
- **`Microsoft.Extensions.*` `10.0.13`** — the SDK packages now require `10.0.13`, so the demo's `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Logging.Console` pins move from `10.0.12` to match. 📌

### ▶️ Run it

```sh
./scripts/codegen.sh                                 # dpm build → dpm codegen-cs        [make codegen]
dotnet build MiniDemo.slnx                           #                                   [make build]
dotnet run --project src/MiniDemo                    # zero-config; defaults to a-validator-1   [make run]
dotnet run --project src/MiniDemo -- --require-pqs   # gate the exit code on PQS too     [REQUIRE_PQS=1 make run]
```

Needs a Canton **LocalNet `v0.9.1-1` or later** up (JSON `:11975` / gRPC `:11901`) from [`canton-localnet`](https://github.com/peacefulstudio/canton-localnet) — `make up PQS=true` there if you want the PQS lane to project — plus `dpm` `>= 1.0.20` with Daml SDK `3.6.0` and a JDK 17+. On Windows, run `pwsh scripts/codegen.ps1` for the first step. Any endpoint, party, token or PQS override still rides a `CANTON_LOCALNET_*` env var — but the happy path needs none.

### 🧪 Under the hood

- Unit tests in `tests/MiniDemo.Tests` run against `Canton.Ledger.Testing` fakes, so the suite stays green with no LocalNet.
- Generated bindings stay committed under `src/MiniDemo.Contracts/Generated` — regenerate with `scripts/codegen.sh` (pinned to `dpm-codegen-cs:0.7.0` by digest). Clear the dpm component cache first when moving between SDK versions.
- The README badge names `0.7.0`, and the release is published as a normal release rather than a prerelease.

📖 Start at the [README](https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/blob/main/README.md) — it walks the whole Daml → codegen → two-step transfer → update-stream loop, section by section.

## [0.7.0-preview.1] — 2026-10-14

The demo moves to the **Canton .NET SDK 0.7.0-preview.1** and the **Canton 3.6.1 / Splice 0.9.1** stack: Daml SDK 3.6.0 and LocalNet `v0.9.1-1`. The demo's behavior and console output are unchanged.

**TL;DR** — the same zero-config `dotnet run` still issues a keyed `GOLD` instrument, mints 42 GOLD to **alice**, has **alice** propose a transfer to **bob** over **gRPC** and **bob** accept it over **JSON/REST** with the locked holding **disclosed**, then observes it on the update stream over both transports. Built on the **Canton .NET SDK 0.7.0-preview.1** (every `Daml.*` / `Canton.Ledger.*` package and the `dpm-codegen-cs` component) and the Splice **1.0.0.18-preview.1** token-standard bindings, with Daml SDK **3.6.0** targeting Daml-LF **2.3**, against **LocalNet `v0.9.1-1`** (Canton 3.6.1, Splice 0.9.1) or later. 🎉

### 🎯 What changed

- **Canton .NET SDK 0.7.0-preview.1** — every `Daml.*` and `Canton.Ledger.*` package, the `dpm-codegen-cs` component (still pinned by digest) and the Splice `holding-v2` and `transfer-instruction-v2` C# bindings (`1.0.0.18-preview.1`) move together. The regenerated bindings now address each submitted command by package name (`PackageName` on the command) and carry the new `commandId` documentation. ⬆️
- **Daml SDK 3.6.0** — the Daml build moves from SDK 3.5.2 to 3.6.0 (still `--target=2.3`), and the install command becomes `curl -sSL https://get.digitalasset.com/install/install.sh | sh -s -- 3.6.0` followed by `dpm install 3.6.0`. That installer lands the `dpm` launcher `1.0.22`, which CI now pins. The package name and id change with the SDK, so the regenerated bindings carry the new package id and name. ⬆️
- **LocalNet `v0.9.1-1`** — the LocalNet testing package (`0.9.1.1`) and the CI LocalNet pin move to `v0.9.1-1`, which carries Splice 0.9.1 (Canton 3.6.1, PQS 3.6.0). The README now states that the demo is tested against this LocalNet or later, and the demo no longer stops with exit `78` for a non-default slot that has no `CANTON_LOCALNET_VALIDATOR_USER_ID`: the package defaults every slot's validator user id. 📌

### ▶️ Run it

```sh
./scripts/codegen.sh                                 # dpm build → dpm codegen-cs        [make codegen]
dotnet build MiniDemo.slnx                           #                                   [make build]
dotnet run --project src/MiniDemo                    # zero-config; defaults to a-validator-1   [make run]
dotnet run --project src/MiniDemo -- --require-pqs   # gate the exit code on PQS too     [REQUIRE_PQS=1 make run]
```

Needs a Canton **LocalNet `v0.9.1-1` or later** up (JSON `:11975` / gRPC `:11901`) from [`canton-localnet`](https://github.com/peacefulstudio/canton-localnet) — `make up PQS=true` there if you want the PQS lane to project — plus `dpm` `>= 1.0.20` with Daml SDK `3.6.0` and a JDK 17+. On Windows, run `pwsh scripts/codegen.ps1` for the first step. Any endpoint, party, token or PQS override still rides a `CANTON_LOCALNET_*` env var — but the happy path needs none.

### 🧪 Under the hood

- Unit tests in `tests/MiniDemo.Tests` run against `Canton.Ledger.Testing` fakes, so the suite stays green with no LocalNet.
- Generated bindings stay committed under `src/MiniDemo.Contracts/Generated` — regenerate with `scripts/codegen.sh` (pinned to `dpm-codegen-cs:0.7.0-preview.1` by digest). Clear the dpm component cache first when moving between SDK versions.

📖 Start at the [README](https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/blob/main/README.md) — it walks the whole Daml → codegen → two-step transfer → update-stream loop, section by section.

## [0.6.0] — 2026-10-07

**The first stable release**, on the **Canton .NET SDK 0.6.0**. The demo's behavior and console output are unchanged from the last preview; the packages, the `dpm-codegen-cs` component and the Splice token-standard bindings move to their stable versions, and the preview wording leaves the docs. The edge cases the clean-slate runs turned up are fixed too.

**TL;DR** — the same zero-config `dotnet run` still issues a keyed `GOLD` instrument, mints 42 GOLD to **alice**, has **alice** propose a transfer to **bob** over **gRPC** and **bob** accept it over **JSON/REST** with the locked holding **disclosed**, then observes it on the update stream over both transports. Built on the **Canton .NET SDK 0.6.0** (every `Daml.*` / `Canton.Ledger.*` package and the `dpm-codegen-cs` component) and the Splice **1.0.0.17** token-standard bindings, with Daml SDK **3.5.2** targeting Daml-LF **2.3**, against **LocalNet 0.8.4-1** or later. 🎉

### 🎯 What changed

- **Canton .NET SDK 0.6.0** — every `Daml.*` and `Canton.Ledger.*` package, the `dpm-codegen-cs` component (still pinned by digest) and the Splice `holding-v2` and `transfer-instruction-v2` C# bindings (`1.0.0.17`) move to their stable versions together. The regenerated bindings are byte-identical to the last preview's. ⬆️
- **A bad slot configuration stops the demo before it touches the ledger** — a non-default `CANTON_LOCALNET_PROFILE` without `CANTON_LOCALNET_VALIDATOR_USER_ID`, or an unknown profile, now prints an actionable message (naming the variable and where `canton-localnet` keeps each slot's validator user id) and exits `78`, instead of dying with an unhandled exception after uploading the DAR and allocating parties. 🛑
- **`--require-pqs` tells the truth** — when PQS is unavailable the run no longer says it is skipping, and the exit-`69` header now distinguishes "PQS is not available" from "did not reach full projection". The exit code is unchanged. 🔍
- **Section 6 lists in a stable order** — the `Asset` list and the `IHolding` list print by amount descending, ties by contract id, so consecutive runs read the same. 📋
- **PQS follows the slot** — the demo reads the PQS database of the selected `CANTON_LOCALNET_PROFILE` (`pqs-<slot>`) and honours `CANTON_LOCALNET_<SLOT>_PQS_CONNECTION_STRING`; a slot without PQS is reported as not available instead of waiting on another slot's database. A slot whose `pqs-<slot>` database exists but was never initialised (`make up PQS=true` starts only `a-validator-1`'s scribe, so SQLSTATE `42883` or `42P01`) is treated the same way, and the hint no longer promises `make up PQS=true` for slots it does not start. 🔌
- **`--require-pqs` names where the run stopped** — a PQS failure in section 3 now says the proposal is left pending, instead of claiming sections 1-5 passed. 📍
- **A missing `.dar` exits `78`** with the codegen hint, instead of an unhandled exception, and the validator-user-id message no longer points at a canton-localnet path that does not exist for `sv-validator-1`. 🛑
- **Docs match the code** — the Canton console walkthrough now leases and revokes read rights so it works after a completed run, `REQUIRE_PQS=1 make run` is documented as exiting `2` (`dotnet run` returns `69`), exit `78` is listed, the REST-only registration call is `AddRestLedgerClient` (`AddCantonLedger` is gRPC only), the project layout is complete, and the adopt guide shows the `appsettings.json` keys and packages. 📖

### ▶️ Run it

```sh
./scripts/codegen.sh                                 # dpm build → dpm codegen-cs        [make codegen]
dotnet build MiniDemo.slnx                           #                                   [make build]
dotnet run --project src/MiniDemo                    # zero-config; defaults to a-validator-1   [make run]
dotnet run --project src/MiniDemo -- --require-pqs   # gate the exit code on PQS too     [REQUIRE_PQS=1 make run]
```

Needs a Canton **LocalNet 0.8.4-1 or later** up (JSON `:11975` / gRPC `:11901`) from [`canton-localnet`](https://github.com/peacefulstudio/canton-localnet) — `make up PQS=true` there if you want the PQS lane to project — plus `dpm` `>= 1.0.20` with Daml SDK `3.5.2` and a JDK 17+. On Windows, run `pwsh scripts/codegen.ps1` for the first step. Any endpoint, party, token or PQS override still rides a `CANTON_LOCALNET_*` env var — but the happy path needs none.

### 🧪 Under the hood

- Unit tests in `tests/MiniDemo.Tests` run against `Canton.Ledger.Testing` fakes, so the suite stays green with no LocalNet.
- Generated bindings stay committed under `src/MiniDemo.Contracts/Generated` — regenerate with `scripts/codegen.sh` (pinned to `dpm-codegen-cs:0.6.0` by digest). Clear the dpm component cache first when moving between SDK versions.
- The README badge now names the SDK version instead of "preview", and the release notes are published as a normal release rather than a prerelease.

📖 Start at the [README](https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/blob/main/README.md) — it walks the whole Daml → codegen → two-step transfer → update-stream loop, section by section.

## [0.6.0-preview.4] — 2026-10-07

The dependency line moves to the **Canton .NET SDK 0.6.0-preview.4**: one failure contract on both transports, choice results exactly as the Daml returns them, and self-registering generated code. The demo's behavior and console output are unchanged.

**TL;DR** — the same zero-config `dotnet run` still issues a keyed `GOLD` instrument, mints 42 GOLD to **alice**, has **alice** propose a transfer to **bob** over **gRPC** and **bob** accept it over **JSON/REST** with the locked holding **disclosed**, then observes it on the update stream over both transports. Built on the **Canton .NET SDK 0.6.0-preview.4** (every `Daml.*` / `Canton.Ledger.*` package and the `dpm-codegen-cs` component) and the Splice **1.0.0.16-preview.4** token-standard bindings, with Daml SDK **3.5.2** targeting Daml-LF **2.3**, against **LocalNet 0.8.4-1** or later. 🎉

### 🎯 What changed

- **Canton .NET SDK 0.6.0-preview.4** — every `Daml.*` and `Canton.Ledger.*` package, the `dpm-codegen-cs` component (still pinned by digest), the Splice `holding-v2` and `transfer-instruction-v2` C# bindings (`1.0.0.16-preview.4`) move together. ⬆️
- **Regenerated bindings** — the committed C# under `src/MiniDemo.Contracts/Generated` is regenerated with the new emitter: `global::`-qualified references and a generated package registration for the `MiniDemo.Asset` module, so the JSON Ledger API client decodes `Asset` payloads through the registry. 📇
- **Choice results match the Daml** — `Instrument.Mint` returns the `ContractId<Asset>` it creates, and the generated `MintResult` wrapper is gone. The by-key mint now reads the one created `Asset` with `TransactionResult.Single<Asset>()`. 🎯

### ▶️ Run it

```sh
./scripts/codegen.sh                                 # dpm build → dpm codegen-cs        [make codegen]
dotnet build MiniDemo.slnx                           #                                   [make build]
dotnet run --project src/MiniDemo                    # zero-config; defaults to a-validator-1   [make run]
dotnet run --project src/MiniDemo -- --require-pqs   # gate the exit code on PQS too     [REQUIRE_PQS=1 make run]
```

Needs a Canton **LocalNet 0.8.4-1 or later** up (JSON `:11975` / gRPC `:11901`) from [`canton-localnet`](https://github.com/peacefulstudio/canton-localnet) — `make up PQS=true` there if you want the PQS lane to project — plus `dpm` `>= 1.0.20` with Daml SDK `3.5.2` and a JDK 17+. On Windows, run `pwsh scripts/codegen.ps1` for the first step. Any endpoint, party, token or PQS override still rides a `CANTON_LOCALNET_*` env var — but the happy path needs none.

### 🧪 Under the hood

- Unit tests in `tests/MiniDemo.Tests` run against `Canton.Ledger.Testing` fakes, so the suite stays green with no LocalNet.
- Generated bindings stay committed under `src/MiniDemo.Contracts/Generated` — regenerate with `scripts/codegen.sh` (pinned to `dpm-codegen-cs:0.6.0-preview.4` by digest). Clear the dpm component cache first when moving between SDK versions.

📖 Start at the [README](https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/blob/main/README.md) — it walks the whole Daml → codegen → two-step transfer → update-stream loop, section by section.

## [0.6.0-preview.3] — 2026-10-01

The two-step transfer now has an **audience**: after bob accepts, the demo watches the ledger emit the transaction on the **update stream** — over **both** transports — instead of only reading state back. The dependency line moves to the **Canton .NET SDK 0.6.0-preview.3**, and the README is re-checked against a real run.

**TL;DR** — the same zero-config `dotnet run` still issues a keyed `GOLD` instrument, mints 42 GOLD to **alice**, has **alice** propose a transfer to **bob** over **gRPC** and **bob** accept it over **JSON/REST** with the locked holding **disclosed**. New: it records the ledger end before the proposal and after the accept, then opens `SubscribeAsync<Asset>` on each transport over that offset window and requires bob's `Created` event to arrive inside it. Built on the **Canton .NET SDK 0.6.0-preview.3** (every `Daml.*` / `Canton.Ledger.*` package and the `dpm-codegen-cs` component) and the Splice **1.0.0.15-preview.3** token-standard bindings, with Daml SDK **3.5.2** targeting Daml-LF **2.3**, against **LocalNet 0.8.4-1** or later. 🎉

### 🎯 What changed

- **The transfer is observed on the update stream** — the runner reads the ledger end with `GetLedgerEndAsync` before alice's proposal and again right after bob's accept, then opens the typed `SubscribeAsync<Asset>` as bob on **each** transport over the half-open window `(windowStart, windowEnd]`. Bob's accepted holding must arrive as a `Created` event at an offset inside that window — both transports deliver the same event, and on one participant they report the same offset. 📡
- **Bounded by offsets and a deadline** — because `toOffset` is set, the stream completes on its own, and a 30-second deadline cancels it should the participant stall. A stream that ends without the event, delivers one outside the window, carries a `StreamError`, or misses the deadline fails the demo with exit `65`; a Ctrl+C still exits `130`. ⏱️
- **Two new `observe` lines in the console output** — section 3 prints one per transport, with the offset each delivered the event at. 🖥️
- **Canton .NET SDK 0.6.0-preview.3** — every `Daml.*` and `Canton.Ledger.*` package, the `dpm-codegen-cs` component (still pinned by digest), the Splice `holding-v2` and `transfer-instruction-v2` C# bindings (`1.0.0.15-preview.3`) and the LocalNet testing package (`0.8.4.1`) move together; the generated bindings regenerate cleanly. ⬆️
- **README audited against a real run** — the expected output, the sequence diagram, the section-to-SDK-call table, the project layout, the pinned-versions table and the exit-code description were re-checked against a real run on LocalNet 0.8.4-1, and a condensed excerpt of the update-stream observer walks the new check. Section 6 now names the Npgsql query that reads the `IHolding` views from PQS, and exit `1` is documented as also covering a ledger failure the demo does not classify. 📖
- **A README section on how the repo stays honest** — it now describes this repository's own workflows: build and unit tests on Linux and Windows, a public-tree gate on every pull request, and a **LocalNet demo lane** on GitHub-hosted runners that runs the demo end to end on every push to `main`. Its runs are on the [LocalNet workflow page](https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/actions/workflows/localnet.yaml). ✅

### ▶️ Run it

```sh
./scripts/codegen.sh                                 # dpm build → dpm codegen-cs        [make codegen]
dotnet build MiniDemo.slnx                           #                                   [make build]
dotnet run --project src/MiniDemo                    # zero-config; defaults to a-validator-1   [make run]
dotnet run --project src/MiniDemo -- --require-pqs   # gate the exit code on PQS too     [REQUIRE_PQS=1 make run]
```

Needs a Canton **LocalNet 0.8.4-1 or later** up (JSON `:11975` / gRPC `:11901`) from [`canton-localnet`](https://github.com/peacefulstudio/canton-localnet) — `make up PQS=true` there if you want the PQS lane to project — plus `dpm` `>= 1.0.20` with Daml SDK `3.5.2` and a JDK 17+. On Windows, run `pwsh scripts/codegen.ps1` for the first step. Any endpoint, party, token or PQS override still rides a `CANTON_LOCALNET_*` env var — but the happy path needs none.

### 🧪 Under the hood

- `UpdateStreamObserver` in `src/MiniDemo` drains the stream under a linked deadline; only the demo's own deadline becomes a verification failure, a cancellation the caller asked for still propagates.
- Unit tests in `tests/MiniDemo.Tests` run against `Canton.Ledger.Testing` fakes, so the suite stays green with no LocalNet. The README's expected output is captured from a real run on 0.6.0-preview.3.
- Generated bindings stay committed under `src/MiniDemo.Contracts/Generated` — regenerate with `scripts/codegen.sh` (pinned to `dpm-codegen-cs:0.6.0-preview.3` by digest).

📖 Start at the [README](https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/blob/main/README.md) — it walks the whole Daml → codegen → two-step transfer → update-stream loop, section by section.

## [0.6.0-preview.2] — 2026-09-30

The mini-demo grows up: the single create → transfer round-trip becomes a **Splice Token Standard V2 two-step transfer**, split across **both** Ledger API transports, with a failure lane, a PQS read-model lane and documented exit codes around it.

**TL;DR** — the same zero-config `dotnet run` now issues a keyed `GOLD` instrument, mints 42 GOLD to **alice** by key, has **alice** propose a transfer to **bob** over **gRPC**, and has **bob** accept it over **JSON/REST** with the locked holding attached as a **disclosed contract**. It then checks `TotalSupply` by key (`52`), cross-reads bob's holdings on both transports, proves a duplicate command is rejected as a typed value, and reads the pending and final holdings back from PQS. Built on the **Canton .NET SDK 0.6.0-preview.2** (every `Daml.*` / `Canton.Ledger.*` package and the `dpm-codegen-cs` component) with Daml SDK **3.5.2** targeting Daml-LF **2.3**, against **LocalNet 0.8.3-2** or later. 🎉

### 🎯 What it shows

- **A Token Standard V2 two-step transfer** — `Asset`, `AssetTransferFactory` and `AssetTransferInstruction` implement the Splice `IHolding`, `ITransferFactory` and `ITransferInstruction` interfaces. Alice proposes through the generated **`TryTransferFactory_TransferAsync`**; her 42 GOLD is re-created **locked** 🔒 to the issuer until the deadline, next to a pending instruction. Bob accepts through **`TryTransferInstruction_AcceptAsync`** and receives an unlocked 42 GOLD. 🔁
- **One transfer, two wires** — the issuer and alice write over gRPC (`AddLedgerClient`), bob writes over REST (`AddRestLedgerClient`), and the runner never learns which wire it is on. A closing section has each transport read back the holdings the *other* one wrote — same contract ids, keys and `IHolding` views — and any divergence exits `65`. 🌐
- **Typed explicit disclosure** — the issuer queries its ACS with `includeDisclosure: true`, reads the locked holding's typed `Disclosure`, and bob attaches it through the generated helper's new `configure` callback: `submission => submission.WithDisclosedContracts(disclosure)`. No hand-built submission, no raw gRPC reader. 🔑
- **Contract keys at Daml-LF 2.3** — `Instrument` and `Asset` are keyed by `(issuer, name)`. Mints go through the generated `MintByKeyCommand`, and `TotalSupply` sums every holding under the (non-unique) key with `lookupAllByKey` — it must equal exactly `52`. 🗝️
- **Two result styles** — `GOLD` is created over gRPC by pattern-matching the `ExerciseOutcome`; `SILVER` over REST with `TryCreateAsync(...).OneOrThrowAsync()`. Pick whichever reads better in your code. 🎨
- **A failure lane** — one `create` submitted twice under one command id with `WithDeduplicationPeriod(...)`, on both transports. The second must come back as `DUPLICATE_COMMAND`: read from the `DamlError` outcome on gRPC, from `LedgerOperationException.ErrorId` on REST. An expected rejection is a value, not a crash. 🧯
- **A PQS lane** — the same generated bindings against the Postgres read model through `IPqsClient`: a bounded `FetchByIdAsync` poll, then `QueryAsync` with `Filter.Field` and `PqsPage` pushed into SQL, plus the `IHolding` interface view. Observational by default; pass **`--require-pqs`** to make anything short of full projection exit `69`. 🐘
- **Documented exit codes** — `0` clean, `1` LocalNet unreachable (gRPC and REST), `65` the demo's own verification failed, `69` PQS short of full projection under `--require-pqs`, `75` LocalNet reachable but unresponsive, `130` Ctrl+C. Anything unrecognised still propagates, never swallowed. 🚨

### ▶️ Run it

```sh
./scripts/codegen.sh                                 # dpm build → dpm codegen-cs        [make codegen]
dotnet build MiniDemo.slnx                           #                                   [make build]
dotnet run --project src/MiniDemo                    # zero-config; defaults to a-validator-1   [make run]
dotnet run --project src/MiniDemo -- --require-pqs   # gate the exit code on PQS too     [REQUIRE_PQS=1 make run]
```

Needs a Canton **LocalNet 0.8.3-2 or later** up (JSON `:11975` / gRPC `:11901`) from [`canton-localnet`](https://github.com/peacefulstudio/canton-localnet) — `make up PQS=true` there if you want the PQS lane to project — plus `dpm` `>= 1.0.20` with Daml SDK `3.5.2` and a JDK 17+. On Windows, run `pwsh scripts/codegen.ps1` for the first step. Any endpoint, party, token or PQS override still rides a `CANTON_LOCALNET_*` env var — but the happy path needs none.

### 🧪 Under the hood

- **Reruns stay clean.** Act-as rights are granted as a **lease**, revoked when the run completes or fails, so repeated runs no longer pile rights onto the validator's ledger user. The Daml package name carries a **content hash** (`scripts/compute-package-name.sh`) of the Daml source and the vendored DARs, so any change uploads under a fresh identity instead of colliding with a package already on the ledger. Parties, command ids and failure-lane asset names are fresh on every run.
- **Fail loud, not silent.** An ACS snapshot that ends without its terminal checkpoint throws instead of returning a truncated list, and a stream error is reported as a ledger fault rather than a content mismatch.
- The Splice `holding-v2`, `metadata-v1` and `transfer-instruction-v2` DARs are vendored under `daml/dars/`; Daml Script tests in `daml/test/` (`make daml-test`) cover accept, reject, withdraw, a late accept and a partial transfer.
- Generated bindings stay committed under `src/MiniDemo.Contracts/Generated` — regenerate with `scripts/codegen.sh` (pinned to `dpm-codegen-cs:0.6.0-preview.2` by digest).
- Unit tests in `tests/MiniDemo.Tests` run against `Canton.Ledger.Testing` fakes, so the suite stays green with no LocalNet. The README's expected output is captured from a real run on 0.6.0-preview.2.

📖 Start at the [README](https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/blob/main/README.md) — it walks the whole Daml → codegen → two-step transfer loop, section by section.

## [0.4.0-preview.1] — 2026-07-21

The first public cut of the mini-demo: a minimal, **runnable** end-to-end tour of the [Canton](https://canton.network) .NET SDK — Daml → C# codegen → a real ledger round-trip against a live LocalNet.

**TL;DR** — one `dotnet run` drives the whole arc: an issuer mints an `Asset` owned by **alice**, **alice** transfers it to **bob**, and the ACS is queried back as **bob** to prove the move landed on-ledger. Zero config — it defaults to a LocalNet `a-validator-1` slot. Built on **Daml codegen 0.4.0-preview.2** + **Canton ledger 0.4.0-preview.1** against **LocalNet 0.6.11**. 🎉

### 🎯 What it shows

- **The full round-trip** — `create → exercise Transfer → query ACS`, each step over the real gRPC Ledger API, printing contract IDs so you can watch alice's asset become bob's. 🔁
- **The 0.4.0 client in anger** — writes go through the capability-split **`ILedgerWriter`** (the generated `Asset` extension methods target it); ACS reads come back as **`AcsSnapshotEntry<T>`** snapshots, including the new **`StreamError`** case that surfaces a failed stream loudly instead of quietly ending. 📼
- **The `readAs` escape hatch** — 0.4.0's generated `Transfer` wrapper no longer carries `readAs`, so the transfer re-creates the `Asset` with stakeholders visible to **bob** but *not* the submitting party via **`TryCreateOneByExerciseAsync`** with a `SubmitterInfo(actAs: alice, readAs: {bob})` — the highest-level typed API that can still carry `readAs`. 🔑
- **Fail-loud preflight** — an unreachable LocalNet prints a clear diagnostic and exits `1`, never a silent no-op. 🚨

### ▶️ Run it

```sh
./scripts/codegen.sh                 # dpm build → dpm codegen-cs
dotnet build MiniDemo.slnx
dotnet run --project src/MiniDemo    # zero-config; defaults to a-validator-1
```

Needs a Canton **LocalNet 0.6.11** up (JSON `:11975` / gRPC `:11901`) and the `dpm` toolchain. LocalNet runs on Docker — budget **Docker ≥ 27 + Compose ≥ 2.27 and ~16 GB RAM**. Any endpoint, party, or token override rides a `CANTON_LOCALNET_*` env var — but the happy path needs none.

### 🧪 Under the hood

- Generated Daml bindings are committed under `src/MiniDemo.Contracts/Generated` — regenerate any time with `scripts/codegen.sh` (pinned to `dpm-codegen-cs:0.4.0-preview.2`).
- Unit tests live in `tests/MiniDemo.Tests` (with coverage) and fake the ledger, so the suite runs green with no LocalNet.
- The README quickstart mirrors a real run — party IDs in their true `<hint>-<hex>::<namespace>` shape and ACS amounts at full `Decimal` scale.

📖 Start at the [README](https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/blob/main/README.md) — it walks the whole Daml → codegen → run loop.

[Unreleased]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.8.2...HEAD
[0.8.2]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.8.1...v0.8.2
[0.8.1]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.8.0...v0.8.1
[0.8.0]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.7.1...v0.8.0
[0.7.1]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.7.0...v0.7.1
[0.7.0]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.7.0-preview.1...v0.7.0
[0.7.0-preview.1]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.6.0...v0.7.0-preview.1
[0.6.0]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.6.0-preview.4...v0.6.0
[0.6.0-preview.4]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.6.0-preview.3...v0.6.0-preview.4
[0.6.0-preview.3]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.6.0-preview.2...v0.6.0-preview.3
[0.6.0-preview.2]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/compare/v0.4.0-preview.1...v0.6.0-preview.2
[0.4.0-preview.1]: https://github.com/peacefulstudio/canton-dotnet-sdk-mini-demo/releases/tag/v0.4.0-preview.1
