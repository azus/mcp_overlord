using System.Runtime.InteropServices;

namespace mcp_overlord.UI
{
    /// <summary>Writes help to the parent console when the process was started from a terminal.</summary>
    public static class ParentConsole
    {
        private const int ATTACH_PARENT_PROCESS = -1;

        private const int STD_ERROR_HANDLE = -12;
        private const uint FILE_TYPE_DISK = 0x0001;
        private const uint FILE_TYPE_PIPE = 0x0003;
        private const uint FILE_TYPE_REMOTE = 0x8000;

        /// <summary>
        /// Attaches to the parent console and writes a line.
        /// </summary>
        /// <param name="text">Usage text.</param>
        public static void WriteLine(string text)
        {
            AttachConsole(ATTACH_PARENT_PROCESS);
            Console.WriteLine(text);
        }

        /// <summary>
        /// Writes one line to standard error. Attaches to the parent console only when standard error
        /// is not already a pipe or a file, so a client redirect is left alone.
        /// </summary>
        /// <param name="text">Error text. This is not written to standard output.</param>
        public static void WriteError(string text)
        {
            try
            {
                if (!ErrorIsRedirected())
                {
                    AttachConsole(ATTACH_PARENT_PROCESS);
                }

                Console.Error.WriteLine(text);
            }
            catch (IOException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private static bool ErrorIsRedirected()
        {
            IntPtr handle = GetStdHandle(STD_ERROR_HANDLE);
            if (handle == IntPtr.Zero || handle == new IntPtr(-1))
            {
                return false;
            }

            uint kind = GetFileType(handle) & ~FILE_TYPE_REMOTE;
            return kind == FILE_TYPE_PIPE || kind == FILE_TYPE_DISK;
        }

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll")]
        private static extern uint GetFileType(IntPtr handle);
    }
}
