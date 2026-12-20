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


[Fact]
public async Task SaveAsync_ValidJpeg_SavesSuccessfully()
{
    // Arrange
    await using var source = new MemoryStream();

    using (var image = new Image<Rgba32>(100, 100))
    {
        await image.SaveAsJpegAsync(source);
    }

    // Act
    var savedBytes = await SaveAndReadAsync(source, "photo.jpg");

    // Assert
    Assert.NotEmpty(savedBytes);

    using var saved = Image.Load(savedBytes);

    Assert.Equal(100, saved.Width);
    Assert.Equal(100, saved.Height);

    Assert.Equal((byte)0xFF, savedBytes[0]);
    Assert.Equal((byte)0xD8, savedBytes[1]);
    Assert.Equal((byte)0xFF, savedBytes[2]);
}

[Fact]
public async Task SaveAsync_ValidPng_SavesSuccessfully()
{
    // Arrange
    await using var source = new MemoryStream();

    using (var image = new Image<Rgba32>(100, 100))
    {
        await image.SaveAsPngAsync(source);
    }

    // Act
    var savedBytes = await SaveAndReadAsync(source, "photo.png");

    // Assert
    Assert.NotEmpty(savedBytes);

    using var saved = Image.Load(savedBytes);

    Assert.Equal(100, saved.Width);
    Assert.Equal(100, saved.Height);

    byte[] expectedSignature =
    {
        0x89, 0x50, 0x4E, 0x47,
        0x0D, 0x0A, 0x1A, 0x0A
    };

    Assert.Equal(
        expectedSignature,
        savedBytes.Take(8).ToArray());
}

[Fact]
public async Task SaveAsync_UnsupportedExtension_ThrowsArgumentException()
{
    // Arrange
    await using var source = new MemoryStream();

    using (var image = new Image<Rgba32>(100, 100))
    {
        await image.SaveAsJpegAsync(source);
    }

    // Act
    var exception = await Assert.ThrowsAsync<ArgumentException>(
        () => SaveAndReadAsync(source, "photo.gif"));

    // Assert
    Assert.Equal(
        "Only JPG and PNG photos are allowed.",
        exception.Message);
}

[Fact]
public async Task SaveAsync_FileExceedsMaxSize_ThrowsArgumentException()
{
    // Arrange
    const int maxFileSize = 5 * 1024 * 1024;

    await using var source = new MemoryStream(
        new byte[maxFileSize + 1]);

    // Act
    var exception = await Assert.ThrowsAsync<ArgumentException>(
        () => SaveAndReadAsync(source, "large.jpg"));

    // Assert
    Assert.Equal(
        "Photo must not exceed 5 MB.",
        exception.Message);
}

[Fact]
public async Task SaveAsync_MismatchedFileSignature_ThrowsArgumentException()
{
    // Arrange
    await using var source = new MemoryStream();

    using (var image = new Image<Rgba32>(100, 100))
    {
        await image.SaveAsJpegAsync(source);
    }

    // Act
    var exception = await Assert.ThrowsAsync<ArgumentException>(
        () => SaveAndReadAsync(source, "fake.png"));

    // Assert
    Assert.Equal(
        "The file content does not match its image type.",
        exception.Message);
}

[Fact]
public async Task SaveAsync_SameOriginalName_GeneratesUniqueFileNames()
{
    // Arrange
    var root = Path.Combine(
        Path.GetTempPath(),
        "uhm-photos-" + Guid.NewGuid().ToString("N"));

    Directory.CreateDirectory(root);

    try
    {
        var service = new PhotoStorageService(
            new TestWebHostEnvironment(root));

        await using var source = new MemoryStream();

        using (var image = new Image<Rgba32>(100, 100))
        {
            await image.SaveAsJpegAsync(source);
        }

        // Act
        source.Position = 0;

        var firstPath = await service.SaveAsync(
            source, "photo.jpg");

        source.Position = 0;

        var secondPath = await service.SaveAsync(
            source, "photo.jpg");

        // Assert
        Assert.NotEqual(firstPath, secondPath);

        Assert.StartsWith("/uploads/reports/", firstPath);
        Assert.StartsWith("/uploads/reports/", secondPath);

        Assert.EndsWith(".jpg", firstPath);
        Assert.EndsWith(".jpg", secondPath);

        Assert.True(Guid.TryParseExact(
            Path.GetFileNameWithoutExtension(firstPath),
            "N",
            out _));

        Assert.True(Guid.TryParseExact(
            Path.GetFileNameWithoutExtension(secondPath),
            "N",
            out _));

        var uploadsFolder = Path.Combine(
            root, "wwwroot", "uploads", "reports");

        Assert.True(File.Exists(Path.Combine(
            uploadsFolder, Path.GetFileName(firstPath))));

        Assert.True(File.Exists(Path.Combine(
            uploadsFolder, Path.GetFileName(secondPath))));

        Assert.Equal(
            2, Directory.GetFiles(uploadsFolder).Length);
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
