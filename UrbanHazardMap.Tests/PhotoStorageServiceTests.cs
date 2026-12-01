using System.Text;
using Xunit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using SixLabors.ImageSharp;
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
