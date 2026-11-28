using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Services
{
    // Development storage on local disk. Swap for an Azure Blob / S3 IFileStorage in production.
    public class LocalFileStorage : IFileStorage
    {
        private readonly string _root;

        public LocalFileStorage(IConfiguration config, IWebHostEnvironment env)
        {
            var configured = config["Storage:ReceiptsRoot"];
            _root = Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(env.ContentRootPath, "uploads", "receipts")
                : configured);
            Directory.CreateDirectory(_root);
        }

        public async Task<string> SaveAsync(string folder, string extension, byte[] content, CancellationToken ct = default)
        {
            var key = $"{folder.Trim('/')}/{Guid.NewGuid():N}{extension}";
            var fullPath = Resolve(key);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            await File.WriteAllBytesAsync(fullPath, content, ct);
            return key;
        }

        public async Task<byte[]?> ReadAsync(string key, CancellationToken ct = default)
        {
            var fullPath = Resolve(key);
            return File.Exists(fullPath) ? await File.ReadAllBytesAsync(fullPath, ct) : null;
        }

        public Task DeleteAsync(string key, CancellationToken ct = default)
        {
            var fullPath = Resolve(key);
            if (File.Exists(fullPath)) File.Delete(fullPath);
            return Task.CompletedTask;
        }

        // Refuses any key that would escape the receipts folder (path traversal).
        private string Resolve(string key)
        {
            var fullPath = Path.GetFullPath(Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar)));
            if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Invalid storage key.");
            return fullPath;
        }
    }
}
