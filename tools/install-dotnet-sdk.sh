#!/usr/bin/env bash
# FR #323: install pinned .NET 8 SDK on Linux cloud / build seats (idempotent).
set -euo pipefail

DOTNET_INSTALL_DIR="${DOTNET_INSTALL_DIR:-/usr/local/dotnet}"
DOTNET_SDK_VERSION="${DOTNET_SDK_VERSION:-8.0.416}"
DOTNET_BIN="${DOTNET_BIN:-/usr/local/bin/dotnet}"

if command -v "${DOTNET_BIN}" >/dev/null 2>&1; then
  installed="$("${DOTNET_BIN}" --version 2>/dev/null || true)"
  if [[ "${installed}" == "${DOTNET_SDK_VERSION}"* ]]; then
    echo "dotnet ${installed} already on PATH (${DOTNET_BIN})"
    exit 0
  fi
fi

if [[ -x "${DOTNET_INSTALL_DIR}/dotnet" ]]; then
  installed="$("${DOTNET_INSTALL_DIR}/dotnet" --version 2>/dev/null || true)"
  if [[ "${installed}" == "${DOTNET_SDK_VERSION}"* ]]; then
    if [[ ! -x "${DOTNET_BIN}" ]]; then
      sudo ln -sf "${DOTNET_INSTALL_DIR}/dotnet" "${DOTNET_BIN}"
    fi
    echo "dotnet ${installed} already in ${DOTNET_INSTALL_DIR}"
    exit 0
  fi
fi

tmp="$(mktemp -d)"
trap 'rm -rf "${tmp}"' EXIT
curl -fsSL https://builds.dotnet.microsoft.com/dotnet/scripts/v1/dotnet-install.sh -o "${tmp}/dotnet-install.sh"
chmod +x "${tmp}/dotnet-install.sh"
sudo mkdir -p "${DOTNET_INSTALL_DIR}"
sudo "${tmp}/dotnet-install.sh" --version "${DOTNET_SDK_VERSION}" --install-dir "${DOTNET_INSTALL_DIR}"
sudo ln -sf "${DOTNET_INSTALL_DIR}/dotnet" "${DOTNET_BIN}"

"${DOTNET_BIN}" --version
"${DOTNET_BIN}" --list-sdks