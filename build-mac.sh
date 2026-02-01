#!/usr/bin/env bash
# Build on macOS: Core + Importer + App (iOS + MacCatalyst only; skip Windows to avoid SDK resolution on Mac).
# Usage: ./build-mac.sh [extra dotnet build args]
dotnet build PdfDictionary.sln -p:BuildMacOnly=true "$@"
