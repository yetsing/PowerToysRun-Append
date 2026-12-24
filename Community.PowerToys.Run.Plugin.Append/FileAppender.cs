using System.Globalization;
using System.IO;
using System.Text;
using Community.PowerToys.Run.Plugin.Append.Properties;

namespace Community.PowerToys.Run.Plugin.Append
{
    public sealed record AppendResult(bool Success, string? WrittenLine, string? FilePath, string? ErrorMessage)
    {
        public static AppendResult Ok(string filePath, string writtenLine) =>
            new(true, writtenLine, filePath, null);

        public static AppendResult Fail(string? filePath, string errorMessage) =>
            new(false, null, filePath, errorMessage);
    }

    public static class FileAppender
    {
        private const int TailSampleSize = 4096;
        private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

        public static string FormatLine(string content, bool includeTimestamp, DateTime? now = null)
        {
            ArgumentNullException.ThrowIfNull(content);

            if (!includeTimestamp)
            {
                return content;
            }

            var timestamp = (now ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            return $"{timestamp} {content}";
        }

        public static AppendResult Append(
            string filePath,
            string content,
            bool includeTimestamp,
            bool autoCreateFile,
            DateTime? now = null)
        {
            if (string.IsNullOrEmpty(content))
            {
                return AppendResult.Fail(filePath, Resources.error_empty_content);
            }

            string fullPath;
            try
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return AppendResult.Fail(filePath, string.Format(CultureInfo.CurrentCulture, Resources.error_invalid_path, filePath));
                }

                fullPath = Path.GetFullPath(filePath);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return AppendResult.Fail(filePath, string.Format(CultureInfo.CurrentCulture, Resources.error_invalid_path, ex.Message));
            }

            if (Directory.Exists(fullPath))
            {
                return AppendResult.Fail(fullPath, string.Format(CultureInfo.CurrentCulture, Resources.error_invalid_path, fullPath));
            }

            var line = FormatLine(content, includeTimestamp, now);

            try
            {
                var fileExists = File.Exists(fullPath);
                if (!fileExists && !autoCreateFile)
                {
                    return AppendResult.Fail(fullPath, string.Format(CultureInfo.CurrentCulture, Resources.error_file_not_found, fullPath));
                }

                if (autoCreateFile)
                {
                    var directory = Path.GetDirectoryName(fullPath);
                    if (!string.IsNullOrEmpty(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }
                }

                using var stream = new FileStream(fullPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);

                var newline = Environment.NewLine;
                var needsLeadingNewline = false;

                if (stream.Length > 0)
                {
                    var sampleLength = (int)Math.Min(TailSampleSize, stream.Length);
                    var tail = new byte[sampleLength];
                    stream.Seek(-sampleLength, SeekOrigin.End);
                    var bytesRead = ReadFully(stream, tail);

                    if (bytesRead > 0)
                    {
                        newline = DetectNewlineStyle(tail.AsSpan(0, bytesRead));
                        var lastByte = tail[bytesRead - 1];
                        needsLeadingNewline = lastByte != (byte)'\n' && lastByte != (byte)'\r';
                    }
                }

                stream.Seek(0, SeekOrigin.End);
                var payload = needsLeadingNewline ? $"{newline}{line}{newline}" : $"{line}{newline}";
                var bytes = Utf8NoBom.GetBytes(payload);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush();

                return AppendResult.Ok(fullPath, line);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
            {
                return AppendResult.Fail(fullPath, ex.Message);
            }
        }

        private static int ReadFully(Stream stream, byte[] buffer)
        {
            var totalRead = 0;
            while (totalRead < buffer.Length)
            {
                var read = stream.Read(buffer, totalRead, buffer.Length - totalRead);
                if (read == 0)
                {
                    break;
                }

                totalRead += read;
            }

            return totalRead;
        }

        private static string DetectNewlineStyle(ReadOnlySpan<byte> tail)
        {
            var hasLf = false;
            for (var i = 0; i < tail.Length; i++)
            {
                if (tail[i] == (byte)'\n')
                {
                    if (i > 0 && tail[i - 1] == (byte)'\r')
                    {
                        return "\r\n";
                    }

                    hasLf = true;
                }
            }

            return hasLf ? "\n" : Environment.NewLine;
        }
    }
}
