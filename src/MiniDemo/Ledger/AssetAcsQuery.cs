// Copyright 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

using Daml.Ledger.Abstractions;
using Daml.Ledger.Abstractions.Extensions;
using Daml.Runtime.Commands;
using Daml.Runtime.Contracts;
using Daml.Runtime.Data;
using Daml.Runtime.Stdlib;
using DemoAsset = MiniDemo.Asset.Asset;

namespace MiniDemo;

internal static class AssetAcsQuery
{
    public static async Task<IReadOnlyList<AssetSnapshot>> QueryForPartyAsync(
        ILedgerClient ledgerClient, Party party, CancellationToken ct)
    {
        var assets = await ledgerClient.SnapshotAsync(
            DemoAsset.Key, new SubmitterInfo(party), cancellationToken: ct);
        return assets.Select(AssetSnapshot.From).ToList();
    }
}

internal sealed record AssetSnapshot(ContractId<DemoAsset> ContractId, string Owner, string Name, decimal Amount, AssetKey Key)
{
    public static AssetSnapshot From(Contract<DemoAsset, Tuple2<Party, string>> contract) =>
        new(contract.Id, contract.Data.Owner.Value, contract.Data.Name, contract.Data.Amount, AssetKey.From(contract.Key.Value));

    public string Describe() => $"owner={Owner}, name={Name}, amount={Amount}, key={Key}";
}

