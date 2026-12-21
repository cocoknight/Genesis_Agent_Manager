using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Infrastructure.Logging
{
    public sealed class ManagerLogger
    {
        private readonly object _gate = new object();
        private readonly string _filePath;
        public event Action<string> MessageLogged;

        public ManagerLogger()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            Directory.CreateDirectory(dir);
            _filePath = Path.Combine(dir, "manager.log");
        }
        public void Info(string message) { Write("INFO", message); }
        public void Warn(string message) { Write("WARN", message); }
        public void Error(string message) { Write("ERROR", message); }

        private void Write(string level, string message)
        {
            string line = string.Format("[{0:yyyy-MM-dd HH:mm:ss.fff}] [{1}] {2}",
                DateTime.Now, level, message);
            lock (_gate)
            {
                try { File.AppendAllText(_filePath, line + Environment.NewLine, Encoding.UTF8); }
                catch (IOException) { /* Logger must not crash API requests. */ }
                catch (UnauthorizedAccessException) { }
            }
            var handler = MessageLogged;
            if (handler != null)
            {
                try { handler(line); }
                catch (ObjectDisposedException)
                {
                }
                catch (InvalidOperationException)
                {
                }
            }
        }
    }


}
