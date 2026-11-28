using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Interfaces
{
    // Receipts sit behind this so local disk can later become Azure Blob or S3 without touching services.
    public interface IFileStorage
    {
        // Returns an opaque storage key such as "claims/5/3f2a....pdf".
        Task<string> SaveAsync(string folder, string extension, byte[] content, CancellationToken ct = default);
        Task<byte[]?> ReadAsync(string key, CancellationToken ct = default);
        Task DeleteAsync(string key, CancellationToken ct = default);
    }
}
