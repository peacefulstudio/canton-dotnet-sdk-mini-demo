#!/usr/bin/env bash
# Copyright 2026 Peaceful Studio OÜ
# SPDX-License-Identifier: Apache-2.0

set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DAML_DIR="${REPO_ROOT}/daml"
BASE_NAME="canton-mini-demo"

hash="$(
  {
    find "${DAML_DIR}/daml" -type f -name '*.daml' | LC_ALL=C sort | while IFS= read -r f; do
      echo "FILE:${f#"${DAML_DIR}/"}"
      cat "${f}"
    done
    grep -v '^name:' "${DAML_DIR}/daml.yaml"
    if [[ -d "${DAML_DIR}/dars" ]]; then
      find "${DAML_DIR}/dars" -type f -name '*.dar' | LC_ALL=C sort | while IFS= read -r f; do
        echo "DAR:${f#"${DAML_DIR}/"}"
        cat "${f}"
      done
    fi
  } | shasum -a 256 | awk '{print $1}' | cut -c1-12
)"

echo "${BASE_NAME}-h${hash}"
