using System.ComponentModel;
using System.Configuration.Install;
using System.ServiceProcess;

namespace DownloadFileWatcher
{
    /// <summary>
    /// Provides the installer configuration required to install the Download File Watcher Windows service using
    /// installation utilities such as InstallUtil.exe.
    /// </summary>
    /// <remarks>This class is typically used by setup projects or installation tools to register the service
    /// and its process account on the target system. The service is configured to run under the LocalSystem account and
    /// to start automatically after installation. The installer adds both a ServiceProcessInstaller and a
    /// ServiceInstaller to the installation process, ensuring that the service is properly registered and started as
    /// intended.</remarks>
    [RunInstaller(true)]
    public class ProjectInstaller : Installer
    {
        /// <summary>
        /// Initializes a new instance of the ProjectInstaller class, configuring the service process and service
        /// installer for the Download File Watcher Windows service.
        /// </summary>
        /// <remarks>This constructor sets up the service to run under the local system account and
        /// configures it to start automatically. The service is registered with the specified name, display name, and
        /// description. Use this installer when deploying the Download File Watcher service via installation utilities
        /// such as InstallUtil.exe.</remarks>
        public ProjectInstaller()
        {
            ServiceProcessInstaller processInstaller = new ServiceProcessInstaller
            {
                Account = ServiceAccount.LocalSystem
            };

            ServiceInstaller serviceInstaller = new ServiceInstaller
            {
                ServiceName = "DownloadFileWatcher",
                DisplayName = "Download File Watcher",
                Description = "Moves files from WatchFolder to TargetDirectory on a timed interval.",
                StartType = ServiceStartMode.Automatic
            };

            Installers.Add(processInstaller);
            Installers.Add(serviceInstaller);
        }
    }
}