using System.Text;
using Xunit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Png.Chunks;
using SixLabors.ImageSharp.Metadata.Profiles.Iptc;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;
using UrbanHazardMap.Infrastructure;

namespace UrbanHazardMap.Tests
{
    public class PhotoStorageServiceTests
    {
        [Fact]
        public async Task SaveAsync_StripsExifAndAppliesOrientation()
        {
            var root = Path.Combine(Path.GetTempPath(), "uhm-photos-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);

            try
            {
                await using var source = new MemoryStream();
                using (var image = new Image<Rgba32>(8, 20))
                {
                    var exif = new ExifProfile();
                    exif.SetValue(ExifTag.Make, "SecretCamera");
                    exif.SetValue(ExifTag.GPSLatitudeRef, "N");
                    exif.SetValue(ExifTag.Orientation, (ushort)6);
                    image.Metadata.ExifProfile = exif;
                    await image.SaveAsJpegAsync(source);
                }

                source.Position = 0;
                Assert.Contains("SecretCamera", Encoding.Latin1.GetString(source.ToArray()), StringComparison.Ordinal);

                source.Position = 0;
                var service = new PhotoStorageService(new TestWebHostEnvironment(root));
                var storedPath = await service.SaveAsync(source, "phone.jpg");

                var savedFile = Path.Combine(root, "wwwroot", "uploads", "reports", Path.GetFileName(storedPath));
                var savedBytes = await File.ReadAllBytesAsync(savedFile);
                Assert.DoesNotContain("SecretCamera", Encoding.Latin1.GetString(savedBytes), StringComparison.Ordinal);

                using var saved = await Image.LoadAsync(new MemoryStream(savedBytes));
                Assert.Null(saved.Metadata.ExifProfile);
                Assert.Equal(20, saved.Width);
                Assert.Equal(8, saved.Height);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        [Fact]
        public async Task SaveAsync_RemovesIptcFromJpeg()
        {
            await using var source = new MemoryStream();
            using (var image = new Image<Rgba32>(8, 8))
            {
                var iptc = new IptcProfile();
                iptc.SetValue(IptcTag.City, "SecretCity");
                image.Metadata.IptcProfile = iptc;
                await image.SaveAsJpegAsync(source);
            }

            var saved = await SaveAndReadAsync(source, "phone.jpg");

            Assert.Contains("SecretCity", Encoding.Latin1.GetString(source.ToArray()), StringComparison.Ordinal);
            Assert.DoesNotContain("SecretCity", Encoding.Latin1.GetString(saved), StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaveAsync_RemovesTextMetadataFromPng()
        {
            await using var source = new MemoryStream();
            using (var image = new Image<Rgba32>(8, 8))
            {
                image.Metadata.GetPngMetadata().TextData.Add(new PngTextData("Author", "SecretAuthor", string.Empty, string.Empty));
                await image.SaveAsPngAsync(source);
            }

            var saved = await SaveAndReadAsync(source, "picture.png");

            Assert.Contains("SecretAuthor", Encoding.Latin1.GetString(source.ToArray()), StringComparison.Ordinal);
            Assert.DoesNotContain("SecretAuthor", Encoding.Latin1.GetString(saved), StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaveAsync_DamagedImage_ThrowsArgumentException()
        {
            await using var source = new MemoryStream();
            using (var image = new Image<Rgba32>(64, 64))
            {
                await using var whole = new MemoryStream();
                await image.SaveAsPngAsync(whole);
                source.Write(whole.ToArray(), 0, 40);
            }

            source.Position = 0;
            var root = Path.Combine(Path.GetTempPath(), "uhm-photos-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);

            try
            {
                var service = new PhotoStorageService(new TestWebHostEnvironment(root));
                await Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync(source, "broken.png"));
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
        }

        private static async Task<byte[]> SaveAndReadAsync(MemoryStream source, string fileName)
        {
            var root = Path.Combine(Path.GetTempPath(), "uhm-photos-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);

            try
            {
                source.Position = 0;
                var service = new PhotoStorageService(new TestWebHostEnvironment(root));
                var storedPath = await service.SaveAsync(source, fileName);
                return await File.ReadAllBytesAsync(Path.Combine(root, "wwwroot", "uploads", "reports", Path.GetFileName(storedPath)));
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
        }

        private sealed class TestWebHostEnvironment : IWebHostEnvironment
        {
            public TestWebHostEnvironment(string contentRoot)
            {
                ContentRootPath = contentRoot;
                WebRootPath = Path.Combine(contentRoot, "wwwroot");
                ApplicationName = "UrbanHazardMap.Tests";
                EnvironmentName = "Development";
                ContentRootFileProvider = new NullFileProvider();
                WebRootFileProvider = new NullFileProvider();
            }

            public string ApplicationName { get; set; }

            public IFileProvider ContentRootFileProvider { get; set; }

            public string ContentRootPath { get; set; }

            public string EnvironmentName { get; set; }

            public IFileProvider WebRootFileProvider { get; set; }

            public string WebRootPath { get; set; }
        }
    }
}
