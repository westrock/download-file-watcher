using System.ServiceProcess;

namespace DownloadFileWatcher
{
    /// <summary>
    /// Provides the main entry point for the application.
    /// </summary>
    /// <remarks>This class is intended for internal use as the startup class for the Windows service
    /// application. It configures and starts the services defined in the application when executed.</remarks>
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        static void Main()
        {
            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[]
            {
                new DownloadFileWatcher()
            };
            ServiceBase.Run(ServicesToRun);
        }
    }
}
