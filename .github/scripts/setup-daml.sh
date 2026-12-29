#!/usr/bin/env bash
# Copyright 2026 Peaceful Studio OÜ
# SPDX-License-Identifier: Apache-2.0

set -euo pipefail

# Use the standalone release until the SDK installer ships dpm >= 1.1.5.
# SDK installation can repoint ~/.dpm/bin/dpm, so keep the CI launcher separate.
version=1.1.5
sha256=68a985a49d056292c58e41c37fc69c1ac9e442f83bb6bd74e03b93388a17447f
bin="${RUNNER_TEMP}/dpm-bin"
archive="${RUNNER_TEMP}/dpm-${version}-linux-amd64.tar.gz"
mkdir -p "${bin}"
curl -fsSL --retry 3 "https://github.com/digital-asset/dpm/releases/download/${version}/${archive##*/}" -o "${archive}"
echo "${sha256}  ${archive}" | sha256sum -c -
tar -xzf "${archive}" -C "${bin}" dpm
export PATH="${bin}:${PATH}"
echo "${bin}" >> "${GITHUB_PATH}"

dpm install 3.7.1
installed="$(dpm --version | awk '/^version:/ {print $2; exit}')"
if [[ "${installed}" != "${version}" ]]; then
  echo "::error::Expected dpm ${version}, got ${installed:-<none>}"
  exit 1
fi

# Install can rewrite a branch or tag to a commit. Check both manifests before building.
(cd daml && dpm install package)
(cd daml/test && dpm install package)
git diff --exit-code -- daml/daml.yaml daml/test/daml.yaml
