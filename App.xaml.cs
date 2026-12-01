using System;
using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace FinanzasPersonal
{
    public partial class App : Application
    {
        private IServiceProvider? _serviceProvider;
        private static readonly string LogsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");

        protected override void OnStartup(StartupEventArgs e)
        {
            ConfigureLogging();
            
            try
            {
                Log.Information("========================================");
                Log.Information("Iniciando GemKB Harvester - Finanzas Personales");
                Log.Information("Version: {Version}", GetApplicationVersion());
                Log.Information("========================================");

                ConfigureServices();
                
                var mainWindow = _serviceProvider!.GetRequiredService<MainWindow>();
                mainWindow.Show();
                
                Log.Information("Aplicacion iniciada correctamente");
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Error critico al iniciar la aplicacion");
                ShowFallbackError(ex);
                Current!.Shutdown(-1);
            }
        }

        private void ConfigureLogging()
        {
            Directory.CreateDirectory(LogsPath);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}")
                .WriteTo.File(
                    Path.Combine(LogsPath, "app-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}")
                .CreateLogger();

            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            DispatcherUnhandledException += OnDispatcherUnhandledException;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            Log.Fatal(ex, "Unhandled Exception (AppDomain)");
            if (!e.IsTerminating)
            {
                ShowErrorToUser(ex ?? new Exception("Error desconocido"));
            }
        }

        private void OnDispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            Log.Fatal(e.Exception, "Unhandled Exception (Dispatcher)");
            e.Handled = true;
            ShowErrorToUser(e.Exception);
        }

        private void ConfigureServices()
        {
            Log.Information("Configurando servicios de Dependency Injection...");

            var services = new ServiceCollection();
            services.AddLogging(builder => builder.AddSerilog());
            services.AddSingleton<MainWindow>();

            _serviceProvider = services.BuildServiceProvider();
            Log.Information("Servicios configurados correctamente");
        }

        private void ShowErrorToUser(Exception ex)
        {
            var message = $"Ha ocurrido un error:\n\n{ex.Message}\n\nConsulte el archivo de log para mas detalles.";
            MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void ShowFallbackError(Exception ex)
        {
            MessageBox.Show(
                $"Error al iniciar la aplicacion:\n\n{ex.Message}\n\nConsulte logs/app-.log",
                "Error Critico",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Log.Information("Cerrando aplicacion...");
            Log.CloseAndFlush();
            (_serviceProvider as IDisposable)?.Dispose();
            base.OnExit(e);
        }

        private string GetApplicationVersion()
        {
            return System.Reflection.Assembly.GetExecutingAssembly()
                .GetName()?.Version?.ToString() ?? "1.0.0";
        }
    }
}
