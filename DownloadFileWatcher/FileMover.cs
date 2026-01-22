using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace DownloadFileWatcher
{
    /// <summary>
    /// Provides functionality to move files to a target directory with support for automatic retries and collision
    /// handling.
    /// </summary>
    /// <remarks>FileMover is designed to reliably move files, handling scenarios where files may be
    /// temporarily inaccessible or where naming collisions occur in the target directory. It logs all move attempts and
    /// failures using the provided EventLog instance. The move operation can be customized by supplying an alternative
    /// file move action. This class is not thread-safe; concurrent use from multiple threads may result in unexpected
    /// behavior.</remarks>
    public class FileMover
    {
        private readonly string _targetDirectory;
        private readonly int _retryCount;
        private readonly int _retryDelayMs;
        private readonly EventLog _log;
        private readonly Action<string, string> _moveAction;

        /// <summary>
        /// Initializes a new instance of the FileMover class with the specified target directory, retry settings, event
        /// log, and optional file move action.
        /// </summary>
        /// <remarks>If a custom move action is provided, it should accept the source and destination file
        /// paths as parameters and perform the move operation. The retry logic and logging are handled by the FileMover
        /// instance.</remarks>
        /// <param name="targetDirectory">The path to the directory where files will be moved. Cannot be null or empty.</param>
        /// <param name="retryCount">The maximum number of times to retry a file move operation if it fails. Must be zero or greater.</param>
        /// <param name="retryDelayMs">The delay, in milliseconds, between retry attempts when a file move operation fails. Must be zero or
        /// greater.</param>
        /// <param name="log">The event log used to record file move operations and errors. Cannot be null.</param>
        /// <param name="moveAction">An optional delegate that performs the file move operation. If null, the default System.IO.File.Move method
        /// is used.</param>
        /// <example>_mover = new FileMover(_tempTarget, 5, 50, new EventLog(), (s,d) => { Console.WriteLine($@"Move '{s}' to '{d}"); });</example>
        public FileMover(string targetDirectory, int retryCount, int retryDelayMs, EventLog log, Action<string, string> moveAction = null)
        {
            _targetDirectory = targetDirectory;
            _retryCount = retryCount;
            _retryDelayMs = retryDelayMs;
            _log = log;
            _moveAction = moveAction ?? File.Move;
        }

        /// <summary>
        /// Attempts to move the specified file to its destination, retrying the operation if the file is not ready or
        /// if an error occurs.
        /// </summary>
        /// <remarks>The method retries the move operation up to the configured retry count, waiting for a
        /// specified delay between attempts. If all attempts fail, an error is logged. This method does not throw
        /// exceptions for move failures; callers should monitor logs for error details.</remarks>
        /// <param name="sourcePath">The full path of the file to move. Must refer to an existing file that is accessible for reading and moving.</param>
        public void MoveFileWithRetry(string sourcePath)
        {
            for (int attempt = 1; attempt <= _retryCount; attempt++)
            {
                try
                {
                    if (IsFileReady(sourcePath))
                    {
                        MoveFileWithCollisionHandling(sourcePath);
                        return;
                    }
                }
                catch (Exception ex)
                {
                    _log.WriteEntry($"Move attempt {attempt} failed for {sourcePath}: {ex}",
                        EventLogEntryType.Warning);
                }

                Thread.Sleep(_retryDelayMs);
            }

            _log.WriteEntry($"Failed to move file after {_retryCount} attempts: {sourcePath}",
                EventLogEntryType.Error);
        }


        /// <summary>
        /// Determines whether the specified file is ready to be accessed for reading.
        /// </summary>
        /// <remarks>This method attempts to open the file for read access with no sharing. It returns
        /// false if the file is locked by another process, does not exist, or is otherwise unavailable. No exceptions
        /// are thrown; callers should check the return value to determine file readiness.</remarks>
        /// <param name="path">The full path of the file to check for readiness. Cannot be null or empty.</param>
        /// <returns>true if the file can be opened for reading exclusively; otherwise, false.</returns>
        private bool IsFileReady(string path)
        {
            try
            {
                using (var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }


        /// <summary>
        /// Moves the specified file to the target directory, renaming it if a file with the same name already exists to
        /// avoid overwriting.
        /// </summary>
        /// <remarks>If a file with the same name exists in the target directory, the method appends a
        /// numeric suffix to the file name to ensure uniqueness. The original file is moved and renamed as needed. This
        /// method does not delete or overwrite any existing files in the target directory.</remarks>
        /// <param name="sourcePath">The full path of the file to move. Must refer to an existing file.</param>
        public void MoveFileWithCollisionHandling(string sourcePath)
        {
            string fileName = Path.GetFileName(sourcePath);
            string destPath = Path.Combine(_targetDirectory, fileName);

            if (File.Exists(destPath))
            {
                string name = Path.GetFileNameWithoutExtension(fileName);
                string ext = Path.GetExtension(fileName);
                int counter = 1;

                while (File.Exists(destPath))
                {
                    destPath = Path.Combine(_targetDirectory, $"{name}({counter}){ext}");
                    counter++;
                }
            }

            _moveAction(sourcePath, destPath);
        }
    }
}