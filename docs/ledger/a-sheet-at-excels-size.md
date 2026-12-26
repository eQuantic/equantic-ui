- **2026-12-23 · A sheet keeps its cells, and its copies are cheap, at Excel's size** (#2268, #2269): an insert of rows
  or columns that would push a cell past the sheet's last line is refused, as Excel refuses it, where it wrote the cell
  over the next row's first one, since past XFD the two share a key, and `SheetController.Insert` and `Delete` answer
  whether they did anything. Their undo gives back the lines and their sizes, and a paste's gives back the size the
  sheet had. A copy costs what the selection holds: on a sheet of 100,000 rows by 100 columns with twenty cells in use,
  ⌘A and ⌘C took 1.8 seconds in .NET and 2.6 in a browser's engine, and take a tenth of a millisecond. An empty cell
  copies as an empty line, as Excel's does, so pasting it clears a cell.
