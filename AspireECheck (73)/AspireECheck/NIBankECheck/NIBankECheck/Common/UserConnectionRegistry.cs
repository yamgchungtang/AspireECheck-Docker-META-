using System.Collections.Concurrent;

namespace NIBankECheck.Services
{
    /// <summary>
    /// 管理 username 與 SignalR connectionId 對應關係（執行緒安全）
    /// </summary>
    public interface IUserConnectionRegistry
    {
        void Register(string username, string connectionId);
        void UnregisterByConnectionId(string connectionId);
        void Unregister(string username, string connectionId);
        IReadOnlyCollection<string> GetConnections(string username);
        string? GetUserByConnectionId(string connectionId);
    }

    /// <summary>
    /// 預設實作：支援一個使用者多連線（多分頁/多裝置）
    /// </summary>
    public class UserConnectionRegistry : IUserConnectionRegistry
    {
        // username -> connectionId set
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> _userToConnections = new();

        // connectionId -> username
        private readonly ConcurrentDictionary<string, string> _connectionToUser = new();

        public void Register(string username, string connectionId)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(connectionId))
                return;

            var set = _userToConnections.GetOrAdd(username, _ => new ConcurrentDictionary<string, byte>());
            set[connectionId] = 0;
            _connectionToUser[connectionId] = username;
        }

        public void UnregisterByConnectionId(string connectionId)
        {
            if (string.IsNullOrWhiteSpace(connectionId))
                return;

            if (_connectionToUser.TryRemove(connectionId, out var username) &&
                _userToConnections.TryGetValue(username, out var set))
            {
                set.TryRemove(connectionId, out _);
                if (set.IsEmpty) _userToConnections.TryRemove(username, out _);
            }
        }

        public void Unregister(string username, string connectionId)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(connectionId))
                return;

            _connectionToUser.TryRemove(connectionId, out _);

            if (_userToConnections.TryGetValue(username, out var set))
            {
                set.TryRemove(connectionId, out _);
                if (set.IsEmpty) _userToConnections.TryRemove(username, out _);
            }
        }

        public IReadOnlyCollection<string> GetConnections(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return Array.Empty<string>();

            return _userToConnections.TryGetValue(username, out var set)
                ? set.Keys.ToArray()
                : Array.Empty<string>();
        }

        public string? GetUserByConnectionId(string connectionId)
        {
            return _connectionToUser.TryGetValue(connectionId, out var username)
                ? username
                : null;
        }
    }
}