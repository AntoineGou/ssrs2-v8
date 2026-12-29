# SSRS2's V8 for ClearScript

ClearScript as [SSRS2](https://ssrs2.net) builds it, around V8 15.6.75.33, with changes that make the scripts of the
pages SSRS2 prints faster (charts, dates and numbers above all): ClearScript 7.5.1.1's native V8 library, one a
runtime (`SSRS2.ClearScriptV8.<rid>`), and its two managed assemblies (`SSRS2.ClearScript.Core.dll`,
`SSRS2.ClearScript.V8.dll`). It is a changed build under its own names: the assemblies, the namespaces
(`SSRS2.ClearScript`, where ClearScript has `Microsoft.ClearScript`) and the library's file name, with ClearScript's API
otherwise. An application can hold it beside ClearScript's own packages, and none of its files passes for Microsoft's.
Until release ssrs2.26 the library alone was built here, under ClearScript's file name, for use with the
`Microsoft.ClearScript.V8` 7.5.1.1 package.

On SSRS2's 300-page test report (a chart a page, drawn by Chart.js), its scripts took 815 ms against 1,419 ms with
ClearScript's own library (V8 14.7), and the whole report 1,458 ms against 2,063 (warm, on an M-series Mac), with the
same output byte for byte.

## The managed assemblies

Since release ssrs2.27 a release carries `ClearScript.managed.zip`: `SSRS2.ClearScript.Core.dll` and
`SSRS2.ClearScript.V8.dll` (`lib/net8.0`, for .NET 8 and later), built by `build-managed.sh` from ClearScript 7.5.1.1's
sources (`SSRS2.ClearScript.V8` needs Newtonsoft.Json 13.0.3, as ClearScript's package does). Beside the names, which
the script changes in every source, `patches/clearscript-managed` changes:

- no ICU data assembly: the libraries built here carry V8's ICU data, and the 10 MB `ClearScript.V8.ICUData.dll`, read
  into memory at each process's start, is neither referenced nor shipped;
- a compiled script's digest is worked out only for a CommonJS module, the one kind of document that reads it
  (ClearScript hashed every script's whole text at each compile);
- two parameters marked `scoped`, which the compiler's by-reference rules ask for when the target is .NET 7 or later;
- no internal global (`0002-no-internal-global.patch`): ClearScript's init script defined
  `EngineInternal` on every context's global object, not configurable, where every script saw it; its object is now
  the init script's result, held by the managed engine. The native library still reads it by that name, once a
  context, the first time it needs it, and keeps it: the engine has it read at once (it takes a generator object, which
  is such a time) and deletes the global before any other script runs. `ExecuteCommand` reaches it through the held
  object. The init script is strict, so no script gets one of its functions as a caller or from a stack trace.
- one client for a debug agent (`0003-debug-agent-one-client.patch`): `V8Settings.DebugAgentOneClient` (static, false by
  default, ClearScript's way) makes an agent stop listening as its first client connects, and its port stays closed for
  the agent's life, after that client leaves too: no other local process reaches a debugged page's isolate.
  Process-wide, as the native side makes an agent through a callback that sees no runtime's flags. `test/Smoke` connects
  a client, is refused a second, and is refused again after the first leaves; without the setting the port accepts
  again.
- the init step's result disposed (`0004-init-step-result-disposed.patch`): 0002's step (the generator object's `next()`)
  answers an object, `{ value, done }`, which was left to its finalizer: its handle kept the engine's context in V8's
  heap after the engine's disposal until .NET's collector came. Disposed at once, a disposed engine's context goes with
  V8's collections alone. `test/Smoke` makes and disposes engines and counts the native contexts in a heap snapshot.
- native AOT (`0005-aot.patch`): host and script objects no longer derive from `DynamicObject` (C#'s `dynamic` access to
  them is gone; the members ClearScript's own binders use stay), and the members that reach types by reflection carry
  trimming and AOT annotations, so that an application published with native AOT that uses these assemblies gets no
  warning from them.

The assemblies are not strong-named. The version they and the libraries state stays ClearScript's, 7.5.1.1: the
managed side checks the library's against its own. The workflow's tests load each library through these assemblies.

## What it changes

V8, in order (`patches/v8`): `0001-clearscript-7.5.1.1-port.patch`, ClearScript 7.5.1.1's own V8 changes ported to
15.6 (its host objects, interrupts, ICU data from memory...), then `0002-ssrs2.patch`, SSRS2's, below, then
`0003-windows-layouts.patch`, V8 15.6's object layouts made to agree with its Torque layouts under Microsoft's C++
library and layout rules (a configuration Chrome does not build: pointers uncompressed, the system's C++ library),
then `0004-eval-cache-by-context.patch`: V8's eval cache is keyed by the native context too (its id, which V8 gives
each context for the embedder's metrics, `Isolate::GetOrRegisterRecorderContextId`, holding the context weakly).
Indirect eval and the Function constructor are keyed by the context's closure, whose SharedFunctionInfo every context
shares, so a context got the code an earlier one had compiled from the same text, its script's eval origin (which
dynamic import's referrer and the stack read) the earlier context's: an `import()` in a later document's `new Function`
resolved against another document's base. A page calling `new Function` in a loop keeps hitting: the key gains one
number, compared first. Then `0005-immutable-proto-undetectable-typeof.patch`: `v8::ssrs2::SetImmutableProto(object)`
(`include/v8-ssrs2.h`, a header of its own so that only `api.cc` is compiled again) makes an existing object's prototype
immutable, its map copied with V8's immutable prototype bit and migrated as a prototype's map change is
(`ObjectTemplate::SetImmutableProto` gives only a template's new objects the bit: WebIDL's global prototype chain is
linked by a host's scripts after the context exists); and `typeof` answers "undefined" for an undetectable object that has
a named interceptor (ClearScript's `typeof` answered "object" for any object with one before it looked at undetectable,
as `Object::TypeOf` does not). Then `0006-prototype-setup.patch`: `v8::ssrs2::SetPrototypeSetupMode(on)` (for the calling
thread) leaves a prototype whose properties change in dictionary mode rather than making it fast again after each
change, as V8 does once inline caches used it (`JSObject::ReoptimizeIfPrototype`, linear in its properties each time: a
host redefining every member of its used prototypes, WebIDL's shapes, took n * n), and `v8::ssrs2::OptimizePrototype(object)`
makes an object changed so fast again, once (a prototype V8 keeps fast as V8 does, any other dictionary-mode object too:
a dictionary holds the same members in about twice the memory). Only how fast properties are found changes. Then
`0008-page-environment.patch` (`0007` is a build setting, below): what a page's scripts see of time, place and chance,
set by the embedder for each document (`include/v8-ssrs2.h`). `v8::ssrs2::SetClock(isolate, clock, origin, step)`:
`Date.now()`, `new Date()` and `Date()` read origin + `*clock` milliseconds, floored, after moving `*clock` on by step
(what a read takes; the embedder's event loop moves it too, and a null clock reads origin + 1). `SetTimeZone(isolate,
name)`: local time, Date's string forms and Intl's default zone in an IANA zone (UTC when empty, as before; a name ICU
does not know is refused and the zone left as it was); while local time is UTC the optimizing compilers still fold a
date's fields, and code they compiled then reads the right fields once the zone changes. The date getters' builtin
compares the isolate's cache stamp, a 32-bit integer, with the date's as a small integer: compared as loaded, a 32-bit
library read a date's fields of the zone before once the stamp was twice the date's, and a 64-bit one never read them
cached. `SetDefaultLocale(isolate,
tag)`: Intl's and the toLocale methods' default locale (en-US when empty; a tag ICU cannot read is refused, a locale it
lacks taken as en-US until 0014, refused since). The toLocaleString methods of numbers and dates keep their formatters by locales and options
(256 at most, let go when the zone or the locale changes, each option read once and copied only for a formatter made):
V8 keeps one only for a call without options and formats numbers with a copy of it, which ICU never compiles (10
microseconds a call). `SeedRandom(context, seed)`: `Math.random` a context's own xorshift128 (four 32-bit words, each
double made of two draws: the generator SSRS2's .NET side draws alike), a context never seeded drawing as from seed 0.
The clock, the zone and the locale are the isolate's (one document runs in an isolate at a time, its frames with it);
the seed is a context's. Then `0009-windows-aligned-allocation.patch`: on Windows an aligned allocation whose first
attempt comes back misaligned is asked of the system in one call (`VirtualAlloc2` with an address requirement, Windows
10 1803); where that function is missing the old way is tried 64 times, not 3. V8 allocated a padded region, freed it
and allocated again at the aligned address inside it ("We might not get the reduced allocation due to a race"): another
thread's allocation takes the freed region, and after three lost races the allocation failed in an address space that
was nearly empty. V8's heap pages come with a random hint and a second try; a page of the C++ heap (cppgc: 128 KB
aligned to 128 KB) is asked with no hint and once, and a 32-bit process takes each from the system (64-bit builds carve
them from a cage reserved once, and POSIX trims a padded mapping in place). An isolate allocates its first such page
while it is initialized (`MicrotaskQueue::SetUpDefaultMicrotaskQueue`, before its heap's spaces exist), cppgc answers a
page it cannot have by asking the heap for a garbage collection, and a collection before the snapshot is deserialized
is fatal: `Fatal JavaScript out of memory: GC during deserialization`, the process gone with 0x4000001F. Every
release's win-x86 library up to ssrs2.32 died so when two threads made runtimes at the same time, with a sixth of its
2 GB in use and 16 GB of commit to take (the free address space read every 5 ms: 1.6 GB before each death): no script
is needed, a lock around the runtimes' creation is enough to stop it (none dead in 521,000 runtimes), and no V8 flag
is (`--no-memory-pool`, `--single-threaded`, `--no-large-page-pool`). Then `0010-page-clock-cells.patch`: the page's
clock as three cells the embedder writes, so that a page's clock goes from virtual time to real time with no call into
the library. `v8::ssrs2::SetClockCells(isolate, cells, origin)`: `Date.now()`, `new Date()` and `Date()` read origin
plus `ReadClock(cells)`, floored. `cells[0]` is the clock (milliseconds since origin), `cells[1]` NaN or an offset from
`MonotonicMilliseconds()` (`base::TimeTicks`), `cells[2]` the step. With NaN a read moves the clock on by the step, as
0008's `SetClock` does; with an offset c it answers the larger of `cells[0]` and c plus the monotonic time, leaves it in
`cells[0]` and raises `cells[1]` to match: the clock never goes back, never stands still while real time passes, and is
never behind where the embedder's offset puts real time. `ReadClock` and `MonotonicMilliseconds` run on any thread
without an isolate, so that the embedder's own clock reads (`performance.now()`) read as Date does. 0008's `SetClock` is
unchanged. Then `0011-precompute-script-hash.patch`: `v8::ssrs2::PrecomputeScriptHash(script)` computes a
script's SHA-256, the hash an inspector reports with it, and keeps it on the script, as V8 keeps it once asked: a
snapshot creator's script carries it into the blob, so that an inspector enabled in an isolate started from the blob
does not hash that source again at each `Debugger.enable`. Then `0012-snapshot-scripts-quiet.patch`: a script read from
the isolate's snapshot (the embedder's, its context data uninitialized) is not listed by the inspector, not counted by
precise coverage and compiled without block counters (which slowed each of its calls while a client took coverage).
Then `0013-embedder-frames-hidden.patch`: the embedder's own frames are hidden from `Error.stack`,
`Error.captureStackTrace`, `prepareStackTrace`'s CallSites and detailed stack traces, as an API function's frame is: a
function of a script read from the snapshot, and the builtin that calls an API object callable as a function (its frame
showed as `at Class.<anonymous> (<anonymous>)`); `--builtins-in-stack-traces` shows them. `test/Smoke` checks 0011 and
0012 through an inspector client on a blob's script and a script of the page, and 0013 on a host delegate's call.
Then `0014-default-locale-in-one-step.patch`: 0008's default locale is replaced in one step. V8's own reset empties the
isolate's default locale before it is set again, and a background thread making a `LocalIsolate` in that window (a
concurrent compile: Sparkplug's batches, Maglev, TurboFan) found it empty, computed ICU's process default and wrote it
over the value being set: the isolate stayed in en-US though the set had answered true. The value is now written under
a lock and never empty in between (concurrent optimization stopped first, the cached ICU objects let go and optimized
code thrown away as before), a background thread copies it under the same lock, and a computation of ICU's default
never replaces a value set meanwhile. A tag ICU has no locale for is refused (false) where it gave en-US silently.
`test/Smoke` switches four runtimes between two locales while new functions get hot enough for the background
compilers, reading the locale Intl resolves after each set. Then `0015-own-loop-stack-checks.patch`: Turboshaft leaves
out the stack check of a loop it knows to be short, found as the first check after the loop's header; a loop made by the
compiler itself has no check, and the one left out was then the next loop's. The checks left out are now the loop's own,
noted one by one when its iterations are counted, and a loop with inner loops keeps its check. `test/Smoke` interrupts
five optimized scripts. SSRS2's own changes (`0002`):

- Local time is UTC once the embedder gives V8 its ICU data (a server prints in UTC), and a date's fields are worked out
  without a time zone.
- `getUTCDate` and its kin are inlined by Maglev and TurboFan, as the local getters are.
- `new Date(number)` and `setUTCDate(number)` are CSA builtins.
- A DateToPrimitive protector: dates are compared or subtracted without calls while `Date.prototype`'s
  `@@toPrimitive` and `valueOf` are as built.
- `Number.prototype.toFixed` is a CSA builtin for up to 20 digits below 2^52, and TurboFan makes `+x.toFixed(f)` a
  number without the string.
- Plain decimals (`"-123.45"`) are made numbers without the runtime.
- `JSON.parse` reads a decimal of at most 15 significant digits and no exponent from the digits it scanned (Clinger's
  fast path: the digits an exact integer, one correctly rounded division by a power of ten up to 10^22), the number
  `StringToDouble` gives, without reading the characters again (a page's data as JSON: SSRS2's 300-page report parses
  1.6 million prices, its scripts about 6 ms faster; a million random decimals read as `Number` reads them).
- The compilation cache checks a script's origin before its source: a long source's hash is little more than its
  length, so each entry left by a document gone (a module compiled again in each new context, its host-defined options
  another document's) cost a whole comparison of the source before its origin rejected it (a Three.js module of
  690 KB rendered again and again: 4% of the page's time).
- TurboFan folds `Date.UTC` of constants, and makes `new Date(c)` of a constant itself, its fields worked out when
  compiling (local time UTC): escape analysis drops a date nothing keeps, as a loop's bound
  (`d <= new Date(Date.UTC(2026, 9, 15))`).
- No low-priority foreground sweeping of the C++ heap: its task posts itself again at once while sweeping is in
  progress, which assumes a platform running it in idle time; ClearScript runs a foreground task at once, through the
  .NET thread pool and an interrupt of the isolate, and with documents on several isolates at once the posts became a
  storm of tasks (SSRS2's 15-chart report rendered 8 at a time fell from 30 documents a second to 1, now and then).
  Incremental sweeping at regular priority, with its delays, and concurrent sweeping still run.

The library, in order (`patches/clearscript`): `0001-v8-15.6-port.patch`, ClearScript 7.5.1.1's native side ported to
V8 15.6's API, with V8 15.6's ICU data built in (ClearScript's ICU data package holds V8 14.7's); then
`0002-ssrs2.patch`: V8 starts with no full collection below 768 MB of old space and inline caches polymorphic up to 16
maps, `SSRS2_V8_FLAGS` adds flags for experiments, and an interrupt of the isolate runs only V8's nestable tasks: a
non-nestable one may run JavaScript (a `FinalizationRegistry`'s cleanup), which V8 forbids in an interrupt (and which
would run in the middle of a script), and waits for the isolate scope's exit; and on Linux the library exports only its own
symbols: V8's and the C++ runtime's, linked from their static archives, stay inside it (86,000 dynamic symbols were a
fifth of the library, and V8's calls between its own functions went through the PLT; `build.sh` fails a library
exporting 20,000 or more); then `0003-direct-calls.patch`, the library's two exports through
which SSRS2's HTML engine lets scripts call .NET straight from V8, without ClearScript's host objects:
`Ssrs2_InstallDirectCalls` makes functions of a script object that call one host dispatcher with their arguments read in
place (numbers, booleans, strings as UTF-16, typed arrays as their memory) and take back a number, a string, null or an
error; `Ssrs2_InstallFastCalls` makes functions of int32 arguments answering an int32, each a host function pointer, as
V8 fast API calls (the optimizing compiler calls them directly), their templates kept once per isolate. Both are called
from inside a host call. `test/Smoke` installs one of each and calls them on every platform. Then
`0004-import-attributes.patch`, modules: an import's `type` attribute (`import t from "./t.txt" with { type: "text" }`,
`import(url, { with: { type: "json" } })`) reaches the host's module loader after the specifier, a NUL and `type=`
(ClearScript gives its loader the specifier alone: a text, JSON or CSS module could not be told from a script); a
dynamic import of a module whose evaluation throws rejects with its error, and one of a module awaiting at its top level
settles when its evaluation does (the import resolved with the namespace of a module that had thrown); and a synthetic
module (ClearScript's JSON modules) finds its context when evaluated (the context was read back with another tag than
it was stored with, V8 15.6 answered null, and V8 stopped the process: "Check failed: has_exception()").
`test/Smoke` imports a text module and a module that throws on every platform. Then `0005-microtask-checkpoint.patch`:
`Ssrs2_PerformMicrotaskCheckpoint`, an export running the current isolate's microtask queue at once, from inside a host
call too (HTML's "perform a microtask checkpoint": V8 runs the queue by itself only when the outermost script returns,
and SSRS2's frames run their parsers' scripts from inside the page's); 0 outside an isolate. Then
`0006-dynamic-import-deferred.patch`: `import()` has its module now (the specifier resolved, the source fetched and
compiled, so a blob URL revoked after the call still loads) and links and evaluates it in a microtask, after the script
that asked for it, as HTML's import() does (ClearScript evaluated it inside the call: the importing script's code after
`import()` ran after the module's). `test/Smoke` checks the order. Then `0007-creation-context.patch`:
`Ssrs2_InstallCreationContext`, called from inside a host call, makes a function answering the global object of the
context an object was created in, a revoked Proxy's too (WebIDL reports a callback's exceptions in its realm, and a
script cannot ask a revoked Proxy anything: its every operation throws). `test/Smoke` asks it of objects and revoked
Proxies of another context of the isolate. Then `0008-dynamic-import-task.patch`: `Ssrs2_InstallImportScheduler`, called from inside a
host call, makes a function the script gives its scheduler to: each `import()` of a module not evaluated yet is then
handed to it as a function running the evaluation, with the module's resource name, and the host calls it a task later,
as a browser's fetch completes (the microtasks of the importing script's task run first: 0006 evaluated it in a
microtask); a module evaluated already, and every one without a scheduler, still in a microtask. And a dynamically
imported module whose evaluation throws rejects the import alone: its evaluation's own promise is handled, where it was
left a rejection without a handler (a page's `unhandledrejection` though it caught the import). `test/Smoke` installs a
scheduler and checks both. Then `0009-dynamic-import-marker.patch`: a dynamic import's specifier reaches the host's module loader
ending with a NUL and `import()` (after 0004's type attribute), a static import's as before: ClearScript gives its
loader the specifier alone, and HTML treats the two apart (every `import()` of a module with a parse error rejects with
the one error its module record keeps, where a static graph reports the first parse error of its own). `test/Smoke`
checks that `import()`'s specifiers are marked and a static import's is not. Then `0010-import-attribute-keys.patch`: an
import's first attribute whose key is not `type` reaches the loader too, before the type: a NUL, `attr=` and the key
(HTML supports the type attribute alone: a static import of another is its importing module's SyntaxError, an `import()`
of one rejects with a TypeError); the loader reads it and takes it off. `test/Smoke` imports a module with one
statically and another with `import()`. Then `0011-heap-limit-on-expansion.patch`: the runtime's soft heap limit
(`MaxHeapSize`) is checked in V8's near-heap-limit expansion too, on the script's own thread: past it, the isolate is out of
memory and the script is terminated (the heap expanded that once, for V8 to unwind it), as ClearScript's heap watch does
under its termination policy. That watch runs from a timer through the .NET thread pool, which a busy host starves: a
script grew its heap to 12 GB past a 96 MB limit in 8 s while the timer waited. `test/Smoke` runs a script past a small
limit while the pool's threads are held, and checks it is stopped. Then `0012-kept-referrers.patch`: a dynamic import's referrer is found by
the live script that made its code once ClearScript's script cache (1,024 scripts) has dropped that script's entry: each
script holder keeps its document info, counted, while it lives, and the import callback looks there after the caches. In
an isolate kept for many documents, the host's own script compiled once at its start (SSRS2's DOM, which compiles event
handlers and string timers) fell out of the cache, and an `import()` in their code, outside a script's execution, failed
with "Invalid module load request": a test passed or failed by how many documents its isolate had run before.
`test/Smoke` runs 1,100 scripts after the host's, then calls its function importing a module, and checks the loader is
asked with the host's document. Then `0013-code-like.patch`: `Ssrs2_InstallCodeLike`, called from inside a host call,
makes a constructor whose instances V8 takes as code (V8's `ObjectTemplate::SetCodeLike`, TC39's dynamic code brand
checks): `eval` of one, and the `Function` constructor, compile its text (its `toString`), where V8 otherwise returns an
object unevaluated. An instance keeps the brand when the script gives it another prototype (V8 reads it from its map's
constructor), so the host makes Trusted Types' `TrustedScript` of it, as Chrome's is code-like: a page's
`eval(policy.createScript(code))` ran nothing. `test/Smoke` evaluates instances with another prototype through both, and
a plain object with the same `toString` through `eval`, which returns it. Then `0014-undetectable.patch`: `Ssrs2_InstallUndetectable`, called from inside a host call, makes a
function `make(target, prototype)` whose objects V8 takes as undetectable (V8's `ObjectTemplate::MarkAsUndetectable`,
HTML's `[[IsHTMLDDA]]`): `typeof` answers `"undefined"`, they are falsy and `== null`, yet callable as `target` (a
call-as-function handler) with `target`'s indices (an indexed interceptor, enumerated by `target.length`) and every other
name their prototype's: the host gives its callable Proxy as both, and makes HTML's `document.all` of it, as Chrome's is
(`typeof document.all` was `"function"`). No named interceptor: ClearScript's own `typeof` answers `"object"` for an object
with one before it looks at undetectable. `test/Smoke` checks `typeof`, the comparisons, an index, a call, the keys and a
name read through the prototype. Then `0015-no-referrer.patch`: `Ssrs2_SetNoReferrerName` names a script the host keeps
(a live holder: 0012's kept document infos) as its stand-in for "no referrer". A dynamic import whose host-defined options
name a script the context no longer knows is loaded with that script's document info, rather than failing with "Invalid
module load request". V8's eval cache is keyed by the text and the outer function, which for an indirect `eval` and the
`Function` constructor is the context's empty function, shared by every context: in an isolate kept for many documents,
a later document's identical `eval` text got the code compiled for an earlier one, whose referrer named that document's
script, gone by then; the host's loader resolves the stand-in as HTML's import with no active script (the settings
object's base). `test/Smoke` makes a second engine of one runtime run the first's `eval` text after its script's holder is
disposed and 1,100 scripts have filled the cache, and checks the loader is asked with the stand-in. Then
`0016-incumbent.patch`: `Ssrs2_InstallIncumbent`, called from inside a host call, makes a function `withIncumbent(f)`
whose native wrapper `W`, called with a `this` and arguments, calls `f` with that `this`, the global of the incumbent
context (V8's `Isolate::GetIncumbentContext`: the context of the script function calling `W`, `W` being native) and
`W`'s arguments, and returns what `f` returns. The host keeps one context a frame and sees other frames' windows through
a view each context makes (HTML's WindowProxy is one object every realm holds): its window accessors (a frame's
`contentWindow`, an event's `target`) are made of `W`, `f` giving the window as the calling context sees it. Before, a
window read through another context's accessor was that context's view, or its own global, which V8's access checks
refuse another context. `test/Smoke` calls a wrapper directly and as an accessor and checks the global, the `this` and
the arguments `f` was given. Then `0017-context-links.patch`: a context's host callbacks (its host objects' interceptors
and functions, `performance.now`...) are given a link to the context as their data, not the context itself; the link is
emptied when the context is torn down and freed when V8 collects the data holding it. A disposed engine's script can
still run: an asynchronous WebAssembly compile it began finishes in a task V8 posts for the isolate, which resolves the
compile's promise in that context and runs its reactions there. A host function they called read the freed context
(SSRS2's WPT run of the `wasm` folder ended on a lock of a freed mutex, or SIGSEGV, at 6 renders at once); it now finds
no context and does nothing, as with no data. `Ssrs2_ContextLinks` (1) tells a host the library has it. `test/Smoke`
disposes an engine while such a compile runs and checks the reactions ran and the host function was not called. Then
`0018-wasm-memory-limit.patch`: the runtime's soft heap limit (`MaxHeapSize`) counts, besides the heap, the memory V8
accounts for outside it other than ArrayBuffers' (which `MaxArrayBufferAllocation` bounds): WebAssembly memories and
compiled modules, external strings. It is checked where it was (the heap watch timer, 0011's heap expansion) and after
each collection, which memory growing outside the heap brings about. A WebAssembly memory is 4 GB at most
(`--wasm_max_mem_pages=65536`, Chrome's and V8's limit for a 32-bit memory; a 64-bit one could be 16 GB). Before, a
page's WebAssembly memories were bounded by nothing: six of 1 GB filled grew SSRS2's process by 6 GB, a 64-bit one of
8 GB by 8; SSRS2 now stops such a page's scripts at its limit, with its note, after 1.1 GB and 0.1 GB.
`Ssrs2_WasmMemoryLimit` (1) tells a host the library has it. `test/Smoke` fills four memories of 128 MB under a 256 MB
limit and checks the script is stopped, and that a 64-bit memory of 8 GB is refused. Then
`0019-code-generation-check.patch`: `Ssrs2_InstallCodeGenCheck` makes a function, `setCodeGenCheck(check, message)`, that
gives a context a check of code made from strings. V8's modify-code-generation callback (the overload with
`is_code_like`), installed on the isolate the first time, calls the check of the compiling context with the value and
whether it is code-like: eval's argument (V8 gives it as not code-like; the callback reads the brand), a Function
constructor's source text, code-like when all its arguments were, and each of its arguments that is an object. The
check answers undefined (as given), a text (compiled in its place: a code-like object's own text) or a refusal, V8's
EvalError with the message given. Giving a check turns code generation from strings off on the context, so that V8
asks it for every string; a context without a check answers as V8 does without the callback. A host enforcing HTML's
Content-Security-Policy and Trusted Types on eval keeps V8's own eval and Function constructors: a direct eval of a
TrustedScript keeps its scope, where a host replacing eval made every eval indirect. Then `0020-entry-context.patch`:
`Ssrs2_InstallEntryContext` makes `entryGlobal()`, which answers while V8 runs its microtasks the global of the context
it runs the job in, or of one entered since (`Isolate::GetEnteredOrMicrotaskContext`), and null outside them: HTML's
entry settings object of a promise job is its callback's realm, which a host cannot know otherwise, V8 running the job
after the host's call returned. Then `0021-immutable-global-prototype.patch`: while a thread has
`Ssrs2_SetImmutableGlobalPrototype(1)` set, the contexts it makes have a global whose prototype cannot be changed
(`ObjectTemplate::SetImmutableProto` on the global's template), WebIDL's `[Global]` objects being immutable prototype
exotic objects; the global's prototype is then the object V8 makes with it, which a host takes as its global's
interface prototype. Then `0022-immutable-prototype.patch`: `Ssrs2_InstallImmutablePrototype` makes
`setImmutablePrototype(object)`, V8's `0005` from a script: WebIDL's immutable prototype exotic objects, a `[Global]`'s
whole prototype chain (Window.prototype, EventTarget.prototype), whose methods can still be added. Then
`0023-interceptors.patch`: `Ssrs2_InstallInterceptors` makes `interceptorFactory(handler, flags)`, which returns
`make(prototype)`: objects of one template whose indexed and string-named properties the handler's traps answer through
V8's interceptors (get, set, has, deleteProperty, defineProperty, getOwnPropertyDescriptor, ownKeys; a trap missing or
answering undefined leaves the request to V8's ordinary lookup), undetectable and callable with flags 4. WebIDL's legacy
platform objects answer `[[DefineOwnProperty]]` of a non-configurable value as their setter does, which a Proxy's
invariants forbid (a select's indices, a DOMStringMap's names), and HTML's document.all has HTMLAllCollection.prototype
as its prototype with its names and indices resolved. Then `0024-prototype-setup-function-script-id.patch`:
`Ssrs2_InstallPrototypeSetup` makes `prototypeSetup(on, objects)`, V8's `0006` from a script (`prototypeSetup(true)`, the
members redefined, `prototypeSetup(false, [the objects changed])`: a document's and each frame's WebIDL shapes, 25 ms and
about 1 MB a window before), and `Ssrs2_InstallFunctionScriptId` makes `functionScriptId(f)`, the id of the script f was
compiled from (`Function::ScriptId`, -1 for none): a host prints its own functions as built-ins by their script, without
a set of them per context. Then `0025-non-masking-interceptors.patch`: `interceptorFactory`'s flags 8 makes the named
interceptor non-masking (`v8::PropertyHandlerFlags::kNonMasking`: asked only for a name neither the object nor its
prototype chain has, a document's named properties; its own and inherited members are then read as an ordinary
object's), and the factory says it takes the flag (`interceptorFactory.nonMasking`). Then `0026-text-digest.patch`: the digest of a script's text, the key of the script and module caches, is XXH64 (32 bytes a step) in place of FNV-1a a byte a step: the library digests a module's whole text every time an import of it is resolved, 2% to 4% of a page made of modules. Then `0027-snapshot-contexts.patch`: contexts read from a snapshot. `Ssrs2_MakeSnapshot` runs a script in a context of V8's snapshot creator, whose global is made by the one function the library makes a context's global with, and keeps the blob V8 writes (while the script runs it has `ssrs2PrototypeSetup`, 0024's function, so the prototypes it shapes are saved in their fast form); isolates made afterwards start from the blob, and `Ssrs2_SnapshotContext` makes the contexts a thread creates come from it, the library's own per-context state set after the read; `Ssrs2_SnapshotData` and `Ssrs2_UseSnapshot` give the blob's bytes out and take them back, for a host that keeps them between processes. Then `0029-string-arena.patch` (there is no `0028`): string arenas, text a host and a context's scripts both read without copying it at each crossing. `Ssrs2_ArenaNew` makes an arena (blocks of memory that never move, a limit of bytes), `Ssrs2_ArenaAdd` adds a string and answers its number, `Ssrs2_ArenaEntry` gives an entry's characters in place (one byte each when all are Latin-1, else two), and `Ssrs2_InstallArena` gives a context `{ text, put, count }`: `text(number)` is a string whose characters are the entry's own (a V8 external string; under 24 characters a copy, whose object is smaller), `put(string)` has V8 write a script's string straight into the arena and answers its number. `Ssrs2_ArenaRelease` ends the host's use: nothing more is added, and the memory is freed with the last string over it. Past its limit an arena answers 0 and the caller copies as before. `test/Smoke` adds short and long strings, Latin-1 and not, reads a script's own back in place, fills a small arena, and reads the strings again after the release and a collection. Then `0030-handles-and-calls.patch`: `Ssrs2_InstallHandles` gives a context its handle table, a script array kept in the context that its own script fills and empties as it likes, by whose indices a host names script values; and `Ssrs2_Call`, from inside a host call, calls the function under a handle with a `this` and arguments given as direct calls give them (0003: numbers, booleans, strings in place, null, undefined), as handles, or as "indexed": the element of a table (itself under a handle) at an index, made by a maker function where the table has none, so that a host passes an object it knows by a number of its own. The answer comes back as a direct call's does, an object left at index 1 of the table; a call that throws answers 0 and leaves what was thrown at index 2, and a direct call's handler may answer "thrown" with that handle: the very value is thrown on to the script that called it. `test/Smoke` calls toy functions with each kind of argument and answer, keeps a thrown error as it is, makes an indexed argument once and finds it again, and is refused outside a host call. Then `0031-interceptor-traps-and-tables.patch`: 0023's interceptor objects read their handler's traps once, when the factory is made (each call made a string of the trap's name and looked it up in the handler: half of what an indexed read cost; a trap put on the handler later is not seen), and `interceptorFactory`'s flags 16 gives a factory's objects an indexed table: `make.setTable(object, values, array, index, expected, ...)` hands an array of values and up to three guards, each a cell of an `Int32Array` and the value it is to hold. While every guard's cell holds its value, an indexed read below the array's length whose value is not undefined is answered from the array and the handler is not called (a call into script from an interceptor costs four times the read); a cell that moved, or a value not in the array, sends the read to the handler's `get`. The factory says it has them: `interceptorFactory.tables`. `test/Smoke` counts a toy handler's calls for reads from the table, past it, after a guard moved and moved back, and with the table taken away. `0031b-interceptor-table-guards.patch`: a table's guards keep the memory their cells are in (each array's backing store), so a read stays valid whatever a script does with the guard's array afterwards (detached, transferred, collected: the cell then holds what it last held), and an array over a buffer a script can resize is refused. `test/Smoke` transfers and drops a guard's buffer and reads on, and makes and drops two thousand objects with tables. Then `0032-code-generation-host-check.patch`: context numbers and a host's check of code generation. `Ssrs2_ContextNumber`, from inside a host call, answers the current context's number: 1 or more, the same at each ask, never given to another context of the process; the exports that follow take a context by that number (0: the current one), and a number names nothing once its context is torn down or collected. `Ssrs2_SetCodeGenHostCheck` gives a context a check that is a C function of the host's, where 0019's check is a script function: V8 asks it before it compiles a string (eval, the Function constructors' assembled source), for a code-like object (0013), for any other object given to them (left at index 1 of the context's handle table) and before it compiles WebAssembly from bytes; the check allows, refuses (an EvalError or a CompileError with its own message, or the one given with the check), or allows with another text compiled in place of what was given. It may run script itself (through `Ssrs2_Call`) and be entered again. `test/Smoke` allows, refuses and replaces toy sources, keeps a direct eval's scope, runs a nested eval from inside the check, gives a second context of the isolate a check by its number and takes it away, and asks for a context that is gone. `0032b-code-like-source.patch`: the host's check is told (flags 2) when a Function constructor's assembled source was made of code-like arguments only, each of which it was asked for first; a constructor given a plain string among its arguments, or none, has its source asked as any string. `test/Smoke` notes the flags of each request for eval and the Function, async and generator function constructors. Then `0033-call-in-context.patch`: `Ssrs2_CallIn` is `Ssrs2_Call`'s call made in the context a number names, whichever context is current, or none: the library enters the context, calls the function and leaves, for a host that runs a task of one context from another context's host call, or from no script at all (inside the lock its engine takes around its own work; the call then runs inside ClearScript's execution scope, so the engine's interrupt stops it). Flags 1 runs a microtask checkpoint after the call, whether it returned or threw, before the answer is read. A call the host stops (`TerminateExecution`, an engine's interrupt) answers -2, from `Ssrs2_Call` too: nothing is thrown that a script could catch, and the termination goes on through the script frames under the host call. `test/Smoke` calls a second context's functions from the first's host call and from no script, runs a queued job with the checkpoint and leaves it without, interrupts a call made from no script and one made from a direct call, and asks for a context that is gone. Then `0034-immutable-prototype-by-handle.patch`: `Ssrs2_MakePrototypeImmutable(context, object)`, 0022's `setImmutablePrototype` for a host that names the object by a handle: its prototype cannot be changed any more, its properties can; no script runs. `test/Smoke` locks objects of two contexts and is answered 0 for a Proxy and a number. Then `0035-proxy-kind-and-target.patch`: `Ssrs2_ProxyKind` says whether the value under a handle is a Proxy (1), a revoked Proxy (2) or neither (0), and `Ssrs2_ProxyTarget` leaves a Proxy's target under another handle: what no script can ask, a Proxy answering every operation through its handler and a revoked one throwing at each. No trap runs. `test/Smoke` asks about a Proxy whose handler counts its traps, a revoked one and a Proxy of a Proxy. Then `0036-import-host-scheduler.patch`: `Ssrs2_SetImportHostScheduler` gives a context a scheduler of dynamic imports that is a C function of the host's, where 0008's is a script function: for each `import()` of a module not evaluated yet it is told the context's number, the module's resource name and a handle under which the library left the continuation, a function that links and evaluates the module and settles the import's promise; the host takes it and calls it later (`Ssrs2_Call`, `Ssrs2_CallIn`), or declines, and the module is evaluated in a microtask as with no scheduler. `test/Smoke` takes two imports and declines one, runs one continuation from another context's host call with a checkpoint and one, of a module that throws, from its own, and takes the scheduler away. Then `0037-named-host-interceptors.patch`: `Ssrs2_SetNamedHostHandler` and `interceptorFactory`'s flags 32. With flags 2 and 32 the objects of a factory's `make(prototype, number)` have their string-named properties answered by one C function of the host's, no script trap called: get, set, delete, query, enumerate and define, told the number of the factory's context, the object's number (an int32 of the host's choosing) and the name, the value given and the answer as a direct call's (an object by a handle); "not intercepted" leaves the request to V8's ordinary lookup. The other flags keep their meaning (indices by the script's handler and its table; flags 8: asked only for a name neither the object nor its prototype chain has). The factory says it knows the flag: `interceptorFactory.namedHost`. `test/Smoke` keeps a toy store of names by object number and reads, sets, deletes, enumerates, defines and throws through it. Then `0038-table-queries.patch`: an indexed table (0031) answers whether the object has an index too (`in`, `hasOwnProperty`, `propertyIsEnumerable`, the lookups `Array.prototype`'s methods make on the object), where each ask went to the handler's `has` trap though the read that follows is the table's: a handler that has a number as its `tableAttributes` when its factory is made says what its `has` trap would answer for a property the table holds (0, or the sum of 1 read-only, 2 not enumerable, 4 not configurable). The factory says it has them: `interceptorFactory.tableQueries`. `test/Smoke` counts a toy handler's `has` calls with and without the attribute. Then `0039-security-token.patch`: `Ssrs2_SetSecurityToken` gives a context a security token of the host's, a string (null: the default again). V8 gives every context a token of its own and refuses a few operations made from one context on another whose token is not the same: the other context's Function constructors (a TypeError), its global eval (undefined), its Promise constructor given another context's executor, and the properties of its global object; ordinary objects and functions of another context are never asked about. Contexts given the same characters have the same token. A context's check of code generation (0019, 0032) is still asked, for the context the constructor or eval belongs to, once the tokens let the call through. `test/Smoke` reaches from one toy context into another with the default tokens, the same and different ones, and with a check on each side. Then `0040-code-like-object.patch`: the host's check (0032) is handed a code-like object as an object (flags 6: code-like and an object, no source, the object at index 1 of the handle table), where the library converted it to text first: a `toString` a script put on the object is no longer called unless the host lets the object be; a host answering 2 gives its own reading of the object as the text to compile. `test/Smoke` counts the calls of a forged `toString` for each answer of the host: none, none, one. Then `0041-sealed-read-only-space.patch`: V8's flag `--no-extensible-ro-snapshot` in the library's flag list. V8 built without pointer compression has one read-only heap for all the process's isolates, made by the first and made again once the last is gone; with V8's default, 0027's snapshot creator, when it was the process's only isolate, left that space writable while it lived, isolates made meanwhile allocated in it from their own threads with no lock, and the creator's `CreateBlob` replaced the space under them: the process died in a write barrier, in the read-only space's allocation or on one of V8's fatal checks, in nearly every run where an isolate was made while the blob was. The creator now seals the space at once, as every isolate does; its blob's read-only part is the default one. `test/Smoke` runs three such trials, each in a child process of its own (a process makes one blob): the creator as the only isolate, four threads making engines and running scripts meanwhile. Then `0042-recording-functions.patch`: recording functions. `Ssrs2_InstallRecording`, from inside a host call, takes a plan (numbers and names; its format is written at the top of the patch's code) that declares kinds of objects, each by the name of a global constructor whose prototype's members it replaces: functions whose native bodies append an operation (a code, then numbers: arguments, slots of a state, constants) to a buffer of the receiver's own and keep a state of numbers with a stack of saved copies (push, pop, a 2x3 matrix product, slots set), and accessors whose getters answer a slot and whose setters take a number within bounds, a keyword of a list, a boolean, or a text the host answers once per text. A call the plan takes calls nothing of the host; a call it does not take (an argument of another type, a count not declared, a rule of the plan) goes to the member it replaced, its delegate, with the same receiver and arguments; members of number arguments only are also V8 fast calls from optimized code. `globalThis[holder].recordedObject(name, prototype, number)` makes an object of a kind, of which the host is told (its `made` callback), and the host reads and writes the object's recorder, its buffer and its state, in place, a layout fixed on every target (`Ssrs2_RecordingRetain`, `Ssrs2_RecordingRelease`, `Ssrs2_RecordingReserve`, `Ssrs2_RecordingTrim`). `test/Smoke` installs a toy plan on a class whose own members count their calls and checks each sort of member, the buffer and the state read in place, a loop hot enough for the optimizing compilers, the calls delegated, an object of no kind refused, the state written back by the host, and the cap. Then `0043-direct-calls-in-place.patch`: 0003's direct calls read their number arguments in place (a small integer, a heap number), answer a whole number of 32 bits as a small integer, and know their slot without V8's function data for the first 4,096 slots: the values given and answered are those of before, which `test/Smoke` checks with numbers of every shape and a slot past the table (the check passes before the patch too). Then `0044-typed-calls.patch`: `Ssrs2_InstallTypedCalls` makes functions on `globalThis[holder]`, each a host function of a declared signature (an int32, double or boolean answer, up to six int32 or double arguments: "dii" is `double f(int32 slot, int32, int32)`) called with a slot the host gave first: V8's fast call from optimized code, a slow callback elsewhere that converts other arguments as ToNumber and ToInt32 do; the answer goes to the script as it is. `test/Smoke` calls four toy signatures with arguments of every kind, in a loop hot enough for TurboFan too, and is refused two signatures. Then `0045-watched-objects.patch`: `Ssrs2_WatchObjects` watches the objects under handles of the current context's table (0030), and `Ssrs2_CollectedObjects` takes the reports of those V8 has collected since, a context's number and a handle each, the oldest first: the collector calls nothing of the host. `test/Smoke` watches three toy objects and a number, lets two objects go and keeps the third, and takes the reports after collections. Then `0046-string-arena-limit.patch`: an arena's limit of bytes (0029) is counted in 64 bits on every target, where a 32-bit process kept the limit's low 32 bits only (exactly 4 GB made a limit of 0: every string refused). `test/Smoke` adds a string to arenas of 4 GB and of 4 GB and 100 bytes, which only a 32-bit library without the patch refuses. Then `0047-collect-once.patch`: `Ssrs2_CollectOnce(on)` is a switch of the process, for every isolate, set from any thread with no isolate needed, that makes a non-exhaustive collection (`CollectGarbage(false)`) one full collection: ClearScript asks V8 for an allocation that fails once, and V8 collects, retries, fails and collects a second time, a collection the first one's weak callbacks rarely leave anything for; with the switch on the retry succeeds after the first (a second only where the heap is still at its limit, as V8 decides). The switch answers its setting before the call; off is the default, and an exhaustive collection is unchanged. `test/Smoke` counts V8's own trace of the full collections in a child process for each setting: one, and two. Then `0048-page-environment.patch`: V8's `0008` for a host, from inside a host call (the isolate entered):
`Ssrs2_SetClock(clock, origin, step)` (the clock a double of the host's memory, which must outlive the setting),
`Ssrs2_SetTimeZone(name, length)` and `Ssrs2_SetDefaultLocale(tag, length)` (UTF-16, up to 256 ASCII characters, empty for
UTC and en-US), each answering 1, or 0 for a name refused or no isolate entered, and `Ssrs2_SeedRandom(context, seed)`
(by 0032's number, 0 the current context). `test/Smoke` reads the clock three ways and a null clock; sets New York's zone
(local fields, the offset, `toString`'s zone, a local date made, Intl's zone, and `getUTCHours` from code TurboFan
compiled while the zone was UTC), UTC again, and is refused an unknown zone; sets Germany's locale (numbers, Intl's
resolved locale, a format with options twice), is refused a locale ICU lacks (0014) and a tag that is none; and
draws `Math.random` alike to the .NET twin: an unseeded context as seed 0, a context seeded twice, and another context
seeded by its number. Then `0049-platform-kept-at-exit.patch`: ClearScript's platform (V8's, with its page allocator) is made
once and never destroyed, where it was a static object: a runtime disposed just before the process ends may have its
isolate torn down on a thread-pool thread while `exit()` runs the library's static destructors, which freed the page
allocator that teardown then gave pages back through (a crash at exit in 4 to 8 runs of the smoke test in 100 on
linux-arm64, ssrs2.27's library too; none in 120 with the platform kept). Then four patches about the tasks V8 posts to an
isolate while it is being made or torn down, all in ClearScript's platform code as its authors publish it (7.5.1.1). V8
posts from wherever it is, under its own locks: its WebAssembly code collection (`WasmEngine::TriggerGC`) posts a task to
every isolate it knows, from inside an isolate's initialization until its disposal, while it holds the process's
WasmEngine mutex, and that task takes the mutex again. `0050-no-inline-task-for-released-isolate.patch`: a foreground task
posted to an isolate that is gone or being torn down is dropped, as V8's own platform drops it; it was run at once on the
posting thread, which then waited for the mutex it held, and every isolate after it waited for that thread (a process
rendering on eight threads deadlocked when a runtime was disposed while wasm code died on another thread).
`0052-isolate-locked-while-initialized.patch`: the isolate's lock is held from before `v8::Isolate::Initialize` to the end
of its constructor; a thread-pool thread ran a posted task inside an isolate whose heap V8 was still deserializing
(crashes in the deserializer and in lazy compilation, a bad free in a locker's destructor, with several threads only).
`0053-isolate-released-off-the-poster.patch`: the reference a poster takes from the runner's weak one is let go on the
thread pool when it is the last (`RefCount::DecrementUnlessLast`); the isolate was otherwise torn down on the posting
thread, under the same mutex, where the teardown ran the task just queued (the same deadlock another way).
`0054-isolate-owned-until-its-creator.patch`: an isolate's constructor keeps one count until its creator's handle holds
its own; in between, the last temporary reference let go destroyed the new isolate under its creator.
`0055-worker-task-never-run-by-its-poster.patch`, a fifth in the same code: a worker task posted from a thread the host
knows goes to the host's thread pool, as V8's own platform hands every worker task to another thread. ClearScript ran it
at once inside the post in two cases: when no isolate is current on the posting thread (a thread running one of V8's
background tasks or jobs, which posts the next: once or twice a document through SSRS2's engine, 512 to 1,023 times in
495 documents on eight threads), and when the isolate it is posted through is being torn down (never seen taken). Run
there, the task ran under whatever its poster held, as 0050's did, and a job's second worker ran inside its first
instead of beside it; no deadlock or crash was traced to either case. One kind of thread keeps the old way: the host is
called through a method table it gives a thread for the length of each call it makes into the library, a thread the
library starts itself has none, and the snapshot creator's worker tasks (0027) run on such threads and post their job's
next workers from them; there the task is run in place. A first form of the patch asked the host from those threads too
and read a null table: a process dead while it made its snapshot. `test/Smoke` makes a snapshot, in three child
processes, from a heap of 16,000 chains of nine WeakMap entries, each entry's value the next one's key, whose marking
before the blob is written starts workers again at every level: that first form died in 27 of 40 such children (macOS
arm64, 2026-11-27), ssrs2.32's library and the patch as it stands in none of 40. `test/Smoke` also runs,
in three child processes under `--stress-wasm-code-gc`, eight threads that each make a runtime, compile and run a small
module in it and dispose it, for 20 s (`SSRS2_SMOKE_ISOLATE_SECONDS`; 100 s in this repository's test jobs): ssrs2.31's
library deadlocked in each of the three within seconds (macOS arm64, 2026-11-26), and without the flag the same loop
through SSRS2's engine crashed it after 1.5 minutes; with the four patches that loop ran ten minutes under the flag
(61,592 documents) and thirty without it (288,460), no crash and no hang; with the fifth as well, ten minutes under the
flag (368,547 documents: the count follows what else the machine runs, and ssrs2.32's library made 370,727 the same
afternoon) and thirty without it (1,101,097), and SSRS2's engine is as fast with it as with ssrs2.32's library in the
same minutes: 12.21 documents a second against 12.13 on a stream of 55 real pages on eight threads, 123.9 ms against
123.9 for 17 documents one at a time (two runs each). The check is not run under emulation (`SSRS2_SMOKE_EMULATED=1`, set by the workflow's linux-arm job).
A child of these checks that does not end clean now says what it wrote: its exit code and the last lines of its error
stream, V8's last words among them, and the isolate lifetimes child writes a line every 5 s (its runtimes, memory,
threads and handles). For `patches/v8/0009`, `test/Smoke` runs that child with no script, "runtimes side by side":
eight threads each making a runtime and disposing it, in two child processes, for as long (20 s, 100 in the test
jobs), which starts runtimes several times closer together. ssrs2.32's win-x86 library lost 28 of 32 such children on
two to sixteen threads, most within ten seconds, and 10 of 15 children of the isolate lifetimes loop (its own build
ran them 20 s and passed); with the patch 42 children of 100 s lived, 24 with no script on 2, 4, 8 and 16 threads, 12
of the isolate lifetimes loop under the flag and 6 running plain JavaScript: 6.8 million runtimes (windows-2022, x86
.NET 8, 2026-11-27). `SSRS2_SMOKE_ISOLATE_THREADS` and `SSRS2_SMOKE_ISOLATE_SCRIPT` (`js`, `none`) vary that child for a
try. For 0019 to 0025 `test/Smoke` checks each: a direct eval keeping its scope and refused strings under a check,
`entryGlobal()` in a job calling another context's function, a global made immutable beside an ordinary one, an existing prototype locked, and an interceptor object defining a
non-configurable value and an undetectable one and a non-masking one asked for the missing names alone, a used
prototype's accessors redefined in setup mode and found again, and two functions' script ids.

`0056-page-clock-cells.patch`: V8's `0010` for a host. `Ssrs2_SetClockCells(cells, origin)`, from the isolate's thread
with the isolate entered, gives the isolate the three cells (1; 0 with no isolate entered); `Ssrs2_ReadClock(cells)` and
`Ssrs2_MonotonicMs()` are V8's read and its time base, on any thread. A live page's host sets the offset when the page
rests, and its scripts' Date reads follow real time from then on, while a page rendered once keeps the virtual clock.
`test/Smoke` reads a virtual clock moved by reads (Date.now, new Date, Date and the host), a real one following time
waited for, one set ahead going on from there and never back, the time base growing, and the refusals.

`0057-query-objects.patch`: `Ssrs2_QueryObjects(context, prototype, into)` answers the live objects made in a context
whose prototype chain holds an object, as DevTools' `Runtime.queryObjects` answers them: V8 collects all it can, then
walks the heap reading chains from the objects' maps (no trap runs; a Proxy ends a chain), leaves the objects as an
array at index `into` of the context's handle table (0030; emptied before the collection, so that what it held is not
counted) and answers their count, -1 for a context, table, handle or index that is none. V8 clears every function's
feedback first, as for the inspector's query: code runs cold for a while after. `test/Smoke` counts a class's live
instances (a subclass's and its prototype among them, as the inspector counts them) before and after some are dropped,
none of another context, and the refusals.

`0058-thrown-symbol.patch`: a Symbol thrown and not caught had no text (ToString of a Symbol throws: "Unknown error; an
unrecognized value was thrown and not caught") and was exported as undefined; its text is now `String(symbol)`'s
("Symbol(s)") and the Symbol itself is left at index 2 of the context's handle table, where a failed `Ssrs2_Call` leaves
what was thrown. Any other value is answered as before. `test/Smoke` throws Symbols with and without a description from
a script and from a module, and a string and undefined, which are answered as before and leave index 2 as it was.

`0059-global-members.patch`: `Ssrs2_AddGlobalMembers(context, object)` makes the object under a handle one of the
context's global members, as ClearScript's `HostItemFlags.GlobalMembers` makes a host object one, but a script object
and with no global property named for it: the global's own interceptors ask its names and indices (an interceptor
object's, 0023, are answered by its handler) and list its keys with the global's. A host answers a window's indices so
from the global itself: an object on the global's prototype chain cannot, as V8 15.6 gives an interceptor no receiver,
and a Proxy there makes a strict script's assignment to an undeclared name define it (V8 asks the chain's `set` before
it throws the ReferenceError). Its get-only twin, `Ssrs2_AddGlobalGetter(context, object)`: an object that the global's
named getter alone reads, never its query, setter, deleter or enumerator, so that its names are read through the global,
a load V8's inline cache keeps included, and are no own properties of it (V8 ends a cached load at the first non-masking
named interceptor that does not answer: the global's own). `test/Smoke` reads, lists and misses a plain object's and an
interceptor object's members through the global, still throws a strict assignment's ReferenceError, leaves another
context untouched, reads a get-only name 3,000 times from one function, finds it no own property of the global, and
checks the refusals.

`0060-snapshot-script-hash.patch`: the snapshot creator (0027) computes its script's hash before the blob is written
(V8's 0011), so that the blob carries it. `0061-rejected-symbol.patch`: a promise rejected with a Symbol reached the
host's rejection callback with no value (V8 hands a Symbol, which the value marshalling does not carry): it now comes
with its own kinds, 4 (rejected without a handler) and 5 (a handler added after), and the Symbol's wrapper object.
`0062-internal-properties.patch`: `Ssrs2_InstallInternalProperties(context, name)` installs a function that answers, from
V8's public API, what an inspector lists as a value's internal properties: a promise's state and result, a bound
function's target, a function's location, a weak collection's or an iterator's entries. `0063-thrown-place.patch`: where
a direct call into script that threw threw (V8's message: script, line, column, then its stack trace's frames),
`Ssrs2_LastThrownPlace`, so that a host reports a thrown value that is no Error (`throw 7`) at its place; and
`Ssrs2_CaptureUncaughtStackTraces(frames)`, V8's own setting for the isolate entered on the thread.
`0064-script-offsets.patch`: `Ssrs2_SetScriptOffsets(line, column)`, the line and column offsets of V8's ScriptOrigin for
the scripts the thread compiles from a host document, until set again: a text that is part of a larger one (an HTML
document's inline script) compiled at its place there, its lines and columns the larger text's in stacks, messages, the
inspector and coverage, with no padding before it. `test/Smoke` checks each.
`0065-lazy-globals.patch`: `Ssrs2_InstallLazyGlobals(holder, name)`, from inside a host call, makes
`globalThis[holder][name]` a function `lazyGlobals(target, names, installer)` that makes each name a lazy data property of
the target (V8's `SetLazyDataProperty`: writable, configurable, not enumerable), its value the installer's answer for the
name at its first read, the installer never called again for it; an installer that defines or deletes the name itself
answers with what it defined, and one that throws throws at each read, the name left lazy. While a snapshot's script runs
(0027) the global's `ssrs2LazyGlobals` is the same function, and the lazy properties it makes are the blob's, answered in a
context read from it. `0066-clear-kept-objects.patch`: `Ssrs2_ClearKeptObjects()`, from inside a host call, lets go of the
objects a script's WeakRefs keep until the end of its task (ECMAScript's ClearKeptObjects, which V8 does at a microtask
checkpoint), so that a collection the host makes in the middle of a task may take their targets. `0067-import-load-later.patch`:
`Ssrs2_SetImportLoadLater(context, on)`: with the host's import scheduler (0036), an `import()` call loads nothing; the
scheduler is given U+0001, the referrer's resource name, U+0001 and the specifier as the loader will be asked for it, and the
runner it takes loads the module through the loader when it is called, then links and evaluates it (a module that cannot be
had rejects the import with the loader's error); a scheduler answering 2 has the module loaded at the call, as without the
setting. `test/Smoke` checks each, 0065's blob in a child process of its own. `0068-wasm-trap-handler.patch`: WebAssembly's
trap handler. `Ssrs2_UseWasmTrapHandler()`, before the process's first isolate, has the library install it as V8 starts
(1; 0 once V8 has started without it): a memory's out-of-bounds access faults in the memory's guard region and V8 turns
the fault into the trap, in place of a bounds check before each access. On Windows it is V8's own vectored handler; on
macOS and Linux the library's handler for SIGSEGV and SIGBUS asks V8 first and passes every other fault to the handler
that was there before (a managed runtime's, for its null references), or to the default action. `Ssrs2_WasmTrapHandlerInstalled()`
answers 1 once it is; 32-bit targets, where V8 has no trap handler, keep the bounds checks. The library's handler
blocks the signals the handlers before it block (.NET's on Linux blocks the signal that suspends a thread for its
collector while it handles a fault and restores the thread's context; ssrs2.39's, blocking none, let a suspension
reach a thread in that restore: Linux x64's smoke child died, and ssrs2.40 left Linux x64 out). A memory then reserves its
whole guard region (8 GB of address space rather than 4). `test/Smoke` asks for it in a child process of its own and
runs out-of-bounds loads on four threads beside managed null references and collections (not under emulation, where
QEMU's user mode stops on its own assertion).

V8 is built with ClearScript's settings and `v8_disallow_js_in_api_interrupts_is_checked=false` (ClearScript runs V8's
nestable tasks and its own calls from its interrupt callback). Apart from local time, the changes keep the language's answers: `test/Smoke`
checks a set of them against Node's on every platform, and SSRS2's output matched the one with ClearScript's own library
byte for byte.

## How it is built

V8 is built as an official build (`is_official_build=true`) with ThinLTO, no symbols and without zeroed stack
variables (`init_stack_vars=false`); `patches/v8-build` changes V8's build files (`//build`, a repository of its own in a
V8 checkout): `0001-official-build-no-hardening.patch` leaves out, in an official build, the stack protector (macOS
and Linux), the array-bounds and return traps (`-fsanitize=array-bounds,return` with `-fsanitize-trap`) and
`-fwhole-program-vtables` (with which V8 15.6's monolith's mksnapshot fails to link: an undefined vtable). On macOS and
Linux V8 has its own C++ library (`use_custom_libcxx=true`, libc++ and libc++abi of V8's tree, built beside the monolith
and linked into the library), without libc++'s hardening (`patches/v8/0007-no-libcxx-hardening.patch`); the library's
own code (ClearScript's, `Unix/ClearScriptV8/Makefile`) is compiled by V8's clang against that libc++ as ThinLTO
bitcode too and linked by V8's lld, so that V8 and the library are optimised as one program at the link. The library
needs no C++ library of the system (`build.sh` checks it); on macOS it exports ClearScript's entry points alone
(`exports-macos.txt`, an exported symbols list: V8's and libc++'s C++ symbols were exported too, 43,000, and the
dynamic loader coalesced 11,000 weak definitions at each load: a library's load took 10.5 ms, 1.9 with the list;
`build.sh` checks the count), as `--exclude-libs` leaves them on Linux; Linux's links GCC's runtime statically, as before. On
Windows V8 keeps Microsoft's C++ library, which ClearScript's projects use (V8's API hands C++ library types across):
ClearScript's project is built with V8's clang-cl and lld-link in place of Visual Studio's, its code ThinLTO bitcode
too. Pointer compression and V8's sandbox stay off (ClearScript's array buffers and external memory live outside any
cage).

### Profile

`profiles/ClearScriptV8.profdata.xz` is a profile of the instrumented library (`chrome_pgo_phase=1`, and ClearScript's
code compiled and linked with `-fprofile-generate`), recorded on macOS arm64 on a corpus of real pages with the
library's main embedder, merged with `llvm-profdata` of the same clang revision as V8's (Chromium's `coverage_tools`
package: `tools/clang/scripts/update.py --package=coverage_tools --output-dir=<folder>`). It names ClearScript's
functions by `ClearScriptV8/<file>.cpp` and V8's by their sources from a folder three levels down (`out/<cpu>/Release`),
as the build compiles them. 36 MB unpacked (`sha256 a2c8f0ce843ba7c76019a549227403f3b151034ef97e561d48312ea0a2524f0f`),
3.3 MB packed with xz; `build.sh` unpacks it into the work folder and V8 and the library are compiled with it
(`chrome_pgo_phase=2`, `pgo_data_path`, `-fprofile-use`).

It applies where a function's name and control flow are those it was recorded with: all of it on osx-arm64; most of
it on osx-x64, linux-x64 and linux-arm64 (the same name mangling; code that differs by CPU or system, and functions
whose signature holds a 64-bit integer, `long long` on macOS and `long` on Linux, go without); less on linux-arm. The
compiler ignores the rest, which is then optimised as without a profile. Windows names functions differently
(Microsoft's mangling), so the Windows libraries are built without it (`chrome_pgo_phase=0`, ThinLTO alone): a profile
for them would be recorded the same way with Windows builds (an instrumented V8 and library, `clang_rt.profile` of V8's
clang, the corpus run on Windows x64, x86 and arm64), merged and committed beside this one.

A profile goes out of date where the code changes (a V8 update, a patch): the functions changed lose it, the rest keep
it. It is recorded again after a V8 update.

## Updating V8

The patches apply to a pristine V8 tag, ClearScript's first and SSRS2's on top, each with a three-way merge: a V8 patch
release (15.6.75.x) usually takes them as they are. For another V8 version, apply the series to the old tag as commits,
rebase them onto the new tag (conflicts come one patch at a time), and export each commit back to its file. When
ClearScript publishes its own changes for that V8, they replace both `0001` patches and only the `0002` ones are
ported. `build.sh` and
`build.ps1` take the revision from `v8_revision`.

## Platforms

osx-arm64, osx-x64, linux-x64, linux-arm64, linux-arm, win-x64, win-x86, win-arm64. The Linux libraries are built
against V8's Debian 11 sysroots, for older glibc versions than the build machine's (the build says which). GitHub
Actions builds each one (`.github/workflows/build.yml`) and loads it through ClearScript on a machine of its kind
(linux-arm under QEMU, osx-x64 under Rosetta). Under QEMU, .NET runs with W^X off (`DOTNET_EnableWriteXorExecute=0`):
QEMU's user mode does not see the code .NET patches through its second mapping of the pages, and a host call's second
run crashed once the test had run enough (the released ssrs2.27 library too, 2026-11-23; with W^X off, every run passes).

## Releases

Each release has a zip per RID holding the library and its licences, `SHA256SUMS`, and GitHub's attestation of where it
was built: `gh attestation verify ClearScriptV8.linux-x64.zip --repo AntoineGou/ssrs2-v8`.

A tag ending in `-mac` (`v15.6.75.33-ssrs2.7-mac`) builds, tests and publishes `osx-arm64` alone, as a prerelease: a
development round in about an hour and a half (a full release takes about two and a half, its slowest build osx-x64's).
Packages take full releases only: tag the same commit without `-mac` when the round is done.

## Building

```
./build.sh <work folder> [arm64|x64|arm]      macOS (arm64, x64) or Linux on x64 (x64, arm64, arm)
./build.ps1 <work folder> [x64|x86|arm64]     Windows with Visual Studio 2022, its Clang tools and the Windows SDK
```

The first build downloads several GB (depot_tools, V8 and its dependencies, V8's own clang, lld and libc++).
`build.sh` needs python3, which unpacks the profile. V8 takes about 15 minutes on an M-series Mac and one to two hours
on a 4-core machine, the library's link-time optimisation a few minutes more. The library lands in
`<work folder>/out`, with its licences.

## Licences

This repository's scripts, workflow and test are under the MIT licence (`LICENSE`). The V8 patch is under V8's licence
(BSD-3-Clause), the ClearScript patch under ClearScript's (MIT). A built library holds V8 (BSD-3-Clause), the
third-party code V8 links in (ICU, Abseil, Highway, simdutf, fast_float, dragonbox, FP16, zlib, inspector_protocol;
on macOS and Linux libc++ and libc++abi, Apache-2.0 with LLVM exceptions), ClearScript (MIT) and nlohmann/json (MIT):
their licences are in each release's `licenses` folder. The profile in `profiles` is under this repository's licence.

Not affiliated with the ClearScript or V8 projects. This repository is SSRS2's build: it takes no issues or pull
requests.
