namespace mcp_overlord.Startup
{
    /// <summary>
    /// Result of parsing the process arguments.
    /// </summary>
    public sealed class CommandLineParseResult
    {
        /// <summary>True when the user asked for help. The process should print <see cref="Usage"/> and exit.</summary>
        public bool Help { get; init; }

        /// <summary>True when the process should start an elevated instance and exit if that start succeeds.</summary>
        public bool Elevate { get; init; }

        /// <summary>True when the process should publish the Start menu jump list and exit.</summary>
        public bool RegisterShell { get; init; }

        /// <summary>True when MCP uses standard input and output instead of the HTTP listener.</summary>
        public bool Stdio { get; init; }

        /// <summary>Absolute configuration path from <c>--config</c> or a positional path, when present.</summary>
        public string? ConfigPath { get; init; }

        /// <summary>Argument error. A stdio error exits. Any other error opens the window and leaves the listener stopped.</summary>
        public string? Error { get; init; }

        /// <summary>Usage text.</summary>
        public string Usage { get; init; } = CommandLineParser.UsageText;
    }

    /// <summary>
    /// Parses a positional configuration path, <c>--config</c>, <c>--stdio</c>, <c>--elevate</c>, <c>--register-shell</c>, <c>--help</c>, and <c>-h</c>.
    /// A second path, or any other argument, is an error.
    /// </summary>
    public static class CommandLineParser
    {
        /// <summary>Argument that starts an elevated instance and exits when that start succeeds.</summary>
        public const string ElevateArgument = "--elevate";

        /// <summary>Argument that publishes the Start menu jump list and exits.</summary>
        public const string RegisterShellArgument = "--register-shell";

        /// <summary>Argument that serves MCP on standard input and output.</summary>
        public const string StdioArgument = "--stdio";

        /// <summary>Error when <c>--stdio</c> has no configuration path.</summary>
        public const string StdioRequiresConfigurationMessage = "--stdio requires a configuration file.";

        /// <summary>Error when <c>--stdio</c> is combined with <c>--elevate</c>.</summary>
        public const string StdioWithElevateMessage = "--stdio cannot be combined with --elevate.";

        /// <summary>Error when <c>--stdio</c> is combined with <c>--register-shell</c>.</summary>
        public const string StdioWithRegisterShellMessage = "--stdio cannot be combined with --register-shell.";

        /// <summary>Usage printed for <c>--help</c>.</summary>
        public const string UsageText =
            "mcp_overlord [file.overlord] [--config <path>] [--stdio] [--elevate] [--register-shell] [--help]\r\n" +
            "\r\n" +
            "file.overlord      Load this file and start the server.\r\n" +
            "--config <path>    Load this file and start the server.\r\n" +
            "--stdio            Serve MCP on stdin and stdout. Requires a configuration file.\r\n" +
            "--elevate          Start an elevated instance and exit when it starts.\r\n" +
            "--register-shell   Rebuild the Start menu list and exit.\r\n" +
            "--help, -h         Show this help and exit.";

        /// <summary>
        /// Parses arguments. A relative configuration path is resolved against <paramref name="workingDirectory"/>.
        /// </summary>
        /// <param name="arguments">Process arguments, without the executable name.</param>
        /// <param name="workingDirectory">Directory relative paths resolve against.</param>
        /// <returns>The parse result.</returns>
        public static CommandLineParseResult Parse(string[] arguments, string workingDirectory)
        {
            if (arguments == null)
            {
                throw new ArgumentNullException(nameof(arguments));
            }

            string? configPath = null;
            bool elevate = false;
            bool registerShell = false;
            bool stdio = false;
            for (int index = 0; index < arguments.Length; index++)
            {
                string argument = arguments[index];
                if (argument == "--help" || argument == "-h")
                {
                    return new CommandLineParseResult
                    {
                        Help = true
                    };
                }

                if (argument == StdioArgument)
                {
                    stdio = true;
                    continue;
                }

                if (argument == ElevateArgument)
                {
                    elevate = true;
                    continue;
                }

                if (argument == RegisterShellArgument)
                {
                    registerShell = true;
                    continue;
                }

                if (argument == "--config")
                {
                    if (index + 1 >= arguments.Length || string.IsNullOrWhiteSpace(arguments[index + 1]))
                    {
                        return Error("Missing path after --config.");
                    }

                    if (configPath != null)
                    {
                        return Error("Only one configuration path can be supplied.");
                    }

                    configPath = ResolvePath(arguments[index + 1], workingDirectory);
                    index++;
                    continue;
                }

                if (argument.StartsWith('-'))
                {
                    return Error($"Unknown argument '{argument}'.");
                }

                if (configPath != null)
                {
                    return Error("Only one configuration path can be supplied.");
                }

                configPath = ResolvePath(argument, workingDirectory);
            }

            if (stdio && elevate)
            {
                return StdioError(StdioWithElevateMessage);
            }

            if (stdio && registerShell)
            {
                return StdioError(StdioWithRegisterShellMessage);
            }

            if (stdio && configPath == null)
            {
                return StdioError(StdioRequiresConfigurationMessage);
            }

            return new CommandLineParseResult
            {
                Elevate = elevate,
                RegisterShell = registerShell,
                Stdio = stdio,
                ConfigPath = configPath
            };
        }

        private static string ResolvePath(string rawPath, string workingDirectory)
        {
            return Path.IsPathRooted(rawPath)
                ? Path.GetFullPath(rawPath)
                : Path.GetFullPath(Path.Combine(workingDirectory, rawPath));
        }

        private static CommandLineParseResult Error(string message)
        {
            return new CommandLineParseResult
            {
                Error = message
            };
        }

        /// <summary>
        /// A stdio failure still reports <see cref="CommandLineParseResult.Stdio"/> so startup can exit
        /// instead of opening the window. The path and the other flags are dropped.
        /// </summary>
        private static CommandLineParseResult StdioError(string message)
        {
            return new CommandLineParseResult
            {
                Stdio = true,
                Error = message
            };
        }
    }
}
