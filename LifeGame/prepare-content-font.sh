#!/usr/bin/env bash
set -euo pipefail

CONTENT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/Content"
FONT_PATH="$(fc-match -f '%{file}' 'Noto Sans' | head -n 1)"

if [[ -z "${FONT_PATH}" || ! -f "${FONT_PATH}" ]]; then
  echo "Noto Sans was not found. Install the Noto Sans font package and retry." >&2
  exit 1
fi

cp "${FONT_PATH}" "${CONTENT_DIR}/Noto Sans.ttf"
echo "Prepared MonoGame font from: ${FONT_PATH}"
