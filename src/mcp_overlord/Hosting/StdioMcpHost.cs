using mcp_overlord.Configuration;
using mcp_overlord.Logging;
using mcp_overlord.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using LogLevel = mcp_overlord.Logging.LogLevel;

namespace mcp_overlord.Hosting
{
    /// <summary>
    /// One MCP session on standard input and output. The HTTP listener is not opened.
    /// Standard output carries only protocol messages.
    /// </summary>
    public sealed class StdioMcpHost : IAsyncDisposable
    {
        private readonly ConfigStore _configStore;
        private readonly WindowLocator _windowLocator;
        private readonly AppLauncher _appLauncher;
        private readonly CaptureService _captureService;
        private readonly ScreenshotScaleStore _scaleStore;
        private readonly InputService _inputService;
        private readonly IWorkstationLock _workstationLock;
        private readonly LogBuffer _log;
        private readonly StatsCounter _stats;
        private readonly object _gate = new object();
        private IHost? _host;
        private Task? _run;
        private int _stopRequested;

        /// <summary>
        /// Creates the host. The services are the same instances the window uses.
        /// </summary>
        public StdioMcpHost(
            ConfigStore configStore,
            WindowLocator windowLocator,
            AppLauncher appLauncher,
            CaptureService captureService,
            ScreenshotScaleStore scaleStore,
            InputService inputService,
            IWorkstationLock workstationLock,
            LogBuffer log,
            StatsCounter stats)
        {
            _configStore = configStore;
            _windowLocator = windowLocator;
            _appLauncher = appLauncher;
            _captureService = captureService;
            _scaleStore = scaleStore;
            _inputService = inputService;
            _workstationLock = workstationLock;
            _log = log;
            _stats = stats;
        }

        /// <summary>True after the session has started and before it stops.</summary>
        public bool IsRunning
        {
            get
            {
                lock (_gate)
                {
                    return _host != null;
                }
            }
        }

        /// <summary>
        /// Starts the session on a background thread. <paramref name="sessionEnded"/> runs on that thread when the session stops,
        /// including when standard input closes.
        /// </summary>
        /// <param name="sessionEnded">Called once after the session task finishes.</param>
        public void Start(Action sessionEnded)
        {
            if (sessionEnded == null)
            {
                throw new ArgumentNullException(nameof(sessionEnded));
            }

            lock (_gate)
            {
                if (_run != null)
                {
                    throw new InvalidOperationException("The server is already running.");
                }

                _run = Task.Run(() => RunSession(sessionEnded));
            }
        }

        /// <summary>
        /// Stops the session. The stop does not use the caller's synchronization context.
        /// </summary>
        public Task StopAsync()
        {
            using (ExecutionContext.SuppressFlow())
            {
                return Task.Run(StopCoreAsync);
            }
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await StopAsync();
        }

        private void RunSession(Action sessionEnded)
        {
            SynchronizationContext.SetSynchronizationContext(null);
            IHost? host = null;
            try
            {
                if (Volatile.Read(ref _stopRequested) == 1)
                {
                    return;
                }

                host = Build();
                lock (_gate)
                {
                    if (Volatile.Read(ref _stopRequested) == 1)
                    {
                        return;
                    }

                    _host = host;
                }

                host.Run();
            }
            catch (OperationCanceledException)
            {
                // Run ends this way when the session is stopped.
            }
            catch (Exception) when (Volatile.Read(ref _stopRequested) == 1)
            {
                // The window close already asked the session to stop.
            }
            catch (Exception exception)
            {
                _log.Append(LogLevel.Error, "server", exception.GetBaseException().Message);
            }
            finally
            {
                lock (_gate)
                {
                    _host = null;
                }

                host?.Dispose();
                sessionEnded();
            }
        }

        private async Task StopCoreAsync()
        {
            SynchronizationContext.SetSynchronizationContext(null);
            Interlocked.Exchange(ref _stopRequested, 1);

            IHost? host;
            Task? run;
            lock (_gate)
            {
                host = _host;
                run = _run;
            }

            if (host != null)
            {
                try
                {
                    await host.StopAsync().ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    _log.Append(LogLevel.Error, "server", exception.GetBaseException().Message);
                }
            }

            if (run != null)
            {
                await run.ConfigureAwait(false);
            }
        }

        private IHost Build()
        {
            HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
            {
                Args = Array.Empty<string>(),
                ApplicationName = "mcp_overlord",
                ContentRootPath = AppContext.BaseDirectory
            });
            builder.Services.AddLogging(logging => logging.ClearProviders());
            builder.Services.Configure<ConsoleLifetimeOptions>(options =>
            {
                options.SuppressStatusMessages = true;
            });
            builder.Services.Configure<HostOptions>(options =>
            {
                options.ShutdownTimeout = TimeSpan.FromSeconds(3);
            });
            // The default lifetime subscribes to console cancel and can fail, or announce itself, on a windowed process.
            builder.Services.AddSingleton<IHostLifetime, SilentLifetime>();
            builder.Services.AddSingleton(_configStore);
            builder.Services.AddSingleton(_windowLocator);
            builder.Services.AddSingleton(_appLauncher);
            builder.Services.AddSingleton(_captureService);
            builder.Services.AddSingleton(_scaleStore);
            builder.Services.AddSingleton(_inputService);
            builder.Services.AddSingleton(_workstationLock);
            builder.Services.AddSingleton(_log);
            builder.Services.AddSingleton(_stats);
            McpServerRegistration.AddStdioServer(builder.Services, _log, _stats);
            return builder.Build();
        }

        /// <summary>Host lifetime that does not touch the console. Standard output is reserved for MCP.</summary>
        private sealed class SilentLifetime : IHostLifetime
        {
            /// <inheritdoc />
            public Task WaitForStartAsync(CancellationToken cancellationToken)
            {
                return Task.CompletedTask;
            }

            /// <inheritdoc />
            public Task StopAsync(CancellationToken cancellationToken)
            {
                return Task.CompletedTask;
            }
        }
    }
}
