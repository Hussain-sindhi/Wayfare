using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Constants
{
    public static class ReceiptRules
    {
        public static readonly string[] AllowedExtensions = { ".pdf", ".jpg", ".jpeg", ".png" };

        // The file's first bytes must match its extension, so a renamed .exe or .txt is refused.
        public static bool MatchesSignature(string extension, byte[] content) => extension switch
        {
            ".pdf" => StartsWith(content, 0x25, 0x50, 0x44, 0x46),
            ".png" => StartsWith(content, 0x89, 0x50, 0x4E, 0x47),
            ".jpg" or ".jpeg" => StartsWith(content, 0xFF, 0xD8, 0xFF),
            _ => false
        };

        public static string ContentTypeFor(string extension) => extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            _ => "image/jpeg"
        };

        private static bool StartsWith(byte[] content, params byte[] signature) =>
            content.Length >= signature.Length && content.AsSpan(0, signature.Length).SequenceEqual(signature);
    }
}
