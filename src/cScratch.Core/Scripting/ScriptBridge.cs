namespace cScratch.Core.Scripting;

/// <summary>JavaScript glue that installs require() and presents a ScriptExecution as the script state object.</summary>
internal static class ScriptBridge
{
    public const string DocumentName = "cScratch-bridge.js";

    /// <summary>Stateless ClearScript access context: scripts reach public members of internal host types but no private state.</summary>
    public static Type HostAccessContext { get; } = typeof(ScriptBridge);

    /// <summary>Evaluates to setup(loadModule), which installs require() and returns run(execution) reporting whether main exists.</summary>
    public const string Source = """
        (function (loadModule) {
            'use strict';
            // Captured before any script runs so scripts that shadow these built-ins cannot break the glue.
            const evaluateGlobally = eval;
            const toText = String;
            const createObject = Object.create;
            const defineProperties = Object.defineProperties;

            function textOrNull(value) {
                return value === undefined || value === null ? null : toText(value);
            }

            globalThis.require = function require(path) {
                if (path === undefined || path === null) {
                    return undefined;
                }

                const source = loadModule(toText(path));
                return source === null ? undefined : evaluateGlobally(source);
            };

            // Every host crossing copies the whole string, so reads are cached per execution while writes go straight through.
            function createState(host) {
                const isSelection = host.IsSelection;
                let cache = createObject(null);

                function read(name) {
                    if (!(name in cache)) {
                        cache[name] = host[name];
                    }

                    return cache[name];
                }

                function write(name, value) {
                    const text = textOrNull(value);
                    if (name in cache && cache[name] === text) {
                        return;
                    }

                    host[name] = text;
                    cache = createObject(null);
                    cache[name] = text;
                }

                function textProperty(name) {
                    return { get: () => read(name), set: value => write(name, value) };
                }

                return defineProperties({}, {
                    isSelection: { get: () => isSelection },
                    text: textProperty('Text'),
                    fullText: textProperty('FullText'),
                    selection: textProperty('Selection'),
                    insert: {
                        value: function insert(value) {
                            host.Insert(textOrNull(value));
                            cache = createObject(null);
                        }
                    },
                    postInfo: {
                        value: function postInfo(message) {
                            host.PostInfo(textOrNull(message));
                        }
                    },
                    postError: {
                        value: function postError(message) {
                            host.PostError(textOrNull(message));
                        }
                    }
                });
            }

            return function run(host) {
                if (typeof main !== 'function') {
                    return false;
                }

                main(createState(host));
                return true;
            };
        })
        """;
}
