using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace FinanzasPersonal.Services
{
    public class SessionState
    {
        public List<string> Queue { get; set; } = new List<string>();
        public List<string> Completed { get; set; } = new List<string>();
        public List<string> Failed { get; set; } = new List<string>();
        public int CurrentIndex { get; set; } = 0;
    }

    public static class SessionStateService
    {
        private static readonly string _statePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "session_state.json");

        public static SessionState LoadState()
        {
            if (!File.Exists(_statePath))
            {
                return new SessionState();
            }

            try
            {
                var json = File.ReadAllText(_statePath);
                return JsonSerializer.Deserialize<SessionState>(json) ?? new SessionState();
            }
            catch
            {
                return new SessionState();
            }
        }

        public static void SaveState(SessionState state)
        {
            var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_statePath, json);
        }
    }
}