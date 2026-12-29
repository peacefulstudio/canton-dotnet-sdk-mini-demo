# Quickstart details

Prerequisites, LocalNet configuration, the run commands and the expected output of the demo.

Back to the [README](../../README.md).

## Prerequisites

| Tool | Version | Why |
|------|---------|-----|
| **.NET SDK** | major version **11** (`11.0.100` or a later `11.x`) | builds and runs the app (`dotnet --version`); `global.json` accepts no other major, older or newer |
| **dpm** (Daml Package Manager) | `>= 1.1.0` | `dpm install package` fetches Git-linked DARs for `dpm build`; `Dpm` mode also runs `dpm codegen-cs`, which needs the `oci://` component syntax and, from `1.0.20`, verifies component digests on a cache hit |
| **JDK** (`Dpm` mode only) | `17+` | `dpm codegen-cs` runs a JVM helper to decode the DAR; the default `Standalone` mode needs no JDK |
| **Docker + Compose** | Docker `>= 27`, Compose `>= 2.27` | runs the Canton LocalNet stack (`make up`); budget ~16 GB RAM for it |
| **Canton LocalNet** | running | the ledger the demo talks to — this repo does **not** start one |
| **PQS** (optional) | `make up PQS=true` in `canton-localnet` | starts the scribe projector + Postgres read model for section 6 on `a-validator-1`, `b-validator-1` and `c-validator-1` (ready once `docker logs pqs-a-validator-1 2>&1 \| grep "Contract filter"` prints a line); without it, section 6 detects the missing database instantly and moves on |

### Get the .NET 11 SDK

`global.json` pins SDK `11.0.100` and rolls forward within 11.x only (`rollForward: latestMinor`). Any other
major version, older or newer, fails with `A compatible .NET SDK was not found`. Run `dotnet --version` inside
the clone to see which SDK it resolves.

If your package manager installs a different major, install .NET 11 next to it with Microsoft's script:

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 11.0
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet --version                     # 11.0.x
```

On macOS the Homebrew `dotnet-sdk` cask follows the newest major, so once a newer major ships it no longer
installs .NET 11. Use the script above, or a versioned cask such as `dotnet-sdk@11` if Homebrew lists one
(`brew search dotnet-sdk`). Keep `rollForward: latestMinor` as is: `latestMajor` lets the build pass on a newer
SDK, but `dotnet run` can then exit `150` (the .NET 11 runtime is not found) unless `DOTNET_ROLL_FORWARD=Major` is set.

### Get dpm and the Daml SDK

The SDK 3.7.1 installer includes a launcher that supports GitLinks. For selective DAR fetches and
cache verification, CI uses [dpm 1.1.5](https://github.com/digital-asset/dpm/releases/tag/1.1.5).
To use the same launcher locally, put the extracted binary's directory first on `PATH` after
`dpm install 3.7.1` and before installing the package dependencies.

```bash
curl -sSL https://get.digitalasset.com/install/install.sh | sh -s -- 3.7.1
export PATH="$HOME/.dpm/bin:$PATH"
dpm --version               # expect 1.1.1-snapshot-20261102.208.0.v13b5087
dpm install 3.7.1           # the SDK this demo builds against
(cd daml && dpm install package)  # fetch the DARs pinned in daml/daml.yaml
```

Bring up a LocalNet from [`peacefulstudio/canton-localnet`](https://github.com/peacefulstudio/canton-localnet)
(`make up`). Against a **stock local LocalNet, no configuration is needed** — every endpoint defaults to
the `a-validator-1` slot (JSON Ledger API `http://localhost:11975`, gRPC `http://localhost:11901`, the
local Keycloak realm, and the demo client credentials). On startup the demo prints exactly which
endpoints it is targeting.

To target a different validator/slot, set `CANTON_LOCALNET_PROFILE`; every value below is an **optional
override** (all default to the local `a-validator-1` slot):

```bash
export CANTON_LOCALNET_PROFILE=c-validator-1    # a-validator-1 (default) … d-validator-1, sv-validator-1
export CANTON_LOCALNET_JSON_API_URL=...         # JSON Ledger API base URL (bootstrap + REST transport)
export CANTON_LOCALNET_TOKEN_URL=...            # OAuth2 token endpoint
export CANTON_LOCALNET_CLIENT_ID=...
export CANTON_LOCALNET_CLIENT_SECRET=...
export CANTON_LOCALNET_AUDIENCE=...             # optional
export CANTON_LOCALNET_SCOPE=...                # optional
export CANTON_LOCALNET_LEDGER_GRPC=...          # gRPC Ledger API (default http://localhost:11901, the a-validator-1 port)
export CANTON_LOCALNET_VALIDATOR_USER_ID=...    # set only when the validator's ledger user isn't the default
export CANTON_LOCALNET_A_VALIDATOR_1_PQS_CONNECTION_STRING=...  # PQS Postgres connection string; the name follows the slot (C_VALIDATOR_1 for c-validator-1, …)
export CANTON_LOCALNET_A_VALIDATOR_1_PQS_PORT=...               # only the Postgres host port (default 5432); ignored when the connection string above is set
```

`make up` in `canton-localnet` is a plain `docker compose up -d` and prints none of these values. A
slot's validator ledger user id is the `AUTH_<SLOT>_VALIDATOR_USER_ID` entry (for example
`AUTH_C_VALIDATOR_1_VALIDATOR_USER_ID`) in that repository's
`compose/modules/keycloak/env/<slot>/on/oauth2.env`. The demo targets a **single-synchronizer**
validator (one Daml module, one program). For a non-default slot the gRPC address still defaults to the
`a-validator-1` port, so set `CANTON_LOCALNET_LEDGER_GRPC`. The port is the slot's two-digit prefix followed by `901`:

| Slot | `sv-validator-1` | `a-validator-1` | `b-validator-1` | `c-validator-1` | `d-validator-1` |
|---|---|---|---|---|---|
| gRPC Ledger API | `http://localhost:10901` | `http://localhost:11901` | `http://localhost:12901` | `http://localhost:13901` | `http://localhost:14901` |

Every slot's validator ledger user id has a default in the `canton-localnet` testing
package, so `CANTON_LOCALNET_VALIDATOR_USER_ID` is only for a rotated id. An unknown `CANTON_LOCALNET_PROFILE` makes the demo stop before it touches the ledger and exit `78` (so does a missing built `.dar`, or a `MINI_DEMO_DAR` that points nowhere), as does `sv-validator-1` until you set its token URL, client id and client secret (it has no defaults for them).

PQS follows the slot too: the demo reads the Postgres database `pqs-<slot>` (for example `pqs-c-validator-1`) on the same host, port and credentials as the default, or the connection string in `CANTON_LOCALNET_<SLOT>_PQS_CONNECTION_STRING`. If your LocalNet publishes Postgres on a host port other than `5432`, set only `CANTON_LOCALNET_<SLOT>_PQS_PORT` (for example `5433`) instead of writing the whole connection string; the connection string wins when both are set. `make up PQS=true` starts PQS for `a-validator-1`, `b-validator-1` and `c-validator-1` (`make up PQS_SLOTS=sv` starts it for `sv-validator-1`), and Postgres creates a slot's `pqs-<slot>` database only when that slot's PQS is on. A slot whose PQS is not running, such as sv after `make up PQS=true`, has no database, and the connection fails with `database "pqs-<slot>" does not exist` (SQLSTATE `3D000`); `d-validator-1` has no PQS at all, so the same applies. A Postgres volume kept from an older LocalNet release can still hold an empty database for such a slot (no tables, no `active` function) until `canton-localnet down --volumes`, and the read then fails with SQLSTATE `42883` or `42P01`. The demo treats all of these alike: section 6 reports PQS as not available and moves on (or exits `69` under `--require-pqs`).

> **No private feed, token, or credential is needed to build.** Every SDK package restores from
> **public nuget.org** — `NuGet.config` lists `nuget.org` only. `dotnet restore` / `dotnet build`
> work on a clean machine with zero secrets.

## Run it

Two commands (each also wrapped by a `make` target):

```bash
dotnet build MiniDemo.slnx           # 1. Daml → DAR → C# bindings → the .NET solution   [make build]
dotnet run --project src/MiniDemo    # 2. run the integration test (needs a running LocalNet; env vars optional) [make run]
```

Pass `--require-pqs` to step 2 (`dotnet run --project src/MiniDemo -- --require-pqs`, or
`REQUIRE_PQS=1 make run`; `true` and `yes` work too, while `0`, `false`, `no` or empty leave it off) to make section 6 gate on PQS reaching full projection — see
[Troubleshooting](troubleshooting.md) for what that changes about the exit code. The demo exits `69`
when the requirement is not met, but `make` reports `Error 69` and exits `2` itself, so check for `69` with `dotnet run` directly.
The demo accepts no other argument: a typo such as `--require-pq` stops it before it touches the ledger, with exit `78` and the usage.

**Windows:** CI tests Linux only, so Windows is not covered. The `make` targets assume a Unix shell, so on
Windows call the `dotnet` commands directly.

Nothing generated is committed: `dotnet build` compiles the DAR and the bindings, and copies the DAR next
to the demo assembly, so `dotnet run` finds it (or set `MINI_DEMO_DAR` to an existing `.dar`). Re-run step 1
whenever you change `Asset.daml`.

### Two ways to generate the bindings

```bash
dotnet build MiniDemo.slnx                              # Standalone (default): bundled decoder, no JDK   [make build]
dotnet build MiniDemo.slnx -p:DamlCodegenMode=Dpm       # dpm codegen-cs: needs dpm >= 1.1.0 and a JDK   [make build-dpm]
```

Both generate the same bindings. Choose `Dpm` when `Standalone` cannot read your DAR, for example one built
for Daml-LF 1.x. [How it works](how-it-works.md#stage-1--codegen-daml--c) has the detail.

<details>
<summary><b>Expected output</b> (party IDs, contract IDs and ledger offsets differ per run and are shortened with <code>…</code> here; the amounts do not)</summary>

```text
Targeting Canton LocalNet (AValidator1). Values default to a local LocalNet; override any via CANTON_LOCALNET_* env vars:
  CANTON_LOCALNET_JSON_API_URL   http://localhost:11975/
  CANTON_LOCALNET_LEDGER_GRPC    http://localhost:11901
  CANTON_LOCALNET_TOKEN_URL      http://localhost:8082/realms/AValidator1/protocol/openid-connect/token
  CANTON_LOCALNET_CLIENT_ID      a-validator-1-validator
== 1. Bootstrap ==
Uploading DAR: …/src/MiniDemo/bin/Debug/net11.0/daml.dar
DAR upload outcome: Uploaded
issuer = issuer-89189719140d::1220…
alice  = alice-89189719140d::1220…
bob    = bob-89189719140d::1220…
Granted act-as (issuer/alice/bob) to ledger user … (leased — revoked when the run completes or fails)

== 2. Issuance — instruments, a transfer factory and a mint by key ==
  create   Instrument(issuer, GOLD) over gRPC -> 00…
             (TryCreateAsync, outcome pattern-matched)
  create   Instrument(issuer, SILVER) over REST -> 00…
             (TryCreateAsync(...).OneOrThrowAsync)
  create   AssetTransferFactory(issuer, users = alice, bob) over gRPC -> 00…
  mint     42 GOLD to alice, by key (issuer-89189719140d::1220…, GOLD) over gRPC -> 00…

== 3. Token Standard V2 two-step transfer — alice -> bob ==
  propose  alice -> bob, 42 GOLD via TransferFactory_Transfer over gRPC -> pending 00…
             (requestedAt 2026-10-01 10:03:20Z <= now < executeBefore 2026-10-01 11:04:20Z)
  acs      alice: 42 GOLD 🔒  locked by issuer-89189719140d::1220… until 2026-10-01 11:04:20Z (transfer to bob-89189719140d::1220…)
             (00…, read as an IHolding view over gRPC)
  pqs      alice: 42 GOLD 🔒  locked by issuer-89189719140d::1220… until 2026-10-01 11:04:20Z (transfer to bob-89189719140d::1220…)
             (the same pending holding, read from the Postgres read model)
  disclose issuer reads the locked holding's typed Disclosure from its gRPC ACS query (1051 bytes) and hands it to bob off-ledger
  accept   bob accepts over REST, the locked holding attached as a disclosed contract -> completed, bob holds 00…
  observe  gRPC update stream (2777, 2783] delivered Created 00… to bob at offset 2781 (1 event(s) read)
  observe  REST update stream (2777, 2783] delivered Created 00… to bob at offset 2781 (1 event(s) read)
  mint     10 GOLD to bob, by key (issuer-89189719140d::1220…, GOLD) over gRPC -> 00…
  supply   TotalSupply by key (issuer-89189719140d::1220…, GOLD) over gRPC = 52 (42 accepted by bob + 10 minted to bob)

== 4. Cross-transport verification ==
  gRPC reads back the Asset written over REST (00…): same key (issuer-89189719140d::1220…, GOLD), same IHolding view 42 GOLD
  gRPC reads back the Asset written over gRPC (00…): same key (issuer-89189719140d::1220…, GOLD), same IHolding view 10 GOLD
  REST reads back the Asset written over REST (00…): same key (issuer-89189719140d::1220…, GOLD), same IHolding view 42 GOLD
  REST reads back the Asset written over gRPC (00…): same key (issuer-89189719140d::1220…, GOLD), same IHolding view 10 GOLD

== 5. Failure lane — expected rejections as typed values ==
  gRPC submit create Asset(issuer, issuer, DEDUP-gRPC-…) as command mini-demo-dedup-gRPC-… (deduplicated for 5 min)
  gRPC committed
  gRPC submit the same command id again (rejection read from the DamlError outcome)
  gRPC rejected as expected: DUPLICATE_COMMAND (category InvalidGivenCurrentSystemStateResourceExists)
  REST submit create Asset(issuer, issuer, DEDUP-REST-…) as command mini-demo-dedup-REST-… (deduplicated for 5 min)
  REST committed
  REST submit the same command id again (rejection read from the LedgerOperationException)
  REST rejected as expected: DUPLICATE_COMMAND (category InvalidGivenCurrentSystemStateResourceExists)

== 6. PQS read model ==
  PQS projected 2 of 2 Asset contract(s) owned by bob (WHERE owner = ? and LIMIT pushed into Postgres — the participant is never queried):
             00… name=GOLD amount=42.0000000000
             00… name=GOLD amount=10.0000000000
  PQS projected 2 of 2 of them as IHolding views (the interface view, decoded without naming the Asset template):
             00… owner=bob-89189719140d::1220…, admin=issuer-89189719140d::1220…, instrument=GOLD, amount=42.0000000000
             00… owner=bob-89189719140d::1220…, admin=issuer-89189719140d::1220…, instrument=GOLD, amount=10.0000000000

Done — one set of generated bindings drove 2 transports (gRPC and REST) through a Token Standard V2 two-step transfer against one ledger.

Done in 10s
```

On startup the program prints the LocalNet endpoints it will target; if LocalNet isn't reachable it
prints `Canton LocalNet is not reachable, or is not ready yet (…)` with a hint and exits `1` — it never silently no-ops.
Every run that gets past the configuration check, successful or not, ends with a `Done in <N>s` line holding its run time.

Only the identifiers and timestamps move between runs. Every run allocates fresh parties — note the
per-run suffix on `issuer-…` / `alice-…` / `bob-…` — so the contract ids and those suffixes differ
each time, but the amounts are fixed: alice's pending holding is always **42 GOLD 🔒**, the total
supply is always **52**, section 3 always prints **2** `observe` lines (one per transport, with the same offset), and section 4 always prints **4** lines — two readers × two of bob's
holdings, each with a matching key and view. A different amount or count is a real divergence, not
run-to-run noise. The `requestedAt` line sits one minute before the proposal and `executeBefore` one
hour after it; the minute absorbs clock skew between your machine and the participant.

Section 6 and the `pqs` line of section 3 are the exception to that rule by default: they are
**observational, not asserted**. If PQS is unreachable they print a one-line "not available" hint
and move on; if it's reachable but still catching up, they poll for up to 120s and report a partial
count or a timeout hint instead of failing. Neither a hint, a partial count, nor the projected count
itself changes the exit code — only sections 1-5 do that, unless `--require-pqs` is passed. With that
flag, an unavailable or a timed-out-with-nothing outcome exits `69` right away — from section 3 if the pending-holding read fails first, leaving alice's proposal pending, otherwise from section 6; a partial outcome keeps
polling until it either reaches `N of N` on both queries or exhausts the same 120s budget, and in the
latter case also exits `69` instead of `0`.

Reproducing this output needs LocalNet [`v0.10.6-1`](https://github.com/peacefulstudio/canton-localnet/releases/tag/v0.10.6-1)
or later (Splice 0.10.6, Canton 3.7.7). SDK 0.8.3 supports Canton 3.7 only, and the `v0.9.x` releases run Canton 3.6.
</details>

## See the whole run as one trace

Set `OTEL_EXPORTER_OTLP_ENDPOINT` and the demo exports its traces over OTLP (gRPC), with every SDK span of the run (gRPC, JSON API and PQS) under one `mini-demo run` parent. With the variable unset, nothing is exported and the output and exit codes are unchanged.

```bash
make up PQS=true OBS=true            # in canton-localnet: LocalNet with PQS and the observability stack
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:14001 dotnet run --project src/MiniDemo
```

The OTLP gRPC port 14001 is published to the host by canton-localnet `v0.9.3-1` or later; on earlier releases, point the endpoint at an OTLP collector you run yourself.

Then open Grafana at <http://localhost:3030>, go to Explore, pick the Tempo data source and search for the service `mini-demo`.
