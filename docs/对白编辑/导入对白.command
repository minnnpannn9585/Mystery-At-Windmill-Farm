#!/bin/sh
set -eu
cd "$(dirname "$0")/../.."
exec python3 -B scripts/dialogue_workbook.py apply
