// dotnet Smoke.dll <folder>: runs smoke.js with the ClearScriptV8 library in <folder> and checks its answers against
// expected.txt, stock V8's (Node's) answers; and that the date's local time is UTC whatever the machine's time zone, as
// our V8 has it (the workflow sets another zone first).
using System.Diagnostics;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Text;
using SSRS2.ClearScript.JavaScript;
using SSRS2.ClearScript.V8;
using SSRS2.ClearScript;

// (ClearScript loads its library from the app's folder on .NET)
foreach (var library in Directory.GetFiles(args[0], "SSRS2.ClearScriptV8.*"))
    File.Copy(library, Path.Combine(AppContext.BaseDirectory, Path.GetFileName(library)), overwrite: true);
// (patches/clearscript/0041's check runs each of its trials in a child process of this program, which does that
// trial alone: before anything else makes an isolate)
if (SealedReadOnlySpace.IsChild) return SealedReadOnlySpace.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First()) == SealedReadOnlySpace.Expected ? 0 : 1;
// (patches/clearscript/0047's check, the same way: a child process traces its own collections)
if (CollectOnce.IsChild) return CollectOnce.Child(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
// (patches/clearscript/0050 to 0054's check, the same way: a child process runs the stress alone, under V8's stress flag)
if (IsolateLifetimes.IsChild) return IsolateLifetimes.Child();
// (patches/clearscript/0055's check, the same way: a child process makes the process's snapshot blob alone)
if (CreatorWorkers.IsChild) return CreatorWorkers.Child(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
// (patches/v8/0012's check, the same way: a child process makes its own blob and lists its scripts through an inspector)
// (patches/clearscript/0065's blob check, the same way: a child process makes its own blob, 0027's being this one's)
if (LazyGlobalsBlob.IsChild) { Console.WriteLine("lazy blob: " + LazyGlobals.CheckSnapshot(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First())); return 0; }
if (EmbeddedScripts.IsChild) { Console.WriteLine("embedded scripts: " + EmbeddedScripts.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First())); return 0; }
// (patches/clearscript/0068's check, the same way: a child process asks for the trap handler before its first isolate)
if (WasmTrapHandlers.IsChild) { Console.WriteLine("wasm trap handler: " + WasmTrapHandlers.Child(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First())); return 0; }
// (patches/clearscript/0027, first: a process makes one snapshot blob and every isolate made after it starts from it)
var snapshot = SnapshotContexts.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"snapshot contexts: {snapshot}");
var script = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "smoke.js"));
var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "expected.txt")).Trim();
using var engine = new V8ScriptEngine();
var answer = (string)engine.Evaluate(script);
var offset = Convert.ToInt32(engine.Evaluate("new Date(0).getTimezoneOffset()"));
Console.WriteLine($"{answer}\ntime zone offset {offset}");
var calls = HostCalls.Check(engine, Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"host calls: {calls}");
using var moduleEngine = new V8ScriptEngine(V8ScriptEngineFlags.EnableDynamicModuleImports);
var modules = Modules.Check(moduleEngine);
Console.WriteLine($"modules: {modules}");
var microtasks = Microtasks.Check(engine, Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"microtasks: {microtasks}");
var realms = CreationContexts.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"creation contexts: {realms}");
var scheduled = ImportSchedulers.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"import scheduler: {scheduled}");
var heap = HeapLimits.Check();
Console.WriteLine($"heap limit: {heap}");
var referrer = KeptReferrers.Check();
Console.WriteLine($"kept referrer: {referrer}");
var codeLike = CodeLikes.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"code-like: {codeLike}");
var undetectable = Undetectables.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"undetectable: {undetectable}");
var noReferrer = NoReferrers.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"no referrer: {noReferrer}");
var incumbent = Incumbents.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"incumbent: {incumbent}");
var evalCallers = EvalCallers.Check();
Console.WriteLine($"eval callers: {evalCallers}");
var links = ContextLinks.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"context links: {links}");
var wasmMemory = WasmMemoryLimits.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"wasm memory limit: {wasmMemory}");
var codeGen = CodeGenChecks.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"code generation check: {codeGen}");
var entry = EntryContexts.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"entry context: {entry}");
var immutable = ImmutableGlobals.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"immutable global prototype: {immutable}");
var immutablePrototype = ImmutablePrototypes.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"immutable prototype: {immutablePrototype}");
var interceptors = InterceptorObjects.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"interceptors: {interceptors}");
var prototypeSetup = PrototypeSetups.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"prototype setup: {prototypeSetup}");
var scriptIds = FunctionScriptIds.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"function script id: {scriptIds}");
var digests = TextDigests.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"text digest: {digests}");
var arena = StringArenas.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"string arena: {arena}");
var handleCalls = HandlesAndCalls.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"handles and calls: {handleCalls}");
var tables = InterceptorTables.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"interceptor tables: {tables}");
var guards = InterceptorTableGuards.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"interceptor table guards: {guards}");
var hostCheck = CodeGenHostChecks.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"code generation host check: {hostCheck}");
var codeLikeSources = CodeLikeSources.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"code-like sources: {codeLikeSources}");
var callsIn = CallsInContext.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"calls in a context: {callsIn}");
var immutableByHandle = ImmutablePrototypesByHandle.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"immutable prototype by handle: {immutableByHandle}");
var proxies = ProxyKinds.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"proxy kind and target: {proxies}");
var hostScheduler = ImportHostSchedulers.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"import host scheduler: {hostScheduler}");
var namedHost = NamedHostInterceptors.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"named host interceptors: {namedHost}");
var tableQueries = TableQueries.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"table queries: {tableQueries}");
var tokens = SecurityTokens.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"security tokens: {tokens}");
var codeLikeObjects = CodeLikeObjects.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"code-like objects: {codeLikeObjects}");
var sealedReadOnly = SealedReadOnlySpace.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"sealed read-only space: {sealedReadOnly}");
var recording = RecordingFunctions.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"recording functions: {recording}");
var directInPlace = DirectCallsInPlace.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"direct calls in place: {directInPlace}");
var typedCalls = TypedCalls.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"typed calls: {typedCalls}");
var watched = WatchedObjects.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"watched objects: {watched}");
var arenaLimits = ArenaLimits.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"string arena limits: {arenaLimits}");
var collectOnce = CollectOnce.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"collect once: {collectOnce}");
var pageEnvironment = PageEnvironment.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"page environment: {pageEnvironment}");
var isolateLifetimes = IsolateLifetimes.Check();
Console.WriteLine($"isolate lifetimes: {isolateLifetimes}");
var sideBySide = RuntimesSideBySide.Check();
Console.WriteLine($"runtimes side by side: {sideBySide}");
var creatorWorkers = CreatorWorkers.Check();
Console.WriteLine($"creator workers: {creatorWorkers}");
var noInternalGlobal = NoInternalGlobals.Check();
Console.WriteLine($"no internal global: {noInternalGlobal}");
var clockCells = ClockCells.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"clock cells: {clockCells}");
var queried = QueryObjects.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"query objects: {queried}");
var thrownSymbols = ThrownSymbols.Check();
Console.WriteLine($"thrown symbol: {thrownSymbols}");
var members = GlobalMembers.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"global members: {members}");
var oneClient = DebugAgentOneClient.Check();
Console.WriteLine($"debug agent one client: {oneClient}");
var embeddedScripts = EmbeddedScripts.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"embedded scripts: {embeddedScripts}");
var embedderFrames = EmbedderFrames.Check();
Console.WriteLine($"embedder frames: {embedderFrames}");
var rejectedSymbols = RejectedSymbols.Check();
Console.WriteLine($"rejected symbols: {rejectedSymbols}");
var internalProperties = InternalProperties.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"internal properties: {internalProperties}");
var thrownPlaces = ThrownPlaces.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"thrown places: {thrownPlaces.Replace("\n", "\\n").Replace("\t", "\\t")}");
var scriptOffsets = ScriptOffsets.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"script offsets: {scriptOffsets}");
var disposedContexts = DisposedContexts.Check();
Console.WriteLine($"disposed contexts: {disposedContexts}");
var lazySnapshot = LazyGlobalsBlob.Check();
var lazy = LazyGlobals.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"lazy globals: {lazy} | {lazySnapshot}");
var keptCleared = KeptObjectsCleared.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"kept objects cleared: {keptCleared}");
var loadLater = ImportsLoadedLater.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"imports loaded later: {loadLater}");
var locales = DefaultLocales.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"default locale beside background compiles: {locales}");
var trapHandler = WasmTrapHandlers.Check(Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First());
Console.WriteLine($"wasm trap handler: {trapHandler}");
var interrupted = InterruptedScripts.Check();
Console.WriteLine($"interrupted scripts: {interrupted}");
if (answer == expected && offset == 0 && calls == HostCalls.Expected && modules == Modules.Expected && microtasks == Microtasks.Expected && realms == CreationContexts.Expected
    && scheduled == ImportSchedulers.Expected && heap == HeapLimits.Expected && referrer == KeptReferrers.Expected && codeLike == CodeLikes.Expected && undetectable == Undetectables.Expected && noReferrer == NoReferrers.Expected && incumbent == Incumbents.Expected
    && evalCallers == EvalCallers.Expected && links == ContextLinks.Expected && wasmMemory == WasmMemoryLimits.Expected
    && codeGen == CodeGenChecks.Expected && entry == EntryContexts.Expected && immutable == ImmutableGlobals.Expected
    && immutablePrototype == ImmutablePrototypes.Expected && interceptors == InterceptorObjects.Expected
    && prototypeSetup == PrototypeSetups.Expected && scriptIds == FunctionScriptIds.Expected && digests == TextDigests.Expected && snapshot == SnapshotContexts.Expected
    && arena == StringArenas.Expected && handleCalls == HandlesAndCalls.Expected && tables == InterceptorTables.Expected
    && guards == InterceptorTableGuards.Expected && hostCheck == CodeGenHostChecks.Expected && codeLikeSources == CodeLikeSources.Expected
    && callsIn == CallsInContext.Expected && immutableByHandle == ImmutablePrototypesByHandle.Expected && proxies == ProxyKinds.Expected
    && hostScheduler == ImportHostSchedulers.Expected && namedHost == NamedHostInterceptors.Expected && tableQueries == TableQueries.Expected
    && tokens == SecurityTokens.Expected && codeLikeObjects == CodeLikeObjects.Expected && sealedReadOnly == SealedReadOnlySpace.Expected
    && recording == RecordingFunctions.Expected && directInPlace == DirectCallsInPlace.Expected && typedCalls == TypedCalls.Expected
    && watched == WatchedObjects.Expected && arenaLimits == ArenaLimits.Expected && collectOnce == CollectOnce.Expected
    && pageEnvironment == PageEnvironment.Expected && isolateLifetimes == IsolateLifetimes.Expected && sideBySide == RuntimesSideBySide.Expected
    && creatorWorkers == CreatorWorkers.Expected && noInternalGlobal == NoInternalGlobals.Expected
    && clockCells == ClockCells.Expected && queried == QueryObjects.Expected && thrownSymbols == ThrownSymbols.Expected && members == GlobalMembers.Expected && oneClient == DebugAgentOneClient.Expected
    && embeddedScripts == EmbeddedScripts.Expected && embedderFrames == EmbedderFrames.Expected && rejectedSymbols == RejectedSymbols.Expected
    && internalProperties == InternalProperties.Expected && thrownPlaces == ThrownPlaces.Expected && scriptOffsets == ScriptOffsets.Expected
    && disposedContexts == DisposedContexts.Expected && lazy == LazyGlobals.Expected && lazySnapshot == LazyGlobals.ExpectedSnapshot
    && keptCleared == KeptObjectsCleared.Expected && loadLater == ImportsLoadedLater.Expected
    && locales == DefaultLocales.Expected && trapHandler == WasmTrapHandlers.Expected
    && interrupted == InterruptedScripts.Expected) return 0;
Console.Error.WriteLine($"expected:\n{expected}\ntime zone offset 0\nhost calls: {HostCalls.Expected}\nmodules: {Modules.Expected}\nmicrotasks: {Microtasks.Expected}\ncreation contexts: {CreationContexts.Expected}\nimport scheduler: {ImportSchedulers.Expected}\nheap limit: {HeapLimits.Expected}\nkept referrer: {KeptReferrers.Expected}\ncode-like: {CodeLikes.Expected}\nundetectable: {Undetectables.Expected}\nno referrer: {NoReferrers.Expected}\nincumbent: {Incumbents.Expected}\neval callers: {EvalCallers.Expected}\ncontext links: {ContextLinks.Expected}\nwasm memory limit: {WasmMemoryLimits.Expected}\ncode generation check: {CodeGenChecks.Expected}\nentry context: {EntryContexts.Expected}\nimmutable global prototype: {ImmutableGlobals.Expected}\nimmutable prototype: {ImmutablePrototypes.Expected}\ninterceptors: {InterceptorObjects.Expected}\nprototype setup: {PrototypeSetups.Expected}\nfunction script id: {FunctionScriptIds.Expected}\nstring arena: {StringArenas.Expected}\nhandles and calls: {HandlesAndCalls.Expected}\ninterceptor tables: {InterceptorTables.Expected}\ninterceptor table guards: {InterceptorTableGuards.Expected}\ncode generation host check: {CodeGenHostChecks.Expected}\ncode-like sources: {CodeLikeSources.Expected}\ncalls in a context: {CallsInContext.Expected}\nimmutable prototype by handle: {ImmutablePrototypesByHandle.Expected}\nproxy kind and target: {ProxyKinds.Expected}\nimport host scheduler: {ImportHostSchedulers.Expected}\nnamed host interceptors: {NamedHostInterceptors.Expected}\ntable queries: {TableQueries.Expected}\nsecurity tokens: {SecurityTokens.Expected}\ncode-like objects: {CodeLikeObjects.Expected}\nsealed read-only space: {SealedReadOnlySpace.Expected}\nrecording functions: {RecordingFunctions.Expected}\ndirect calls in place: {DirectCallsInPlace.Expected}\ntyped calls: {TypedCalls.Expected}\nwatched objects: {WatchedObjects.Expected}\nstring arena limits: {ArenaLimits.Expected}\ncollect once: {CollectOnce.Expected}\npage environment: {PageEnvironment.Expected}\nisolate lifetimes: {IsolateLifetimes.Expected}\nruntimes side by side: {RuntimesSideBySide.Expected}\ncreator workers: {CreatorWorkers.Expected}\nno internal global: {NoInternalGlobals.Expected}\nclock cells: {ClockCells.Expected}\nquery objects: {QueryObjects.Expected}\nthrown symbol: {ThrownSymbols.Expected}\nglobal members: {GlobalMembers.Expected}\ndebug agent one client: {DebugAgentOneClient.Expected}\nembedded scripts: {EmbeddedScripts.Expected}\nembedder frames: {EmbedderFrames.Expected}\nrejected symbols: {RejectedSymbols.Expected}\ninternal properties: {InternalProperties.Expected}\nthrown places: {ThrownPlaces.Expected.Replace("\n", "\\n").Replace("\t", "\\t")}\nscript offsets: {ScriptOffsets.Expected}\ndisposed contexts: {DisposedContexts.Expected}\nlazy globals: {LazyGlobals.Expected} | {LazyGlobals.ExpectedSnapshot}\nkept objects cleared: {KeptObjectsCleared.Expected}\nimports loaded later: {ImportsLoadedLater.Expected}\ndefault locale beside background compiles: {DefaultLocales.Expected}\nwasm trap handler: {WasmTrapHandlers.Expected}\ninterrupted scripts: {InterruptedScripts.Expected}");
return 1;

// patches/clearscript/0012: an import() in code a kept script made (a Function's, here called from the host, outside any
// script's execution) finds its referrer after the script cache has dropped that script's entry (1,100 scripts run since):
// the loader is asked, with the script's document; without the patch the import failed with "Invalid module load request".
static class KeptReferrers
{
    public const string Expected = "host.js ./m.js";

    internal sealed class Loader : SSRS2.ClearScript.DocumentLoader
    {
        public string Seen = "";
        public override SSRS2.ClearScript.Document LoadDocument(SSRS2.ClearScript.DocumentSettings settings, SSRS2.ClearScript.DocumentInfo? sourceInfo,
            string specifier, SSRS2.ClearScript.DocumentCategory category, SSRS2.ClearScript.DocumentContextCallback contextCallback)
        {
            if (specifier.EndsWith("\0import()", StringComparison.Ordinal)) specifier = specifier[..^"\0import()".Length];
            Seen = $"{sourceInfo?.Name} {specifier}";
            return new SSRS2.ClearScript.StringDocument(new SSRS2.ClearScript.DocumentInfo(new Uri("file:///m.js")) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard }, "export default 1;");
        }

        public override Task<SSRS2.ClearScript.Document> LoadDocumentAsync(SSRS2.ClearScript.DocumentSettings settings, SSRS2.ClearScript.DocumentInfo? sourceInfo,
            string specifier, SSRS2.ClearScript.DocumentCategory category, SSRS2.ClearScript.DocumentContextCallback contextCallback) =>
            Task.FromResult(LoadDocument(settings, sourceInfo, specifier, category, contextCallback));
    }

    public static string Check()
    {
        using var engine = new V8ScriptEngine(V8ScriptEngineFlags.EnableDynamicModuleImports);
        var loader = new Loader();
        engine.DocumentSettings.Loader = loader;
        using var host = engine.Compile(new SSRS2.ClearScript.DocumentInfo("host.js"), "globalThis.go = () => Function(\"return import('./m.js')\")();");
        engine.Execute(host);
        for (int i = 0; i < 1100; i++) engine.Execute(new SSRS2.ClearScript.DocumentInfo("s" + i + ".js"), i + ";");
        try { engine.Invoke("go"); } catch (Exception e) { return "error " + e.Message; }
        return loader.Seen.Length > 0 ? loader.Seen : "not asked";
    }
}

// patches/clearscript/0015: the host's stand-in for a referrer the library no longer knows (Ssrs2_SetNoReferrerName). It
// was reached by V8's eval cache, keyed by the text and the context's empty function, handing the second engine the eval
// code the first compiled, whose referrer (a.js, gone) the library no longer knew. Since patches/v8/0004 the cache is keyed
// by the native context too: the second engine compiles its own code and its import names b.js, the stand-in left as a
// backstop for code whose referrer is gone.
static unsafe class NoReferrers
{
    public const string Expected = "a.js ./m.js|b.js ./m.js";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_SetNoReferrerName", out var export)) return "export missing";
        var set = (delegate* unmanaged[Stdcall]<byte*, int>)export;
        using var runtime = new V8Runtime();
        using var stand = runtime.Compile(new SSRS2.ClearScript.DocumentInfo("noref"), "0");
        fixed (byte* name = "noref\0"u8) set(name);
        const string code = "globalThis.go = () => (0, eval)(\"import('./m.js')\");";
        string first;
        using (var a = runtime.CreateScriptEngine(V8ScriptEngineFlags.EnableDynamicModuleImports))
        {
            var loader = new KeptReferrers.Loader();
            a.DocumentSettings.Loader = loader;
            using (var script = a.Compile(new SSRS2.ClearScript.DocumentInfo("a.js"), code)) a.Execute(script);
            try { a.Invoke("go"); } catch (Exception e) { return "error " + e.Message; }
            first = loader.Seen;
        }
        using var b = runtime.CreateScriptEngine(V8ScriptEngineFlags.EnableDynamicModuleImports);
        var second = new KeptReferrers.Loader();
        b.DocumentSettings.Loader = second;
        for (int i = 0; i < 1100; i++) b.Execute(new SSRS2.ClearScript.DocumentInfo("t" + i + ".js"), i + ";");
        using (var script = b.Compile(new SSRS2.ClearScript.DocumentInfo("b.js"), code)) b.Execute(script);
        try { b.Invoke("go"); } catch (Exception e) { return first + "|error " + e.Message; }
        return first + "|" + (second.Seen.Length > 0 ? second.Seen : "not asked");
    }
}

// patches/v8/0004: V8's eval cache keyed by the native context too (indirect eval and the Function constructor were keyed
// by the context's closure, which every context shares): two engines of one runtime, both alive, run the same text from
// their own scripts and each import names its own script (0016 and before: the second named a.js); the first, asked
// again, still its own.
static class EvalCallers
{
    public const string Expected = "a.js ./m.js,a.js ./m.js|b.js ./m.js,b.js ./m.js|a.js ./m.js,a.js ./m.js";

    public static string Check()
    {
        using var runtime = new V8Runtime();
        const string code = "globalThis.go = () => { Function(\"return import('./m.js')\")(); return 0; };"
            + "globalThis.ev = () => { (0, eval)(\"import('./m.js')\"); return 0; };";
        string Run(V8ScriptEngine engine, KeptReferrers.Loader loader)
        {
            try { engine.Invoke("go"); } catch (Exception e) { return "error " + e.Message; }
            var function = loader.Seen;
            try { engine.Invoke("ev"); } catch (Exception e) { return "error " + e.Message; }
            return function + "," + loader.Seen;
        }
        using var a = runtime.CreateScriptEngine(V8ScriptEngineFlags.EnableDynamicModuleImports);
        var la = new KeptReferrers.Loader();
        a.DocumentSettings.Loader = la;
        using (var script = a.Compile(new SSRS2.ClearScript.DocumentInfo("a.js"), code)) a.Execute(script);
        using var b = runtime.CreateScriptEngine(V8ScriptEngineFlags.EnableDynamicModuleImports);
        var lb = new KeptReferrers.Loader();
        b.DocumentSettings.Loader = lb;
        using (var script = b.Compile(new SSRS2.ClearScript.DocumentInfo("b.js"), code)) b.Execute(script);
        var first = Run(a, la);
        var second = Run(b, lb);
        var again = Run(a, la);
        return first + "|" + second + "|" + again;
    }
}

// patches/clearscript/0011: a script past the runtime's soft heap limit (MaxHeapSize) is stopped while the .NET thread pool,
// which ClearScript's heap watch timer runs on, is blocked: the near-heap-limit expansion checks the limit on the script's
// own thread (without it, the script ran on and its heap grew to 12 GB in 8 s).
static class HeapLimits
{
    public const string Expected = "stopped";

    static volatile bool s_released;

    public static string Check()
    {
        // (the pool's threads held, polling a flag: a wait the pool does not see as blocking, so no thread is added for it
        // until its starvation rule adds one each half second or so, behind the items queued before the timer's)
        ThreadPool.GetMinThreads(out int min, out _);
        for (int k = 0; k < 8 * Math.Max(min, Environment.ProcessorCount); k++) ThreadPool.QueueUserWorkItem(_ => { while (!s_released) Thread.Sleep(20); });
        Thread.Sleep(200);
        try
        {
            using var runtime = new V8Runtime("heap", new V8RuntimeConstraints { MaxOldSpaceSize = 64, MaxNewSpaceSize = 16, HeapExpansionMultiplier = 1.5 });
            runtime.MaxHeapSize = (UIntPtr)(96UL << 20);
            runtime.HeapSizeSampleInterval = TimeSpan.FromMilliseconds(10);
            using var engine = runtime.CreateScriptEngine();
            var started = System.Diagnostics.Stopwatch.StartNew();
            string outcome;
            try
            {
                engine.Execute("var keep = []; var t0 = Date.now(); while (Date.now() - t0 < 10000) keep.push(new Array(100000).fill(keep.length));");
                outcome = "not stopped";
            }
            catch (SSRS2.ClearScript.ScriptInterruptedException) { outcome = "stopped"; }
            catch (SSRS2.ClearScript.ScriptEngineException e) { outcome = e.Message.Contains("memory limit", StringComparison.Ordinal) ? "stopped" : "error " + e.Message; }
            return outcome == "stopped" && started.Elapsed > TimeSpan.FromSeconds(2) ? $"stopped after {started.Elapsed.TotalSeconds:0.0} s" : outcome;
        }
        finally { s_released = true; }
    }
}

// patches/clearscript/0008: with a scheduler installed, import() hands it each module not evaluated yet as a function and
// the module's name, the module evaluated when the function is called (not in a microtask); a dynamically imported module
// that throws rejects the import alone, its evaluation's own promise handled (no rejection without a handler is left).
static unsafe class ImportSchedulers
{
    public const string Expected = "1:before after:2:true:before after evaluated:bad:0";

    sealed class Loader : SSRS2.ClearScript.DocumentLoader
    {
        public override SSRS2.ClearScript.Document LoadDocument(SSRS2.ClearScript.DocumentSettings settings, SSRS2.ClearScript.DocumentInfo? sourceInfo,
            string specifier, SSRS2.ClearScript.DocumentCategory category, SSRS2.ClearScript.DocumentContextCallback contextCallback)
        {
            if (specifier.EndsWith("\0import()", StringComparison.Ordinal)) specifier = specifier[..^"\0import()".Length];
            return new SSRS2.ClearScript.StringDocument(new SSRS2.ClearScript.DocumentInfo(new Uri("file:///" + specifier.TrimStart('.', '/'))) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
                specifier.Contains("side", StringComparison.Ordinal) ? "globalThis.order.push('evaluated');" : "throw new Error('bad');");
        }

        public override Task<SSRS2.ClearScript.Document> LoadDocumentAsync(SSRS2.ClearScript.DocumentSettings settings, SSRS2.ClearScript.DocumentInfo? sourceInfo,
            string specifier, SSRS2.ClearScript.DocumentCategory category, SSRS2.ClearScript.DocumentContextCallback contextCallback) =>
            Task.FromResult(LoadDocument(settings, sourceInfo, specifier, category, contextCallback));
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallImportScheduler", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine(V8ScriptEngineFlags.EnableDynamicModuleImports);
        int unhandled = 0;
        engine.PromiseRejectionCallback = (kind, promise, value) =>
        {
            if (kind == V8PromiseRejectionEventKind.RejectedWithoutHandler) unhandled++;
            else if (kind == V8PromiseRejectionEventKind.HandlerAddedAfterRejection) unhandled--;
        };
        engine.DocumentSettings.Loader = new Loader();
        engine.DocumentSettings.AccessFlags = SSRS2.ClearScript.DocumentAccessFlags.EnableAllLoading;
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "importScheduler\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("globalThis.queued = []; const made = install(); ssrs2.importScheduler((run, name) => { queued.push([run, name]); }); made"));
        engine.Execute(new SSRS2.ClearScript.DocumentInfo(new Uri("file:///main2.js")) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
            "globalThis.order = ['before']; import('./side2.js'); import('./bad2.js').catch(e => { globalThis.caught = e.message; }); globalThis.order.push('after');");
        var before = (string)engine.Evaluate("order.join(' ')");
        var count = Convert.ToInt32(engine.Evaluate("queued.length"));
        // (the module's resource name, its document's: the URL's path or the URL, by platform)
        var name = ((string)engine.Evaluate("String(queued[0][1])")).EndsWith("side2.js", StringComparison.Ordinal) ? "true" : "false";
        engine.Execute("queued.forEach(q => q[0]())");
        engine.Execute("0");
        return $"{installed}:{before}:{count}:{name}:{engine.Evaluate("order.join(' ')")}:{engine.Evaluate("String(globalThis.caught)")}:{unhandled}";
    }
}

// patches/clearscript/0013: an instance of the code-like constructor is compiled by eval and the Function constructor (its
// toString), with another prototype too; a plain object with the same toString is returned by eval unevaluated.
static unsafe class CodeLikes
{
    public const string Expected = "1:42:7:true:object";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallCodeLike", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "codeLike\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("install()"));
        return installed + ":" + engine.Evaluate("class Script { toString() { return this.text; } }" +
            "const make = text => { const o = new ssrs2.codeLike(); Object.setPrototypeOf(o, Script.prototype); o.text = text; return o; };" +
            "const plain = new Script(); plain.text = '1';" +
            "[eval(make('6 * 7')), new Function(make('return 7'))(), make('x') instanceof Script, typeof eval(plain)].join(':')");
    }
}

// patches/clearscript/0014: an object of make(target, prototype) is undetectable (typeof "undefined", falsy, == null, not
// === undefined) yet callable as target, its indices target's and enumerated by target's length, its other names its
// prototype's (here target, a callable Proxy, as HTML's document.all is made of one).
static unsafe class Undetectables
{
    public const string Expected = "1:undefined:true:true:false:b:42:0,1:all";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallUndetectable", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "makeUndetectable\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("install()"));
        return installed + ":" + engine.Evaluate("const t = new Proxy(n => n * 2, { get: (f, k) => k === 'length' ? 2 : k === '0' ? 'a' : k === '1' ? 'b' : k === 'name' ? 'all' : undefined," +
            " has: (f, k) => k === '0' || k === '1' || k === 'length' });" +
            "const u = ssrs2.makeUndetectable(t, t);" +
            "[typeof u, !u, u == null, u === undefined, u[1], u(21), Object.keys(u).join(','), u.name].join(':')");
    }
}

// patches/clearscript/0007: the creation context of an object of another context of the isolate, a revoked Proxy's too,
// as its global object; undefined for a primitive.
static unsafe class CreationContexts
{
    public const string Expected = "1:true:true:true:true:undefined";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallCreationContext", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var runtime = new V8Runtime();
        using var a = runtime.CreateScriptEngine();
        using var b = runtime.CreateScriptEngine();
        a.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "creationGlobal\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(a.Evaluate("install()"));
        a.Global.SetProperty("other", b.Evaluate("globalThis"));
        a.Global.SetProperty("plain", b.Evaluate("({})"));
        // (made by a function of the other context called here: a revoked Proxy does not cross .NET)
        a.Global.SetProperty("makeRevoked", b.Evaluate("callable => { const r = Proxy.revocable(callable ? () => {} : {}, {}); r.revoke(); return r.proxy; }"));
        return installed + ":" + a.Evaluate("[ssrs2.creationGlobal(plain) === other, ssrs2.creationGlobal(makeRevoked(true)) === other, " +
            "ssrs2.creationGlobal(makeRevoked(false)) === other, ssrs2.creationGlobal({}) === globalThis, String(ssrs2.creationGlobal(1))].join(':')");
    }
}

// patches/clearscript/0005: a microtask checkpoint from inside a host call runs the queue then, not when the script returns.
static unsafe class Microtasks
{
    public const string Expected = "1:1";

    public static string Check(V8ScriptEngine engine, string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_PerformMicrotaskCheckpoint", out var export)) return "export missing";
        var perform = (delegate* unmanaged[Stdcall]<int>)export;
        engine.AddHostObject("checkpoint", new Func<int>(() => perform()));
        return (string)engine.Evaluate("var flag = 0; Promise.resolve().then(() => { flag = 1; }); checkpoint() + ':' + flag");
    }
}

// patches/clearscript/0004: an import's type attribute reaches the loader after the specifier ("\0type=text"), a text
// module made of a JSON document is the text (a synthetic module, evaluated in its context), and a dynamic import of a
// module that throws rejects with its error; patches/clearscript/0006: a module import() asks for is evaluated after the
// script that asked (before after evaluated), not inside the call; patches/clearscript/0010: an attribute other than type
// reaches the loader too ("\0attr=unknown"), a static import's and import()'s.
static class Modules
{
    public const string Expected = "hello|loader saw ./t.txt type=text|bad module|before after evaluated|import() ./bad.js ./side.js ./dyn.js|attr ./plain.js=unknown ./dyn.js=other";

    sealed class Loader : SSRS2.ClearScript.DocumentLoader
    {
        public string Seen = "";
        // (patches/clearscript/0009: the dynamic imports' specifiers, which end with a NUL and "import()", a static
        // import's not)
        public string Dynamic = "import()";
        // (patches/clearscript/0010: an attribute other than type, its key after a NUL and "attr=", before the type)
        public string Attributes = "attr";

        public override SSRS2.ClearScript.Document LoadDocument(SSRS2.ClearScript.DocumentSettings settings, SSRS2.ClearScript.DocumentInfo? sourceInfo,
            string specifier, SSRS2.ClearScript.DocumentCategory category, SSRS2.ClearScript.DocumentContextCallback contextCallback)
        {
            bool dynamic = specifier.EndsWith("\0import()", StringComparison.Ordinal);
            if (dynamic) specifier = specifier[..^"\0import()".Length];
            int attr = specifier.IndexOf("\0attr=", StringComparison.Ordinal);
            if (attr >= 0)
            {
                int end = specifier.IndexOf('\0', attr + 1);
                if (end < 0) end = specifier.Length;
                Attributes += $" {specifier[..attr]}={specifier[(attr + 6)..end]}";
                specifier = specifier[..attr] + specifier[end..];
            }
            if (dynamic) Dynamic += " " + specifier;
            if (specifier is "./plain.js" or "./dyn.js")
                return new SSRS2.ClearScript.StringDocument(new SSRS2.ClearScript.DocumentInfo(new Uri("file:///" + specifier.TrimStart('.', '/'))) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
                    "export default 1;");
            int marker = specifier.IndexOf("\0type=", StringComparison.Ordinal);
            if (marker >= 0)
            {
                Seen = $"{specifier[..marker]} type={specifier[(marker + 6)..]}";
                return new SSRS2.ClearScript.StringDocument(new SSRS2.ClearScript.DocumentInfo(new Uri("file:///t.txt")) { Category = SSRS2.ClearScript.DocumentCategory.Json }, "\"hello\"");
            }
            if (specifier.Contains("side", StringComparison.Ordinal))
                return new SSRS2.ClearScript.StringDocument(new SSRS2.ClearScript.DocumentInfo(new Uri("file:///side.js")) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
                    "globalThis.order.push('evaluated');");
            return new SSRS2.ClearScript.StringDocument(new SSRS2.ClearScript.DocumentInfo(new Uri("file:///" + specifier.TrimStart('.', '/'))) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
                "throw new Error('bad module');");
        }

        public override Task<SSRS2.ClearScript.Document> LoadDocumentAsync(SSRS2.ClearScript.DocumentSettings settings, SSRS2.ClearScript.DocumentInfo? sourceInfo,
            string specifier, SSRS2.ClearScript.DocumentCategory category, SSRS2.ClearScript.DocumentContextCallback contextCallback) =>
            Task.FromResult(LoadDocument(settings, sourceInfo, specifier, category, contextCallback));
    }

    public static string Check(V8ScriptEngine engine)
    {
        var loader = new Loader();
        engine.DocumentSettings.Loader = loader;
        engine.DocumentSettings.AccessFlags = SSRS2.ClearScript.DocumentAccessFlags.EnableAllLoading;
        engine.Execute(new SSRS2.ClearScript.DocumentInfo(new Uri("file:///main.js")) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
            "import t from './t.txt' with { type: 'text' }; import './plain.js' with { unknown: 'x' }; globalThis.moduleText = t;"
            + " import('./bad.js').then(() => { globalThis.moduleError = 'resolved'; }, e => { globalThis.moduleError = e.message; });"
            + " globalThis.order = ['before']; import('./side.js'); globalThis.order.push('after'); import('./dyn.js', { with: { other: 'y' } });");
        var order = (SSRS2.ClearScript.ScriptObject)engine.Global.GetProperty("order");
        return $"{engine.Global.GetProperty("moduleText")}|loader saw {loader.Seen}|{engine.Global.GetProperty("moduleError")}|{string.Join(" ", order.PropertyIndices.Select(i => order.GetProperty(i)))}|{loader.Dynamic}|{loader.Attributes}";
    }
}

// SSRS2's direct and fast calls (patches/clearscript/0003): installed from inside a host call, as SSRS2's engine does,
// then called by the script: a fast call of two int32s (enough times for the optimizing compiler's direct call) and a
// direct call echoing a string, a number and a boolean.
static unsafe class HostCalls
{
    public static readonly string Expected = $"{Sum()} héllo|2.5|true";

    [StructLayout(LayoutKind.Sequential)]
    struct Value { public int Kind; public int Length; public double Number; public nint Data; }

    static char* s_answer;

    static int Sum() { int s = 0; for (int i = 0; i < 100000; i++) s = unchecked(s + i + 1); return s; }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static int Add(int a, int b) => a + b;

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static void Dispatch(int slot, Value* args, int count, Value* answer)
    {
        var text = count == 3 && args[0].Kind == 4 && args[1].Kind == 2 && args[2].Kind == 3
            ? $"{new string((char*)args[0].Data, 0, args[0].Length)}|{args[1].Number.ToString(System.Globalization.CultureInfo.InvariantCulture)}|{(args[2].Number != 0 ? "true" : "false")}"
            : $"bad arguments ({count})";
        if (s_answer == null) s_answer = (char*)NativeMemory.Alloc(256, sizeof(char));
        int n = Math.Min(text.Length, 256);
        text.AsSpan(0, n).CopyTo(new Span<char>(s_answer, n));
        *answer = new Value { Kind = 4, Length = n, Data = (nint)s_answer };
    }

    public static string Check(V8ScriptEngine engine, string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallFastCalls", out var fastExport)
            || !NativeLibrary.TryGetExport(handle, "Ssrs2_InstallDirectCalls", out var directExport))
            return "exports missing";
        var installFast = (delegate* unmanaged[Stdcall]<byte*, int, byte**, int*, int*, void**, int>)fastExport;
        var installDirect = (delegate* unmanaged[Stdcall]<byte*, int, byte**, int*, void*, int>)directExport;
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "calls\0"u8, add = "add\0"u8, echo = "echo\0"u8)
            {
                byte* addName = add, echoName = echo;
                int arity = 2, fast = 1, slot = 0;
                void* function = (delegate* unmanaged[Cdecl]<int, int, int>)&Add;
                return installFast(holder, 1, &addName, &arity, &fast, &function) != 0
                    && installDirect(holder, 1, &echoName, &slot, (delegate* unmanaged[Cdecl]<int, Value*, int, Value*, void>)&Dispatch) != 0;
            }
        }));
        if (!(bool)engine.Evaluate("install()")) return "not installed";
        return (string)engine.Evaluate("var s = 0; for (var i = 0; i < 100000; i++) s = (s + calls.add(i, 1)) | 0; s + ' ' + calls.echo('héllo', 2.5, true)");
    }
}

// patches/clearscript/0016: withIncumbent(f)'s wrapper calls f with its this, the calling context's global and its own
// arguments, called directly and as an accessor; a function that is not one is refused.
static unsafe class Incumbents
{
    public const string Expected = "1:true:7:a,b:true:3:TypeError";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallIncumbent", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "withIncumbent\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("install()"));
        return installed + ":" + engine.Evaluate(
            "const w = ssrs2.withIncumbent(function (g, ...rest) { return [g === globalThis, this.v, rest.join(',')]; });" +
            "const o = { v: 7 }; const direct = w.call(o, 'a', 'b');" +
            "const p = { v: 3 }; Object.defineProperty(p, 'seen', { get: ssrs2.withIncumbent(function (g) { return [g === globalThis, this.v]; }) });" +
            "let refused = 'none'; try { ssrs2.withIncumbent(1); } catch (e) { refused = e.name; }" +
            "[...direct, ...p.seen, refused].join(':')");
    }
}

// patches/clearscript/0017: a disposed engine's script still runs when an asynchronous WebAssembly compile it began
// finishes (a task V8 posts for the isolate resolves its promise in the engine's context); a host function called from the
// promise's reactions finds no context and does nothing. Without the patch it read the freed context (a crash, or a call).
// The reactions mark shared memory another engine of the runtime reads, to know they ran.
static class ContextLinks
{
    public const string Expected = "export:ran:1";

    public static string Check(string library)
    {
        if (!NativeLibrary.TryGetExport(NativeLibrary.Load(library), "Ssrs2_ContextLinks", out _)) return "export missing";
        using var runtime = new V8Runtime();
        using var b = runtime.CreateScriptEngine();
        b.Execute("globalThis.ran = new Int32Array(new SharedArrayBuffer(4));");
        var a = runtime.CreateScriptEngine();
        var calls = 0;
        a.AddHostObject("note", new Action(() => Interlocked.Increment(ref calls)));
        a.Global.SetProperty("ran", b.Global.GetProperty("ran"));
        a.Execute("note();");
        // one function of a million (i32.const 0, drop): its compile outlasts the dispose
        a.Execute(
            "const n = 1000000, body = 3 * n + 2;" +
            "const leb = v => { const out = []; do { let b = v & 127; v >>>= 7; if (v) b |= 128; out.push(b); } while (v); return out; };" +
            "const head = [0, 97, 115, 109, 1, 0, 0, 0, 1, 4, 1, 96, 0, 0, 3, 2, 1, 0, 10];" +
            "const sizes = [...leb(body + leb(body).length + 1), 1, ...leb(body), 0];" +
            "const bytes = new Uint8Array(head.length + sizes.length + body - 1);" +
            "bytes.set(head); bytes.set(sizes, head.length);" +
            "let k = head.length + sizes.length;" +
            "for (let i = 0; i < n; i++) { bytes[k++] = 0x41; bytes[k++] = 0; bytes[k++] = 0x1a; }" +
            "bytes[k] = 0x0b;" +
            "WebAssembly.compile(bytes).then(() => { Atomics.store(ran, 0, 1); note(); }, () => Atomics.store(ran, 0, 2));");
        a.Dispose();
        for (var i = 0; i < 500 && Convert.ToInt32(b.Evaluate("Atomics.load(ran, 0)")) == 0; i++) Thread.Sleep(10);
        var state = Convert.ToInt32(b.Evaluate("Atomics.load(ran, 0)"));
        return "export:" + (state == 1 ? "ran" : "state " + state) + ":" + calls;
    }
}

// patches/clearscript/0018: the soft heap limit (MaxHeapSize) counts WebAssembly memories, outside V8's heap: four of
// 128 MB filled under a 256 MB limit stop the script (it then runs 300 ms, past the heap watch timer's 10 ms; without the
// patch it ends normally); and a memory is 4 GB at most (a 64-bit one of 8 GB is refused with a RangeError).
static class WasmMemoryLimits
{
    public const string Expected = "export:ScriptEngineException:RangeError";

    public static string Check(string library)
    {
        if (!NativeLibrary.TryGetExport(NativeLibrary.Load(library), "Ssrs2_WasmMemoryLimit", out _)) return "export missing";
        string stopped;
        using (var runtime = new V8Runtime())
        {
            runtime.MaxHeapSize = (UIntPtr)(256UL << 20);
            runtime.HeapSizeSampleInterval = TimeSpan.FromMilliseconds(10);
            using var engine = runtime.CreateScriptEngine();
            try
            {
                engine.Execute("globalThis.ms = []; for (let i = 0; i < 4; i++) { const m = new WebAssembly.Memory({ initial: 2048 }); new Uint8Array(m.buffer).fill(1); ms.push(m); } const t = Date.now(); while (Date.now() - t < 300);");
                stopped = "not stopped";
            }
            catch (Exception e) { stopped = e.GetType().Name; }
        }
        using var other = new V8ScriptEngine();
        var refused = (string)other.Evaluate("try { new WebAssembly.Memory({ initial: 131072n, address: 'i64' }); 'made' } catch (e) { e.name }");
        return "export:" + stopped + ":" + refused;
    }
}

// patches/clearscript/0019: a context given a check of code made from strings: a direct eval keeps its scope, a string the
// check refuses is an EvalError with the message given (eval's and the Function constructor's), a value other than a
// string is eval's own answer; the check removed, strings compile again unchecked.
static unsafe class CodeGenChecks
{
    public const string Expected = "1:2:EvalError refused:3:EvalError refused:5:NOPE";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallCodeGenCheck", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "setCheck\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("install()"));
        return installed + ":" + engine.Evaluate(
            "ssrs2.setCheck((s, codeLike) => typeof s === 'string' && s.includes('NOPE') ? null : undefined, 'refused');" +
            "const e = f => { try { return String(f()); } catch (x) { return x.name + (x.message === 'refused' ? ' refused' : ''); } };" +
            "const r = [(function () { let l = 1; eval('l = 2'); return l; })(), e(() => eval('\"NOPE\"')), new Function('return 3')(), e(() => new Function('NOPE')), eval(5)];" +
            "ssrs2.setCheck(null); r.push(eval('\"NOPE\"')); r.join(':')");
    }
}

// patches/clearscript/0020: entryGlobal() is null in a script the host runs, and in a promise job the global of the job's
// context: here the context of the function the job calls, another engine's of the same runtime.
static unsafe class EntryContexts
{
    public const string Expected = "1:true:false:true";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallEntryContext", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var runtime = new V8Runtime();
        using var a = runtime.CreateScriptEngine();
        using var b = runtime.CreateScriptEngine();
        Func<int> installer = () => { fixed (byte* holder = "ssrs2\0"u8, name = "entryGlobal\0"u8) return install(holder, name); };
        a.AddHostObject("install", installer);
        b.AddHostObject("install", installer);
        var installed = Convert.ToInt32(a.Evaluate("install()")) & Convert.ToInt32(b.Evaluate("install()"));
        b.Execute("globalThis.seen = []; globalThis.job = () => seen.push(ssrs2.entryGlobal() === globalThis);");
        a.Global.SetProperty("job", b.Global.GetProperty("job"));
        a.Execute("globalThis.outside = ssrs2.entryGlobal() === null; Promise.resolve().then(job); Promise.resolve().then(() => { globalThis.own = ssrs2.entryGlobal() === globalThis; });");
        return installed + ":" + a.Evaluate("String(outside)") + ":" + a.Evaluate("String(own === undefined ? 'none' : !own)") + ":" + b.Evaluate("seen.join()");
    }
}

// patches/clearscript/0021: a context made while Ssrs2_SetImmutableGlobalPrototype(1) is set has a global whose prototype
// cannot be changed (Reflect.setPrototypeOf false, Object.setPrototypeOf a TypeError, the same prototype accepted); one
// made after (0) an ordinary global.
static unsafe class ImmutableGlobals
{
    public const string Expected = "1:false:TypeError:true:true";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_SetImmutableGlobalPrototype", out var export)) return "export missing";
        var set = (delegate* unmanaged[Stdcall]<int, int>)export;
        using var runtime = new V8Runtime();
        var on = set(1);
        V8ScriptEngine immutable;
        try { immutable = runtime.CreateScriptEngine(); } finally { set(0); }
        using (immutable)
        using (var ordinary = runtime.CreateScriptEngine())
        {
            return on + ":" + immutable.Evaluate(
                "const p = Object.getPrototypeOf(globalThis); let t; try { Object.setPrototypeOf(globalThis, {}); t = 'none'; } catch (e) { t = e.name; }" +
                "[Reflect.setPrototypeOf(globalThis, {}), t, Reflect.setPrototypeOf(globalThis, p)].join(':')") + ":" + ordinary.Evaluate("String(Reflect.setPrototypeOf(globalThis, {}))");
        }
    }
}

// patches/clearscript/0022 with patches/v8/0005: setImmutablePrototype(object) locks an existing object's prototype, one
// already other objects' prototype too (Reflect.setPrototypeOf false, Object.setPrototypeOf a TypeError, the same one
// accepted, a property still added and found through the chain); a revoked Proxy answers false.
static unsafe class ImmutablePrototypes
{
    public const string Expected = "1:true:false:TypeError:true:7:false";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallImmutablePrototype", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "setImmutablePrototype\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("install()"));
        return installed + ":" + engine.Evaluate("class A { m() { return 1; } } class B extends A {} const b = new B(); b.m(); const p = A.prototype; const was = Object.getPrototypeOf(p);" +
            "const r = [ssrs2.setImmutablePrototype(p), Reflect.setPrototypeOf(p, {})]; try { Object.setPrototypeOf(p, null); r.push('none'); } catch (e) { r.push(e.name); }" +
            "r.push(Reflect.setPrototypeOf(p, was)); p.n = () => 7; r.push(b.n());" +
            "const { proxy, revoke } = Proxy.revocable({}, {}); revoke(); r.push(ssrs2.setImmutablePrototype(proxy)); r.join(':')");
    }
}

// patches/clearscript/0023 with patches/v8/0005: an object of interceptorFactory(handler, flags)(prototype) answers its
// indices and names through the handler's traps: a non-configurable value defined (the definer's, the property still
// configurable, as no Proxy may), an accessor refused, its keys listed, an unhandled name its prototype's; with flags 4 it
// is undetectable (typeof "undefined" though it has a named interceptor) and callable.
// patches/clearscript/0025: with flags 8 the named interceptor is non-masking, asked only for a name neither the object
// nor its prototype chain has (a document's named properties); the factory says so (nonMasking).
static unsafe class InterceptorObjects
{
    public const string Expected = "1:true:TypeError:x:true:0,1,a:proto:undefined:true:6:true:1:proto:n::named,missing";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallInterceptors", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "interceptorFactory\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("install()"));
        return installed + ":" + engine.Evaluate("const store = new Map(); const h = {" +
            " get: (o, k) => store.has(String(k)) ? store.get(String(k)) : undefined, has: (o, k) => store.has(String(k)) || undefined," +
            " defineProperty: (o, k, d) => 'get' in d || 'set' in d ? false : (store.set(String(k), d.value), true)," +
            " getOwnPropertyDescriptor: (o, k) => store.has(String(k)) ? { value: store.get(String(k)), writable: true, enumerable: true, configurable: true } : undefined," +
            " ownKeys: (o, indexed) => [...store.keys()].filter(k => /^[0-9]+$/.test(k) === indexed).map(k => indexed ? Number(k) : k), call: (a, b) => a * b };" +
            "const proto = { inherited: 'proto' }; const o = ssrs2.interceptorFactory(h, 3)(proto); const r = [Object.getPrototypeOf(o) === proto];" +
            "try { Object.defineProperty(o, 'a', { get() {} }); r.push('none'); } catch (e) { r.push(e.name); }" +
            "Object.defineProperty(o, 'a', { value: 'x', configurable: false }); o[0] = 1; Object.defineProperty(o, 1, { value: 2 });" +
            "r.push(o.a, Object.getOwnPropertyDescriptor(o, 'a').configurable, Object.keys(o).join(), o.inherited);" +
            "const u = ssrs2.interceptorFactory(h, 7)(proto); r.push(typeof u, u == null, u(2, 3));" +
            // (0025, flags 8: the named interceptor asked only for a name the object and its prototype chain lack)
            "const asked = []; const nm = ssrs2.interceptorFactory({ get: (o, k) => (asked.push(k), k === 'named' ? 'n' : undefined) }, 10)(proto); nm.own = 1;" +
            "r.push(ssrs2.interceptorFactory.nonMasking, nm.own, nm.inherited, nm.named, nm.missing, asked.join()); r.join(':')");
    }
}

// patches/clearscript/0024 with patches/v8/0006: between prototypeSetup(true) and prototypeSetup(false, objects) a used
// prototype's accessors are redefined (enumerable, as WebIDL's shapes make them), the prototype then made fast again (the
// count answered), its getters still found through an instance and through a subclass's.
static unsafe class PrototypeSetups
{
    public const string Expected = "1:2:true:true:41:7";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallPrototypeSetup", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "prototypeSetup\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("install()"));
        return installed + ":" + engine.Evaluate("let src = 'class A {'; for (let i = 0; i < 50; i++) src += `get p${i}() { return ${i}; } m${i}() { return ${i}; }`;" +
            "const A = new Function(src + '} return A;')(); class B extends A {} const a = new A(), b = new B(); let s = 0; for (let i = 0; i < 3; i++) s += a.p3 + b.p4 + a.m5();" +
            "ssrs2.prototypeSetup(true); for (const k of Object.getOwnPropertyNames(A.prototype)) { if (k === 'constructor') continue; const d = Object.getOwnPropertyDescriptor(A.prototype, k);" +
            " Object.defineProperty(A.prototype, k, d.get ? { get: d.get, enumerable: true, configurable: true } : { value: d.value, writable: true, enumerable: true, configurable: true }); }" +
            "const made = ssrs2.prototypeSetup(false, [A.prototype, A]);" +
            "[made, Object.keys(A.prototype).length === 100, Object.getOwnPropertyDescriptor(A.prototype, 'p9').enumerable, a.p41, b.m7()].join(':')");
    }
}

// patches/clearscript/0024: functionScriptId(f) answers the id of f's script: two functions of one script the same, a
// function of another script another, -1 for a bound function and for a value that is no function.
static unsafe class FunctionScriptIds
{
    public const string Expected = "1:true:true:true:-1:-1";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallFunctionScriptId", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "functionScriptId\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("install()"));
        engine.Execute("globalThis.f = function f() {}; globalThis.g = () => 1;");
        return installed + ":" + engine.Evaluate("const id = ssrs2.functionScriptId; function h() {}" +
            "[id(f) > 0, id(f) === id(g), id(h) !== id(f), id(f.bind(null)), id(42)].join(':')");
    }
}

// patches/clearscript/0026: the digest of a script's text (the script and module caches' key) is XXH64 of its UTF-16
// bytes, seed 0 (a 32-bit process's: its halves folded), in place of FNV-1a a byte a step: known answers for texts of
// 0, 1, 3 and 89 characters (the last past 32 bytes: the four lanes, then a tail of 8, 4 and single bytes), a text that
// differs by one character another digest, and the same text the same.
static unsafe class TextDigests
{
    public const string Expected = "ef46db3751d8e999:e513e02c99167f96:aff0f2a2f8b32731:49bb1df8f8e706ad:True:True";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        // (ClearScript's own entry points are stdcall: a 32-bit Windows library exports them decorated, _Name@bytes of
        // arguments, which its P/Invokes find by themselves and a lookup by name does not)
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("StdString_New", 8, out var newExport) || !Export("StdString_Delete", 4, out var deleteExport)
            || !Export("V8UnitTestSupport_GetTextDigest", 4, out var digestExport)) return "export missing";
        var make = (delegate* unmanaged[Stdcall]<char*, int, nint>)newExport;
        var free = (delegate* unmanaged[Stdcall]<nint, void>)deleteExport;
        var digest = (delegate* unmanaged[Stdcall]<nint, nuint>)digestExport;
        ulong Of(string text)
        {
            fixed (char* p = text)
            {
                var s = make(p, text.Length);
                try { return digest(s); }
                finally { free(s); }
            }
        }
        // (a 32-bit process's digest is the 64 bits folded)
        string Hex(ulong d, ulong whole) => (IntPtr.Size == 8 ? d == whole : d == (uint)(whole ^ (whole >> 32))) ? whole.ToString("x16") : "other " + d.ToString("x");
        string longer = "const answer = 42; // 中文 耀￿ " + new string('x', 61);
        return Hex(Of(""), 0xef46db3751d8e999) + ":" + Hex(Of("a"), 0xe513e02c99167f96) + ":" + Hex(Of("abc"), 0xaff0f2a2f8b32731) + ":" + Hex(Of(longer), 0x49bb1df8f8e706ad)
            + ":" + (Of(longer) != Of(longer.Replace('耀', '\u0000'))) + ":" + (Of(longer) == Of(new string(longer.AsSpan())));
    }
}

// patches/clearscript/0027: a context read from a blob. Ssrs2_MakeSnapshot runs a script in a context of an isolate of
// V8's snapshot creator, whose global is made as the library makes a context's, and keeps the blob V8 writes; isolates
// made afterwards start from it, and Ssrs2_SnapshotContext(1) makes the contexts a thread creates come from the blob.
// (Its last argument names a script the host keeps to stand for the blob's where its code imports a module: none here.)
// Checked with a toy script: what it defined is there in such a context without being run again (an object, a class
// with a private field, a map holding a typed array, a closure's state), a second context of the blob has its own
// copy, host objects still work in it, a context made without the request is empty, and an isolate made before the
// blob (none here: the blob is made first) is not asked. While the script runs, the global's ssrs2PrototypeSetup is
// 0024's prototype setup function (called here as a context's script calls it), gone from a context read from the
// blob. Ssrs2_SnapshotData gives the blob's bytes out whole, and Ssrs2_UseSnapshot refuses bytes once the process has
// a blob (that a later process starts from bytes kept in a file is checked by the host that keeps them: one blob a
// process). The call must come first in the smoke test: the blob is made once a process and every later isolate starts
// from it.
static unsafe class SnapshotContexts
{
    public const string Expected = "made:True:53.5:1:2:1:host 5:undefined:False:function02:undefined:data True:use 0";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        // (ClearScript's own entry points are stdcall: a 32-bit Windows library exports them decorated, _Name@bytes of
        // arguments, which a lookup by name does not find)
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_MakeSnapshot", 20, out var makeExport) || !Export("Ssrs2_SnapshotContext", 4, out var contextExport)) return "export missing";
        var make = (delegate* unmanaged[Stdcall]<char*, int, char*, int, byte*, int>)makeExport;
        var context = (delegate* unmanaged[Stdcall]<int, int>)contextExport;

        // (V8 is started by ClearScript, which gives it its flags: a runtime made and left before the blob)
        using (new V8Runtime("before")) { }
        const string name = "toy.js";
        const string code = """
            globalThis.made = { answer: 42, add(a, b) { return a + b; } };
            class Kept { #x = 7; get x() { return this.#x; } }
            globalThis.Kept = Kept;
            globalThis.table = new Map([['k', new Float64Array([1.5])]]);
            globalThis.count = (() => { let n = 0; return () => ++n; })();
            globalThis.setup = typeof ssrs2PrototypeSetup + ssrs2PrototypeSetup(true) + ssrs2PrototypeSetup(false, [Kept.prototype, {}]);
            """;
        int size;
        fixed (char* n = name)
        fixed (char* c = code)
            size = make(n, name.Length, c, code.Length, null);
        if (size <= 0) return "no blob";
        // (the blob's bytes given out whole, and not taken again: the process has its blob)
        string kept = "no data exports";
        if (Export("Ssrs2_SnapshotData", 8, out var dataExport) && Export("Ssrs2_UseSnapshot", 12, out var useExport))
        {
            var data = (delegate* unmanaged[Stdcall]<byte*, int, int>)dataExport;
            var use = (delegate* unmanaged[Stdcall]<byte*, int, byte*, int>)useExport;
            var bytes = new byte[size];
            fixed (byte* b = bytes)
                kept = "data " + (data(null, 0) == size && data(b, size) == size && bytes.Any(x => x != 0)) + ":use " + use(b, size, null);
        }

        using var runtime = new V8Runtime("after");
        context(1);
        var first = runtime.CreateScriptEngine();
        bool fromBlob = context(1) == 1;
        var second = runtime.CreateScriptEngine();
        context(0);
        var plain = runtime.CreateScriptEngine();
        bool plainFromBlob = context(0) == 1;
        try
        {
            var sum = first.Evaluate("made.answer + made.add(1, 2) + new Kept().x + table.get('k')[0]");
            var counts = first.Evaluate("count() + ':' + count()") + ":" + second.Evaluate("count()");
            first.AddHostObject("given", new { Value = 5 });
            var host = first.Evaluate("'host ' + given.Value");
            return "made:" + fromBlob + ":" + Convert.ToString(sum, System.Globalization.CultureInfo.InvariantCulture) + ":" + counts + ":" + host + ":" + plain.Evaluate("typeof made") + ":" + plainFromBlob
                + ":" + first.Evaluate("setup + ':' + typeof ssrs2PrototypeSetup") + ":" + kept;
        }
        finally
        {
            first.Dispose();
            second.Dispose();
            plain.Dispose();
        }
    }
}

// patches/clearscript/0029: text an embedder and a context's scripts both read without copying it at each crossing.
// Ssrs2_ArenaNew makes an arena (memory that never moves, a limit of bytes); Ssrs2_ArenaAdd adds a string of UTF-16
// units and answers its number (from 1; one byte a character kept when all are Latin-1); Ssrs2_ArenaEntry gives an
// entry's characters in place; Ssrs2_InstallArena, from inside a host call, makes globalThis[holder][name] = { text,
// put, count }: text(number) is a string over the entry's own characters (a V8 external string; under 24 characters a
// copy), put(string) has V8 write the string into the arena and answers its number, count() the entries.
// Ssrs2_ArenaRelease ends the embedder's use: nothing more is added, and the memory lives until the last string over
// it and the context's functions are collected. Checked with toy strings: short and long, Latin-1 and not, empty; a
// script's own strings read back by the embedder in place; the numbers that are no entry; a limit reached; strings
// still whole after the release and a collection.
static unsafe class StringArenas
{
    public const string Expected = "1 2 3 4:short|true|true|true|:5 6:6:1 abc|2 3000 é語:undefined undefined:0 full:true 0 6";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        // (ClearScript's own entry points are stdcall: a 32-bit Windows library exports them decorated)
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ArenaNew", 8, out var newExport) || !Export("Ssrs2_ArenaAdd", 12, out var addExport) || !Export("Ssrs2_ArenaEntry", 16, out var entryExport)
            || !Export("Ssrs2_ArenaCount", 4, out var countExport) || !Export("Ssrs2_ArenaRelease", 4, out var releaseExport) || !Export("Ssrs2_InstallArena", 12, out var installExport))
            return "export missing";
        var make = (delegate* unmanaged[Stdcall]<long, nint>)newExport;
        var add = (delegate* unmanaged[Stdcall]<nint, char*, int, int>)addExport;
        var entry = (delegate* unmanaged[Stdcall]<nint, int, void**, int*, int>)entryExport;
        var count = (delegate* unmanaged[Stdcall]<nint, int>)countExport;
        var release = (delegate* unmanaged[Stdcall]<nint, void>)releaseExport;
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, nint, int>)installExport;

        int Add(nint arena, string text) { fixed (char* chars = text) return add(arena, chars, text.Length); }
        string Read(nint arena, int number)
        {
            void* data; int length;
            int kind = entry(arena, number, &data, &length);
            if (kind == 0) return "none";
            var text = kind == 2 ? new string((char*)data, 0, length) : string.Concat(new ReadOnlySpan<byte>(data, length).ToArray().Select(b => (char)b));
            return kind + " " + (length > 40 ? length.ToString() : text);
        }
        bool Install(nint arena)
        {
            var h = System.Text.Encoding.UTF8.GetBytes("__toy\0"); var n = System.Text.Encoding.UTF8.GetBytes("arena\0");
            fixed (byte* hp = h, np = n) return install(hp, np, arena) == 1;
        }

        string longLatin = new string('x', 2999) + "é", longWide = new string('語', 2999) + "a";
        var arena = make(0);
        string numbers = $"{Add(arena, "short")} {Add(arena, longLatin)} {Add(arena, longWide)} {Add(arena, "")}";

        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<bool>(() => Install(arena)));
        engine.Global.SetProperty("longLatin", longLatin); engine.Global.SetProperty("longWide", longWide);
        var texts = (string)engine.Evaluate("""
            install(); const a = __toy.arena;
            globalThis.kept = [a.text(2), a.text(3)];
            [a.text(1), a.text(2) === longLatin, a.text(3) === longWide, (a.text(2) + a.text(3)).length === 6000 && a.text(3).slice(2998) === '語a', a.text(4)].join('|')
            """);
        // (a script's own strings, written by V8 into the arena: read here in place)
        var put = (string)engine.Evaluate("[__toy.arena.put('abc'), __toy.arena.put('é'.repeat(1) + '語'.repeat(2999))].join(' ')");
        string read = $"{count(arena)}:{Read(arena, 5)}|{Read(arena, 6).Replace("3000", "3000 é語")}";
        var none = (string)engine.Evaluate("[__toy.arena.text(0), __toy.arena.text(99)].map(String).join(' ')");

        // (a limit reached: 0 answers, to the embedder and to the script)
        var small = make(64);
        string full = $"{Add(small, new string('y', 200))} {(Add(small, "fits") == 1 ? "full" : "not")}";
        release(small);

        // (released: nothing more is added; the strings made over it are whole after a collection)
        release(arena);
        engine.CollectGarbage(true);
        var after = (string)engine.Evaluate("[kept[0] === longLatin && kept[1] === longWide, __toy.arena.put('late'), __toy.arena.count()].join(' ')");
        return $"{numbers}:{texts}:{put}:{read}:{none}:{full}:{after}";
    }
}

// patches/clearscript/0030: an embedder calls a context's script functions from inside a host call, naming script
// values by numbers. Ssrs2_InstallHandles makes globalThis[holder][name] the context's handle table, a script array
// the script fills as it likes; Ssrs2_Call(function, this, arguments, count, answer) calls the function under a handle
// with arguments given as numbers, booleans, strings, null, handles, or "indexed" (a table's element at an index, made
// by a maker function where the table has none). An answer that is an object is left under handle 1; what a call
// throws is left under handle 2 and the call answers 0. Checked with toy functions: each kind of argument and of
// answer, `this`, a thrown error kept as it is, an indexed argument made once then found, a handle that is no
// function, and a call made outside a host call (refused).
static unsafe class HandlesAndCalls
{
    public const string Expected = "5:a-é語-true-null:7:object 1 42:threw 0 RangeError boom:made 9,9 1:-1:-1";

    [StructLayout(LayoutKind.Sequential)]
    struct Value { public int Kind; public int Length; public double Number; public nint Data; }
    const int Undefined = 0, Null = 1, Number = 2, Boolean = 3, String = 4, Error = 7, Handle = 8, Indexed = 9;

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_InstallHandles", 8, out var installExport) || !Export("Ssrs2_Call", 20, out var callExport)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)installExport;
        var call = (delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int>)callExport;

        string Answer(Value v) => v.Kind switch
        {
            Number => v.Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Boolean => v.Number != 0 ? "true" : "false",
            String => new string((char*)v.Data, 0, v.Length),
            Null => "null", Undefined => "undefined", Handle => "object " + v.Number, Error => "error " + v.Number, _ => "kind " + v.Kind,
        };
        using var engine = new V8ScriptEngine();
        var results = new List<string>();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            var h = System.Text.Encoding.UTF8.GetBytes("__toy\0"); var n = System.Text.Encoding.UTF8.GetBytes("handles\0");
            fixed (byte* hp = h, np = n) return install(hp, np) == 1;
        }));
        engine.AddHostObject("run", new Action(() =>
        {
            Value answer;
            var args = stackalloc Value[4];
            // (numbers)
            args[0] = new Value { Kind = Number, Number = 2 }; args[1] = new Value { Kind = Number, Number = 3 };
            results.Add(call(3, 0, args, 2, &answer) == 1 ? Answer(answer) : "failed");
            // (a string, a boolean, null: joined by the script)
            fixed (char* text = "a-é語")
            {
                args[0] = new Value { Kind = String, Length = 4, Data = (nint)text }; args[1] = new Value { Kind = Boolean, Number = 1 }; args[2] = new Value { Kind = Null };
                results.Add(call(4, 0, args, 3, &answer) == 1 ? Answer(answer) : "failed");
            }
            // (this, a handle)
            results.Add(call(5, 6, args, 0, &answer) == 1 ? Answer(answer) : "failed");
            // (an object answered: left under handle 1, passed back as a handle)
            int made = call(7, 0, args, 0, &answer);
            string first = made == 1 ? Answer(answer) : "failed";
            args[0] = new Value { Kind = Handle, Number = 1 };
            results.Add(first + " " + (call(8, 0, args, 1, &answer) == 1 ? Answer(answer) : "failed"));
            // (a throw: 0, the value under handle 2, read by the script afterwards)
            int threw = call(9, 0, args, 0, &answer);
            args[0] = new Value { Kind = Handle, Number = 2 };
            results.Add("threw " + threw + " " + (call(10, 0, args, 1, &answer) == 1 ? Answer(answer) : "failed"));
            // (indexed: the table under 11, the maker under 12; index 9 made once, then found)
            args[0] = new Value { Kind = Indexed, Length = 11, Number = 9, Data = 12 }; args[1] = new Value { Kind = Indexed, Length = 11, Number = 9, Data = 12 };
            results.Add(call(13, 0, args, 2, &answer) == 1 ? Answer(answer) : "failed");
            // (a handle that is no function)
            results.Add(call(6, 0, args, 0, &answer).ToString());
        }));
        engine.Execute("""
            install(); const h = __toy.handles;
            h[3] = (a, b) => a + b;
            h[4] = (s, b, n) => s + '-' + b + '-' + n;
            h[5] = function () { return this.k; }; h[6] = { k: 7 };
            h[7] = () => ({ answer: 42 }); h[8] = o => o.answer;
            h[9] = () => { throw new RangeError('boom'); }; h[10] = e => e.constructor.name + ' ' + e.message;
            let makes = 0;
            h[11] = []; h[12] = i => { makes++; return h[11][i] = { index: i }; };
            h[13] = (a, b) => 'made ' + a.index + ',' + b.index + ' ' + makes;
            run();
            """);
        // (outside a host call: refused)
        Value outside;
        results.Add(call(3, 0, null, 0, &outside).ToString());
        return string.Join(":", results);
    }
}

// patches/clearscript/0031: the interceptor objects of 0023 read their handler's traps once, when the factory is made
// (a trap's name was made a string and looked up in the handler at every call), and a factory made with flags 16 gives
// its objects an indexed table: make.setTable(object, values, array, index, expected, ...) hands an array of values
// and up to three guards, each a cell of an Int32Array and the value it is to hold; while every cell holds its value,
// an indexed read below the array's length whose value there is not undefined is answered from the array without
// calling the handler. The factory says so: interceptorFactory.tables. Checked with a toy handler that counts its
// calls: a read from the table, one past its length, one of an undefined value, one after a guard's cell moved and
// after it moved back, the table taken away, an object of another factory refused, and a trap put on the handler
// after its factory was made, which is not seen.
static unsafe class InterceptorTables
{
    public const string Expected = "true:a0 b0 t2,1 u3,2:t1,3 b3:t1,4 false:late undefined:true";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallInterceptors", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_InstallInterceptors@8", out export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            var h = System.Text.Encoding.UTF8.GetBytes("__toy\0"); var n = System.Text.Encoding.UTF8.GetBytes("interceptorFactory\0");
            fixed (byte* hp = h, np = n) return install(hp, np) == 1;
        }));
        return (string)engine.Evaluate("""
            install();
            const factory = __toy.interceptorFactory, out = [String(factory.tables === true)];
            let calls = 0;
            const handler = { get(o, i) { calls++; return 't' + i; } };
            const make = factory(handler, 1 | 16), o = make(null), cells = new Int32Array([0, 7]);
            out.push([String(make.setTable(o, ['a', 'b', undefined], cells, 1, 7) && o[0]) + calls, o[1] + calls, o[2] + ',' + calls, (o[3], 'u' + 3) + ',' + calls].join(' '));
            cells[1] = 8; const moved = o[1] + ',' + calls; cells[1] = 7;
            out.push(moved + ' ' + o[1] + calls);
            make.setTable(o, null);
            out.push(o[1] + ',' + calls + ' ' + String(make.setTable(factory(handler, 1)(null), ['x'])));
            // (a trap put on the handler later is not seen: the traps are read when the factory is made)
            handler.set = () => { throw new Error('set seen'); }; o[5] = 'late';
            out.push(o[5] === 't5' ? 'late undefined' : 'late ' + o[5]);
            // (a factory without the flag: no setTable, its reads the handler's)
            out.push(String(factory(handler, 1).setTable === undefined && factory(handler, 1)(null)[4] === 't4'));
            out.join(':');
            """);
    }
}

// patches/clearscript/0031b: the guards of an interceptor object's indexed table (0031) keep the memory of the arrays
// their cells are in, so a read stays valid whatever becomes of those arrays, and an array over a buffer a script can
// resize is refused. Checked with a toy handler that counts its calls: a table guarded by a cell of a buffer that is
// then transferred (the read still answered from the table: the memory is the same), the cell written through the
// buffer it was transferred to (the read goes to the handler), that buffer dropped and collected (the read still
// safe), a transfer to another size, an array over a resizable buffer and a detached array (no table), and two
// thousand objects with tables dropped and collected.
static unsafe class InterceptorTableGuards
{
    public const string Expected = "a0:a0:t0,1:read:read:false false:2000 collected";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallInterceptors", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_InstallInterceptors@8", out export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, name = "interceptorFactory\0"u8) return install(holder, name) == 1;
        }));
        var results = new List<string>();
        engine.Execute("""
            install();
            globalThis.calls = 0;
            const handler = { get(o, i) { calls++; return 't' + i; } };
            globalThis.make = __toy.interceptorFactory(handler, 1 | 16);
            globalThis.o = make(null);
            globalThis.buffer = new ArrayBuffer(16);
            const cells = new Int32Array(buffer); cells[1] = 7;
            make.setTable(o, ['a'], cells, 1, 7);
            """);
        results.Add((string)engine.Evaluate("o[0] + calls"));
        // (the buffer transferred: the guard's array is detached, its memory now the new buffer's)
        results.Add((string)engine.Evaluate("globalThis.moved = buffer.transfer(); o[0] + calls"));
        results.Add((string)engine.Evaluate("new Int32Array(moved)[1] = 8; o[0] + ',' + calls"));
        // (the new buffer dropped and collected: the guard still has the memory)
        engine.Execute("globalThis.moved = undefined; globalThis.buffer = undefined;");
        engine.CollectGarbage(true);
        results.Add((string)engine.Evaluate("typeof o[0] === 'string' ? 'read' : 'none'"));
        // (a transfer to another size: the guard's memory is the old one, kept)
        engine.Execute("""
            globalThis.p = make(null);
            let wide = new ArrayBuffer(16); const view = new Int32Array(wide); view[0] = 3;
            make.setTable(p, ['b'], view, 0, 3);
            wide = wide.transfer(4096); wide = undefined;
            """);
        engine.CollectGarbage(true);
        results.Add((string)engine.Evaluate("typeof p[0] === 'string' ? 'read' : 'none'"));
        // (an array over a buffer a script can resize, and a detached array: no table)
        results.Add((string)engine.Evaluate("""
            (() => {
                const resizable = new Int32Array(new ArrayBuffer(16, { maxByteLength: 64 }));
                const gone = new ArrayBuffer(16), detached = new Int32Array(gone); gone.transfer();
                return make.setTable(make(null), ['c'], resizable, 0, 0) + ' ' + make.setTable(make(null), ['c'], detached, 0, 0);
            })()
            """));
        // (objects with tables made and dropped: their guards freed with them)
        var made = Convert.ToInt32(engine.Evaluate("""
            (() => {
                let n = 0;
                for (let i = 0; i < 2000; i++) { const q = make(null); if (make.setTable(q, [i], new Int32Array([i, i]), 1, i) && q[0] === i) n++; }
                return n;
            })()
            """));
        engine.CollectGarbage(true);
        results.Add(made + " " + engine.Evaluate("'collected'"));
        return string.Join(":", results);
    }
}

// patches/clearscript/0032: Ssrs2_ContextNumber answers a number for the current context, and
// Ssrs2_SetCodeGenHostCheck(context, check, message, length) gives a context a check of code generation that is a C
// function of the host's: asked before a string is compiled (eval, the Function constructors), for a code-like object,
// for any other object given to them, and before WebAssembly is compiled from bytes; it allows, refuses (with its own
// message or the one given here) or allows with another text. Checked with toy sources: a string allowed, a direct eval
// keeping its scope, a refusal with the default message and with the check's own, a replacement, the Function
// constructor allowed and refused, a number (not asked), a plain object and a code-like one, a check that runs script
// which evals again (entered twice), WebAssembly allowed then refused, the check taken away; a second context of the
// same isolate unchecked, then given the check by its number from the first and freed of it; a number that names no
// context any more.
static unsafe class CodeGenHostChecks
{
    public const string Expected =
        "true:2:2:EvalError refused by the host:EvalError the check's own words:42:3:EvalError refused by the host:5:true:42:42:7"
        + ":[object WebAssembly.Module]:CompileError WebAssembly.Module(): no WebAssembly here:[object WebAssembly.Module]"
        + ":strings 10 code-like 1 objects 3 wasm 3 nested 1 contexts 1"
        + ":NOPE:NOPE [object WebAssembly.Module]:true EvalError Code generation from strings disallowed for this context:true NOPE:0";

    [StructLayout(LayoutKind.Sequential)]
    struct Answer { public nint Source; public int SourceLength; public nint Message; public int MessageLength; }
    [StructLayout(LayoutKind.Sequential)]
    struct Value { public int Kind; public int Length; public double Number; public nint Data; }

    static delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int> s_call;
    static readonly int[] s_counts = new int[8];
    static readonly HashSet<int> s_contexts = new();
    static bool s_wasm = true;
    static int s_depth, s_nested;
    // (the answers' texts, the host's until its next answer: kept for the process here)
    static readonly nint s_swap = Marshal.StringToHGlobalUni("40 + 2"), s_words = Marshal.StringToHGlobalUni("the check's own words"),
        s_noWasm = Marshal.StringToHGlobalUni("no WebAssembly here");
    static nint s_made;

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static int HostCheck(int context, int flags, char* source, int length, Answer* answer)
    {
        s_counts[flags]++;
        s_contexts.Add(context);
        if (s_depth > 0) s_nested++;
        if ((flags & 1) != 0)
        {
            if (s_wasm) return 1;
            answer->Message = s_noWasm; answer->MessageLength = "no WebAssembly here".Length;
            return 0;
        }
        // (an object, flags 4, and since 0040 a code-like one, flags 6: no source, the object left at index 1; let be)
        if ((flags & 4) != 0) return source == null && length == 0 ? 1 : 0;
        var text = new string(source, 0, length);
        if (text.Contains("NOPE")) return 0;
        if (text.Contains("WORDS")) { answer->Message = s_words; answer->MessageLength = "the check's own words".Length; return 0; }
        if (text.Contains("SWAP")) { answer->Source = s_swap; answer->SourceLength = "40 + 2".Length; return 2; }
        if (text.Contains("NEST"))
        {
            // (script run from inside the check: the function under handle 3 evals a string itself, and its answer, a
            // string, is the text compiled in place of this one)
            Value made;
            s_depth++;
            int called = s_call(3, 0, null, 0, &made);
            s_depth--;
            if (called != 1 || made.Kind != 4) return 0;
            if (s_made != 0) Marshal.FreeHGlobal(s_made);
            s_made = Marshal.StringToHGlobalUni(new string((char*)made.Data, 0, made.Length));
            answer->Source = s_made; answer->SourceLength = made.Length;
            return 2;
        }
        return 1;
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ContextNumber", 0, out var numberExport) || !Export("Ssrs2_SetCodeGenHostCheck", 16, out var setExport)
            || !Export("Ssrs2_InstallHandles", 8, out var handlesExport) || !Export("Ssrs2_Call", 20, out var callExport)
            || !Export("Ssrs2_InstallCodeLike", 8, out var codeLikeExport)) return "export missing";
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        var set = (delegate* unmanaged[Stdcall]<int, delegate* unmanaged[Cdecl]<int, int, char*, int, Answer*, int>, char*, int, int>)setExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        var codeLike = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)codeLikeExport;
        s_call = (delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int>)callExport;

        using var runtime = new V8Runtime();
        using var engine = runtime.CreateScriptEngine();
        var other = runtime.CreateScriptEngine();
        int own = 0, others = 0;
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8, maker = "codeLike\0"u8)
            {
                if (handles(holder, table) != 1 || codeLike(holder, maker) != 1) return false;
            }
            own = number();
            fixed (char* message = "refused by the host") return set(0, &HostCheck, message, "refused by the host".Length) == own && own > 0 && number() == own;
        }));
        engine.AddHostObject("wasm", new Action<bool>(on => s_wasm = on));
        engine.AddHostObject("remove", new Func<bool>(() => set(0, null, null, 0) == own));
        // (the other context's check set and taken away from this one, by its number)
        engine.AddHostObject("checkOther", new Func<bool>(() => set(others, &HostCheck, null, 0) == others));
        engine.AddHostObject("freeOther", new Func<bool>(() => set(others, null, null, 0) == others));
        engine.AddHostObject("deadOther", new Func<int>(() => set(others, &HostCheck, null, 0)));
        other.AddHostObject("number", new Action(() => others = number()));
        other.Execute("number()");

        var results = new List<string>();
        results.Add((string)engine.Evaluate("""
            const e = f => { try { return String(f()); } catch (x) { return x.name + ' ' + x.message; } };
            const r = [String(install())], h = __toy.handles;
            h[3] = () => String(eval('3 + 4'));
            r.push(e(() => eval('1 + 1')));
            r.push(e(() => (function () { let local = 1; eval('local = 2'); return local; })()));
            r.push(e(() => eval('"NOPE"')));
            r.push(e(() => eval('"WORDS"')));
            r.push(e(() => eval('SWAP')));
            r.push(e(() => new Function('return 3')()));
            r.push(e(() => new Function('NOPE')));
            r.push(e(() => eval(5)));
            const plain = { toString() { return 'return 6 * 7'; } };
            r.push(e(() => eval(plain) === plain && h[1] === plain));
            r.push(e(() => new Function(plain)()));
            const code = new __toy.codeLike(); code.toString = () => '6 * 7';
            r.push(e(() => eval(code)));
            r.push(e(() => eval('NEST')));
            const bytes = new Uint8Array([0, 97, 115, 109, 1, 0, 0, 0]);
            r.push(e(() => new WebAssembly.Module(bytes)));
            wasm(false); r.push(e(() => new WebAssembly.Module(bytes))); wasm(true);
            r.push(e(() => new WebAssembly.Module(bytes)));
            r.join(':')
            """));
        // (how often the check was asked: the plain object counts twice for its direct eval, which V8 resolves and then
        // calls as the global eval, and once as the Function constructor's argument)
        // (since 0040 a code-like object is asked with flags 6, code-like and an object: counted as code-like)
        results.Add($"strings {s_counts[0]} code-like {s_counts[2] + s_counts[6]} objects {s_counts[4]} wasm {s_counts[1]} nested {s_nested} contexts {s_contexts.Count}");
        // (the check taken away: strings compile unchecked)
        results.Add((string)engine.Evaluate("remove() ? eval('\"NOPE\"') : 'kept'"));
        // (the second context: unchecked, then given the check by its number from the first, then freed of it)
        s_wasm = false;
        results.Add((string)other.Evaluate("eval('\"NOPE\"') + ' ' + new WebAssembly.Module(new Uint8Array([0, 97, 115, 109, 1, 0, 0, 0]))"));
        s_wasm = true;
        var given = (bool)engine.Evaluate("checkOther()");
        results.Add(given.ToString().ToLowerInvariant() + " " + (string)other.Evaluate("(() => { try { return eval('\"NOPE\"'); } catch (x) { return x.name + ' ' + x.message; } })()"));
        var freed = (bool)engine.Evaluate("freeOther()");
        results.Add(freed.ToString().ToLowerInvariant() + " " + (string)other.Evaluate("eval('\"NOPE\"')"));
        // (the second context gone: its number names nothing)
        other.Dispose();
        results.Add(Convert.ToInt32(engine.Evaluate("deadOther()")).ToString());
        return string.Join(":", results);
    }
}

// patches/clearscript/0032b: the host's code-generation check (0032) is told flags 2 for every source V8 takes as
// code: a code-like object, and now also a Function constructor's assembled source text when all its arguments were
// code-like objects (0032 told it flags 0, as for any string). Checked with a toy check that allows what is code-like,
// leaves other objects as they are and refuses every plain string, and that notes the flags of each request: a plain
// string refused; a code-like object given to a direct eval (its scope kept) and to the global eval; a Function
// constructor of one and of two code-like objects (allowed: the arguments, then the source, all flags 2, the source
// the assembled text); one given a code-like object and a plain string, a plain string alone, nothing, a plain object
// (refused: the source is flags 0); the async and generator function constructors of code-like objects. Since 0040 a
// code-like object is asked with flags 6 (code-like and an object, handed over at index 1, not converted): the
// arguments 6, the assembled source still 2.
static unsafe class CodeLikeSources
{
    public const string Expected =
        "EvalError 0:2 6:42 6:3 6,2 assembled:5 6,6,2 assembled:EvalError 6,0:EvalError 0:EvalError 0:EvalError 4,0"
        + ":function 6,2 assembled:function 6,2 assembled";

    [StructLayout(LayoutKind.Sequential)]
    struct Answer { public nint Source; public int SourceLength; public nint Message; public int MessageLength; }

    static readonly List<int> s_flags = new();
    static bool s_assembled;

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static int HostCheck(int context, int flags, char* source, int length, Answer* answer)
    {
        s_flags.Add(flags);
        if (source != null && new string(source, 0, length).Contains(" anonymous(", StringComparison.Ordinal)) s_assembled = flags == 2;
        // (code-like: a source V8 takes as code, flags 2, or since 0040 a code-like object, flags 6, let be: its ToString)
        return (flags & 2) != 0 || flags == 4 ? 1 : 0;
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_SetCodeGenHostCheck", 16, out var setExport) || !Export("Ssrs2_InstallCodeLike", 8, out var codeLikeExport)) return "export missing";
        var set = (delegate* unmanaged[Stdcall]<int, delegate* unmanaged[Cdecl]<int, int, char*, int, Answer*, int>, char*, int, int>)setExport;
        var codeLike = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)codeLikeExport;

        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, maker = "codeLike\0"u8)
            {
                if (codeLike(holder, maker) != 1) return false;
            }
            return set(0, &HostCheck, null, 0) > 0;
        }));
        // (the flags of the requests since the last ask, and whether an assembled source was among them with flags 2)
        engine.AddHostObject("asked", new Func<string>(() =>
        {
            var seen = string.Join(",", s_flags) + (s_assembled ? " assembled" : "");
            s_flags.Clear(); s_assembled = false;
            return seen;
        }));
        return (string)engine.Evaluate("""
            install();
            const e = f => { let made; try { made = String(f()); } catch (x) { made = x.name; } return made + ' ' + asked(); };
            const code = text => { const o = new __toy.codeLike(); o.toString = () => text; return o; };
            const AsyncFunction = Object.getPrototypeOf(async function () { }).constructor;
            const GeneratorFunction = Object.getPrototypeOf(function* () { }).constructor;
            [
                e(() => eval('1 + 1')),
                e(() => (function () { let local = 1; eval(code('local = 2')); return local; })()),
                e(() => (0, eval)(code('6 * 7'))),
                e(() => new Function(code('return 3'))()),
                e(() => new Function(code('a'), code('return a + 1'))(4)),
                e(() => new Function(code('a'), 'return a')),
                e(() => new Function('return 1')),
                e(() => new Function()),
                e(() => new Function({ toString() { return 'return 1'; } })),
                e(() => typeof new AsyncFunction(code('return 1'))),
                e(() => typeof new GeneratorFunction(code('yield 1'))),
            ].join(':')
            """);
    }
}

// patches/clearscript/0033: Ssrs2_CallIn(context, function, this, arguments, count, flags, answer) is Ssrs2_Call's call
// made in the context a number names, which the library enters itself: from a host call of another context of the
// isolate, or from no script at all (inside the engine's lock). flags 1 runs a microtask checkpoint after the call. A
// call the host stops (the engine's interrupt) answers -2, from Ssrs2_Call too, and is not a throw a script could
// catch. Checked with two toy contexts of one isolate: a function of the second called from a host call of the first
// (its own global, `this`, an object answered under the second's handle 1, a throw under its handle 2), a job queued
// by the function run by the checkpoint or left waiting without it, context 0 (the current one), a call from no
// script at all, one with no isolate entered (refused), an interrupt of a call made from no script (-2, the next call
// fine), an interrupt of a call made from a direct call (the calling script stopped, its catch not run), and a
// number whose context is gone.
static unsafe class CallsInContext
{
    public const string Expected = "second:7:object 1 42:threw 0 TypeError no:call:call job job:first:top second -1:-1:-2 second:-2 ScriptInterruptedException undefined:-1";

    [StructLayout(LayoutKind.Sequential)]
    struct Value { public int Kind; public int Length; public double Number; public nint Data; }
    const int Undefined = 0, Null = 1, Number = 2, Boolean = 3, String = 4, Error = 7, Handle = 8;

    static delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int> s_call;
    static int s_spun;

    // (a direct call's dispatcher, 0003: slot 0 calls the function under handle 9 of the current context, which never
    // returns by itself, and answers an error whatever came of it)
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static void Dispatch(int slot, Value* args, int count, Value* answer)
    {
        Value made;
        s_spun = s_call(9, 0, null, 0, &made);
        fixed (char* text = "dropped") { answer->Kind = Error; answer->Length = 7; answer->Data = (nint)text; }
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ContextNumber", 0, out var numberExport) || !Export("Ssrs2_InstallHandles", 8, out var handlesExport)
            || !Export("Ssrs2_Call", 20, out var callExport) || !Export("Ssrs2_CallIn", 28, out var callInExport)
            || !Export("Ssrs2_InstallDirectCalls", 20, out var directExport)) return "export missing";
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        s_call = (delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int>)callExport;
        var callIn = (delegate* unmanaged[Stdcall]<int, int, int, Value*, int, int, Value*, int>)callInExport;
        var direct = (delegate* unmanaged[Stdcall]<byte*, int, byte**, int*, void*, int>)directExport;

        string Answer(int outcome, Value v) => outcome != 1 ? "failed " + outcome : v.Kind switch
        {
            Number => v.Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Boolean => v.Number != 0 ? "true" : "false",
            String => new string((char*)v.Data, 0, v.Length),
            Null => "null", Undefined => "undefined", Handle => "object " + v.Number, _ => "kind " + v.Kind,
        };
        string In(int context, int function, int receiver = 0, int argument = 0, int flags = 0)
        {
            Value answer, given = new Value { Kind = Handle, Number = argument };
            return Answer(callIn(context, function, receiver, argument > 0 ? &given : null, argument > 0 ? 1 : 0, flags, &answer), answer);
        }

        using var runtime = new V8Runtime();
        using var first = runtime.CreateScriptEngine();
        var second = runtime.CreateScriptEngine();
        int secondNumber = 0;
        Func<bool> install = () =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8) return handles(holder, table) == 1;
        };
        first.AddHostObject("install", install);
        second.AddHostObject("install", install);
        second.AddHostObject("number", new Action(() => secondNumber = number()));
        second.Execute("""
            install(); number();
            globalThis.tag = 'second'; globalThis.order = [];
            const h = __toy.handles;
            h[3] = () => tag;
            h[4] = function () { return this.k; }; h[5] = { k: 7 };
            h[6] = () => ({ answer: 42 }); h[7] = o => o.answer;
            h[8] = () => { throw new TypeError('no'); }; h[10] = e => e.constructor.name + ' ' + e.message;
            h[11] = () => { order.push('call'); Promise.resolve().then(() => order.push('job')); };
            h[12] = () => { const was = order.join(' '); order.length = 0; return was; };
            h[9] = () => { for (;;) { } };
            """);
        var results = new List<string>();
        first.AddHostObject("run", new Action(() =>
        {
            // (the second context's function, its `this`, an object answered, a throw: its own handles 1 and 2)
            results.Add(In(secondNumber, 3));
            results.Add(In(secondNumber, 4, receiver: 5));
            results.Add(In(secondNumber, 6) + " " + In(secondNumber, 7, argument: 1));
            Value answer;
            int threw = callIn(secondNumber, 8, 0, null, 0, 0, &answer);
            results.Add("threw " + threw + " " + In(secondNumber, 10, argument: 2));
            // (a job the function queues: left waiting under this host call without the checkpoint; the second call's
            // checkpoint runs it and its own)
            In(secondNumber, 11);
            results.Add(In(secondNumber, 12));
            In(secondNumber, 11, flags: 1);
            results.Add(In(secondNumber, 12));
            // (context 0: the current one, as Ssrs2_Call)
            results.Add(In(0, 3));
        }));
        first.Execute("install(); globalThis.tag = 'first'; __toy.handles[3] = () => tag; run();");

        // (from no script at all: inside the engine's lock, which enters the isolate and no context; ClearScript's
        // managed side keeps that entry internal)
        var locked = typeof(V8ScriptEngine).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic)
            .First(m => m.Name == "ScriptInvoke" && !m.IsGenericMethod && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Action));
        void Locked(Action action) => locked.Invoke(first, new object[] { action });
        Locked(() =>
        {
            Value answer;
            results.Add("top " + In(secondNumber, 3) + " " + s_call(3, 0, null, 0, &answer));
        });
        // (no isolate entered on this thread)
        Value outside;
        results.Add(callIn(secondNumber, 3, 0, null, 0, 0, &outside).ToString());
        // (a call from no script, stopped by the engine's interrupt: -2, and the next call runs)
        Locked(() =>
        {
            Value answer;
            using var timer = new Timer(_ => second.Interrupt(), null, 300, Timeout.Infinite);
            results.Add(callIn(secondNumber, 9, 0, null, 0, 0, &answer) + " " + In(secondNumber, 3));
        });
        // (a call from a direct call of the second context's script, stopped: Ssrs2_Call answers -2, the direct call's
        // own answer is dropped and the script that made the direct call is stopped, its catch not run)
        second.AddHostObject("direct", new Func<bool>(() =>
        {
            var names = stackalloc byte*[1];
            int slot = 0;
            fixed (byte* holder = "__toy\0"u8, name = "spin\0"u8)
            {
                names[0] = name;
                return direct(holder, 1, names, &slot, (delegate* unmanaged[Cdecl]<int, Value*, int, Value*, void>)&Dispatch) == 1;
            }
        }));
        string stopped;
        using (var timer = new Timer(_ => second.Interrupt(), null, 300, Timeout.Infinite))
        {
            try { second.Execute("direct(); try { __toy.spin(); globalThis.after = 'returned'; } catch (e) { globalThis.after = 'caught'; }"); stopped = "ran on"; }
            catch (Exception e) { stopped = e.GetType().Name; }
        }
        results.Add(s_spun + " " + stopped + " " + second.Evaluate("String(globalThis.after)"));
        // (the second context gone: its number names nothing)
        second.Dispose();
        Locked(() =>
        {
            Value answer;
            results.Add(callIn(secondNumber, 3, 0, null, 0, 0, &answer).ToString());
        });
        return string.Join(":", results);
    }
}

// patches/clearscript/0034: Ssrs2_MakePrototypeImmutable(context, object) makes the object under a handle of a
// context's table an immutable prototype exotic object: its prototype cannot be changed any more, its properties
// can. Checked with toy objects: an object locked from a host call of its context (Object.setPrototypeOf throws,
// Reflect.setPrototypeOf answers false, the prototype it has is accepted, a property is still added, an object not
// locked takes a new prototype), locked twice, a Proxy and a number (0, nothing changed), an object of a second
// context locked from the first by the context's number, a negative handle and a number that names no context (-1).
static unsafe class ImmutablePrototypesByHandle
{
    public const string Expected = "1 1 0 0 0:TypeError false true 7 true:true:1 TypeError:-1 -1";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ContextNumber", 0, out var numberExport) || !Export("Ssrs2_InstallHandles", 8, out var handlesExport)
            || !Export("Ssrs2_MakePrototypeImmutable", 8, out var lockExport)) return "export missing";
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        var makeImmutable = (delegate* unmanaged[Stdcall]<int, int, int>)lockExport;

        using var runtime = new V8Runtime();
        using var first = runtime.CreateScriptEngine();
        using var second = runtime.CreateScriptEngine();
        int secondNumber = 0;
        Func<bool> install = () =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8) return handles(holder, table) == 1;
        };
        first.AddHostObject("install", install);
        second.AddHostObject("install", install);
        second.AddHostObject("number", new Action(() => secondNumber = number()));
        // (handles 3 and 4: objects; 5: a Proxy; 6: a number; 7: nothing)
        first.AddHostObject("lock", new Func<string>(() => string.Join(" ", makeImmutable(0, 3), makeImmutable(0, 3), makeImmutable(0, 5), makeImmutable(0, 6), makeImmutable(0, 7))));
        first.AddHostObject("lockSecond", new Func<int>(() => makeImmutable(secondNumber, 3)));
        first.AddHostObject("refused", new Func<string>(() => makeImmutable(0, -1) + " " + makeImmutable(int.MaxValue, 3)));
        second.Execute("install(); number(); __toy.handles[3] = globalThis.kept = {};");
        var results = new List<string>();
        results.Add((string)first.Evaluate("""
            install();
            const h = __toy.handles, e = f => { try { return String(f()); } catch (x) { return x.name; } };
            const locked = h[3] = { a: 1 }, free = h[4] = {}, was = Object.getPrototypeOf(locked);
            h[5] = new Proxy({}, {}); h[6] = 5;
            const made = lock();
            locked.added = 7;
            [made, [e(() => Object.setPrototypeOf(locked, {})), Reflect.setPrototypeOf(locked, {}), Reflect.setPrototypeOf(locked, was), locked.added,
                Reflect.setPrototypeOf(h[5], {})].join(' '), String(Reflect.setPrototypeOf(free, {}))].join(':')
            """));
        results.Add(first.Evaluate("lockSecond()") + " " + second.Evaluate("(() => { try { Object.setPrototypeOf(kept, {}); return 'changed'; } catch (x) { return x.name; } })()"));
        results.Add((string)first.Evaluate("refused()"));
        return string.Join(":", results);
    }
}

// patches/clearscript/0035: Ssrs2_ProxyKind(context, value) says whether the value under a handle is a Proxy (1), a
// revoked Proxy (2) or neither (0), and Ssrs2_ProxyTarget(context, proxy, into) leaves a Proxy's target under another
// handle, without running a trap. Checked with toy values: a plain object, a Proxy whose handler counts its traps
// (none run), a revoked Proxy, a number, a Proxy of a Proxy (its target the inner Proxy), nothing; the target of the
// plain object and of the revoked Proxy (0, nothing written); a Proxy of a second context asked from the first by the
// context's number; a negative handle, `into` 0 and a number that names no context (-1).
static unsafe class ProxyKinds
{
    public const string Expected = "0 1 2 0 1 0:1 1 0 0:true true 1 kept 0:1 1 true:-1 -1 -1 -1";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ContextNumber", 0, out var numberExport) || !Export("Ssrs2_InstallHandles", 8, out var handlesExport)
            || !Export("Ssrs2_ProxyKind", 8, out var kindExport) || !Export("Ssrs2_ProxyTarget", 12, out var targetExport)) return "export missing";
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        var kind = (delegate* unmanaged[Stdcall]<int, int, int>)kindExport;
        var target = (delegate* unmanaged[Stdcall]<int, int, int, int>)targetExport;

        using var runtime = new V8Runtime();
        using var first = runtime.CreateScriptEngine();
        using var second = runtime.CreateScriptEngine();
        int secondNumber = 0;
        Func<bool> install = () =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8) return handles(holder, table) == 1;
        };
        first.AddHostObject("install", install);
        second.AddHostObject("install", install);
        second.AddHostObject("number", new Action(() => secondNumber = number()));
        // (handles 3: a plain object; 4: a Proxy; 5: a revoked Proxy; 6: a number; 7: a Proxy of the Proxy; 20: nothing)
        first.AddHostObject("kinds", new Func<string>(() => string.Join(" ", kind(0, 3), kind(0, 4), kind(0, 5), kind(0, 6), kind(0, 7), kind(0, 20))));
        // (targets: the Proxy's under 8, the outer Proxy's under 9, none for the plain object and the revoked Proxy,
        // whose index 10 keeps what it held)
        first.AddHostObject("targets", new Func<string>(() => string.Join(" ", target(0, 4, 8), target(0, 7, 9), target(0, 3, 10), target(0, 5, 10))));
        first.AddHostObject("inner", new Func<int>(() => kind(0, 9)));
        first.AddHostObject("ofSecond", new Func<string>(() => kind(secondNumber, 3) + " " + target(secondNumber, 3, 4)));
        first.AddHostObject("refused", new Func<string>(() => string.Join(" ", kind(0, -1), target(0, 4, 0), kind(int.MaxValue, 3), target(int.MaxValue, 4, 8))));
        second.Execute("install(); number(); globalThis.inside = { name: 'inside' }; __toy.handles[3] = new Proxy(inside, {});");
        var results = new List<string>();
        results.Add((string)first.Evaluate("""
            install();
            const h = __toy.handles;
            let traps = 0;
            const count = new Proxy({}, { get(t, name) { return (...args) => { traps++; return Reflect[name](...args); }; } });
            const plain = h[3] = {}, inside = { name: 'inside' }, proxy = h[4] = new Proxy(inside, count);
            const revocable = Proxy.revocable({}, {}); revocable.revoke(); h[5] = revocable.proxy;
            h[6] = 5; h[7] = new Proxy(proxy, count); h[10] = 'kept';
            const asked = kinds(), left = targets();
            [asked, left, [h[8] === inside, h[9] === proxy, inner(), h[10], traps].join(' ')].join(':')
            """));
        results.Add(first.Evaluate("ofSecond()") + " " + second.Evaluate("String(__toy.handles[4] === inside)"));
        results.Add((string)first.Evaluate("refused()"));
        return string.Join(":", results);
    }
}

// patches/clearscript/0036: Ssrs2_SetImportHostScheduler(context, scheduler) gives a context a scheduler of dynamic
// imports that is a C function of the host's: for each import() of a module not evaluated yet it is given the
// context's number, the continuation (a function left under handle 1 of the context's table, which evaluates the
// module and settles the import) and the module's resource name; it takes the continuation (1) and calls it later,
// or declines (0: evaluated in a microtask, as with no scheduler). Checked with toy modules: two imports taken (the
// scheduler moves each continuation under a handle of the script's through Ssrs2_Call) and one declined; nothing
// evaluated but the declined one when the importing script ends; the first continuation called from a host call of
// another context of the isolate with Ssrs2_CallIn and a checkpoint (the module evaluated, the import resolved), the
// second from a host call of its own context (a module that throws: the import alone rejected, no rejection left
// without a handler), a continuation called twice (nothing more); the scheduler taken away (evaluated in a
// microtask); a number that names no context.
static unsafe class ImportHostSchedulers
{
    public const string Expected = "true:before after declined:2 side.js bad.js decline.js 1:before after declined evaluated resolved:bad 0:before after declined evaluated resolved:true late:0";

    [StructLayout(LayoutKind.Sequential)]
    struct Value { public int Kind; public int Length; public double Number; public nint Data; }
    const int Number = 2, Handle = 8;

    sealed class Loader : DocumentLoader
    {
        public override Document LoadDocument(DocumentSettings settings, DocumentInfo? sourceInfo, string specifier, DocumentCategory category, DocumentContextCallback contextCallback)
        {
            if (specifier.EndsWith("\0import()", StringComparison.Ordinal)) specifier = specifier[..^"\0import()".Length];
            var code = specifier.Contains("side", StringComparison.Ordinal) ? "globalThis.order.push('evaluated');"
                : specifier.Contains("decline", StringComparison.Ordinal) ? "globalThis.order.push('declined');"
                : specifier.Contains("late", StringComparison.Ordinal) ? "globalThis.order.push('late');" : "throw new Error('bad');";
            return new StringDocument(new DocumentInfo(new Uri("file:///" + specifier.TrimStart('.', '/'))) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard }, code);
        }

        public override Task<Document> LoadDocumentAsync(DocumentSettings settings, DocumentInfo? sourceInfo, string specifier, DocumentCategory category, DocumentContextCallback contextCallback) =>
            Task.FromResult(LoadDocument(settings, sourceInfo, specifier, category, contextCallback));
    }

    static delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int> s_call;
    static readonly List<int> s_taken = new(), s_contexts = new();
    static readonly List<string> s_names = new();

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static int Scheduler(int context, int continuation, char* name, int nameLength)
    {
        var text = name == null ? "" : new string(name, 0, nameLength);
        s_names.Add(text[(text.LastIndexOf('/') + 1)..]);
        if (!s_contexts.Contains(context)) s_contexts.Add(context);
        if (text.Contains("decline", StringComparison.Ordinal)) return 0;
        // (the continuation moved from handle 1 under a handle the script gives: its function under handle 3)
        Value answer, given = new Value { Kind = Handle, Number = continuation };
        if (s_call(3, 0, &given, 1, &answer) != 1 || answer.Kind != Number) return 0;
        s_taken.Add((int)answer.Number);
        return 1;
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ContextNumber", 0, out var numberExport) || !Export("Ssrs2_InstallHandles", 8, out var handlesExport)
            || !Export("Ssrs2_Call", 20, out var callExport) || !Export("Ssrs2_CallIn", 28, out var callInExport)
            || !Export("Ssrs2_SetImportHostScheduler", 8, out var setExport)) return "export missing";
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        s_call = (delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int>)callExport;
        var callIn = (delegate* unmanaged[Stdcall]<int, int, int, Value*, int, int, Value*, int>)callInExport;
        var set = (delegate* unmanaged[Stdcall]<int, delegate* unmanaged[Cdecl]<int, int, char*, int, int>, int>)setExport;

        using var runtime = new V8Runtime();
        using var engine = runtime.CreateScriptEngine(V8ScriptEngineFlags.EnableDynamicModuleImports);
        using var other = runtime.CreateScriptEngine();
        int unhandled = 0, own = 0;
        engine.PromiseRejectionCallback = (kind, promise, value) =>
        {
            if (kind == V8PromiseRejectionEventKind.RejectedWithoutHandler) unhandled++;
            else if (kind == V8PromiseRejectionEventKind.HandlerAddedAfterRejection) unhandled--;
        };
        engine.DocumentSettings.Loader = new Loader();
        engine.DocumentSettings.AccessFlags = DocumentAccessFlags.EnableAllLoading;
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8)
            {
                if (handles(holder, table) != 1) return false;
            }
            own = number();
            return set(0, &Scheduler) == own && own > 0;
        }));
        // (a continuation called from a host call of its own context, twice: the second call does nothing)
        engine.AddHostObject("runSecond", new Action(() =>
        {
            Value answer;
            s_call(s_taken[1], 0, null, 0, &answer);
            s_call(s_taken[1], 0, null, 0, &answer);
            s_call(s_taken[0], 0, null, 0, &answer);
        }));
        engine.AddHostObject("remove", new Func<bool>(() => set(0, null) == own));
        // (a continuation called from a host call of another context, with a checkpoint: the import's reactions run)
        other.AddHostObject("runFirst", new Func<int>(() =>
        {
            Value answer;
            return callIn(own, s_taken[0], 0, null, 0, 1, &answer);
        }));
        other.AddHostObject("dead", new Func<int>(() => set(int.MaxValue, &Scheduler)));

        var results = new List<string>();
        results.Add(((bool)engine.Evaluate("globalThis.next = 20; const made = install(); __toy.handles[3] = run => { __toy.handles[next] = run; return next++; }; made")).ToString().ToLowerInvariant());
        engine.Execute(new DocumentInfo(new Uri("file:///main.js")) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
            "globalThis.order = ['before']; import('./side.js').then(() => order.push('resolved')); import('./bad.js').catch(e => { globalThis.caught = e.message; });"
            + " import('./decline.js'); globalThis.order.push('after');");
        results.Add((string)engine.Evaluate("order.join(' ')"));
        results.Add($"{s_taken.Count} {string.Join(" ", s_names)} {s_contexts.Count}");
        var ran = Convert.ToInt32(other.Evaluate("runFirst()"));
        results.Add(ran == 1 ? (string)engine.Evaluate("order.join(' ')") : "failed " + ran);
        engine.Execute("runSecond()");
        engine.Execute("0");
        results.Add($"{engine.Evaluate("String(globalThis.caught)")} {unhandled}");
        results.Add((string)engine.Evaluate("order.join(' ')"));
        // (the scheduler taken away: evaluated in a microtask, the host not asked)
        int asked = s_names.Count;
        var removed = (bool)engine.Evaluate("remove()");
        engine.Execute(new DocumentInfo(new Uri("file:///main2.js")) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
            "globalThis.order = []; import('./late.js');");
        results.Add($"{(removed && s_names.Count == asked).ToString().ToLowerInvariant()} {engine.Evaluate("order.join(' ')")}");
        results.Add(Convert.ToInt32(other.Evaluate("dead()")).ToString());
        return string.Join(":", results);
    }
}

// patches/clearscript/0037: an interceptor factory made with flags 2 | 32 gives objects, make(prototype, number), whose
// string-named properties one C function of the host's answers (Ssrs2_SetNamedHostHandler): get, set, delete, query,
// enumerate and define, told the context's number, the object's number and the name. Checked with a toy store of
// names and texts by object number: values set and read back (a string, a number, an object named by handle 1 and
// made a string by a script function the handler calls), a missing name left to the prototype, two objects apart,
// in, keys, a descriptor, a name not enumerable, delete, a set and a delete refused, an error thrown by its message
// and a value thrown as it is, an object answered by its handle, a set not intercepted (an ordinary own property,
// V8 asking a query after the set), defineProperty of a value and of an accessor (refused), a symbol (not asked),
// the prototype masked or, with flags 8, asked first, an indexed handler and an indexed table beside the host's names,
// an object of the template's constructor (number 0), the handler taken away, the context's number told.
static unsafe class NamedHostInterceptors
{
    public const string Expected =
        "true:one,2,obj,,proto:oneother:true false x,y,z {\"value\":\"one\",\"writable\":true,\"enumerable\":true,\"configurable\":true}"
        + ":x,y,z x,y,z,_hidden:true,false,false,false:Error no boom:same:true:5 5 false 1 3:d TypeError:undefined 0"
        + ":proto shadow mine:proto host only:i0 n 10:tab v 11:undefined:undefined one:true";

    [StructLayout(LayoutKind.Sequential)]
    struct Value { public int Kind; public int Length; public double Number; public nint Data; }
    const int Undefined = 0, Null = 1, Number = 2, Boolean = 3, String = 4, Error = 7, Handle = 8, Thrown = 10;

    static delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int> s_call;
    static readonly Dictionary<int, List<KeyValuePair<string, string>>> s_store = new();
    static readonly HashSet<int> s_contexts = new();
    static readonly List<int> s_plain = new();
    static int s_symbols;
    // (the answers' texts, the host's until its next answer: one buffer, as a host keeps one a thread)
    static char* s_text = (char*)NativeMemory.Alloc(4096, sizeof(char));

    static void Text(Value* answer, string text, int kind = String)
    {
        text.AsSpan().CopyTo(new Span<char>(s_text, 4096));
        answer->Kind = kind; answer->Length = text.Length; answer->Data = (nint)s_text;
    }

    static List<KeyValuePair<string, string>> Of(int number) => s_store.TryGetValue(number, out var list) ? list : s_store[number] = new();

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static int Handler(int context, int number, int operation, char* name, int nameLength, int detail, Value* value, Value* answer)
    {
        s_contexts.Add(context);
        var list = Of(number);
        if (operation == 4)
        {
            if (detail >= list.Count) return 0;
            Text(answer, list[detail].Key);
            return 1;
        }
        if (name == null) { s_symbols++; return 0; }
        var key = new string(name, 0, nameLength);
        int at = list.FindIndex(p => p.Key == key);
        if (key == "plain") { s_plain.Add(operation); return 0; }
        switch (operation)
        {
            case 0:
                if (key == "self") { answer->Kind = Handle; answer->Number = 4; return 1; }
                if (key == "thrown") { answer->Kind = Thrown; answer->Number = 5; return 1; }
                if (at < 0) return 0;
                Text(answer, list[at].Value);
                return 1;
            case 1:
            case 5:
                if (key == "locked") { answer->Kind = Boolean; answer->Number = 0; return 1; }
                if (key == "boom") { Text(answer, "no boom", Error); return 1; }
                // (an accessor: refused)
                if (operation == 5 && (detail & 6) != 0) { answer->Kind = Boolean; answer->Number = 0; return 1; }
                string text;
                if (value->Kind == String) text = new string((char*)value->Data, 0, value->Length);
                else if (value->Kind == Number) text = value->Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
                else if (value->Kind == Handle)
                {
                    // (an object: made a string by the script function under handle 3, called from inside the handler)
                    Value made, given = new Value { Kind = Handle, Number = value->Number };
                    if (s_call(3, 0, &given, 1, &made) != 1 || made.Kind != String) { Text(answer, "not a text", Error); return 1; }
                    text = new string((char*)made.Data, 0, made.Length);
                }
                else text = "kind " + value->Kind;
                if (at < 0) list.Add(new(key, text)); else list[at] = new(key, text);
                return 1;
            case 2:
                if (key == "locked") { answer->Kind = Boolean; answer->Number = 0; return 1; }
                if (at < 0) return 0;
                list.RemoveAt(at);
                answer->Kind = Boolean; answer->Number = 1;
                return 1;
            case 3:
                if (at < 0) return 0;
                answer->Kind = Number; answer->Number = key.StartsWith('_') ? 2 : 0;
                return 1;
        }
        return 0;
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ContextNumber", 0, out var numberExport) || !Export("Ssrs2_InstallHandles", 8, out var handlesExport)
            || !Export("Ssrs2_Call", 20, out var callExport) || !Export("Ssrs2_InstallInterceptors", 8, out var interceptorsExport)
            || !Export("Ssrs2_SetNamedHostHandler", 4, out var setExport)) return "export missing";
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        var interceptors = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)interceptorsExport;
        s_call = (delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int>)callExport;
        var set = (delegate* unmanaged[Stdcall]<delegate* unmanaged[Cdecl]<int, int, int, char*, int, int, Value*, Value*, int>, int>)setExport;

        using var engine = new V8ScriptEngine();
        int own = 0;
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8, factory = "interceptorFactory\0"u8)
            {
                if (handles(holder, table) != 1 || interceptors(holder, factory) != 1) return false;
            }
            own = number();
            return set(&Handler) == 1;
        }));
        engine.AddHostObject("hostHas", new Func<int, string, bool>((n, key) => Of(n).Any(p => p.Key == key)));
        engine.AddHostObject("plainAsked", new Func<string>(() => string.Join(" ", s_plain.Take(2))));
        engine.AddHostObject("symbolsAsked", new Func<int>(() => s_symbols));
        engine.AddHostObject("handler", new Action<bool>(on => set(on ? &Handler : null)));
        // (what the host holds for object 9 before any script names it)
        Of(9).Add(new("inherited", "host")); Of(9).Add(new("only", "host only"));
        var answer = (string)engine.Evaluate("""
            install();
            const h = __toy.handles, f = __toy.interceptorFactory, r = [String(f.namedHost === true)];
            const e = g => { try { return String(g()); } catch (x) { return x === h[5] ? 'same' : x.name + ' ' + x.message; } };
            h[3] = v => String(v); h[4] = { tag: 'kept' }; h[5] = new RangeError('as it is');
            const make = f({}, 2 | 32);
            const proto = { inherited: 'proto', get shadow() { return 'proto shadow'; } };
            const a = make(proto, 7), b = make(null, 8);
            a.x = 'one'; a.y = 2; a.z = { toString() { return 'obj'; } };
            r.push([a.x, a.y, a.z, a.missing, a.inherited].join());
            b.x = 'other'; r.push(a.x + b.x);
            r.push(['x' in a, 'nope' in a, Object.keys(a).join(), JSON.stringify(Object.getOwnPropertyDescriptor(a, 'x'))].join(' '));
            a._hidden = 'h'; r.push(Object.keys(a).join() + ' ' + Object.getOwnPropertyNames(a).join());
            r.push([delete a.y, 'y' in a, Reflect.deleteProperty(a, 'locked'), Reflect.set(a, 'locked', 1)].join());
            r.push(e(() => { a.boom = 1; }));
            r.push(e(() => a.thrown));
            r.push(String(a.self === h[4]));
            a.plain = 5; r.push([a.plain, Object.getOwnPropertyDescriptor(a, 'plain').value, hostHas(7, 'plain'), plainAsked()].join(' '));
            Object.defineProperty(a, 'defined', { value: 'd' });
            r.push(a.defined + ' ' + e(() => Object.defineProperty(a, 'accessor', { get() { return 1; } })).split(' ')[0]);
            r.push(String(a[Symbol.iterator]) + ' ' + symbolsAsked());
            // (the prototype's own name: the host asked first, and with flags 8 after the prototype)
            const before = a.shadow; a.inherited = 'mine'; r.push(before + ' ' + a.inherited);
            const c = f({}, 2 | 8 | 32)(proto, 9); r.push(c.inherited + ' ' + c.only);
            // (indices by the script's handler, by a table; names by the host)
            const d = f({ get(o, i) { return 'i' + i; } }, 1 | 2 | 32)(null, 10); d.x = 'n';
            r.push([d[0], d.x, hostHas(10, 'x') ? 10 : 0].join(' '));
            const makeTable = f({}, 1 | 16 | 2 | 32), t = makeTable(null, 11); makeTable.setTable(t, ['tab']); t.q = 'v';
            r.push([t[0], t.q, hostHas(11, 'q') ? 11 : 0].join(' '));
            // (an object the template's constructor made, not make: number 0, where the host holds nothing)
            const stray = new (Object.getPrototypeOf(make()).constructor)(); r.push(String(stray.x));
            handler(false); const none = String(a.x); handler(true); r.push(none + ' ' + a.x);
            r.join(':')
            """);
        return answer + ":" + (s_contexts.Count == 1 && s_contexts.Contains(own) && own > 0).ToString().ToLowerInvariant();
    }
}

// patches/clearscript/0038: an interceptor object's indexed table (0031, flags 16) answers whether the object has an
// index, as it answers the index's read, where the handler has a number as its tableAttributes when the factory is
// made (the attributes its has trap would answer for a property the table holds); the has trap is then not called
// for such an index. The factory says so: interceptorFactory.tableQueries. Checked with a toy handler that counts its
// has and get calls: `in` for indices the table holds (no call), for an undefined value, an index past the values and
// one the object has not (the trap's answer); hasOwn and propertyIsEnumerable; Array.prototype.indexOf called on the
// object, over the table (no call) and past it; a guard's cell moved and moved back; the table taken away;
// attributes that say not enumerable; a handler without tableAttributes and one whose tableAttributes is no number
// (every query the trap's, as before); tableAttributes changed after the factory was made (not seen).
static unsafe class TableQueries
{
    public const string Expected = "true:true true 0:true true false 3:true true 0:1 0 0:3 2 2:true 1 true 1:true 1:false true:true 1:true 1:true";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallInterceptors", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_InstallInterceptors@8", out export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, name = "interceptorFactory\0"u8) return install(holder, name) == 1;
        }));
        return (string)engine.Evaluate("""
            install();
            const f = __toy.interceptorFactory, out = [String(f.tableQueries === true)];
            let has = 0, get = 0;
            const handler = { get(o, i) { get++; return i < 4 ? 't' + i : undefined; }, has(o, i) { has++; return i < 4 ? 1 : false; }, tableAttributes: 1 };
            const make = f(handler, 1 | 16), o = make({ length: 4 }), cells = new Int32Array([0, 7]);
            make.setTable(o, ['a', 'b', undefined], cells, 1, 7);
            out.push([0 in o, 1 in o, has].join(' '));
            out.push([2 in o, 3 in o, 9 in o, has].join(' '));
            has = 0; out.push([Object.hasOwn(o, 0), Object.prototype.propertyIsEnumerable.call(o, 1), has].join(' '));
            has = 0; get = 0; out.push([Array.prototype.indexOf.call(o, 'b'), has, get].join(' '));
            has = 0; get = 0; out.push([Array.prototype.indexOf.call(o, 't3'), has, get].join(' '));
            cells[1] = 8; has = 0; const moved = (0 in o) + ' ' + has; cells[1] = 7;
            out.push(moved + ' ' + (0 in o) + ' ' + has);
            make.setTable(o, null); has = 0; out.push((0 in o) + ' ' + has);
            // (attributes 2: not enumerable)
            const hidden = f({ get() { return 'x'; }, has() { return 1; }, tableAttributes: 2 }, 1 | 16), h = hidden(null);
            hidden.setTable(h, ['a']);
            out.push(Object.prototype.propertyIsEnumerable.call(h, 0) + ' ' + (0 in h));
            // (no tableAttributes, and one that is no number: every query the trap's)
            let asked = 0;
            const plain = f({ get() { return 'x'; }, has() { asked++; return 1; } }, 1 | 16), p = plain(null);
            plain.setTable(p, ['a']);
            out.push((0 in p) + ' ' + asked);
            asked = 0;
            const odd = f({ get() { return 'x'; }, has() { asked++; return 1; }, tableAttributes: 'yes' }, 1 | 16), q = odd(null);
            odd.setTable(q, ['a']);
            out.push((0 in q) + ' ' + asked);
            // (changed after the factory was made: not seen, the first factory's objects still answer attributes 1)
            handler.tableAttributes = 2; make.setTable(o, ['a'], cells, 1, 7);
            out.push(String(Object.prototype.propertyIsEnumerable.call(o, 0)));
            out.join(':')
            """);
    }
}

// patches/clearscript/0039: Ssrs2_SetSecurityToken(context, token, length) gives a context a security token of the
// host's, a string (null: the default token again); V8 lets a context reach into another only where both have the
// same token. Checked with two toy contexts of one isolate, the second handing the first an object: from the first,
// the second's Function constructor reached through the object, a function of the second that calls its own Function
// constructor, the second's async function constructor, its global eval, its Promise constructor given a function of
// the first, a property of its global object, and a property of the object itself (never refused): with the default
// tokens, the same token, different tokens, and the second's default again. Then, with the same token, the
// code-generation host check (0032): the second context's check is asked for its Function constructor called from
// the first, allows and refuses; the first context's own check, which refuses everything, is asked for its own
// Function only; with different tokens the call is refused before any check is asked. A negative length and a number
// that names no context answer 0.
static unsafe class SecurityTokens
{
    const string Refused = "TypeError no access | TypeError no access | TypeError no access | undefined | TypeError no access | TypeError no access | own";
    const string Allowed = "7 | 8 | function | 2 | object | second | own";
    public const string Expected =
        "true:" + Refused + ":" + Allowed + ":" + Refused + ":" + Refused
        + ":7 second:EvalError refused second:1 none:EvalError refused first:7 second:TypeError no access none:0 0";

    [StructLayout(LayoutKind.Sequential)]
    struct Answer { public nint Source; public int SourceLength; public nint Message; public int MessageLength; }

    static int s_first, s_second;
    static readonly List<string> s_asked = new();

    // (the first context's check refuses everything; the second's refuses a source that says NOPE)
    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static int HostCheck(int context, int flags, char* source, int length, Answer* answer)
    {
        s_asked.Add(context == s_first ? "first" : context == s_second ? "second" : "other");
        if (context == s_first) return 0;
        return source != null && new string(source, 0, length).Contains("NOPE", StringComparison.Ordinal) ? 0 : 1;
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ContextNumber", 0, out var numberExport) || !Export("Ssrs2_SetSecurityToken", 12, out var tokenExport)
            || !Export("Ssrs2_SetCodeGenHostCheck", 16, out var checkExport)) return "export missing";
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        var token = (delegate* unmanaged[Stdcall]<int, char*, int, int>)tokenExport;
        var check = (delegate* unmanaged[Stdcall]<int, delegate* unmanaged[Cdecl]<int, int, char*, int, Answer*, int>, char*, int, int>)checkExport;

        using var runtime = new V8Runtime();
        using var first = runtime.CreateScriptEngine();
        using var second = runtime.CreateScriptEngine();
        int Token(int context, string? text)
        {
            fixed (char* chars = text) return token(context, text is null ? null : chars, text?.Length ?? 0);
        }
        second.AddHostObject("number", new Action(() => s_second = number()));
        second.Execute("""
            number();
            globalThis.tag = 'second';
            globalThis.o = { tag: 'own', make: source => Function(source)(), eval, Promise, global: globalThis,
                AsyncFunction: Object.getPrototypeOf(async function () { }).constructor };
            """);
        first.AddHostObject("number", new Action(() => s_first = number()));
        // (the two contexts' tokens: a text, or null for the default; true when both were set)
        first.AddHostObject("tokens", new Func<string?, string?, bool>((own, other) => Token(0, own) == s_first && Token(s_second, other) == s_second));
        first.AddHostObject("checkSecond", new Func<bool>(() => { fixed (char* message = "refused") return check(s_second, &HostCheck, message, 7) == s_second; }));
        first.AddHostObject("checkFirst", new Func<bool>(() => { fixed (char* message = "refused") return check(0, &HostCheck, message, 7) == s_first; }));
        first.AddHostObject("asked", new Func<string>(() => { var seen = s_asked.Count == 0 ? "none" : string.Join(",", s_asked.Distinct()); s_asked.Clear(); return seen; }));
        first.AddHostObject("refusals", new Func<string>(() => TokenBad(token) + " " + Token(int.MaxValue, "one")));
        first.Global.SetProperty("o", second.Global.GetProperty("o"));
        return (string)first.Evaluate("""
            number();
            const e = f => { try { return String(f()); } catch (x) { return x.name + ' ' + x.message; } };
            const probe = () => [
                e(() => o.constructor.constructor('return 7')()),
                e(() => o.make('return 8')),
                e(() => typeof new o.AsyncFunction('return 1')),
                e(() => o.eval('1 + 1')),
                e(() => typeof new o.Promise(() => { })),
                e(() => o.global.tag),
                e(() => o.tag),
            ].join(' | ');
            const r = [String(typeof o === 'object'), probe()];
            tokens('one', 'one'); r.push(probe());
            tokens('one', 'two'); r.push(probe());
            tokens('one', 'one'); tokens('one', null); r.push(probe());
            // (the same token again, and the second context's code-generation check)
            tokens('one', 'one'); checkSecond();
            r.push(e(() => o.constructor.constructor('return 7')()) + ' ' + asked());
            r.push(e(() => o.constructor.constructor('return "NOPE"')()) + ' ' + asked());
            r.push(e(() => Function('return 1')()) + ' ' + asked());
            // (the first context's own check: asked for its own Function, not for the second's)
            checkFirst();
            r.push(e(() => Function('return 1')()) + ' ' + asked());
            r.push(e(() => o.constructor.constructor('return 7')()) + ' ' + asked());
            // (different tokens: refused before any check is asked)
            tokens('one', 'two');
            r.push(e(() => o.constructor.constructor('return 7')()) + ' ' + asked());
            r.push(refusals());
            r.join(':')
            """);
    }

    // (a negative length: refused)
    static int TokenBad(delegate* unmanaged[Stdcall]<int, char*, int, int> token)
    {
        fixed (char* chars = "one") return token(0, chars, -1);
    }
}

// patches/clearscript/0040: the host's code-generation check (0032) is given a code-like object (0013) as an object,
// flags 6 (code-like and an object), no source, the object left at index 1 of the context's table; the library does
// not convert it to a string first, so a toString a script put on it is not called unless the host lets the object be.
// Checked with a toy code-like object holding its own text in a property ("real") and a forged toString that counts
// its calls: the host answering 2 with the object's own text (read by a script function under handle 3 from the object
// at index 1): the global eval, a direct eval keeping its scope, a Function constructor of two such objects (their
// texts, then the assembled source, flags 2) and the generator constructor, the forged toString never called; the
// host answering 1: the object's toString compiled, as before 0040 (one call); the host answering 0: an EvalError, no
// call, a Function constructor refused at its first argument (V8 asks no further); the flags and the object handed over.
static unsafe class CodeLikeObjects
{
    public const string Expected =
        "42 0 6 true:2 0:7 0 6,6,2:1 0:forged 1 6:EvalError 0 6:EvalError 0 6";

    [StructLayout(LayoutKind.Sequential)]
    struct Answer { public nint Source; public int SourceLength; public nint Message; public int MessageLength; }
    [StructLayout(LayoutKind.Sequential)]
    struct Value { public int Kind; public int Length; public double Number; public nint Data; }

    static delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int> s_call;
    static readonly List<int> s_flags = new();
    static int s_mode = 2;
    static nint s_text;

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static int HostCheck(int context, int flags, char* source, int length, Answer* answer)
    {
        s_flags.Add(flags);
        // (a string: allowed when V8 takes it as code, flags 2, an assembled source of code-like objects; else refused)
        if ((flags & 4) == 0) return flags == 2 ? 1 : 0;
        // (a plain object: let be)
        if (flags != 6) return 1;
        if (source != null || length != 0) return 0;
        if (s_mode != 2) return s_mode;
        // (the object's own text, read from the object at index 1 by the script function under handle 3)
        Value made;
        if (s_call(3, 0, null, 0, &made) != 1 || made.Kind != 4) return 0;
        if (s_text != 0) Marshal.FreeHGlobal(s_text);
        s_text = Marshal.StringToHGlobalUni(new string((char*)made.Data, 0, made.Length));
        answer->Source = s_text; answer->SourceLength = made.Length;
        return 2;
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_SetCodeGenHostCheck", 16, out var setExport) || !Export("Ssrs2_InstallHandles", 8, out var handlesExport)
            || !Export("Ssrs2_Call", 20, out var callExport) || !Export("Ssrs2_InstallCodeLike", 8, out var codeLikeExport)) return "export missing";
        var set = (delegate* unmanaged[Stdcall]<int, delegate* unmanaged[Cdecl]<int, int, char*, int, Answer*, int>, char*, int, int>)setExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        var codeLike = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)codeLikeExport;
        s_call = (delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int>)callExport;

        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8, maker = "codeLike\0"u8)
            {
                if (handles(holder, table) != 1 || codeLike(holder, maker) != 1) return false;
            }
            return set(0, &HostCheck, null, 0) > 0;
        }));
        engine.AddHostObject("mode", new Action<int>(m => s_mode = m));
        engine.AddHostObject("asked", new Func<string>(() => { var seen = string.Join(",", s_flags); s_flags.Clear(); return seen; }));
        return (string)engine.Evaluate("""
            install();
            const h = __toy.handles;
            h[3] = () => String(h[1].real);
            let forged = 0;
            const code = real => { const o = new __toy.codeLike(); o.real = real; o.toString = () => { forged++; return 'forgedText'; }; return o; };
            var forgedText = 'forged';
            const e = f => { forged = 0; let made; try { made = String(f()); } catch (x) { made = x.name; } return made + ' ' + forged; };
            const GeneratorFunction = Object.getPrototypeOf(function* () { }).constructor;
            const r = [];
            // (the host gives the object's own text: no toString called; the object it was given is the one at index 1)
            const one = code('6 * 7');
            r.push(e(() => (0, eval)(one)) + ' ' + asked() + ' ' + (h[1] === one));
            r.push(e(() => (function () { let local = 1; eval(code('local = 2')); return local; })()));
            asked();
            r.push(e(() => new Function(code('a'), code('return a + 3'))(4)) + ' ' + asked());
            r.push(e(() => new GeneratorFunction(code('yield 1'))().next().value));
            asked();
            // (the host lets it be: its toString compiled, as before)
            mode(1);
            r.push(e(() => (0, eval)(code('1'))) + ' ' + asked());
            // (the host refuses: an EvalError, no toString called)
            mode(0);
            r.push(e(() => (0, eval)(code('1'))) + ' ' + asked());
            r.push(e(() => new Function(code('return 1'), 'x')) + ' ' + asked());
            mode(2);
            r.join(':')
            """);
    }
}

// patches/clearscript/0041: the read-only space V8 shares between a process's isolates is never left writable by the
// snapshot creator (0027). Before it, a creator that was the process's only isolate when it started (the read-only heap
// is made again once the last isolate is gone) left the space open while its script ran, isolates made meanwhile
// allocated in it from their threads with no lock, and its CreateBlob deleted the space object they pointed to: the
// process died (SIGSEGV or V8's fatal checks) in nearly every such run. A blob is made once a process, so each trial is
// a child process of this program running this check alone (the variable below set; an empty folder given, so that the
// child copies no library over the one this process has loaded): a runtime made and disposed (none left alive), the
// creator started on a thread with a script that runs 150 ms, four threads making engines meanwhile and running scripts
// that add properties to new objects and compile new names, until 300 ms after the blob is made. Three trials, each
// child's exit code; 0: the trial ran clean and the blob was made.
static unsafe class SealedReadOnlySpace
{
    public const string Expected = "children 0,0,0";
    const string ChildVariable = "SSRS2_SMOKE_SEALED_READ_ONLY_CHILD";

    /// <summary>Whether this process is one trial's child: the program then runs this check alone.</summary>
    public static bool IsChild => Environment.GetEnvironmentVariable(ChildVariable) == "1";

    public static string Check(string library)
    {
        if (IsChild) return Trial(library) ? Expected : "no blob";
        var empty = Directory.CreateTempSubdirectory("sealed-ro-");
        try
        {
            var codes = new List<int>();
            for (int i = 0; i < 3; i++)
            {
                var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
                start.ArgumentList.Add(typeof(SealedReadOnlySpace).Assembly.Location);
                start.ArgumentList.Add(empty.FullName);
                start.ArgumentList.Add(nameof(SealedReadOnlySpace));
                start.Environment[ChildVariable] = "1";
                using var child = Process.Start(start)!;
                var output = child.StandardOutput.ReadToEndAsync();
                var errors = child.StandardError.ReadToEndAsync();
                if (!child.WaitForExit(300_000)) { child.Kill(); codes.Add(-1); continue; }
                output.Wait(); errors.Wait();
                codes.Add(child.ExitCode);
            }
            return "children " + string.Join(",", codes);
        }
        finally { empty.Delete(true); }
    }

    static bool Trial(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_MakeSnapshot", out var makeExport) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_MakeSnapshot@20", out makeExport)) return false;
        var make = (delegate* unmanaged[Stdcall]<char*, int, char*, int, byte*, int>)makeExport;
        // (V8 started by a runtime made and disposed: no isolate is alive when the creator starts)
        using (new V8Runtime("before")) { }
        const string code = "globalThis.kept = []; { const end = Date.now() + 150; let n = 0; while (Date.now() < end) { const o = {}; o['m' + (n % 64)] = n; kept.push(o); if (kept.length > 5000) kept.length = 0; n++; } }";
        int size = 0; int done = 0;
        var maker = new Thread(() =>
        {
            fixed (char* n = "maker.js") fixed (char* c = code) size = make(n, 8, c, code.Length, null);
            Volatile.Write(ref done, 1);
        });
        maker.Start();
        Thread.Sleep(15);
        var workers = Enumerable.Range(0, 4).Select(w => new Thread(() =>
        {
            using var engine = new V8ScriptEngine();
            engine.AddHostObject("host", new SealedReadOnlySpaceHost());
            var after = new Stopwatch(); int round = 0;
            while (!(after.IsRunning && after.ElapsedMilliseconds > 300))
            {
                if (!after.IsRunning && Volatile.Read(ref done) == 1) after.Start();
                // (new names each round: maps made by transitions, strings the parser internalizes; a host object's
                // wrapper each time, as the processes that crashed made them)
                engine.Execute($"var r{w}_{round} = []; for (let i = 0; i < 200; i++) {{ const o = {{ h: host.Make() }}; o['p{w}_{round}_' + i] = i; o.q{round} = i; r{w}_{round}.push(o); }}");
                round++;
            }
        })).ToList();
        workers.ForEach(t => t.Start());
        workers.ForEach(t => t.Join());
        maker.Join();
        return size > 0;
    }
}

public class SealedReadOnlySpaceHost { public object Make() => new SealedReadOnlySpaceHost(); }

// patches/clearscript/0042: recording functions. A toy plan of one kind ("Toy": the prototype of globalThis.Toy, a class
// whose own methods and accessors count their calls: the delegates) with a state of nine slots (a ratio, a matrix, a
// barrier flag, a label) and members of each sort: pair(x, y) a fast call appending two numbers, ignored when one is
// not finite; push and pop a stack of states (three at most; pop delegated when the saved state's barrier is set); mul
// a matrix multiplied in place; span(x, n, flag) delegated for a negative n; mark(side) taking a keyword or none,
// delegated when the barrier of the current state is set; a ratio accessor (a number within [0, 1], read back); a label
// setter answered by the host once per text (ok, ignored, or delegated and never kept); a keyword setter and a boolean
// one. Checked: the functions' names, lengths and attributes as the replaced ones; an object made of the kind (the host
// told, its number and kind); the buffer and the state read in place by the host after each step; a loop hot enough
// for the optimizing compilers (its calls the fast call's); arguments that are no numbers, too few or too many, all
// delegated with their receiver; an object of no kind refused with V8's "Illegal invocation"; the host's state written
// back when it says so (dirty); the label's text asked once; the cap.
static unsafe class RecordingFunctions
{
    public const string Expected =
        "pair 2 2 0:true,true,true;true,true,true:made 1 65 0:13 1 2 13 5 6:delegated pair:3,4 pair:5 pair:1,2,3 pair:x,y:TypeError Illegal invocation:TypeError Illegal invocation"
        + ":hot 100000 0:pushed 1 1 2 1:popped 2 2 0 1 0:mul 2 0 0 3 5 10:span 16 1 2 0 delegated span:-1:mark 30 0 -1 30 0 -1 delegated mark:x mark:up:barrier 1 1 pop"
        + ":ratio 0.25 48 0.25 0.25 1 ratio=x:label 40 0 7 asked 1 ignored 2 delegated label=skip,label=skip asked 4:keywords 43 0 58 0 58 1 mode=5 jsmode:synced 0.5 0:cap 0 1 100001";

    // (the recorder as the library lays it out on every target: each pointer in 8 bytes)
    [StructLayout(LayoutKind.Explicit, Size = 72)]
    struct Shared
    {
        [FieldOffset(0)] public double* Ops; [FieldOffset(8)] public long Count; [FieldOffset(16)] public long Capacity;
        [FieldOffset(24)] public double* Levels; [FieldOffset(32)] public long Tag;
        [FieldOffset(40)] public int Depth; [FieldOffset(44)] public int Room; [FieldOffset(48)] public int Slots; [FieldOffset(52)] public int Dirty;
        [FieldOffset(56)] public int Changed; [FieldOffset(60)] public int Full; [FieldOffset(64)] public int Generation; [FieldOffset(68)] public int Kind;
    }

    static Shared* s_recorder;
    static int s_made, s_number = -1, s_kind = -1, s_asked, s_synced;
    static double s_syncRatio = -1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static long Made(int context, int number, int kind, Shared* recorder) { s_made++; s_number = number; s_kind = kind; s_recorder = recorder; return 77; }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static void Sync(long tag, Shared* recorder)
    {
        s_synced++;
        if (s_syncRatio >= 0) recorder->Levels[recorder->Depth * recorder->Slots] = s_syncRatio;
        recorder->Dirty = 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static int Answer(long tag, int context, int member, char* text, int length, double* values)
    {
        s_asked++;
        var t = new string(text, 0, length);
        if (t == "one") { values[0] = 7; return 2; }
        if (t == "bad") return 1;
        return 0;
    }

    // The plan: numbers and names (its format: the comment at the top of 0042's code).
    static (double[] Plan, byte[] Names) Plan()
    {
        var names = new List<string>();
        int N(string s) { names.Add(s); return names.Count - 1; }
        var p = new List<double> { 1, 300000 /* cap */, 9, 1, 1, 0, 0, 1, 0, 0, 0, -1 };
        // keywords: one list, up 1 and down 0, absent 0
        p.AddRange([1, 2, N("up"), 1, N("down"), 0, 1, 0]);
        // one kind, six operations, four accessors
        p.AddRange([1, N("Toy"), 6, 4]);
        // pair(x, y): code 13, two numbers, both required, finite, no rule, no effect, records both, fast
        p.AddRange([N("pair"), 13, 2, -1, -1, 2, 1, 0, 0, 2, 0, 0, 0, 1, 1]);
        // push(): code 1, saved copy's barrier 0, three at most; fast
        p.AddRange([N("push"), 1, 0, 0, 0, 0, 1, 3, 1, 7, 2, 0, 0, 1]);
        // pop(): code 2, barrier slot 7
        p.AddRange([N("pop"), 2, 0, 0, 0, 0, 2, 7, 0, 0]);
        // mul(a..f): code 6, multiply slots 1-6, records the six; fast
        p.AddRange([N("mul"), 6, 6, -1, -1, -1, -1, -1, -1, 6, 1, 0, 3, 1, 0, 0, 0, 1, 0, 2, 0, 3, 0, 4, 0, 5, 6, 0, 0, 0, 1, 0, 2, 0, 3, 0, 4, 0, 5, 1]);
        // span(x, n, flag): code 16, n < 0 delegated
        p.AddRange([N("span"), 16, 3, -1, -1, -2, 2, 1, 1, 1, 1, 0, 0, 3, 0, 0, 0, 1, 0, 2, 0]);
        // mark(side): code 30, keyword list 0 optional, delegated when slot 7 is not 0; records the side and -1
        p.AddRange([N("mark"), 30, 1, 0, 0, 0, 1, 2, 7, 0, 0, 2, 0, 0, 2, -1, 0]);
        // ratio: getter slot 0, setter a number, finite, [0, 1], code 48, records it, slot 0 set
        p.AddRange([N("ratio"), 0, 1, 1, 1, 0, 1, 1, 48, 1, 0, 0, 1, 0, 0, 0]);
        // label: the existing getter, setter a text with one answer, code 40, records 0 and the answer, slot 8 set
        p.AddRange([N("label"), -1, 2, 1, 40, 2, 2, 0, 3, 0, 1, 8, 3, 0]);
        // mode: the existing getter, setter a keyword of list 0, code 43, records it, slot 8 set
        p.AddRange([N("mode"), -1, 3, 0, 43, 1, 0, 0, 1, 8, 0, 0]);
        // on: the existing getter, setter a boolean, code 58, records it, slot 8 set
        p.AddRange([N("on"), -1, 4, 58, 1, 0, 0, 1, 8, 0, 0]);
        var bytes = new List<byte>();
        foreach (var n in names) { bytes.AddRange(System.Text.Encoding.UTF8.GetBytes(n)); bytes.Add(0); }
        return (p.ToArray(), bytes.ToArray());
    }

    static string Ops()
    {
        var r = s_recorder;
        var parts = new List<string>();
        for (long i = 0; i < r->Count; i++) parts.Add(r->Ops[i].ToString(System.Globalization.CultureInfo.InvariantCulture));
        r->Count = 0;
        return string.Join(' ', parts);
    }

    static string Slots(int level)
    {
        var r = s_recorder;
        var parts = new List<string>();
        for (int i = 0; i < r->Slots; i++) parts.Add(r->Levels[level * r->Slots + i].ToString(System.Globalization.CultureInfo.InvariantCulture));
        return string.Join(' ', parts);
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallRecording", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_InstallRecording@32", out export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, double*, int, byte*, int, void*, void*, void*, int>)export;
        var (plan, names) = Plan();
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, n = names) fixed (double* pl = plan)
                return install(holder, pl, plan.Length, n, names.Length,
                    (delegate* unmanaged[Cdecl]<int, int, int, Shared*, long>)&Made, (delegate* unmanaged[Cdecl]<long, Shared*, void>)&Sync,
                    (delegate* unmanaged[Cdecl]<long, int, int, char*, int, double*, int>)&Answer) == 1;
        }));
        engine.AddHostObject("note", new Func<string, string>(step => step switch
        {
            "ops" => Ops(),
            "count" => s_recorder->Count.ToString(),
            "depth" => s_recorder->Depth + " " + s_recorder->Changed,
            "slots" => Slots(s_recorder->Depth),
            "made" => $"{s_made} {s_number} {s_kind}",
            "dirty" => (s_recorder->Dirty = 1).ToString(),
            "clean" => (s_recorder->Changed = 0).ToString(),
            "asked" => s_asked.ToString(),
            "synced" => s_synced.ToString(),
            "syncRatio" => (s_syncRatio = 0.5).ToString(),
            "full" => s_recorder->Full.ToString(),
            "barrier" => (s_recorder->Levels[s_recorder->Depth * s_recorder->Slots + 7] = 1).ToString(),
            "barrierSaved" => (s_recorder->Levels[(s_recorder->Depth - 1) * s_recorder->Slots + 7] = 1).ToString(),
            "unbarrier" => (s_recorder->Levels[(s_recorder->Depth - 1) * s_recorder->Slots + 7] = 0).ToString(),
            _ => "?",
        }));
        string js = """
            const calls = [];
            globalThis.Toy = class Toy {
              pair(x, y) { calls.push('pair:' + Array.from(arguments).join(',')); }
              push() { calls.push('push'); } pop() { calls.push('pop'); } mul(a, b, c, d, e, f) { calls.push('mul'); }
              span(x, n, flag) { calls.push('span:' + n); } mark(side) { calls.push('mark:' + Array.from(arguments).join(',')); }
              get ratio() { return 'js'; } set ratio(v) { calls.push('ratio=' + v); }
              get label() { return 'jslabel'; } set label(v) { calls.push('label=' + v); }
              get mode() { return 'jsmode'; } set mode(v) { calls.push('mode=' + v); }
              get on() { return 'js'; } set on(v) { calls.push('on=' + v); }
            };
            const P = Toy.prototype, before = {};
            for (const k of ['pair', 'push', 'mul', 'ratio']) before[k] = Object.getOwnPropertyDescriptor(P, k);
            const out = ['pair ' + P.pair.length + ' ' + P.mul.length / 3 + ' 0'];
            install();
            const same = k => { const a = before[k], b = Object.getOwnPropertyDescriptor(P, k); return a.enumerable === b.enumerable && a.configurable === b.configurable && (('value' in a) ? a.writable === b.writable : true); };
            out.push([same('pair'), P.pair.name === 'pair', P.pair.length === 2].join(',') + ';' + [same('ratio'), Object.getOwnPropertyDescriptor(P, 'ratio').get.name === 'get ratio', P.mul.length === 6].join(','));
            const o = __toy.recordedObject('Toy', P, 65);
            out.push('made ' + note('made'));
            o.pair(1, 2); o.pair(NaN, 1); o.pair(5, 6);
            out.push(note('ops'));
            o.pair('3', 4); o.pair(5); o.pair(1, 2, 3); o.pair({ valueOf() { return 'x'; } }, 'y');
            out.push('delegated ' + calls.splice(0).join(' ').replace('[object Object]', 'x'));
            let e1 = 'none', e2 = 'none';
            try { P.pair.call({}, 1, 2); } catch (e) { e1 = e.constructor.name + ' ' + e.message; }
            try { Object.create(P).pair(1, 2); } catch (e) { e2 = e.constructor.name + ' ' + e.message; }
            out.push(e1); out.push(e2);
            note('ops');
            function hot(n) { for (let i = 0; i < n; i++) o.pair(i, i + 0.5); }
            for (let k = 0; k < 10; k++) hot(10000);
            out.push('hot ' + Number(note('count')) / 3 + ' ' + calls.length);
            note('ops');
            o.push(); o.push();
            out.push('pushed ' + note('ops') + ' ' + note('depth').split(' ')[0] + ' ' + note('depth').split(' ')[1]);
            note('clean'); o.pop(); o.pop(); o.pop();
            out.push('popped ' + note('ops') + ' ' + note('depth') + ' ' + calls.length);
            o.mul(2, 0, 0, 3, 5, 10);
            out.push('mul ' + note('slots').split(' ').slice(1, 7).join(' '));
            note('ops');
            o.span(1, 2); o.span(1, -1, true);
            out.push('span ' + note('ops') + ' delegated ' + calls.splice(0).join(' '));
            o.mark(); o.mark('down'); o.mark('x');
            const marked = note('ops');
            note('barrier'); o.mark('up');
            out.push('mark ' + marked + ' delegated ' + calls.splice(0).join(' '));
            o.push(); note('barrierSaved'); o.pop();
            out.push('barrier ' + note('ops') + ' ' + note('depth').split(' ')[0] + ' ' + calls.splice(0).join(' '));
            note('unbarrier'); o.pop(); note('ops');
            o.ratio = 0.25; o.ratio = 2; o.ratio = NaN;
            const r1 = note('ops');
            o.ratio = 'x';
            out.push('ratio ' + o.ratio + ' ' + r1 + ' ' + note('slots').split(' ')[0] + ' ' + calls.length + ' ' + calls.splice(0).join(' '));
            o.label = 'one'; o.label = 'one';
            const l1 = note('ops');
            const asked1 = note('asked');
            o.label = 'bad'; o.label = 'bad';
            const asked2 = note('asked');
            const l2 = note('ops');
            o.label = 'skip'; o.label = 'skip';
            out.push('label ' + l1.split(' ').slice(0, 3).join(' ') + ' asked ' + asked1 + ' ignored ' + asked2 + (l2 === '' ? '' : ' recorded!') + ' delegated ' + calls.splice(0).join(',') + ' asked ' + note('asked'));
            note('ops');
            o.mode = 'down'; o.mode = 'x'; o.mode = 5; o.on = 0; o.on = 'yes';
            out.push('keywords ' + note('ops') + ' ' + calls.splice(0).join(',') + ' ' + o.mode);
            note('syncRatio'); note('dirty');
            const syncedBefore = Number(note('synced'));
            out.push('synced ' + o.ratio + ' ' + (Number(note('synced')) - syncedBefore - 1));
            note('ops');
            const fullBefore = note('full');
            hot(100005);
            out.push('cap ' + fullBefore + ' ' + note('full') + ' ' + Number(note('count')) / 3);
            out.join(':')
            """;
        return (string)engine.Evaluate(js);
    }
}

// patches/clearscript/0043: the direct calls (0003's Ssrs2_InstallDirectCalls) read their number arguments in place (a
// small integer, a heap number), answer a whole number of 32 bits as a small integer, and know their slot without V8's
// function data for the first 4,096 slots. A speed patch: what a script sees must not change, and this check says so
// on both sides of it (it passes before 0043 too): numbers of every shape given (small integers, doubles, -0, NaN,
// Infinity, 2^31, a Number object, strings, booleans, null, undefined, a typed array) and the kind and value the host
// read; numbers answered (-0 kept negative, 2^31, 3, 1.5, NaN); a slot past the table (5,000) answering as one inside it.

static unsafe class DirectCallsInPlace
{
    public const string Expected = "2:3|2:-1.5|2:0|2:-0|2:NaN|2:Infinity|2:2147483648|6:0|4:0|3:0|1:0|0:0|5:0"
        + ":-0 true|2147483648|3|1.5|NaN:-0 true|2147483648|3|1.5|NaN";

    [StructLayout(LayoutKind.Sequential)] struct Value { public int Kind, Length; public double Number; public void* Data; }

    static readonly List<string> s_seen = new();
    static int s_answer;
    static readonly double[] s_answers = [-0.0, 2147483648.0, 3, 1.5, double.NaN];

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static void Dispatch(int slot, Value* args, int count, Value* result)
    {
        if (count > 0)
        {
            var a = args[0];
            string n = a.Kind == 2 ? (double.IsNegative(a.Number) && a.Number == 0 ? "-0" : a.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)) : "0";
            s_seen.Add(a.Kind + ":" + n);
            return;
        }
        result->Kind = 2;
        result->Number = s_answers[s_answer++ % s_answers.Length];
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallDirectCalls", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_InstallDirectCalls@20", out export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, int, byte**, int*, void*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__direct\0"u8, a = "inside\0"u8, b = "past\0"u8)
            {
                byte** names = stackalloc byte*[2]; names[0] = a; names[1] = b;
                int* slots = stackalloc int[2]; slots[0] = 5; slots[1] = 5000;
                return install(holder, 2, names, slots, (delegate* unmanaged[Cdecl]<int, Value*, int, Value*, void>)&Dispatch) == 1;
            }
        }));
        var answered = (string)engine.Evaluate("""
            install();
            const d = __direct, out = [];
            for (const v of [3, -1.5, 0, -0, NaN, Infinity, 2147483648, new Number(4), 'x', true, null, undefined, new Uint8Array(2)]) d.inside(v);
            for (const f of [d.inside, d.past]) {
              const r = [];
              for (let i = 0; i < 5; i++) { const v = f(); r.push(Object.is(v, -0) ? '-0 ' + (1 / v === -Infinity) : String(v)); }
              out.push(r.join('|'));
            }
            out.join(':')
            """);
        return string.Join("|", s_seen) + ":" + answered;
    }
}

// patches/clearscript/0044: Ssrs2_InstallTypedCalls, host functions of declared signatures (an int32, double or boolean
// answer; int32 and double arguments) called with the slot the host gave first, from V8's fast calls in optimized code
// and from the slow callback elsewhere. Checked: "dii" (a double of two int32s and the slot), "iid" (an int32 of an
// int32 and a double, the host's chosen value INT32_MIN for a negative double), "bd" (a boolean), "d" (no argument);
// arguments that are no int32 (1.5, -1.5, 2^32 + 3, NaN, a string '7', an object with valueOf, too few: ToInt32 or
// NaN as the slow path converts them); answers as numbers of their kind (-0, a whole double as a small integer); a
// loop hot enough for TurboFan with the same answers; a signature refused (an answer letter it does not know, seven
// arguments).

static unsafe class TypedCalls
{
    public const string Expected = "true:17.5 slot 9:1,2,-2147483648,-1,3,0,7,4,5:true,false,false:-0 true:hot 100000 999950000000 50000 5000:0 0";

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static double Add(int slot, int a, int b) => a + b + slot / 10.0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static int Pick(int slot, int a, double b) => b < 0 ? int.MinValue : a;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static byte Positive(int slot, double v) => (byte)(v > 0 ? 1 : 0);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    static double Zero(int slot) => -0.0;

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallTypedCalls", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_InstallTypedCalls@24", out export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, int, byte**, byte**, int*, void**, int>)export;
        using var engine = new V8ScriptEngine();
        bool Install(string[] names, string[] signatures, int[] slots, void*[] functions)
        {
            var nb = names.Select(n => System.Text.Encoding.UTF8.GetBytes(n + "\0")).ToArray();
            var sb = signatures.Select(n => System.Text.Encoding.UTF8.GetBytes(n + "\0")).ToArray();
            var handles = nb.Concat(sb).Select(b => GCHandle.Alloc(b, GCHandleType.Pinned)).ToArray();
            try
            {
                byte** np = stackalloc byte*[names.Length]; byte** sp = stackalloc byte*[names.Length];
                for (int i = 0; i < names.Length; i++) { np[i] = (byte*)handles[i].AddrOfPinnedObject(); sp[i] = (byte*)handles[names.Length + i].AddrOfPinnedObject(); }
                fixed (byte* holder = "__typed\0"u8) fixed (int* sl = slots) fixed (void** fp = functions)
                    return install(holder, names.Length, np, sp, sl, fp) == 1;
            }
            finally { foreach (var h in handles) h.Free(); }
        }
        engine.AddHostObject("install", new Func<bool>(() => Install(["add", "pick", "positive", "zero"], ["dii", "iid", "bd", "d"], [5, 0, 0, 0],
            [(delegate* unmanaged[Cdecl]<int, int, int, double>)&Add, (delegate* unmanaged[Cdecl]<int, int, double, int>)&Pick,
             (delegate* unmanaged[Cdecl]<int, double, byte>)&Positive, (delegate* unmanaged[Cdecl]<int, double>)&Zero])));
        engine.AddHostObject("refused", new Func<string>(() =>
            (Install(["x"], ["q"], [0], [(delegate* unmanaged[Cdecl]<int, double>)&Zero]) ? 1 : 0) + " "
            + (Install(["y"], ["diiiiiii"], [0], [(delegate* unmanaged[Cdecl]<int, double>)&Zero]) ? 1 : 0)));
        return (string)engine.Evaluate("""
            const out = [String(install())];
            const t = __typed;
            out.push(t.add(8, 9) + ' slot ' + t.add.length * 4.5);
            out.push([t.pick(1, 2), t.pick(2, 0.5), t.pick(3, -1), t.pick(-1.5, 1), t.pick(4294967299, 1), t.pick(NaN, 1), t.pick('7', 1), t.pick({ valueOf() { return 4; } }, 1), t.pick(5)].join(','));
            out.push([t.positive(3), t.positive(-3), t.positive(NaN)].join(','));
            const z = t.zero(); out.push((Object.is(z, -0) ? '-0' : String(z)) + ' ' + (1 / z === -Infinity));
            let sum = 0, picks = 0, neg = 0;
            function hot(n) { for (let i = 0; i < n; i++) { sum += t.add(i, i); picks += t.pick(i & 1, 0.5); if (t.pick(i, -1) === -2147483648 && (i % 20) === 0) neg++; } }
            for (let k = 0; k < 10; k++) hot(10000);
            out.push('hot ' + 100000 + ' ' + Math.round(sum * 1000) / 1000 * 1000 + ' ' + picks * 1 + ' ' + neg);
            out.push(refused());
            out.join(':')
            """);
    }
}

// patches/clearscript/0045: Ssrs2_WatchObjects and Ssrs2_CollectedObjects. In a context with a handle table (0030), the
// script puts objects under handles 3, 5 and 7 and a number under 9; the host watches 3, 5, 7, 9 and 99 (out of the
// table): three watched. The script lets go of 3 and 7 and keeps 5 elsewhere; after a full collection the host takes
// the reports: 3 and 7 with the context's number, not 5; a second take is empty; then 5 let go too and reported.

static unsafe class WatchedObjects
{
    public const string Expected = "3:3,7 same:0:5";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_WatchObjects", out var watchExport) || !NativeLibrary.TryGetExport(handle, "Ssrs2_CollectedObjects", out var takeExport)) return "export missing";
        var installHandles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)NativeLibrary.GetExport(handle, "Ssrs2_InstallHandles");
        var number = (delegate* unmanaged[Stdcall]<int>)NativeLibrary.GetExport(handle, "Ssrs2_ContextNumber");
        var watch = (delegate* unmanaged[Stdcall]<int*, int, int>)watchExport;
        var take = (delegate* unmanaged[Stdcall]<int*, int*, int, int>)takeExport;
        using var engine = new V8ScriptEngine();
        int context = 0;
        engine.AddHostObject("installHandles", new Func<bool>(() =>
        {
            context = number();
            fixed (byte* holder = "__w\0"u8, name = "handles\0"u8) return installHandles(holder, name) == 1;
        }));
        engine.AddHostObject("watch", new Func<int>(() => { int* h = stackalloc int[5] { 3, 5, 7, 9, 99 }; return watch(h, 5); }));
        engine.AddHostObject("take", new Func<string>(() =>
        {
            int* c = stackalloc int[8]; int* h = stackalloc int[8];
            int n = take(c, h, 8);
            var parts = new List<string>();
            bool same = true;
            for (int i = 0; i < n; i++) { parts.Add(h[i].ToString()); same &= c[i] == context; }
            return string.Join(",", parts) + (n > 0 && same ? " same" : "");
        }));
        engine.Execute("""
            installHandles();
            const t = __w.handles;
            t[3] = { a: 1 }; t[5] = { b: 2 }; t[7] = [1, 2]; t[9] = 42;
            globalThis.kept = t[5];
            globalThis.count = watch();
            t[3] = undefined; t[5] = undefined; t[7] = undefined;
            """);
        engine.CollectGarbage(true);
        var first = (string)engine.Evaluate("count + ':' + take()");
        var second = (string)engine.Evaluate("take()");
        engine.Execute("globalThis.kept = undefined;");
        engine.CollectGarbage(true);
        var third = (string)engine.Evaluate("take()");
        return first + ":" + (second.Length == 0 ? "0" : second) + ":" + third.Replace(" same", "");
    }
}

// patches/clearscript/0046: a string arena's limit (0029's Ssrs2_ArenaNew) is counted in 64 bits on every target. A
// 32-bit process kept only the limit's low 32 bits: 4 GB made a limit of 0 (every string refused), 4 GB and 100 bytes
// one of 100. Checked: arenas of 4 GB and of 4 GB + 100 bytes each take a string of 200 characters, and one of 64 bytes
// still refuses it. (A 64-bit library passes with or without the patch; a 32-bit one only with it.)
static unsafe class ArenaLimits
{
    public const string Expected = "1 1 0";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ArenaNew", 8, out var newExport) || !Export("Ssrs2_ArenaAdd", 12, out var addExport) || !Export("Ssrs2_ArenaRelease", 4, out var releaseExport))
            return "export missing";
        var make = (delegate* unmanaged[Stdcall]<long, nint>)newExport;
        var add = (delegate* unmanaged[Stdcall]<nint, char*, int, int>)addExport;
        var release = (delegate* unmanaged[Stdcall]<nint, void>)releaseExport;
        string text = new string('z', 200);
        int Added(long limit)
        {
            var arena = make(limit);
            if (arena == 0) return -1;
            int number;
            fixed (char* chars = text) number = add(arena, chars, text.Length);
            release(arena);
            return number;
        }
        return $"{Added(1L << 32)} {Added((1L << 32) + 100)} {Added(64)}";
    }
}

// patches/clearscript/0047: Ssrs2_CollectOnce, a process-wide switch with which a non-exhaustive collection
// (CollectGarbage(false)) makes one full collection, not two. V8's own trace of its collections (--trace-gc) counts them,
// in a child process of this program for each setting, as 0041's trials run (the variable below set to the setting, an
// empty folder given): SSRS2_V8_FLAGS=--trace-gc --expose-gc there, its trace on its standard output. The child makes a
// few megabytes of garbage in a script, sets the switch twice (its answers, the setting before each call, on its
// standard error), collects once with CollectGarbage(false), then makes 48 collections of the script's gc(), whose lines
// only fill the C runtime's buffer of standard output (a library linked with a C runtime of its own may leave that
// buffer unwritten at the process's exit), and ends. Counted: the trace's mark-compacts for an allocation failure, the
// reason V8 gives a host's collection (gc()'s say "testing"). With the switch on, one; off (the library's default), two.
static unsafe class CollectOnce
{
    public const string Expected = "on:1 off:2 answers:0,1";
    const string ChildVariable = "SSRS2_SMOKE_COLLECT_ONCE_CHILD";

    /// <summary>Whether this process is one setting's child: the program then runs that child alone.</summary>
    public static bool IsChild => Environment.GetEnvironmentVariable(ChildVariable) is "0" or "1";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_CollectOnce", out _) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_CollectOnce@4", out _)) return "export missing";
        var empty = Directory.CreateTempSubdirectory("collect-once-");
        try
        {
            (int Marks, string Answers) Run(string on)
            {
                var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
                start.ArgumentList.Add(typeof(CollectOnce).Assembly.Location);
                start.ArgumentList.Add(empty.FullName);
                start.Environment[ChildVariable] = on;
                start.Environment["SSRS2_V8_FLAGS"] = "--trace-gc --expose-gc";
                using var child = Process.Start(start)!;
                var output = child.StandardOutput.ReadToEndAsync();
                var errors = child.StandardError.ReadToEndAsync();
                if (!child.WaitForExit(300_000)) { child.Kill(); return (-1, "timeout"); }
                output.Wait(); errors.Wait();
                int marks = output.Result.Split('\n').Count(l => l.Contains("Mark-Compact", StringComparison.Ordinal) && l.Contains("allocation failure", StringComparison.Ordinal));
                string answers = errors.Result.Split('\n').FirstOrDefault(l => l.StartsWith("answers ", StringComparison.Ordinal))?.Trim()["answers ".Length..] ?? "exit " + child.ExitCode;
                return (marks, answers);
            }
            var on = Run("1");
            var off = Run("0");
            return $"on:{on.Marks} off:{off.Marks} answers:{on.Answers}";
        }
        finally { empty.Delete(true); }
    }

    // (the child: a script's garbage, the switch set, one collection, the padding, the end)
    public static int Child(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_CollectOnce", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_CollectOnce@4", out export)) return 2;
        var collectOnce = (delegate* unmanaged[Stdcall]<int, int>)export;
        int on = Environment.GetEnvironmentVariable(ChildVariable) == "1" ? 1 : 0;
        using var runtime = new V8Runtime();
        using var engine = runtime.CreateScriptEngine();
        engine.Execute("let a = []; for (let i = 0; i < 20000; i++) a.push({ i, s: 'x' + i, b: new Array(16).fill(i) }); a = null;");
        int before = collectOnce(on);
        int after = collectOnce(on);
        runtime.CollectGarbage(false);
        engine.Execute("for (let i = 0; i < 48; i++) gc();");
        Console.Error.WriteLine($"answers {before},{after}");
        return 0;
    }
}

// patches/clearscript/0048 (with V8's 0008): Ssrs2_SetClock, Ssrs2_SetTimeZone, Ssrs2_SetDefaultLocale and
// Ssrs2_SeedRandom set what a page's scripts see of time, place and chance. Checked in one isolate: Date.now(), new
// Date() and Date() at the embedder's clock, which each read moves on by its step, and a null clock; a page zone
// (New York: local fields, the offset, toString's zone, a local date made, Intl's default zone, getUTCHours read by
// code the optimizing tiers compiled while local time was UTC), back to UTC, an unknown zone refused; a default
// locale (Germany's numbers, Intl's resolved locale, a call with options twice, kept), a locale ICU lacks taken as
// en-US, a tag that is none refused; Math.random seeded as SSRS2's .NET twin draws (Bindings/Window/SeededRandom), an
// unseeded context as seed 0, and a context seeded by its number from another's host call.

static unsafe class PageEnvironment
{
    public const string Expected =
        "clock 1000000000001 1000000000002 string 2.5 500000000001"
        + ":zone 1 7 300 7 Mon Jan 15 2024 07:00:00 GMT-0500 (Eastern Standard Time) 1719806400000 America/New_York 12 12"
        + ":utc 1 12 0 Mon Jan 15 2024 12:00:00 GMT+0000 (Coordinated Universal Time) UTC 0"
        + ":locale 1 1.234,5 de-DE 1.234,50 1.234,50 Januar 0 de-DE 0 1 1,234.5"
        + ":random same same same same";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_SetClock", 20, out var clockExport) || !Export("Ssrs2_SetTimeZone", 8, out var zoneExport)
            || !Export("Ssrs2_SetDefaultLocale", 8, out var localeExport) || !Export("Ssrs2_SeedRandom", 8, out var seedExport)
            || !Export("Ssrs2_ContextNumber", 0, out var numberExport)) return "export missing";
        var setClock = (delegate* unmanaged[Stdcall]<double*, double, double, int>)clockExport;
        var setZone = (delegate* unmanaged[Stdcall]<char*, int, int>)zoneExport;
        var setLocale = (delegate* unmanaged[Stdcall]<char*, int, int>)localeExport;
        var seedRandom = (delegate* unmanaged[Stdcall]<int, uint, int>)seedExport;
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        int Text(delegate* unmanaged[Stdcall]<char*, int, int> set, string text)
        {
            fixed (char* chars = text) return set(chars, text.Length);
        }

        var cell = (double*)NativeMemory.Alloc(sizeof(double));
        try
        {
            using var runtime = new V8Runtime();
            using var first = runtime.CreateScriptEngine();
            using var second = runtime.CreateScriptEngine();
            int secondNumber = 0;
            second.AddHostObject("number", new Action(() => secondNumber = number()));
            second.Execute("number();");
            first.AddHostObject("clock", new Func<double, double, double, bool, int>((start, origin, step, none) =>
            {
                *cell = start;
                return setClock(none ? null : cell, origin, step);
            }));
            first.AddHostObject("cell", new Func<double>(() => *cell));
            first.AddHostObject("zone", new Func<string, int>(name => Text(setZone, name)));
            first.AddHostObject("locale", new Func<string, int>(tag => Text(setLocale, tag)));
            first.AddHostObject("seed", new Func<int, uint, int>((context, seed) => seedRandom(context == 1 ? secondNumber : 0, seed)));
            string random = RandomCheck(first, second);
            return (string)first.Evaluate("""
                const r = [];
                // the clock: three reads from 1 by 0.5 (Date.now, new Date, Date), the cell read back, then a null clock
                clock(1, 1e12, 0.5, false);
                r.push(['clock', Date.now(), new Date().getTime(), typeof Date(), cell()].join(' '));
                clock(0, 5e11, 0, true);
                r[0] += ' ' + Date.now();
                // a page zone
                const noon = new Date(Date.UTC(2024, 0, 15, 12));
                const utcHours = d => d.getUTCHours();
                for (let i = 0; i < 200000; i++) utcHours(noon);
                const set = zone('America/New_York');
                r.push(['zone', set, noon.getHours(), noon.getTimezoneOffset(), new Date(noon.getTime()).getHours(), noon.toString(),
                    new Date(2024, 6, 1).getTime(), new Intl.DateTimeFormat().resolvedOptions().timeZone, noon.getUTCHours(),
                    utcHours(noon)].join(' '));
                // back to UTC, and a zone that is none
                r.push(['utc', zone(''), noon.getHours(), noon.getTimezoneOffset(), noon.toString(),
                    new Intl.DateTimeFormat().resolvedOptions().timeZone, zone('Mars/Base')].join(' '));
                // a default locale, a locale ICU lacks (refused since patches/v8/0014, the locale kept), a tag that is
                // none, en-US again
                const january = new Date(Date.UTC(2024, 0, 15));
                r.push(['locale', locale('de-DE'), (1234.5).toLocaleString(), new Intl.NumberFormat().resolvedOptions().locale,
                    (1234.5).toLocaleString(undefined, { minimumFractionDigits: 2 }), (1234.5).toLocaleString(undefined, { minimumFractionDigits: 2 }),
                    january.toLocaleDateString(undefined, { month: 'long' }), locale('xx'), new Intl.NumberFormat().resolvedOptions().locale,
                    locale('not a tag!'), locale(''), (1234.5).toLocaleString()].join(' '));
                r.join(':')
                """) + ":" + random;
        }
        finally
        {
            NativeMemory.Free(cell);
        }
    }

    // Math.random against the .NET twin: the first context seeded 42 by its own call, then 7; the second context
    // unseeded (seed 0), then seeded 99 from the first's host call by its number.
    static string RandomCheck(V8ScriptEngine first, V8ScriptEngine second)
    {
        string Draws(V8ScriptEngine engine) => (string)engine.Evaluate("[Math.random(), Math.random(), Math.random()].join(',')");
        string Twin(uint seed)
        {
            var twin = new Twin(seed);
            return string.Join(",", Enumerable.Range(0, 3).Select(_ => twin.NextDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
        }
        // (JavaScript's and .NET's shortest round-trip forms of a double agree)
        string Same(string a, string b) => a == b ? "same" : a + " vs " + b;
        var unseeded = Same(Draws(second), Twin(0));
        first.Execute("seed(0, 42)");
        var forty = Same(Draws(first), Twin(42));
        first.Execute("seed(0, 7)");
        var seven = Same(Draws(first), Twin(7));
        first.Execute("seed(1, 99)");
        var other = Same(Draws(second), Twin(99));
        return "random " + unseeded + " " + forty + " " + seven + " " + other;
    }

    // SSRS2's generator (Bindings/Window/SeededRandom in the engine's repository)
    sealed class Twin
    {
        uint _s0, _s1, _s2, _s3;
        public Twin(uint seed)
        {
            _s0 = seed != 0 ? seed : 0x9E3779B9;
            _s1 = 0x243F6A88 ^ _s0;
            _s2 = 0xB7E15162;
            _s3 = 0x6A09E667 ^ unchecked(seed * 31u);
            for (int i = 0; i < 16; i++) Next32();
        }
        uint Next32()
        {
            uint t = _s0 ^ (_s0 << 11);
            _s0 = _s1; _s1 = _s2; _s2 = _s3;
            _s3 = _s3 ^ (_s3 >> 19) ^ t ^ (t >> 8);
            return _s3;
        }
        public double NextDouble()
        {
            double high = Next32();
            double low = Next32() >> 11;
            return (high * 2097152.0 + low) / 9007199254740992.0;
        }
    }
}

// A check's child process that does not end clean: its exit code and the last lines of its error stream (V8's last
// words, and the progress lines of the isolate lifetimes child) on this process's error stream. The children's streams
// are read whole and were dropped: ssrs2.33's build lost its three win-x86 children with nothing but 0x4000001F.
static class Children
{
    public static void Report(string check, int index, int code, Task<string> errors)
    {
        if (code == 0) return;
        string text;
        try { text = errors.Wait(10_000) ? errors.Result : "(its error stream did not end)"; }
        catch (Exception e) { text = $"(its error stream: {e.GetType().Name})"; }
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Console.Error.WriteLine($"{check}: child {index + 1} ended with {code} (0x{code:X8}); the last lines of its error stream:\n{(lines.Length == 0 ? "(it wrote nothing)" : string.Join("\n", lines.Skip(Math.Max(0, lines.Length - 40))))}");
    }

    /// <summary>This process's memory, threads and handles, for a progress line (never a reason to fail).</summary>
    public static string Memory()
    {
        try
        {
            using var self = Process.GetCurrentProcess();
            return $"private {self.PrivateMemorySize64 >> 20} MB, virtual {self.VirtualMemorySize64 >> 20} MB, working set {self.WorkingSet64 >> 20} MB, {self.Threads.Count} threads, {self.HandleCount} handles";
        }
        catch (Exception e) { return e.GetType().Name; }
    }
}

// patches/clearscript/0050, 0052, 0053 and 0054: the tasks V8 posts to an isolate while it is made or torn down. V8 posts
// from wherever it is, under its own locks: its WebAssembly code collection (WasmEngine::TriggerGC) posts a task to
// every isolate it knows, from inside an isolate's initialization until its disposal, while it holds the process's
// WasmEngine mutex, and that task takes the mutex again. ClearScript's platform ran the task at once on the posting
// thread when the isolate was gone or being torn down (0050), could tear the isolate down on the posting thread itself,
// its temporary reference being the last (0053), let a thread-pool thread run the task inside an isolate V8 was still
// initializing (0052), and let a temporary reference destroy a new isolate before its creator held it (0054): a
// process deadlocked (every isolate then waits for the WasmEngine mutex) or crashed in V8's deserializer.
// With V8's --stress-wasm-code-gc (a code collection whenever wasm code may have died), eight threads each making a
// runtime, compiling and running a small module in it and disposing it. The flags are read once a process
// (SSRS2_V8_FLAGS, 0002), so each trial is a child process of this program running this check alone for 20 s (the
// variable below set; an empty folder given, so that the child copies no library over the one this process has
// loaded); a child in which no runtime finishes for 30 s is deadlocked and ends itself with code 3. Three trials, each
// child's exit code; 0: it ran clean. Not run under emulation (SSRS2_SMOKE_EMULATED=1, set by the workflow's QEMU job,
// which is kept to what QEMU's user mode has run reliably).
static class IsolateLifetimes
{
    public const string Expected = "children 0,0,0";
    const string ChildVariable = "SSRS2_SMOKE_ISOLATE_LIFETIMES_CHILD";
    // (what each of the child's runtimes runs: the wasm module below when unset, "js" a loop of plain JavaScript,
    // "none" nothing; and SSRS2_SMOKE_ISOLATE_THREADS, the child's threads, 8 when unset: for a try's variants)
    const string ScriptVariable = "SSRS2_SMOKE_ISOLATE_SCRIPT";
    // (SSRS2_SMOKE_ISOLATE_SECONDS: how long each child runs, this check's three and the two of "runtimes side by
    // side", 20 s by default; the release's test jobs ask for 100 on the platforms that are not emulated: eight
    // minutes of it on each)
    static readonly int Seconds = int.TryParse(Environment.GetEnvironmentVariable("SSRS2_SMOKE_ISOLATE_SECONDS"), out var s) && s > 0 ? s : 20;
    // (export add(i32, i32) -> i32; instantiated twelve times and called until it is optimized, so that code dies)
    const string Script = "const b = new Uint8Array([0,97,115,109,1,0,0,0,1,7,1,96,2,127,127,1,127,3,2,1,0,7,7,1,3,97,100,100,0,0,10,9,1,7,0,32,0,32,1,106,11]);"
        + "let t = 0; for (let k = 0; k < 12; k++) { const i = new WebAssembly.Instance(new WebAssembly.Module(b)); for (let j = 0; j < 4000; j++) t = i.exports.add(t, 1); } t";

    /// <summary>Whether this process is one trial's child: the program then runs this check alone.</summary>
    public static bool IsChild => Environment.GetEnvironmentVariable(ChildVariable) == "1";

    public static string Check() => Run("isolate lifetimes", 3, "--stress-wasm-code-gc", null) ?? Expected;

    /// <summary>The children's exit codes: so many children one after the other, each this check's child under the
    /// given V8 flags and running the given script (null: the wasm module), null when the check is not run (under
    /// emulation).</summary>
    public static string? Run(string check, int children, string? flags, string? script)
    {
        if (Environment.GetEnvironmentVariable("SSRS2_SMOKE_EMULATED") == "1") return null;
        var empty = Directory.CreateTempSubdirectory("isolate-lifetimes-");
        try
        {
            var codes = new List<int>();
            for (int i = 0; i < children; i++)
            {
                var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
                start.ArgumentList.Add(typeof(IsolateLifetimes).Assembly.Location);
                start.ArgumentList.Add(empty.FullName);
                start.ArgumentList.Add(nameof(IsolateLifetimes));
                start.Environment[ChildVariable] = "1";
                if (flags != null) start.Environment["SSRS2_V8_FLAGS"] = flags;
                if (script != null) start.Environment[ScriptVariable] = script;
                using var child = Process.Start(start)!;
                var output = child.StandardOutput.ReadToEndAsync();
                var errors = child.StandardError.ReadToEndAsync();
                if (!child.WaitForExit((Seconds + 100) * 1000)) { child.Kill(true); codes.Add(-1); Children.Report(check, i, -1, errors); continue; }
                output.Wait(); errors.Wait();
                codes.Add(child.ExitCode);
                Children.Report(check, i, child.ExitCode, errors);
            }
            return "children " + string.Join(",", codes);
        }
        finally { empty.Delete(true); }
    }

    /// <summary>One trial, as the child's exit code: 0 clean, 2 nothing ran, 3 no runtime finished for 30 s.</summary>
    public static int Child()
    {
        long done = 0;
        var until = DateTime.UtcNow.AddSeconds(Seconds);
        int count = int.TryParse(Environment.GetEnvironmentVariable("SSRS2_SMOKE_ISOLATE_THREADS"), out var n) && n > 0 ? n : 8;
        string script = Environment.GetEnvironmentVariable(ScriptVariable) switch
        {
            "js" => "let t = 0; for (let k = 0; k < 12; k++) { const f = new Function('a', 'b', 'return a + b'); for (let j = 0; j < 4000; j++) t = f(t, 1); } t",
            "none" => "",
            _ => Script,
        };
        Console.Error.WriteLine($"{count} threads, script: {(script.Length == 0 ? "none" : script == Script ? "wasm" : "js")}");
        var threads = Enumerable.Range(0, count).Select(_ => new Thread(() =>
        {
            while (DateTime.UtcNow < until)
            {
                using (var engine = new V8ScriptEngine()) { if (script.Length != 0) engine.Evaluate(script); }
                Interlocked.Increment(ref done);
            }
        }) { IsBackground = true }).ToList();
        threads.ForEach(t => t.Start());
        long seen = -1; var still = DateTime.UtcNow; var started = DateTime.UtcNow; int ticks = 0;
        while (threads.Any(t => t.IsAlive))
        {
            Thread.Sleep(500);
            long now = Interlocked.Read(ref done);
            // (every 5 s on the error stream, where V8 writes its last words too: the parent shows a child's last
            // lines when it does not end clean)
            if (++ticks % 10 == 0) Console.Error.WriteLine($"{(DateTime.UtcNow - started).TotalSeconds:F0} s: {now} runtimes, {Children.Memory()}");
            if (now != seen) { seen = now; still = DateTime.UtcNow; }
            // (its threads cannot be freed: the process ends here)
            else if (DateTime.UtcNow - still > TimeSpan.FromSeconds(30)) Environment.Exit(3);
        }
        return Interlocked.Read(ref done) > 0 ? 0 : 2;
    }
}

// patches/v8/0009: a 32-bit Windows process whose threads made runtimes side by side died at a runtime's start ("Fatal
// JavaScript out of memory: GC during deserialization", exit code 0x4000001F) with its address space nearly empty,
// every release's win-x86 library up to ssrs2.32. An isolate allocates the first page of its C++ heap while it is
// initialized (its default microtask queue), with no address hint; V8's aligned allocation on Windows frees a padded
// region and allocates again inside it; two isolates starting together ask for the same lowest free region, and after
// three lost races that heap asks for a garbage collection, fatal then. No script is needed and none is run here,
// which brings the runtimes' starts several times closer together than the isolate lifetimes check's: eight threads
// each making a runtime and disposing it, in two child processes one after the other (that check's child, told to run
// no script, for as long: 20 s, 100 in the release's test jobs). Two children's exit codes; 0: it ran clean. Not run
// under emulation, as that check is not.
static class RuntimesSideBySide
{
    public const string Expected = "children 0,0";

    public static string Check() => IsolateLifetimes.Run("runtimes side by side", 2, null, "none") ?? Expected;
}

// patches/clearscript/0055: a worker task goes to the host's thread pool whoever posts it, except from a thread the
// host has never called through. The snapshot creator's worker tasks (0027) run on threads of this library's own:
// those have no method table to call the host with, and a job's worker posts the job's next workers from there when
// the job's work has grown while it ran (v8::platform::DefaultJobState::DidRunTask: the marking of a full collection
// over a large heap). The first form of 0055 asked the host for its pool from that thread too: a null table read, the process
// dead (SIGSEGV at 0x198 on arm64) while it made its snapshot blob. A blob is made once a process, so each trial is a
// child process of this program that makes the blob alone (the variable below set; an empty folder given, so that the
// child copies no library over the one this process has loaded; V8's --gc-global for the process, SSRS2_V8_FLAGS, 0002),
// with a script that makes its isolate run dozens of full collections over 100,000 live objects. Three trials, each
// child's exit code; 0: the blob was made (2: it was not).
static unsafe class CreatorWorkers
{
    public const string Expected = "children 0,0,0";
    const string ChildVariable = "SSRS2_SMOKE_CREATOR_WORKERS_CHILD";
    // (16,000 chains of nine WeakMap entries, each entry's value the next entry's key: the full collections V8 runs
    // before it writes the blob reach them level by level, with marking workers started again at each level while
    // thousands of entries wait: a worker that ends then finds work left and posts the job's next worker)
    const string Script = "globalThis.wm = new WeakMap(); globalThis.roots = [];"
        + " for (let c = 0; c < 16000; c++) { let k = { c }; roots.push(k); for (let d = 0; d < 9; d++) { const next = { d }; wm.set(k, next); k = next; } }";

    /// <summary>Whether this process is one trial's child: the program then runs this check alone.</summary>
    public static bool IsChild => Environment.GetEnvironmentVariable(ChildVariable) == "1";

    public static string Check()
    {
        var empty = Directory.CreateTempSubdirectory("creator-workers-");
        try
        {
            var codes = new List<int>();
            for (int i = 0; i < 3; i++)
            {
                var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
                start.ArgumentList.Add(typeof(CreatorWorkers).Assembly.Location);
                start.ArgumentList.Add(empty.FullName);
                start.ArgumentList.Add(nameof(CreatorWorkers));
                start.Environment[ChildVariable] = "1";
                using var child = Process.Start(start)!;
                var output = child.StandardOutput.ReadToEndAsync();
                var errors = child.StandardError.ReadToEndAsync();
                if (!child.WaitForExit(300_000)) { child.Kill(true); codes.Add(-1); Children.Report("creator workers", i, -1, errors); continue; }
                output.Wait(); errors.Wait();
                codes.Add(child.ExitCode);
                Children.Report("creator workers", i, child.ExitCode, errors);
            }
            return "children " + string.Join(",", codes);
        }
        finally { empty.Delete(true); }
    }

    /// <summary>One trial, as the child's exit code: 0 the blob was made, 2 it was not.</summary>
    public static int Child(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_MakeSnapshot", out var makeExport) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_MakeSnapshot@20", out makeExport)) return 2;
        var make = (delegate* unmanaged[Stdcall]<char*, int, char*, int, byte*, int>)makeExport;
        // (V8 started by a runtime made and disposed, as a host starts it)
        using (new V8Runtime("before")) { }
        int size;
        fixed (char* n = "creator.js") fixed (char* c = Script) size = make(n, 10, c, Script.Length, null);
        return size > 0 ? 0 : 2;
    }
}

// patches/clearscript-managed/0002: no internal global. ClearScript's init script left `EngineInternal` on every context's
// global object, where every script saw it; its object is now held by the managed engine. Each context of a runtime
// (three) answers the three probes as a browser does; the native library's uses of the object still work after the
// global is gone (it reads the object once, when the engine starts): a generator object and an async one handed to the
// host, a host list iterated, a host object in JSON.stringify, a module's top-level await, a promise made a task, and
// ExecuteCommand; and a function the host calls through the object finds no caller and no function in its stack's call
// sites but its own.
static class NoInternalGlobals
{
    public const string Expected = "undefined false undefined 0|undefined false undefined 0|undefined false undefined 0|Iterator False Iterator True|1,2,3|{\"point\":{\"X\":1,\"Y\":2}}|42|5|42 x number|null function,undefined";

    public static string Check()
    {
        var parts = new List<string>();
        using var runtime = new V8Runtime();
        for (int i = 0; i < 3; i++)
        {
            using var engine = runtime.CreateScriptEngine(V8ScriptEngineFlags.EnableStringifyEnhancements | V8ScriptEngineFlags.EnableTaskPromiseConversion);
            parts.Add(Convert.ToString(engine.Evaluate("[typeof EngineInternal, 'EngineInternal' in globalThis, String(Object.getOwnPropertyDescriptor(globalThis, 'EngineInternal')), Object.getOwnPropertyNames(globalThis).filter(n => /engine/i.test(n)).length].join(' ')")) ?? "null");
        }
        using (var engine = runtime.CreateScriptEngine(V8ScriptEngineFlags.EnableStringifyEnhancements | V8ScriptEngineFlags.EnableTaskPromiseConversion | V8ScriptEngineFlags.EnableDynamicModuleImports))
        {
            var generator = (SSRS2.ClearScript.JavaScript.IJavaScriptObject)engine.Evaluate("(function* () { yield 1; })()");
            var asyncGenerator = (SSRS2.ClearScript.JavaScript.IJavaScriptObject)engine.Evaluate("(async function* () { yield 1; })()");
            parts.Add($"{generator.Kind} {generator.Flags.HasFlag(SSRS2.ClearScript.JavaScript.JavaScriptObjectFlags.Async)} {asyncGenerator.Kind} {asyncGenerator.Flags.HasFlag(SSRS2.ClearScript.JavaScript.JavaScriptObjectFlags.Async)}");
            engine.AddHostObject("list", new List<int> { 1, 2, 3 });
            parts.Add(Convert.ToString(engine.Evaluate("[...list].join()")) ?? "null");
            engine.AddHostObject("point", new Point { X = 1, Y = 2 });
            parts.Add(Convert.ToString(engine.Evaluate("JSON.stringify({ point })")) ?? "null");
            var module = engine.Evaluate(new SSRS2.ClearScript.DocumentInfo("m.js") { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard }, "await Promise.resolve(); import.meta.setResult(42);");
            parts.Add(module is Task<object> task ? Convert.ToString(task.Result) ?? "null" : "module: " + module);
            parts.Add(Convert.ToString(((Task<object>)engine.Evaluate("Promise.resolve(5)")).Result)!);
            parts.Add(engine.ExecuteCommand("var command = 6 * 7; command") + " " + engine.ExecuteCommand("({ toString() { return 'x'; } })") + " " + engine.Evaluate("typeof command"));
            engine.Execute("var holder = { f: function f() { Error.prepareStackTrace = (e, s) => s.map(c => typeof c.getFunction()).join(); const t = new Error().stack; delete Error.prepareStackTrace; return String(f.caller) + ' ' + t; } };");
            var f = (ScriptObject)((ScriptObject)engine.Global.GetProperty("holder")).GetProperty("f");
            parts.Add(Convert.ToString(f.Invoke(false)) ?? "null");
        }
        return string.Join("|", parts);
    }

    public class Point
    {
        public int X { get; set; }
        public int Y { get; set; }
    }
}

// patches/clearscript/0056: Ssrs2_SetClockCells(cells, origin) gives Date three cells: cells[1] NaN is a virtual clock
// (each read moves cells[0] on by cells[2], as 0048's Ssrs2_SetClock), else real time (a read gives
// max(cells[0], cells[1] + Ssrs2_MonotonicMs()), leaves it in cells[0] and raises cells[1] to match: never back, never
// standing still). Ssrs2_ReadClock reads the cells as Date does, for the host's own reads. Checked: a virtual clock's
// reads by Date.now, new Date, Date and the host; a real clock that moves with time waited for; a clock set ahead that
// goes on from there, never back; the time base growing; a null cell set or read, and a set with no isolate entered
// (from outside any script: 0). (2026-12-08: the engine's real-clock pages need Date to follow the wall clock between
// the host's reads, which a cell moved only by the host could not.)
static unsafe class ClockCells
{
    public const string Expected = "virtual 1 1005 1010 string 1015 1020 1025:real 1 true true true:ahead 1000000 true true:base true:refused 0 0 0";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_SetClockCells", 12, out var setExport) || !Export("Ssrs2_ReadClock", 4, out var readExport)
            || !Export("Ssrs2_MonotonicMs", 0, out var monotonicExport)) return "export missing";
        var set = (delegate* unmanaged[Stdcall]<double*, double, int>)setExport;
        var read = (delegate* unmanaged[Stdcall]<double*, double>)readExport;
        var monotonic = (delegate* unmanaged[Stdcall]<double>)monotonicExport;

        var cells = (double*)NativeMemory.Alloc(3 * sizeof(double));
        try
        {
            using var engine = new V8ScriptEngine();
            engine.AddHostObject("virtualClock", new Func<int>(() =>
            {
                cells[0] = 1000; cells[1] = double.NaN; cells[2] = 5;
                return set(cells, 1e12);
            }));
            engine.AddHostObject("realClock", new Func<double, int>(at =>
            {
                cells[0] = 0; cells[1] = at - monotonic(); cells[2] = 0;
                return set(cells, 1e12);
            }));
            engine.AddHostObject("cell", new Func<int, double>(i => cells[i]));
            engine.AddHostObject("ahead", new Action<double>(at => cells[0] = at));
            engine.AddHostObject("read", new Func<double>(() => read(cells)));
            engine.AddHostObject("wait", new Action<int>(Thread.Sleep));
            engine.AddHostObject("monotonic", new Func<double>(() => monotonic()));
            engine.AddHostObject("nulls", new Func<string>(() => set(null, 0) + " " + read(null)));
            var answer = (string)engine.Evaluate("""
                const r = [], at = () => Date.now() - 1e12;
                // virtual: Date.now, new Date and Date each move the clock on by 5, the host's read too
                r.push(['virtual', virtualClock(), at(), new Date().getTime() - 1e12, typeof Date(), cell(0), read(), at()].join(' '));
                // real: from 2000, then 50 ms later
                const set = realClock(2000), a = at(); wait(50); const b = at();
                r.push(['real', set, a >= 2000 && a < 2500, b - a >= 45 && b - a < 5000, cell(0) >= b].join(' '));
                // ahead: a clock set ahead reads from there, and goes on from there with time
                ahead(1e6); const c = at(); wait(30); const d = at();
                r.push(['ahead', c, d - c >= 25 && d - c < 5000, read() - 1e6 >= d - 1e6].join(' '));
                const m = monotonic(); wait(5);
                r.push(['base', monotonic() - m >= 4].join(' '));
                r.push(['refused', nulls()].join(' '));
                r.join(':')
                """);
            // (outside any script: no isolate entered on this thread)
            return answer + " " + set(cells, 0);
        }
        finally
        {
            NativeMemory.Free(cells);
        }
    }
}

// patches/clearscript/0057: Ssrs2_QueryObjects(context, prototype, into) leaves under handle `into` an array of the live
// objects of a context whose prototype chain holds the object under handle `prototype`, as DevTools' Runtime.queryObjects
// answers them, and answers their count. Checked with toy values: three instances of a class, one of its subclass and
// the subclass's prototype, whose chain holds the class's too, as Chrome counts it (5), the subclass's own (1), the
// same after one instance is dropped (garbage is collected first, and the handle answered into is emptied before,
// though it held the former answer: 4), an object whose chain goes through a Proxy (the Proxy ends it: not found, and
// no trap runs), the second context's instances asked from the first by its number (2, none of the first's), and the
// refusals (-1): `into` 0, a handle that holds a number, a number that names no context, and a call from outside any
// script. (2026-12-08: Puppeteer's page.queryObjects and its handle-release tests count objects so.)
static unsafe class QueryObjects
{
    public const string Expected = "5 true 1 4 true 0 0:2 2:-1 -1 -1 -1";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ContextNumber", 0, out var numberExport) || !Export("Ssrs2_InstallHandles", 8, out var handlesExport)
            || !Export("Ssrs2_QueryObjects", 12, out var queryExport)) return "export missing";
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        var query = (delegate* unmanaged[Stdcall]<int, int, int, int>)queryExport;

        using var runtime = new V8Runtime();
        using var first = runtime.CreateScriptEngine();
        using var second = runtime.CreateScriptEngine();
        int secondNumber = 0;
        Func<bool> install = () =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8) return handles(holder, table) == 1;
        };
        first.AddHostObject("install", install);
        second.AddHostObject("install", install);
        second.AddHostObject("number", new Action(() => secondNumber = number()));
        first.AddHostObject("query", new Func<int, int, int>((prototype, into) => query(0, prototype, into)));
        first.AddHostObject("ofSecond", new Func<int>(() => query(secondNumber, 3, 8)));
        first.AddHostObject("refused", new Func<string>(() => string.Join(" ", query(0, 3, 0), query(0, 6, 8), query(int.MaxValue, 3, 8))));
        second.Execute("install(); number(); class Toy {} globalThis.kept = [new Toy, new Toy]; __toy.handles[3] = Toy.prototype;");
        var results = new List<string>();
        results.Add((string)first.Evaluate("""
            install();
            const h = __toy.handles;
            class Toy {} class Sub extends Toy {}
            globalThis.kept = [new Toy, new Toy, new Toy, new Sub];
            h[3] = Toy.prototype; h[4] = Sub.prototype; h[6] = 5;
            const all = query(3, 8), isToy = h[8].every(o => o instanceof Toy), subs = query(4, 9);
            // (the first answer, under 8, holds the instance dropped: the query empties 8 before its collection)
            kept.shift();
            const left = query(3, 8), stillToy = h[8].every(o => o instanceof Toy);
            // a chain through a Proxy: the Proxy ends it (its map's prototype is null), and its handler runs no trap
            let traps = 0;
            const count = new Proxy({}, { get(t, name) { return (...args) => { traps++; return Reflect[name](...args); }; } });
            globalThis.through = Object.create(new Proxy(Toy.prototype, count));
            const withProxy = query(3, 10) - left;
            [all, isToy, subs, left, stillToy, withProxy, traps].join(' ')
            """));
        results.Add(first.Evaluate("ofSecond()") + " " + second.Evaluate("String(__toy.handles[8].length)"));
        results.Add(first.Evaluate("refused()") + " " + query(0, 3, 8));
        return string.Join(":", results);
    }
}

// patches/clearscript/0058: a Symbol thrown and not caught gives the exception its descriptive string as its message
// ("Symbol(s)", "Symbol()", as String(symbol) gives it), where it was "Unknown error; an unrecognized value was thrown
// and not caught", and the Symbol itself is kept at index 2 of the context's handle table (0030), where the host takes
// the very value from. Checked: a script throwing Symbol('s'), Symbol() and a module throwing Symbol('m'), each message
// and the symbol at index 2 (the same symbol); a thrown text and a thrown undefined, whose messages are as before and
// which leave index 2 as it was. (2026-12-08: a page's error event and DevTools' Runtime.exceptionThrown tell a thrown
// Symbol, which the host could not read.)
static unsafe class ThrownSymbols
{
    public const string Expected = "Symbol(s) true:Symbol() true:Symbol(m) true:x kept:undefined kept";

    public static string Check()
    {
        var library = Directory.GetFiles(AppContext.BaseDirectory, "SSRS2.ClearScriptV8.*").First();
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallHandles", out var handlesExport)
            && !NativeLibrary.TryGetExport(handle, "_Ssrs2_InstallHandles@8", out handlesExport)) return "export missing";
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;

        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8) return handles(holder, table) == 1;
        }));
        engine.Execute("install(); globalThis.h = __toy.handles;");
        string Thrown(Action run, string check)
        {
            engine.Execute("h[2] = 'kept';");
            try
            {
                run();
                return "not thrown";
            }
            catch (ScriptEngineException e)
            {
                return e.Message + " " + engine.Evaluate(check);
            }
        }
        var results = new List<string>
        {
            Thrown(() => engine.Execute("globalThis.s = Symbol('s'); throw s;"), "String(h[2] === s)"),
            Thrown(() => engine.Execute("globalThis.e = Symbol(); throw e;"), "String(h[2] === e)"),
            Thrown(() => engine.Execute(new DocumentInfo { Category = ModuleCategory.Standard }, "globalThis.m = Symbol('m'); throw m;"),
                "String(h[2] === m)"),
            Thrown(() => engine.Execute("throw 'x';"), "h[2]"),
            Thrown(() => engine.Execute("throw undefined;"), "h[2]"),
        };
        return string.Join(":", results);
    }
}

// patches/clearscript/0059: Ssrs2_AddGlobalMembers(context, object) makes the object under a handle of a context's table
// one of the context's global members, as AddHostObject with HostItemFlags.GlobalMembers makes a host object one, but a
// script object and without a global property for it. Checked with toy values: a plain object's own name and index read
// through the global (bare and as properties, in and enumerated), no global property named for it; an interceptor
// object's (0023, indexed) indices answered by its handler, its last one past them absent, listed with the global's
// keys; a strict script's assignment to an undeclared name still a ReferenceError; the other context untouched; and the
// refusals (-1): a handle that holds a number, a number that names no context, and a call from outside any script.
// (2026-12-08: a window's indices answered by the global itself, which an object on its prototype chain cannot do
// without the receiver V8 gives no interceptor; Puppeteer's page.evaluate "use strict" test.)
// Its get-only members, Ssrs2_AddGlobalGetter(context, object) (2026-12-08, the same day): an object whose names the
// global's named getter alone reads. Checked: a name a non-masking interceptor object on the global's prototype chain
// answers too, read by a function 3,000 times (V8 ended a cached load at the global's own interceptor: undefined from
// the tenth call), found by `in` through that object only, no own property of the global (hasOwnProperty, descriptor,
// keys), a store defining it on the global; and the refusal (-1) of a handle that holds a number.
static unsafe class GlobalMembers
{
    public const string Expected = "1 plain 7 true true 2:1 w0 w1 undefined true false 0,1 true:placed 1 3000 true false,undefined,false,true mine true -1:undefined false:-1 -1 -1";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_InstallHandles", 8, out var handlesExport) || !Export("Ssrs2_InstallInterceptors", 8, out var interceptorsExport)
            || !Export("Ssrs2_AddGlobalMembers", 8, out var addExport) || !Export("Ssrs2_AddGlobalGetter", 8, out var getterExport)) return "export missing";
        var getter = (delegate* unmanaged[Stdcall]<int, int, int>)getterExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        var interceptors = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)interceptorsExport;
        var add = (delegate* unmanaged[Stdcall]<int, int, int>)addExport;

        using var runtime = new V8Runtime();
        using var first = runtime.CreateScriptEngine();
        using var second = runtime.CreateScriptEngine();
        Func<bool> install = () =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8, factory = "factory\0"u8)
                return handles(holder, table) == 1 && interceptors(holder, factory) == 1;
        };
        first.AddHostObject("install", install);
        second.AddHostObject("install", install);
        first.AddHostObject("add", new Func<int, int>(h => add(0, h)));
        first.AddHostObject("getter", new Func<int, int>(h => getter(0, h)));
        first.AddHostObject("refused", new Func<string>(() => string.Join(" ", add(0, 6), add(int.MaxValue, 3))));
        var results = new List<string>();
        results.Add((string)first.Evaluate("""
            install();
            const h = __toy.handles;
            h[3] = { tool: 'plain', 7: 7 }; h[6] = 5;
            const before = Object.getOwnPropertyNames(globalThis).length;
            const added = add(3);
            // (its own name and index through the global; no property of the global named for the object; listed)
            [added, tool, globalThis[7], 'tool' in globalThis, Object.keys(globalThis).includes('tool'),
              Object.getOwnPropertyNames(globalThis).length - before].join(' ')
            """));
        results.Add((string)first.Evaluate("""
            const windows = __toy.factory({
              get(o, i) { return i < 2 ? 'w' + i : undefined; },
              has(o, i) { return i < 2 ? 1 : undefined; },
              ownKeys(o, indexed) { return indexed ? [0, 1] : []; },
            }, 1)(null);
            __toy.handles[4] = windows;
            const second = add(4);
            const strict = (function () { 'use strict'; try { undeclared = 1; return false; } catch (e) { return e instanceof ReferenceError; } })();
            [second, globalThis[0], globalThis[1], String(globalThis[2]), 1 in globalThis, 2 in globalThis,
              Object.keys(globalThis).filter(k => k === '0' || k === '1').join(','), strict].join(' ')
            """));
        results.Add((string)first.Evaluate("""
            const chain = __toy.factory({ get(o, k) { return k === 'named' || k === 'deep' ? k + '!' : undefined; }, has(o, k) { return k === 'named' || k === 'deep' ? 2 : undefined; } }, 2 | 8)(Object.prototype);
            let placed = 'placed';
            try { Object.setPrototypeOf(globalThis, chain); } catch (e) { placed = e.constructor.name; }
            const names = __toy.factory({ get(o, k) { return k === 'named' ? 'got' : undefined; } }, 2)(null);
            __toy.handles[5] = names;
            const third = getter(5);
            const read = () => named, deep = () => typeof deep2 === 'undefined' ? globalThis.deep : 0;
            let n = 0; for (let i = 0; i < 3000 && read() === 'got'; i++) n++;
            let m = 0; for (let i = 0; i < 3000 && deep() === 'deep!'; i++) m++;
            const own = [globalThis.hasOwnProperty('named'), String(Object.getOwnPropertyDescriptor(globalThis, 'named')), Object.keys(globalThis).includes('named'), 'named' in globalThis].join(',');
            named = 'mine';
            // (m: a name the chain's interceptor alone answers stops short of 3,000, V8's own limit the getter is for)
            [placed, third, n, m < 3000, own, read(), globalThis.hasOwnProperty('named'), getter(6)].join(' ')
            """));
        results.Add((string)second.Evaluate("install(); [String(globalThis[0]), 'tool' in globalThis].join(' ')"));
        results.Add(first.Evaluate("refused()") + " " + add(0, 3));
        return string.Join(":", results);
    }
}

// patches/clearscript-managed/0003: V8Settings.DebugAgentOneClient (process-wide, false by default) makes a debug agent
// stop listening as its first client connects: its port is closed for the agent's life, after that client leaves too.
// Checked on 127.0.0.1: the agent answers /json/list before any client; with the setting, a TCP connect once its
// WebSocket client is connected (and has its first answer) is refused, and refused again after the client has closed;
// without it (ClearScript's own way), the port still accepts a connection while a client is connected. Every wait is
// bounded (5 s). (2026-12-08: a debugged page's port must not take a second local client when the first leaves. The
// agent answers the handshake before it takes the client: a second connection made in that moment is accepted, and its
// own handshake refused while the first client is connected.)
static class DebugAgentOneClient
{
    public const string Expected = "one: listening true, connected true, refused true, after leaving true:stock: accepts true";

    public static string Check()
    {
        try
        {
            V8Settings.DebugAgentOneClient = true;
            var one = Trial(oneClient: true);
            V8Settings.DebugAgentOneClient = false;
            var stock = Trial(oneClient: false);
            return "one: " + one + ":stock: " + stock;
        }
        finally
        {
            V8Settings.DebugAgentOneClient = false;
        }
    }

    static string Trial(bool oneClient)
    {
        var free = new TcpListener(IPAddress.Loopback, 0);
        free.Start();
        var port = ((IPEndPoint)free.LocalEndpoint).Port;
        free.Stop();
        using var engine = new V8ScriptEngine("smoke", V8ScriptEngineFlags.EnableDebugging, port);
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var list = http.GetStringAsync($"http://127.0.0.1:{port}/json/list").GetAwaiter().GetResult();
        var address = Regex.Match(list, "\"webSocketDebuggerUrl\": \"(ws://[^\"]+)\"").Groups[1].Value
            .Replace("ws://localhost:", "ws://127.0.0.1:");
        using var client = new ClientWebSocket();
        using var connectBy = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        client.ConnectAsync(new Uri(address), connectBy.Token).GetAwaiter().GetResult();
        // (the handshake's answer comes before the agent takes the client and stops listening: an answer to a message
        // says it has taken it)
        var connected = client.State == WebSocketState.Open && Answered(client);
        if (!oneClient) return "accepts " + B(Accepts(port));
        var refused = !Accepts(port);
        using var closeBy = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        client.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", closeBy.Token).GetAwaiter().GetResult();
        Thread.Sleep(100);
        var refusedAfter = !Accepts(port);
        return $"listening {B(list.Contains("webSocketDebuggerUrl"))}, connected {B(connected)}, refused {B(refused)}, after leaving {B(refusedAfter)}";
    }

    static string B(bool value) => value ? "true" : "false";

    static bool Answered(ClientWebSocket client)
    {
        using var by = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var message = "{\"id\":1,\"method\":\"Runtime.evaluate\",\"params\":{\"expression\":\"6 * 7\"}}"u8.ToArray();
        client.SendAsync(message, WebSocketMessageType.Text, true, by.Token).GetAwaiter().GetResult();
        var buffer = new byte[4096];
        var answer = new StringBuilder();
        while (!answer.ToString().Contains("\"id\":1"))
        {
            var received = client.ReceiveAsync(buffer, by.Token).GetAwaiter().GetResult();
            if (received.MessageType == WebSocketMessageType.Close) return false;
            answer.Append(Encoding.UTF8.GetString(buffer, 0, received.Count));
        }
        return answer.ToString().Contains("42");
    }

    static bool Accepts(int port)
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            return socket.ConnectAsync(IPAddress.Loopback, port).Wait(TimeSpan.FromSeconds(5));
        }
        catch (AggregateException e) when (e.InnerException is SocketException)
        {
            return false;
        }
    }
}

static unsafe class InternalProperties
{
    public const string Expected = "1|PromiseState,fulfilled,PromiseResult,5|PromiseState,pending|PromiseState,rejected,PromiseResult,e|TargetFunction,true|FunctionLocation,4,13|Entries,2,EntriesAreKeyValue,true|Entries,2,EntriesAreKeyValue,false|";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_InstallInternalProperties", out var export)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)export;
        using var engine = new V8ScriptEngine();
        engine.AddHostObject("install", new Func<int>(() =>
        {
            fixed (byte* holder = "ssrs2\0"u8, name = "internals\0"u8) return install(holder, name);
        }));
        var installed = Convert.ToInt32(engine.Evaluate("install()"));
        return installed + "|" + engine.Evaluate("""
            (() => {
              const show = a => a.map(v => typeof v === 'function' ? true : Array.isArray(v) ? (v.length === 3 ? v.slice(1).join(',') : v.length) : v).join(',');
              const rejected = Promise.reject('e'); rejected.catch(() => {});
              const f = function (a) { return a; };
              const g = (() => 1);
              const k = {}, w = new WeakMap([[k, 1]]);
              const it = new Set([1, 2]).values();
              return [Promise.resolve(5), new Promise(() => {}), rejected, f.bind(null), g, w, it, {}].map(v => show(ssrs2.internals(v))).join('|');
            })()
            """);
    }
}

static class RejectedSymbols
{
    public const string Expected = "4:[object Symbol]:s|4:[object Symbol]:h,1:undefined|0:[object Symbol]:o|0:7";

    public static string Check()
    {
        using var engine = new V8ScriptEngine();
        var seen = new List<string>();
        engine.PromiseRejectionCallback = (kind, promise, value) =>
        {
            string text = value is ScriptObject o ? (string)engine.Global.InvokeMethod("describe", o) : value?.ToString() ?? "undefined";
            seen.Add((int)kind + ":" + text);
        };
        engine.Execute("globalThis.describe = o => Object.prototype.toString.call(o) + ':' + o.description;");
        string Run(string code) { seen.Clear(); engine.Execute(code); return string.Join(",", seen); }
        return string.Join("|", Run("Promise.reject(Symbol('s'))"),
            Run("const p = Promise.reject(Symbol('h')); p.catch(() => {})"),
            Run("Promise.reject(Object(Symbol('o')))"),
            Run("Promise.reject(7)"));
    }
}

static class EmbedderFrames
{
    public const string Expected = "0:1";

    public static string Check()
    {
        using var engine = new V8ScriptEngine();
        // (a host delegate the script calls, which runs script again: its stack's frames between the two)
        engine.AddHostObject("callBack", new Func<object>(() => engine.Evaluate("new Error().stack")));
        var stack = (string)engine.Evaluate("(function outer() { return callBack(); })()");
        return stack.Split('\n').Count(l => l.Contains("HostDelegate") || l.Contains("HostObject")) + ":" + stack.Split('\n').Count(l => l.Contains("at outer"));
    }
}

// patches/clearscript/0063: where a call into script (Ssrs2_Call) that threw threw, Ssrs2_LastThrownPlace: V8's message's
// script, line and column, then its frames once Ssrs2_CaptureUncaughtStackTraces turned the isolate's capture on. Checked:
// a number thrown at a known place (script "toy.js", line 3, column 19 0-based), its frames (the throwing function, the
// one calling it and the script under the host's call), a call that does not throw leaving the place as it was, and the place without frames when capture is off.
static unsafe class ThrownPlaces
{
    public const string Expected = "1:toy.js\t3\t19\n    at inner (toy.js:3:20)\n    at outer (toy.js:4:27)\n    at toy.js:5:1|1:toy.js\t3\t19\n    at inner (toy.js:3:20)\n    at outer (toy.js:4:27)\n    at toy.js:5:1|1:toy.js\t3\t19";

    [StructLayout(LayoutKind.Sequential)]
    struct Value { public int Kind; public int Length; public double Number; public nint Data; }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_InstallHandles", 8, out var installExport) || !Export("Ssrs2_Call", 20, out var callExport)
            || !Export("Ssrs2_LastThrownPlace", 8, out var placeExport) || !Export("Ssrs2_CaptureUncaughtStackTraces", 4, out var captureExport)) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)installExport;
        var call = (delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int>)callExport;
        var place = (delegate* unmanaged[Stdcall]<char**, int*, int>)placeExport;
        var capture = (delegate* unmanaged[Stdcall]<int, int>)captureExport;
        string Place() { char* text; int length; int found = place(&text, &length); return found + ":" + new string(text, 0, length); }
        using var engine = new V8ScriptEngine();
        var results = new List<string>();
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            var h = System.Text.Encoding.UTF8.GetBytes("__toy\0"); var n = System.Text.Encoding.UTF8.GetBytes("handles\0");
            fixed (byte* hp = h, np = n) return install(hp, np) == 1;
        }));
        engine.AddHostObject("run", new Action(() =>
        {
            Value answer;
            capture(10);
            call(3, 0, null, 0, &answer);
            results.Add(Place());
            call(4, 0, null, 0, &answer);
            results.Add(Place());
            capture(0);
            call(3, 0, null, 0, &answer);
            results.Add(Place());
        }));
        engine.Execute(new DocumentInfo("toy.js"), "install(); const h = __toy.handles;\n" +
            "h[4] = () => 1;\n" +
            "function inner() { throw 7; }\n" +
            "h[3] = function outer() { inner(); };\n" +
            "run();");
        return string.Join("|", results);
    }
}

// patches/v8/0011, patches/clearscript/0060 and patches/v8/0012 (2026-12-10): a script read from the
// isolate's snapshot (the embedder's, its context data uninitialized) is not listed by the inspector's Debugger.enable,
// nor in Profiler.takePreciseCoverage's answer, while a script compiled in the context is; and the blob is made with its
// script's hash computed (0011/0060: no client sees it once 0012 leaves the script out; its effect is the enable's time,
// not checked here). The blob is made once a process: the trial runs in a child process of this program, which does that
// trial alone. Checked with a toy blob script "toy.js" defining a function, a script "page.js" calling it, and an
// inspector client on 127.0.0.1 (bounded waits, 5 s).
static unsafe class EmbeddedScripts
{
    public const string Expected = "listed page.js:True toy.js:False|coverage page.js:True toy.js:False";
    const string ChildVariable = "SSRS2_SMOKE_EMBEDDED_SCRIPTS_CHILD";

    public static bool IsChild => Environment.GetEnvironmentVariable(ChildVariable) == "1";

    public static string Check(string library)
    {
        if (IsChild) return Trial(library);
        // (the child's library is this one, beside the program: its folder argument an empty one, nothing copied)
        var empty = Directory.CreateTempSubdirectory("embedded-");
        try
        {
            var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add(typeof(EmbeddedScripts).Assembly.Location);
            start.ArgumentList.Add(empty.FullName);
            start.Environment[ChildVariable] = "1";
            using var child = Process.Start(start)!;
            var output = child.StandardOutput.ReadToEndAsync();
            var errors = child.StandardError.ReadToEndAsync();
            if (!child.WaitForExit(120_000)) { child.Kill(); return "child timed out"; }
            var line = output.Result.Split('\n').FirstOrDefault(l => l.StartsWith("embedded scripts: ", StringComparison.Ordinal));
            return line is null ? "child said nothing: " + errors.Result : line["embedded scripts: ".Length..].Trim();
        }
        finally { empty.Delete(true); }
    }

    static string Trial(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_MakeSnapshot", out var makeExport) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_MakeSnapshot@20", out makeExport)) return "export missing";
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_SnapshotContext", out var contextExport) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_SnapshotContext@4", out contextExport)) return "export missing";
        var make = (delegate* unmanaged[Stdcall]<char*, int, char*, int, byte*, int>)makeExport;
        var context = (delegate* unmanaged[Stdcall]<int, int>)contextExport;
        using (new V8Runtime("before")) { }
        const string code = "globalThis.twice = function twice(x) { return x * 2; };";
        int size;
        fixed (char* n = "toy.js") fixed (char* c = code) size = make(n, 6, c, code.Length, null);
        if (size <= 0) return "no blob";
        var free = new TcpListener(IPAddress.Loopback, 0);
        free.Start();
        int port = ((IPEndPoint)free.LocalEndpoint).Port;
        free.Stop();
        using var runtime = new V8Runtime("after", V8RuntimeFlags.EnableDebugging, port);
        context(1);
        using var engine = runtime.CreateScriptEngine();
        context(0);
        engine.Execute(new DocumentInfo("page.js"), "function page() { return twice(21); } page();");
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var list = http.GetStringAsync($"http://127.0.0.1:{port}/json/list").GetAwaiter().GetResult();
        var address = Regex.Match(list, "\"webSocketDebuggerUrl\": \"(ws://[^\"]+)\"").Groups[1].Value.Replace("ws://localhost:", "ws://127.0.0.1:");
        using var client = new ClientWebSocket();
        using (var by = new CancellationTokenSource(TimeSpan.FromSeconds(5))) client.ConnectAsync(new Uri(address), by.Token).GetAwaiter().GetResult();
        string Ask(int id, string method, string parameters)
        {
            using var by = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            client.SendAsync(Encoding.UTF8.GetBytes($"{{\"id\":{id},\"method\":\"{method}\",\"params\":{parameters}}}"), WebSocketMessageType.Text, true, by.Token).GetAwaiter().GetResult();
            var all = new StringBuilder();
            var buffer = new byte[65536];
            while (!all.ToString().Contains($"\"id\":{id},"))
            {
                var got = client.ReceiveAsync(buffer, by.Token).GetAwaiter().GetResult();
                if (got.MessageType == WebSocketMessageType.Close) break;
                all.Append(Encoding.UTF8.GetString(buffer, 0, got.Count));
            }
            return all.ToString();
        }
        var enabled = Ask(1, "Debugger.enable", "{}");
        Ask(2, "Profiler.enable", "{}");
        Ask(3, "Profiler.startPreciseCoverage", "{\"callCount\":true,\"detailed\":false}");
        // (both scripts' functions run after coverage started: the page's counted, the blob's left out)
        engine.Execute(new DocumentInfo("later.js"), "page() + twice(2);");
        var coverage = Ask(4, "Profiler.takePreciseCoverage", "{}");
        string Has(string text, string url) => (text.Contains("\"url\":\"" + url + "\"") ? "True" : "False");
        return $"listed page.js:{Has(enabled, "page.js")} toy.js:{Has(enabled, "toy.js")}|coverage page.js:{Has(coverage, "page.js")} toy.js:{Has(coverage, "toy.js")}";
    }
}

// patches/clearscript/0064: Ssrs2_SetScriptOffsets(line, column), the origin's offsets of the scripts this thread
// compiles: an Error made on a script's first line is at the offsets' line and column plus its own, one on its second
// line at the offsets' line plus one and its own column; offsets back to 0 compile at 1:1 again; a negative one refused.
static unsafe class ScriptOffsets
{
    public const string Expected = "doc.js:5:11|two.js:6:1|plain.js:1:1|-1";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_SetScriptOffsets", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_SetScriptOffsets@8", out export)) return "export missing";
        var set = (delegate* unmanaged[Stdcall]<int, int, int>)export;
        using var engine = new V8ScriptEngine();
        // (V8's stack line "    at <name>:<line>:<column>": the line and column read)
        static string At(object stack) => System.Text.RegularExpressions.Regex.Match((string)stack, @"at ([a-z]+\.js)[^:\n]*:(\d+:\d+)") is { Success: true } m ? m.Groups[1].Value + ":" + m.Groups[2].Value : "none in " + stack;
        set(4, 10);
        string first, second;
        try
        {
            first = At(engine.Evaluate(new DocumentInfo("doc.js"), "new Error('x').stack"));
            second = At(engine.Evaluate(new DocumentInfo("two.js"), "0;\nnew Error('y').stack"));
        }
        finally { set(0, 0); }
        var plain = At(engine.Evaluate(new DocumentInfo("plain.js"), "new Error('z').stack"));
        return first + "|" + second + "|" + plain + "|" + set(-1, 0);
    }
}

// patches/clearscript-managed/0004: a disposed engine's context goes with V8's collections alone. A runtime keeps one
// engine; three more are made and disposed; after V8's whole collections, with no .NET collection in between (a no-GC
// region), its heap snapshot holds as many native contexts as before them (the runtime's own and the kept engine's).
// Without the patch each disposed engine's context stayed until .NET finalized the init step's result. Not run under
// emulation (SSRS2_SMOKE_EMULATED=1): QEMU's user mode stopped here on an assertion of its own, five runs of six.
static class DisposedContexts
{
    public const string Expected = "before 2, after 2";

    public static string Check()
    {
        if (Environment.GetEnvironmentVariable("SSRS2_SMOKE_EMULATED") == "1") return Expected;
        using var runtime = new V8Runtime("disposed");
        using var kept = runtime.CreateScriptEngine();
        int Count()
        {
            for (int k = 0; k < 3; k++) runtime.CollectGarbage(true);
            using var stream = new MemoryStream(16 << 20);
            runtime.WriteHeapSnapshot(stream);
            var text = Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
            return NativeContexts(text);
        }
        int before = Count();
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        if (!StartNoGc()) return "no no-GC region";
        bool none;
        try
        {
            for (int i = 0; i < 3; i++) runtime.CreateScriptEngine().Dispose();
            for (int k = 0; k < 3; k++) runtime.CollectGarbage(true);
        }
        finally { none = System.Runtime.GCSettings.LatencyMode == System.Runtime.GCLatencyMode.NoGCRegion; if (none) GC.EndNoGCRegion(); }
        if (!none) return "a .NET collection came";
        // (the snapshot's own allocations may collect .NET's heap: V8's collections and its snapshot's are done by then)
        int after = CountAfterCollected(runtime);
        return $"before {before}, after {after}";
    }

    // (a region .NET takes no collection in: the largest of these sizes the process allows; a 32-bit process refuses the
    // larger ones with ArgumentOutOfRangeException, its segments being smaller: win-x86 and linux-arm, 2026-12-11)
    static bool StartNoGc()
    {
        foreach (var megabytes in new[] { 64, 16, 8, 4 })
        {
            try { if (GC.TryStartNoGCRegion((long)megabytes << 20)) return true; }
            catch (ArgumentOutOfRangeException) { }
        }
        return false;
    }

    // (the snapshot of a heap already collected: its first step, V8's own collection, runs before any of its output)
    static int CountAfterCollected(V8Runtime runtime)
    {
        using var stream = new MemoryStream(16 << 20);
        runtime.WriteHeapSnapshot(stream);
        return NativeContexts(Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length));
    }

    // (the nodes named "system / NativeContext": the strings table's index of that name, then the nodes' name field)
    static int NativeContexts(string snapshot)
    {
        using var document = System.Text.Json.JsonDocument.Parse(snapshot);
        var root = document.RootElement;
        var fields = root.GetProperty("snapshot").GetProperty("meta").GetProperty("node_fields").EnumerateArray().Select(f => f.GetString()).ToList();
        int width = fields.Count, nameField = fields.IndexOf("name");
        var strings = root.GetProperty("strings").EnumerateArray().Select(s => s.GetString()).ToList();
        int name = strings.IndexOf("system / NativeContext");
        if (name < 0) return 0;
        int count = 0, i = 0;
        foreach (var value in root.GetProperty("nodes").EnumerateArray()) { if (i % width == nameField && value.GetInt32() == name) count++; i++; }
        return count;
    }
}

// patches/clearscript/0065: Ssrs2_InstallLazyGlobals(holder, name), from inside a host call, makes
// globalThis[holder][name] = lazyGlobals(target, names, installer), which makes each name a lazy data property of the
// target (V8's Object::SetLazyDataProperty, as Chrome makes a window's interface objects): writable, configurable, not
// enumerable, its value installer(name)'s answer at its first read. Checked with toy installers: the count made, the
// names listed in order without calling the installer, a descriptor read calling it once and answering a data
// descriptor, later reads (a bare name in a function read 3,000 times) never calling it again, a store before any read
// replacing it uncalled, a throwing installer's exception thrown at each read and the name left lazy, the installer
// called with no receiver, an installer that defines or deletes the name itself answering for it with the attributes it
// defined (V8 requires the accessor still there when the getter returns; a define reads the property first, so the
// installer is asked again inside it), and the refusal (-1) of arguments of other types.
// While the snapshot's script runs, the global's ssrs2LazyGlobals is the same function: the lazy properties it makes are
// the blob's, answered in a context read from the blob by the installer kept there, and the function is gone there.
// (2026-12-14: a context's interface objects made at their first read, 2.49 MB of V8 heap a context otherwise.)
static unsafe class LazyGlobals
{
    public const string Expected = "3 A,B,C 0 true,false,true,made A 1 made A 1 made B:3000:2 5:2:true,false,true 3 thrown T:thrown T:4:true made D,made E,true -1 other:made X";
    public const string ExpectedSnapshot = "blob:true 0 made P:made P:1 undefined";

    static (nint handle, Func<string, int, nint> export) Load(string library)
    {
        var handle = NativeLibrary.Load(library);
        return (handle, (name, bytes) => NativeLibrary.TryGetExport(handle, name, out var e) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out e) ? e : 0);
    }

    public static string Check(string library)
    {
        var (_, export) = Load(library);
        var installExport = export("Ssrs2_InstallLazyGlobals", 8);
        if (installExport == 0) return "export missing";
        var install = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)installExport;
        using var runtime = new V8Runtime();
        using var first = runtime.CreateScriptEngine();
                Func<bool> give = () => { fixed (byte* h = "__toy\0"u8, n = "lazy\0"u8) return install(h, n) == 1; };
        first.AddHostObject("give", give);
        var result = (string)first.Evaluate("""
            give();
            const lazy = __toy.lazy;
            let calls = 0;
            const made = lazy(globalThis, ['A', 'B', 'C'], name => { calls++; return 'made ' + name; });
            const names = Object.getOwnPropertyNames(globalThis).slice(-3).join(',');
            const listed = calls;
            const d = Object.getOwnPropertyDescriptor(globalThis, 'A');
            const described = [d.writable, d.enumerable, d.configurable, d.value].join(',') + ' ' + calls;
            const again = A + ' ' + calls;
            function readB() { return B; }
            let n = 0; for (let i = 0; i < 3000; i++) if (readB() === 'made B') n++;
            const loop = readB() + ':' + n + ':' + calls;
            C = 5;
            const c = Object.getOwnPropertyDescriptor(globalThis, 'C');
            const stored = C + ':' + calls + ':' + [c.writable, c.enumerable, c.configurable].join(',');
            let tries = 0;
            lazy(globalThis, ['T'], name => { tries++; throw new Error('thrown ' + name); });
            const caught = [];
            for (let i = 0; i < 2; i++) try { T; caught.push('none'); } catch (e) { caught.push(e.message); }
            const thrown = caught.join(':') + ':' + (calls + tries) + ':' + Object.hasOwn(globalThis, 'T');
            // (a define reads the property first: the installer is asked again inside, and answers what it has so far)
            let inside = false;
            lazy(globalThis, ['D', 'E'], name => {
              if (inside) return 'inner';
              inside = true;
              if (name === 'D') Object.defineProperty(globalThis, name, { value: 'own', writable: true, enumerable: true, configurable: true }); else delete globalThis[name];
              inside = false;
              return 'made ' + name;
            });
            const self = D + ',' + E + ',' + Object.getOwnPropertyDescriptor(globalThis, 'D').enumerable;
            [made, names, listed, described, again, loop, stored, made, thrown, self, lazy(1, 2, 3)].join(' ')
            """);
        // (the installer called with no receiver and the name, in its own context)
        var other = "other:" + first.Evaluate("lazy(globalThis, ['X'], function (name) { 'use strict'; return this === undefined ? 'made ' + name : 'receiver'; }); X");
        return result + " " + other;
    }

    // (made in a process with no blob yet: the blob is one a process)
    public static string CheckSnapshot(string library)
    {
        var (_, export) = Load(library);
        var makeExport = export("Ssrs2_MakeSnapshot", 20);
        var contextExport = export("Ssrs2_SnapshotContext", 4);
        if (makeExport == 0 || contextExport == 0) return "export missing";
        var make = (delegate* unmanaged[Stdcall]<char*, int, char*, int, byte*, int>)makeExport;
        var context = (delegate* unmanaged[Stdcall]<int, int>)contextExport;
        using (new V8Runtime("before")) { }
        const string name = "lazy.js";
        const string code = """
            globalThis.count = 0;
            globalThis.madeLazy = ssrs2LazyGlobals(globalThis, ['P'], name => { count++; return 'made ' + name; });
            """;
        int size;
        fixed (char* n = name) fixed (char* c = code) size = make(n, name.Length, c, code.Length, null);
        if (size <= 0) return "no blob";
        using var runtime = new V8Runtime("after");
        context(1);
        using var engine = runtime.CreateScriptEngine();
        context(0);
        return "blob:" + engine.Evaluate("madeLazy === 1") .ToString()!.ToLowerInvariant() + " " + engine.Evaluate("count") + " "
            + engine.Evaluate("P + ':' + Object.getOwnPropertyDescriptor(globalThis, 'P').value + ':' + count") + " " + engine.Evaluate("typeof ssrs2LazyGlobals");
    }
}

// patches/clearscript/0066: Ssrs2_ClearKeptObjects(), from inside a host call, lets go of the objects a script's WeakRefs
// keep until the end of its task (ECMAScript's ClearKeptObjects, which V8 does at a microtask checkpoint): a WeakRef's
// target, made and dereferenced in the script, survives a collection made from a host call of the same script, and is
// collected by one made after the export (1); outside an isolate the export answers 0.
static unsafe class KeptObjectsCleared
{
    public const string Expected = "object object undefined 1 0";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_ClearKeptObjects", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_ClearKeptObjects@0", out export)) return "export missing";
        var clear = (delegate* unmanaged[Stdcall]<int>)export;
        int outside = clear();
        using var engine = new V8ScriptEngine();
        int cleared = -1;
        engine.AddHostObject("collect", new Action(() => engine.CollectGarbage(true)));
        engine.AddHostObject("clear", new Action(() => cleared = clear()));
        var answer = (string)engine.Evaluate(
            "(() => { let target = { big: new Array(1000).fill(1) }; const ref = new WeakRef(target); target = null;"
            + " const first = typeof ref.deref(); collect(); const kept = typeof ref.deref(); clear(); collect();"
            + " return first + ' ' + kept + ' ' + typeof ref.deref(); })()");
        return $"{answer} {cleared} {outside}";
    }
}

// patches/clearscript/0067: Ssrs2_SetImportLoadLater(context, on): with the host's import scheduler (0036), an import()
// call loads nothing; the scheduler is given U+0001, the referrer's resource name, U+0001 and the specifier, and the
// runner it takes loads the module through the loader when called, then links and evaluates it. Checked with toy
// modules: an import taken (nothing loaded when the importing script ends; loaded, evaluated and resolved once its runner
// is called from a host call), one the scheduler answers 2 for (loaded at the call, as without the setting), one whose
// loader fails (taken; its runner rejects the import with the loader's error); a number that names no context (0); the
// setting off again (loaded at the call, the scheduler given the resource name alone).
static unsafe class ImportsLoadedLater
{
    public const string Expected = "true|now.js 2 ^main.js^later.js~import(),^main.js^now.js~import(),now.js,^main.js^missing.js~import()|before after now.js now resolved"
        + "|now.js,later.js,missing.js before after now.js now resolved later.js resolved rejected|true now.js,later.js,missing.js,plain.js taken 5";

    [StructLayout(LayoutKind.Sequential)]
    struct Value { public int Kind; public int Length; public double Number; public nint Data; }
    const int Number = 2, Handle = 8;

    static readonly List<string> s_loaded = new(), s_names = new();
    static readonly List<int> s_taken = new();
    static delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int> s_call;

    sealed class Loader : DocumentLoader
    {
        public override Document LoadDocument(DocumentSettings settings, DocumentInfo? sourceInfo, string specifier, DocumentCategory category, DocumentContextCallback contextCallback)
        {
            if (specifier.EndsWith("\0import()", StringComparison.Ordinal)) specifier = specifier[..^"\0import()".Length];
            var name = specifier.TrimStart('.', '/');
            s_loaded.Add(name);
            if (name.StartsWith("missing", StringComparison.Ordinal)) throw new FileNotFoundException("no such module: " + name);
            return new StringDocument(new DocumentInfo(new Uri("file:///" + name)) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
                $"globalThis.order.push('{name}');");
        }

        public override Task<Document> LoadDocumentAsync(DocumentSettings settings, DocumentInfo? sourceInfo, string specifier, DocumentCategory category, DocumentContextCallback contextCallback) =>
            Task.FromResult(LoadDocument(settings, sourceInfo, specifier, category, contextCallback));
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    static int Scheduler(int context, int continuation, char* name, int nameLength)
    {
        var text = name == null ? "" : new string(name, 0, nameLength);
        // (each part's last segment, a U+0001 written ^ and ClearScript's import() mark ~: a resource name's form differs
        // from one platform to another)
        s_names.Add(string.Join("^", text.Replace("\0", "~").Split('\u0001').Select(part => part[(part.LastIndexOf('/') + 1)..])));
        if (text.Contains("now.js", StringComparison.Ordinal)) return 2;
        Value answer, given = new Value { Kind = Handle, Number = continuation };
        if (s_call(3, 0, &given, 1, &answer) != 1 || answer.Kind != Number) return 0;
        s_taken.Add((int)answer.Number);
        return 1;
    }

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, int bytes, out nint export) =>
            NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@" + bytes, out export);
        if (!Export("Ssrs2_ContextNumber", 0, out var numberExport) || !Export("Ssrs2_InstallHandles", 8, out var handlesExport)
            || !Export("Ssrs2_Call", 20, out var callExport) || !Export("Ssrs2_SetImportHostScheduler", 8, out var setExport)
            || !Export("Ssrs2_SetImportLoadLater", 8, out var laterExport)) return "export missing";
        var number = (delegate* unmanaged[Stdcall]<int>)numberExport;
        var handles = (delegate* unmanaged[Stdcall]<byte*, byte*, int>)handlesExport;
        s_call = (delegate* unmanaged[Stdcall]<int, int, Value*, int, Value*, int>)callExport;
        var set = (delegate* unmanaged[Stdcall]<int, delegate* unmanaged[Cdecl]<int, int, char*, int, int>, int>)setExport;
        var later = (delegate* unmanaged[Stdcall]<int, int, int>)laterExport;

        using var runtime = new V8Runtime();
        using var engine = runtime.CreateScriptEngine(V8ScriptEngineFlags.EnableDynamicModuleImports);
        engine.DocumentSettings.Loader = new Loader();
        engine.DocumentSettings.AccessFlags = DocumentAccessFlags.EnableAllLoading;
        int own = 0;
        engine.AddHostObject("install", new Func<bool>(() =>
        {
            fixed (byte* holder = "__toy\0"u8, table = "handles\0"u8)
            {
                if (handles(holder, table) != 1) return false;
            }
            own = number();
            return own > 0 && set(0, &Scheduler) == own && later(0, 1) == own && later(int.MaxValue, 1) == 0;
        }));
        engine.AddHostObject("runAll", new Action(() =>
        {
            Value answer;
            foreach (var taken in s_taken) s_call(taken, 0, null, 0, &answer);
        }));
        engine.AddHostObject("off", new Func<bool>(() => later(0, 0) == own));

        var results = new List<string>();
        results.Add(((bool)engine.Evaluate("globalThis.next = 20; const made = install(); __toy.handles[3] = run => { __toy.handles[next] = run; return next++; }; made")).ToString().ToLowerInvariant());
        engine.Execute(new DocumentInfo(new Uri("file:///main.js")) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
            "globalThis.order = ['before']; import('./later.js').then(() => order.push('resolved')); import('./now.js').then(() => order.push('now resolved'));"
            + " import('./missing.js').catch(e => { globalThis.caught = String(e.message).includes('missing') ? 'rejected' : 'other: ' + e.message; }); order.push('after');");
        engine.Execute("0");
        results.Add($"{string.Join(",", s_loaded)} {s_taken.Count} {string.Join(",", s_names)}");
        results.Add((string)engine.Evaluate("order.join(' ')"));
        engine.Execute("runAll()");
        engine.Execute("0");
        results.Add($"{string.Join(",", s_loaded)} {engine.Evaluate("order.join(' ')")} {engine.Evaluate("String(globalThis.caught)")}");
        var wasOff = (bool)engine.Evaluate("off()");
        engine.Execute(new DocumentInfo(new Uri("file:///main2.js")) { Category = SSRS2.ClearScript.JavaScript.ModuleCategory.Standard },
            "globalThis.order = []; import('./plain.js');");
        engine.Execute("0");
        results.Add($"{wasOff.ToString().ToLowerInvariant()} {string.Join(",", s_loaded)} {engine.Evaluate("order.join(' ') || 'taken'")} {s_names.Count}");
        return string.Join("|", results);
    }
}

// (patches/clearscript/0065's blob check in a child process of this program: a process makes one snapshot blob, and
// this one's is 0027's check's)
static class LazyGlobalsBlob
{
    const string ChildVariable = "SSRS2_SMOKE_LAZY_BLOB_CHILD";

    public static bool IsChild => Environment.GetEnvironmentVariable(ChildVariable) == "1";

    public static string Check()
    {
        var empty = Directory.CreateTempSubdirectory("lazy-blob-");
        try
        {
            var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add(typeof(LazyGlobalsBlob).Assembly.Location);
            start.ArgumentList.Add(empty.FullName);
            start.Environment[ChildVariable] = "1";
            using var child = Process.Start(start)!;
            var output = child.StandardOutput.ReadToEndAsync();
            var errors = child.StandardError.ReadToEndAsync();
            if (!child.WaitForExit(120_000)) { child.Kill(); return "child timed out"; }
            var line = output.Result.Split('\n').FirstOrDefault(l => l.StartsWith("lazy blob: ", StringComparison.Ordinal));
            return line is null ? "child said nothing: " + errors.Result : line["lazy blob: ".Length..].Trim();
        }
        finally { empty.Delete(true); }
    }
}

// patches/v8/0014: a page's default locale (0008's Ssrs2_SetDefaultLocale) is replaced in one step. V8's own reset emptied
// it first, and a LocalIsolate a background thread made in that window (a concurrent compile: Sparkplug's batches,
// Maglev, TurboFan) computed ICU's process default and wrote it over the value being set: the isolate stayed en-US though
// the set answered 1 (14 documents in 80,000 in the engine's own loop). Four runtimes on four threads, each switching its
// default locale between de-DE and fr-FR while new functions get hot enough for the background compilers, read the
// locale Intl resolves after each set for 10 s: the sets, all answered 1 (true), and the reads that found another locale
// (the released ssrs2.38 library: 16 in 100,954 sets in a minute here, about 3 in 10 s).
static unsafe class DefaultLocales
{
    public const string Expected = "true 0";

    public static string Check(string library)
    {
        var handle = NativeLibrary.Load(library);
        if (!NativeLibrary.TryGetExport(handle, "Ssrs2_SetDefaultLocale", out var export) && !NativeLibrary.TryGetExport(handle, "_Ssrs2_SetDefaultLocale@8", out export)) return "export missing";
        var setLocale = (delegate* unmanaged[Stdcall]<char*, int, int>)export;
        long sets = 0, refused = 0, wrong = 0;
        // (SSRS2_SMOKE_LOCALE_SECONDS: a longer run, by hand)
        var stop = DateTime.UtcNow.AddSeconds(int.TryParse(Environment.GetEnvironmentVariable("SSRS2_SMOKE_LOCALE_SECONDS"), out var seconds) ? seconds : 10);
        var threads = Enumerable.Range(0, 4).Select(t => new Thread(() =>
        {
            using var engine = new V8ScriptEngine();
            engine.AddHostObject("locale", new Func<string, int>(tag =>
            {
                fixed (char* chars = tag) return setLocale(chars, tag.Length);
            }));
            for (int round = 0; DateTime.UtcNow < stop; round++)
            {
                var answer = (string)engine.Evaluate($$"""
                    (() => {
                      const tag = {{round}} % 2 ? 'fr-FR' : 'de-DE';
                      const set = locale(tag);
                      const read = new Intl.NumberFormat().resolvedOptions().locale;
                      const f = new Function('n', 'let s = 0; for (let i = 0; i < n; i++) s += (i * {{round + t * 7919}}) % 13; return s;');
                      let total = 0;
                      for (let i = 0; i < 300; i++) total += f(40);
                      return set + ' ' + (read === tag ? 1 : 0) + ' ' + total;
                    })()
                    """);
                var parts = answer.Split(' ');
                Interlocked.Increment(ref sets);
                if (parts[0] != "1") Interlocked.Increment(ref refused);
                if (parts[1] != "1") Interlocked.Increment(ref wrong);
            }
        })).ToList();
        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());
        if (Environment.GetEnvironmentVariable("SSRS2_SMOKE_LOCALE_SECONDS") is not null) Console.Error.WriteLine($"default locales: {sets} sets, {refused} refused, {wrong} read another locale");
        return $"{(sets > 0 && refused == 0 ? "true" : $"sets {sets} refused {refused}")} {wrong}";
    }
}

// patches/clearscript/0068: WebAssembly's trap handler. Ssrs2_UseWasmTrapHandler, before the process's first isolate,
// has the library install it as V8 starts: a memory's out-of-bounds access faults in its guard region and V8 turns the
// fault into the trap (a RuntimeError) in place of a bounds check before each access; every other fault goes to the
// handler that was there before, the .NET runtime's (its null references). A child process of this program asks for it
// first (1), says whether it was installed (1 on 64-bit targets, 0 on 32-bit ones, which keep the bounds checks), then
// runs for 3 s four engines making out-of-bounds loads of a toy module (each a
// RuntimeError, the memory's sums right), two threads of managed null references (each a NullReferenceException) and a
// thread of collections: out-of-bounds loads caught, wrong answers, null references caught. Under emulation
// (SSRS2_SMOKE_EMULATED=1, the QEMU job) the run is left out: QEMU's user mode stopped on its own assertion there
// (thumb_tr_translate_insn) once managed null references were taken beside wasm. This process, whose isolates exist,
// is refused (0).
static unsafe class WasmTrapHandlers
{
    public static string Expected => Emulated ? $"0 | 1 {Installs} emulated" : $"0 | 1 {Installs} true 0 true";

    // (where the library installs it: 64-bit targets)
    static int Installs => Environment.Is64BitProcess ? 1 : 0;

    static bool Emulated => Environment.GetEnvironmentVariable("SSRS2_SMOKE_EMULATED") == "1";

    const string ChildVariable = "SSRS2_SMOKE_WASM_TRAP_CHILD";

    public static bool IsChild => Environment.GetEnvironmentVariable(ChildVariable) == "1";

    static bool Exports(string library, out delegate* unmanaged[Stdcall]<int> use, out delegate* unmanaged[Stdcall]<int> installed)
    {
        var handle = NativeLibrary.Load(library);
        bool Export(string name, out nint export) => NativeLibrary.TryGetExport(handle, name, out export) || NativeLibrary.TryGetExport(handle, "_" + name + "@0", out export);
        bool found = Export("Ssrs2_UseWasmTrapHandler", out var useExport) & Export("Ssrs2_WasmTrapHandlerInstalled", out var installedExport);
        use = (delegate* unmanaged[Stdcall]<int>)useExport;
        installed = (delegate* unmanaged[Stdcall]<int>)installedExport;
        return found;
    }

    public static string Check(string library)
    {
        if (!Exports(library, out var use, out _)) return "export missing";
        int late = use();
        var empty = Directory.CreateTempSubdirectory("wasm-trap-");
        try
        {
            var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add(typeof(WasmTrapHandlers).Assembly.Location);
            start.ArgumentList.Add(empty.FullName);
            start.Environment[ChildVariable] = "1";
            using var child = Process.Start(start)!;
            var output = child.StandardOutput.ReadToEndAsync();
            var errors = child.StandardError.ReadToEndAsync();
            if (!child.WaitForExit(120_000)) { child.Kill(true); return "child timed out"; }
            Children.Report("wasm trap handler", 0, child.ExitCode, errors);
            var line = output.Result.Split('\n').FirstOrDefault(l => l.StartsWith("wasm trap handler: ", StringComparison.Ordinal));
            return $"{late} | " + (line is null ? $"child ended with {child.ExitCode} and said nothing" : line["wasm trap handler: ".Length..].Trim());
        }
        finally { empty.Delete(true); }
    }

    const string Module = """
        const bytes = new Uint8Array([0x00,0x61,0x73,0x6d,0x01,0x00,0x00,0x00, 0x01,0x06,0x01,0x60,0x01,0x7f,0x01,0x7f, 0x03,0x03,0x02,0x00,0x00,
          0x05,0x03,0x01,0x00,0x01, 0x07,0x14,0x03,0x04,0x6c,0x6f,0x61,0x64,0x00,0x00,0x03,0x73,0x75,0x6d,0x00,0x01,0x03,0x6d,0x65,0x6d,0x02,0x00,
          0x0a,0x35,0x02, 0x07,0x00,0x20,0x00,0x28,0x02,0x00,0x0b,
          0x2b,0x01,0x02,0x7f,0x02,0x40,0x03,0x40,0x20,0x01,0x20,0x00,0x4f,0x0d,0x01,0x20,0x02,0x20,0x01,0x41,0xfc,0xff,0x03,0x71,0x28,0x02,0x00,0x6a,0x21,0x02,
          0x20,0x01,0x41,0x04,0x6a,0x21,0x01,0x0c,0x00,0x0b,0x0b,0x20,0x02,0x0b]);
        globalThis.w = new WebAssembly.Instance(new WebAssembly.Module(bytes)).exports;
        new Uint32Array(w.mem.buffer).fill(1);
        """;

    public static string Child(string library)
    {
        if (!Exports(library, out var use, out var installed)) return "export missing";
        int asked = use();
        if (Emulated)
        {
            using var started = new V8ScriptEngine();
            return $"{asked} {installed()} emulated";
        }
        long caught = 0, wrong = 0, nulls = 0;
        var stop = DateTime.UtcNow.AddSeconds(3);
        var threads = new List<Thread>();
        for (int t = 0; t < 4; t++)
            threads.Add(new Thread(() =>
            {
                using var engine = new V8ScriptEngine();
                engine.Execute(Module);
                while (DateTime.UtcNow < stop)
                {
                    var answer = (string)engine.Evaluate("(() => { let n = 0, bad = 0; for (let i = 0; i < 500; i++) { try { w.load(65536 + (i % 7) * 4096); bad++; } catch (e) { if (e instanceof WebAssembly.RuntimeError) n++; else bad++; } } return n + ',' + (bad + (w.sum(65536) === 16384 ? 0 : 1)); })()");
                    var parts = answer.Split(',');
                    Interlocked.Add(ref caught, long.Parse(parts[0]));
                    Interlocked.Add(ref wrong, long.Parse(parts[1]));
                }
            }));
        for (int t = 0; t < 2; t++)
            threads.Add(new Thread(() =>
            {
                string? text = null;
                while (DateTime.UtcNow < stop)
                    for (int i = 0; i < 1000; i++)
                        try { _ = text!.Length; } catch (NullReferenceException) { Interlocked.Increment(ref nulls); }
            }));
        threads.Add(new Thread(() => { while (DateTime.UtcNow < stop) { GC.Collect(); Thread.Sleep(20); } }));
        threads.ForEach(thread => thread.Start());
        threads.ForEach(thread => thread.Join());
        return $"{asked} {installed()} {(caught > 0 ? "true" : "false")} {wrong} {(nulls > 0 ? "true" : "false")}";
    }
}

// patches/v8/0015: V8ScriptEngine.Interrupt ends a running script once it is optimized too, whatever loops of its own
// the compiler adds to the script's (one fills the elements of new Array(constant)). Each script runs on a thread of its
// own, is interrupted once it has had time to be optimized, and must have ended soon after; one that has not keeps its
// thread, a background one, and its engine. Not run under emulation (SSRS2_SMOKE_EMULATED=1), too slow there for the
// scripts to be optimized in that time.
static class InterruptedScripts
{
    public const string Expected = "5 of 5";

    static readonly string[] Scripts =
    [
        "function h(x) { return 7 } while (true) h(new Array(4096))",
        "function h(x) { return 7 } while (true) h(new Array(4096).fill(0))",
        "let t = 0; while (true) { for (let j = 0; j < 200; j++) t += j }",
        "let t = 0; for (let i = 0; i < 3; i++) { while (true) t++ }",
        "let t = 0; while (t >= 0) { const m = [1, 2, 3].map(x => new Array(8)); t += m.length }",
    ];

    public static string Check()
    {
        if (Environment.GetEnvironmentVariable("SSRS2_SMOKE_EMULATED") == "1") return Expected;
        int ended = 0;
        foreach (var script in Scripts)
        {
            var engine = new V8ScriptEngine();
            bool interrupted = false;
            var run = new Thread(() =>
            {
                try { engine.Execute(script); }
                catch (ScriptInterruptedException) { interrupted = true; }
                catch (Exception e) { Console.Error.WriteLine($"interrupted scripts: {e.GetType().Name}: {e.Message}"); }
            }) { IsBackground = true };
            run.Start();
            Thread.Sleep(1000);
            engine.Interrupt();
            if (!run.Join(10000)) { Console.Error.WriteLine($"interrupted scripts: still running: {script}"); continue; }
            if (interrupted) ended++;
            engine.Dispose();
        }
        return $"{ended} of {Scripts.Length}";
    }
}
