# what failed in a log, without the stacks
grep -v '^\[xUnit\|^\s*at \|^\s*Passed\|^\s*$' "$1" | cut -c1-900
