using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.ServiceProcess;

namespace DownloadFileWatcher
{
    /// <summary>
    /// Provides a Windows service that monitors a specified folder for newly downloaded files matching configured
    /// extensions and moves them to a target directory with collision handling and retry logic.
    /// </summary>
    /// <remarks>DownloadFileWatcher is designed to automate the organization of downloaded files by
    /// monitoring a folder for new or renamed files with specific extensions. When a matching file is detected, the
    /// service attempts to move it to a target directory, handling name collisions and retrying failed moves according
    /// to application settings. All errors and significant events are logged to the Windows application event log. The
    /// service reads its configuration from application settings, including the watch folder, target directory, file
    /// extensions to monitor, and retry parameters. This class is intended to run as a Windows service and should be
    /// installed and managed using standard service control tools.</remarks>
    public partial class DownloadFileWatcher : ServiceBase
    {
        private FileSystemWatcher _watcher;
        private FileMover _fileMover;
        private string _watchFolder;
        private string _targetDirectory;
        private string[] _extensions;
        private readonly EventLog eventLog1 = new EventLog();

        public DownloadFileWatcher()
        {
            InitializeComponent();

            if (!EventLog.SourceExists("DownloadFileWatcher"))
            {
                EventLog.CreateEventSource("DownloadFileWatcher", "Application");
            }

            eventLog1.Source = "DownloadFileWatcher";
            eventLog1.Log = "Application";
        }


        /// <summary>
        /// Initializes the service when it starts, configuring file monitoring and file moving operations based on
        /// application settings.
        /// </summary>
        /// <remarks>This method sets up the file system watcher to monitor the target directory for new
        /// or renamed files and configures the file mover with retry settings from the application configuration. If an
        /// error occurs during startup, the service writes an error entry to the event log and stops.</remarks>
        /// <param name="args">An array of command-line arguments passed to the service at startup. These arguments are not used by this
        /// implementation.</param>
        protected override void OnStart(string[] args)
        {
            try
            {
                ValidateConfiguration();

                int retryCount = int.Parse(ConfigurationManager.AppSettings["RetryCount"]);
                int retryDelay = int.Parse(ConfigurationManager.AppSettings["RetryDelayMs"]);

                _fileMover = new FileMover(_targetDirectory, retryCount, retryDelay, eventLog1);

                _watcher = new FileSystemWatcher
                {
                    Path = _watchFolder,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime | NotifyFilters.Size,
                    IncludeSubdirectories = false,
                    EnableRaisingEvents = true
                };

                _watcher.Created += OnCreated;
                _watcher.Renamed += OnCreated;
            }
            catch (Exception ex)
            {
                eventLog1.WriteEntry("Fatal startup error: " + ex, EventLogEntryType.Error);
                Stop();
            }
        }


        /// <summary>
        /// Scans the watch folder for files matching the configured extensions and initiates processing for each
        /// detected file.
        /// </summary>
        /// <remarks>This method attempts to move all matching files using collision handling. Errors
        /// encountered during processing are logged to the application event log. This method does not throw exceptions
        /// to the caller.</remarks>
        public void InitialCheck()
        {
            try
            {
                List<string> files = Directory.GetFiles(_watchFolder)
                    .Where(f => _extensions.Contains(Path.GetExtension(f).ToLower()))
                    .ToList();

                foreach (var file in files)
                {
                    _fileMover.MoveFileWithCollisionHandling(file);
                }
            }
            catch (Exception ex)
            {
                eventLog1.WriteEntry("Error in TimerElapsed: " + ex, EventLogEntryType.Error);
            }
        }


        /// <summary>
        /// Validates that all required configuration settings are present and that the specified directories exist.
        /// </summary>
        /// <remarks>This method should be called before performing operations that depend on
        /// configuration values. It ensures that the application is correctly configured and prevents runtime errors
        /// due to missing or invalid settings.</remarks>
        /// <exception cref="ApplicationException">Thrown if any required appSettings values ('WatchFolder', 'TargetDirectory', or 'WatchForExtensions') are
        /// missing or empty.</exception>
        /// <exception cref="DirectoryNotFoundException">Thrown if the directory specified by 'WatchFolder' or 'TargetDirectory' does not exist.</exception>
        private void ValidateConfiguration()
        {
            _watchFolder = ConfigurationManager.AppSettings["WatchFolder"];
            _targetDirectory = ConfigurationManager.AppSettings["TargetDirectory"];
            string ext = ConfigurationManager.AppSettings["WatchForExtensions"];

            if (string.IsNullOrWhiteSpace(_watchFolder) ||
                string.IsNullOrWhiteSpace(_targetDirectory) ||
                string.IsNullOrWhiteSpace(ext))
            {
                throw new ApplicationException("Missing required appSettings values.");
            }

            if (!Directory.Exists(_watchFolder))
                throw new DirectoryNotFoundException($"WatchFolder does not exist: {_watchFolder}");

            if (!Directory.Exists(_targetDirectory))
                throw new DirectoryNotFoundException($"TargetDirectory does not exist: {_targetDirectory}");

            _extensions = ext.Split('|')
                             .Select(e => e.Trim().ToLower())
                             .ToArray();
        }


        /// <summary>
        /// Handles the event triggered when a new file is created in the monitored directory. Processes the file if its
        /// extension matches the configured set.
        /// </summary>
        /// <remarks>Only files with extensions included in the configured set are processed. Files with
        /// other extensions are ignored. Errors encountered during processing are logged to the application event
        /// log.</remarks>
        /// <param name="sender">The source of the event, typically the file system watcher that detected the file creation.</param>
        /// <param name="e">The event data containing information about the created file, including its full path and change type.</param>
        private void OnCreated(object sender, FileSystemEventArgs e)
        {
            try
            {
                string extension = Path.GetExtension(e.FullPath).ToLower();
                if (!_extensions.Contains(extension))
                    return;

                _fileMover.MoveFileWithRetry(e.FullPath);
            }
            catch (Exception ex)
            {
                eventLog1.WriteEntry("Error in OnCreated: " + ex, EventLogEntryType.Error);
            }
        }


        /// <summary>
        /// Stops the service and releases resources used by the file system watcher.
        /// </summary>
        /// <remarks>This method is called by the service control manager when a stop command is issued.
        /// Override this method to implement custom cleanup logic for your service. After this method is called, the
        /// service will no longer monitor file system changes.</remarks>
        protected override void OnStop()
        {
            _watcher?.Dispose();
        }
    }
}