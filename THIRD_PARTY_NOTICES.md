# Third-party notices

## Mem Reduct memory-management approach

- Original project: [Mem Reduct by Henry++](https://github.com/henrypp/memreduct)
- Copyright (c) 2011–2026 Henry++
- License: GNU General Public License version 3 (GPL-3.0).
- Adaptation: `src/MemoryCleaner.cs` implements selected native memory-list operations in C# for ModeSwitch's existing Dashboard. It is **not** the original Mem Reduct executable or a drop-in, full-featured replacement.
- The upstream implementation includes operations such as standby-list purging, working-set cleanup and modified-page cleanup. ModeSwitch intentionally excludes disk-cache flushing, registry-cache flushing, automatic memory purging and most aggressive options.
- Attribution does not imply endorsement or affiliation by Henry++.

Because of this code adaptation, ModeSwitch is distributed under GPL-3.0 as documented in the root `LICENSE` file. Recipients may inspect, modify and redistribute covered source under the GPL terms.
