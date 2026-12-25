#!/usr/bin/env bash
# The same checks as tests.yml, on the exact commit being released.
set -euo pipefail
source .github/scripts/good-games/setup.sh
python3 .github/scripts/good-games/ios_version.py
(cd packages && sha256sum -c SHA256SUMS)
install_dotnet
dotnet build Good.Draw.slnx -c Release
dotnet test --solution Good.Draw.slnx -c Release --no-build
dotnet run --project eng/Good.Draw.Authoring -c Release --no-build -- check
