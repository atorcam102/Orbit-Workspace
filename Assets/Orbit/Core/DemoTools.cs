using System;

namespace Orbit.Core
{
    public static class DemoTools
    {
        // This is the entire command set. No shell, process execution or path expansion.
        public static string Command(string input, CodeBuffer file)
        {
            string command = input.Trim();
            if (command.StartsWith("echo ", StringComparison.OrdinalIgnoreCase))
                return command.Substring(5);

            switch (command.ToLowerInvariant())
            {
                case "help": return "ls    cat    stats    todo\necho <text>    clear";
                case "ls": return CodeBuffer.FileName;
                case "cat":
                case "cat beacon.cs": return file.Text;
                case "stats": return file.Summary;
                case "todo": return file.Review();
                case "clear": return "";
                default: return "Unknown command. Type help.";
            }
        }

        public static string Reply(string input, CodeBuffer file)
        {
            string query = input.ToLowerInvariant();
            if (query.Contains("todo") || query.Contains("review"))
                return file.Review();
            if (query.Contains("stats") || query.Contains("lines"))
                return file.Summary;
            if (query.Contains("explain") && file.Text == CodeBuffer.Sample)
                return "Beacon turns around its local Y axis. Multiplying speed by Time.deltaTime keeps rotation consistent as the frame rate changes.";
            return "Demo mode can review TODOs, count lines and explain the starter sample. Switch to Ollama for other questions.";
        }
    }
}
