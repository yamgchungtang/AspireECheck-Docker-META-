using System.Collections.Concurrent;

namespace ApiTestClientBlazor.Services
{
    /// <summary>
    /// Tiny in-memory cache backing InGoingQuery.razor's "以檢視器開啟" (open in viewer) link: holds an
    /// attachment's already-decoded image bytes, keyed by a random Guid, so Program.cs's
    /// "/attachment-image/{id:guid}" endpoint can serve them over a real HTTP GET instead of navigating
    /// a browser tab directly to a data: URI. Some Chromium-based browsers render a data: URI opened via
    /// target="_blank" as a blank tab until the user manually refreshes it - this cache plus the
    /// endpoint exist purely to work around that, by giving the link a real URL to GET instead.
    ///
    /// Deliberately process-local and short-lived: entries are never written to disk and are lost on
    /// restart, which is fine since every entry is rebuilt from the same query results the next time the
    /// user searches. Capped at a small count with FIFO eviction so a long-running session querying many
    /// attachments can't grow this without bound; there's no "the user closed this image" signal to act
    /// on, so eviction is purely size-based rather than lifetime-based.
    /// </summary>
    public static class AttachmentImageCache
    {
        private const int MaxEntries = 300;

        private sealed record Entry(byte[] Bytes, string MimeType);

        private static readonly ConcurrentDictionary<Guid, Entry> _entries = new();
        private static readonly ConcurrentQueue<Guid> _order = new();

        public static Guid Store(byte[] bytes, string mimeType)
        {
            var id = Guid.NewGuid();
            _entries[id] = new Entry(bytes, mimeType);
            _order.Enqueue(id);

            while (_order.Count > MaxEntries && _order.TryDequeue(out var oldest))
            {
                _entries.TryRemove(oldest, out _);
            }

            return id;
        }

        public static bool TryGet(Guid id, out byte[] bytes, out string mimeType)
        {
            if (_entries.TryGetValue(id, out var entry))
            {
                bytes = entry.Bytes;
                mimeType = entry.MimeType;
                return true;
            }

            bytes = Array.Empty<byte>();
            mimeType = string.Empty;
            return false;
        }
    }
}
