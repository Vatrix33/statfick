#!/usr/bin/env bash
# w.sh <file> <mark>: waits up to 112 s for the mark in the file, then prints the file
for i in $(seq 1 56); do grep -q "$2" "$1" 2>/dev/null && break; sleep 2; done; cat "$1" | tail -${3:-40}
