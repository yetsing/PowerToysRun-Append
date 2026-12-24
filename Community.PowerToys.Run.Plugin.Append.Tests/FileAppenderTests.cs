using System.IO;
using System.Text;
using Community.PowerToys.Run.Plugin.Append;
using Xunit;

namespace Community.PowerToys.Run.Plugin.Append.Tests
{
    public sealed class FileAppenderTests : IDisposable
    {
        private readonly string _tempDir;

        public FileAppenderTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "PowerToysRunAppendTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        [Fact]
        public void Append_CreatesMissingDirectoriesAndFile_Utf8WithoutBom()
        {
            var filePath = Path.Combine(_tempDir, "nested", "notes", "todo.md");

            var result = FileAppender.Append(filePath, "买牛奶", includeTimestamp: false, autoCreateFile: true);

            Assert.True(result.Success);
            var bytes = File.ReadAllBytes(filePath);
            Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
            Assert.Equal("买牛奶\r\n", Encoding.UTF8.GetString(bytes));
        }

        [Fact]
        public void Append_AutoCreateDisabled_FailsWithoutCreatingFile()
        {
            var filePath = Path.Combine(_tempDir, "missing", "todo.md");

            var result = FileAppender.Append(filePath, "hello", includeTimestamp: false, autoCreateFile: false);

            Assert.False(result.Success);
            Assert.False(File.Exists(filePath));
            Assert.False(Directory.Exists(Path.GetDirectoryName(filePath)!));
            Assert.NotNull(result.ErrorMessage);
        }

        [Fact]
        public void Append_ExistingLfFileWithTrailingNewline_PreservesLf()
        {
            var filePath = Path.Combine(_tempDir, "lf.md");
            File.WriteAllBytes(filePath, Encoding.UTF8.GetBytes("line1\n"));

            var result = FileAppender.Append(filePath, "line2", includeTimestamp: false, autoCreateFile: true);

            Assert.True(result.Success);
            Assert.Equal("line1\nline2\n", Encoding.UTF8.GetString(File.ReadAllBytes(filePath)));
        }

        [Fact]
        public void Append_ExistingLfFileWithoutTrailingNewline_InsertsLfBeforeContent()
        {
            var filePath = Path.Combine(_tempDir, "lf-no-eof.md");
            File.WriteAllBytes(filePath, Encoding.UTF8.GetBytes("line1\nline2"));

            var result = FileAppender.Append(filePath, "line3", includeTimestamp: false, autoCreateFile: true);

            Assert.True(result.Success);
            Assert.Equal("line1\nline2\nline3\n", Encoding.UTF8.GetString(File.ReadAllBytes(filePath)));
        }

        [Fact]
        public void Append_ExistingCrLfFileWithoutTrailingNewline_InsertsCrLfBeforeContent()
        {
            var filePath = Path.Combine(_tempDir, "crlf-no-eof.md");
            File.WriteAllBytes(filePath, Encoding.UTF8.GetBytes("line1\r\nline2"));

            var result = FileAppender.Append(filePath, "line3", includeTimestamp: false, autoCreateFile: true);

            Assert.True(result.Success);
            Assert.Equal("line1\r\nline2\r\nline3\r\n", Encoding.UTF8.GetString(File.ReadAllBytes(filePath)));
        }

        [Fact]
        public void Append_WithTimestamp_FormatsAsExpected()
        {
            var filePath = Path.Combine(_tempDir, "time.md");
            var fixedTime = new DateTime(2026, 12, 24, 21, 30, 45);

            var result = FileAppender.Append(filePath, "check log", includeTimestamp: true, autoCreateFile: true, now: fixedTime);

            Assert.True(result.Success);
            Assert.Equal("2026-12-24 21:30:45 check log", result.WrittenLine);
            Assert.Equal("2026-12-24 21:30:45 check log\r\n", File.ReadAllText(filePath, Encoding.UTF8));
        }

        [Fact]
        public void Append_LiteralBackslashN_IsNotEscaped()
        {
            var filePath = Path.Combine(_tempDir, "literal.md");

            var result = FileAppender.Append(filePath, @"first\nsecond", includeTimestamp: false, autoCreateFile: true);

            Assert.True(result.Success);
            Assert.Equal("first\\nsecond\r\n", File.ReadAllText(filePath, Encoding.UTF8));
        }

        [Fact]
        public void Append_LockedFile_ReturnsFailureWithoutThrowing()
        {
            var filePath = Path.Combine(_tempDir, "locked.md");
            File.WriteAllText(filePath, "existing\r\n", Encoding.UTF8);

            using var lockStream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            var result = FileAppender.Append(filePath, "blocked", includeTimestamp: false, autoCreateFile: true);

            Assert.False(result.Success);
            Assert.NotNull(result.ErrorMessage);
        }
    }
}
