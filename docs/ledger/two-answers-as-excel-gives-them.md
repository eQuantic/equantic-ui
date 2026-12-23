- **2026-12-23 · MOD and TEXTJOIN answer what Excel answers at their edges** (#2776): measured in Excel for the web, `MOD`
  is `#NUM!` from a quotient of 1,125,900,000,000 on either side of zero, where the engine answered a remainder no double
  holds, and `TEXTJOIN` takes an empty cell of its delimiters in its turn and writes nothing there, where it left the cell
  out of the turns. The texts an argument computes for each cell of a range hold up to 67,108,864 characters together,
  and past it the answer is `#NUM!` on every target: a browser answered thirty billion of them and .NET ran out of memory.
