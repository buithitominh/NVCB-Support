using Microsoft.EntityFrameworkCore;
using NVCBManagement.Common;
using NVCBManagement.Models;
using System.Security.Cryptography;
using System.Text;

namespace NVCBManagement.Services
{
    public interface IUrlMappingService
    {
        Task<string> CreateOrGetCodeAsync(string realPath, DateTimeOffset? expires = null, string? createdBy = null);
        Task<UrlMapping?> ResolveAsync(string code, bool countClick = true);
    }

    // Services/UrlMappingService.cs
    public class UrlMappingService : IUrlMappingService
    {
        private readonly AppDbContext _db;
        private static readonly char[] Base62 = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz".ToCharArray();
        private readonly RandomNumberGenerator _rng = RandomNumberGenerator.Create();

        public UrlMappingService(AppDbContext db) => _db = db;

        public async Task<string> CreateOrGetCodeAsync(string realPath, DateTimeOffset? expires = null, string? createdBy = null)
        {
            if (!IsLocalPath(realPath)) throw new ArgumentException("RealPath must be a local path that starts with '/'.");
            string code;
            do { code = GenCode(10); } while (await _db.UrlMappings.AnyAsync(x => x.Code == code));

            var m = new UrlMapping
            {
                Code = code,
                RealPath = realPath,
                ExpiresAt = expires,
                CreatedBy = createdBy,
                IsActive = true
            };
            _db.UrlMappings.Add(m);
            await _db.SaveChangesAsync();
            return code;
        }

        public async Task<UrlMapping?> ResolveAsync(string code, bool countClick = true)
        {
            var m = await _db.UrlMappings.FirstOrDefaultAsync(x => x.Code == code);
            if (m is null || !m.IsActive) return null;
            if (m.ExpiresAt.HasValue && m.ExpiresAt.Value < DateTimeOffset.UtcNow) return null;

            if (countClick)
            {
                m.Clicks++;
                await _db.SaveChangesAsync();
            }
            return m;
        }

        private string GenCode(int len)
        {
            var bytes = new byte[len];
            _rng.GetBytes(bytes);
            var sb = new StringBuilder(len);
            foreach (var b in bytes) sb.Append(Base62[b % Base62.Length]);
            return sb.ToString();
        }

        private static bool IsLocalPath(string p)
            => !string.IsNullOrWhiteSpace(p) && p.StartsWith('/') && !p.StartsWith("//") && !p.Contains("://");
    }
}
