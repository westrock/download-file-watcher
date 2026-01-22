using System.Diagnostics;

namespace DownloadFileWatcher.Tests
{
    [TestClass]
    public class FileMoverTests
    {
        private string? _tempSource;
        private string? _tempTarget;
        private FileMover? _mover;

        [TestInitialize]
        public void Setup()
        {
            _tempSource = Path.Combine(Path.GetTempPath(), "DFW_Source");
            _tempTarget = Path.Combine(Path.GetTempPath(), "DFW_Target");

            Directory.CreateDirectory(_tempSource);
            Directory.CreateDirectory(_tempTarget);

            _mover = new FileMover(_tempTarget, 5, 50, new EventLog() /* , (s,d) => { Console.WriteLine($@"Move '{s}' to '{d}"); } */);
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_tempSource, true);
            Directory.Delete(_tempTarget, true);
        }

        [TestMethod]
        public void MovesUnlockedFile()
        {
            string file = Path.Combine(_tempSource, "test.3mf");
            File.WriteAllText(file, "hello");

            _mover?.MoveFileWithRetry(file);

            Assert.IsFalse(File.Exists(file));
            Assert.IsTrue(File.Exists(Path.Combine(_tempTarget, "test.3mf")));
        }

        [TestMethod]
        public void PerformInitialCheck()
        {
            string file1 = Path.Combine(_tempSource, "test.txt");
            File.WriteAllText(file1, "hello");
            string file2 = Path.Combine(_tempSource, "test.3mf");
            File.WriteAllText(file2, "hello");

                List<string> files = Directory.GetFiles(_tempSource)
                    .Where(f => (new[] { ".3mf" }).Contains(Path.GetExtension(f).ToLower()))
                    .ToList();

                foreach (var file in files)
                {
                    _mover?.MoveFileWithCollisionHandling(file);
                }

            Assert.IsTrue(File.Exists(file1));
            Assert.IsFalse(File.Exists(Path.Combine(_tempTarget, "test.txt")));

            Assert.IsFalse(File.Exists(file2));
            Assert.IsTrue(File.Exists(Path.Combine(_tempTarget, "test.3mf")));
        }

        [TestMethod]
        public void AppendsCounterWhenFileExists()
        {
            File.WriteAllText(Path.Combine(_tempTarget, "test.3mf"), "existing");

            string file = Path.Combine(_tempSource, "test.3mf");
            File.WriteAllText(file, "new");

            _mover?.MoveFileWithRetry(file);

            Assert.IsTrue(File.Exists(Path.Combine(_tempTarget, "test(1).3mf")));
        }
    }
}