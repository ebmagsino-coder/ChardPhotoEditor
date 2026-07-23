using ChardPhotoEditor.Core.Abstractions;
using ChardPhotoEditor.Core.BusinessLogic;
using ChardPhotoEditor.Core.Domain;

namespace ChardPhotoEditor.Tests.Infrastructure;

/// <summary>
/// Tests for the PhotoLibrary component: upload validation (BR8.1-BR8.4).
/// Uses test doubles for repositories and renderer to test business logic in isolation.
/// Repository-layer integration tests against MSSQL are in the Build and Test phase.
/// </summary>
public sealed class PhotoLibraryTests
{
    private static (PhotoLibrary lib, InMemoryPhotoRepo repo) CreatePhotoLibrary()
    {
        var repo = new InMemoryPhotoRepo();
        var renderer = new FakeRenderer();
        var lib = new PhotoLibrary(repo, renderer);
        return (lib, repo);
    }

    // Valid JPEG magic bytes for testing
    private static byte[] ValidJpeg => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 }.Concat(new byte[100]).ToArray();

    // Valid PNG magic bytes
    private static byte[] ValidPng => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.Concat(new byte[100]).ToArray();

    [Fact]
    public async Task UploadPhoto_ValidJpeg_Succeeds()
    {
        var (lib, repo) = CreatePhotoLibrary();
        var photo = await lib.UploadPhotoAsync(Guid.NewGuid(), ValidJpeg, "test.jpg", "image/jpeg");

        Assert.NotEqual(Guid.Empty, photo.PhotoId);
        Assert.Single(repo.Store);
    }

    [Fact]
    public async Task UploadPhoto_ValidPng_Succeeds()
    {
        var (lib, _) = CreatePhotoLibrary();
        var photo = await lib.UploadPhotoAsync(Guid.NewGuid(), ValidPng, "test.png", "image/png");
        Assert.Equal("image/png", photo.OriginalContentType);
    }

    [Fact]
    public async Task UploadPhoto_EmptyFile_Throws()
    {
        var (lib, _) = CreatePhotoLibrary();
        await Assert.ThrowsAsync<ValidationException>(
            () => lib.UploadPhotoAsync(Guid.NewGuid(), [], "empty.jpg", "image/jpeg"));
    }

    [Fact]
    public async Task UploadPhoto_TooLarge_Throws()
    {
        var (lib, _) = CreatePhotoLibrary();
        var huge = new byte[26 * 1024 * 1024]; // 26 MB, over 25 MB limit
        huge[0] = 0xFF; huge[1] = 0xD8; huge[2] = 0xFF; // JPEG header
        await Assert.ThrowsAsync<ValidationException>(
            () => lib.UploadPhotoAsync(Guid.NewGuid(), huge, "big.jpg", "image/jpeg"));
    }

    [Fact]
    public async Task UploadPhoto_UnsupportedFormat_Throws()
    {
        var (lib, _) = CreatePhotoLibrary();
        var bmpData = new byte[] { 0x42, 0x4D, 0x00, 0x00 }.Concat(new byte[100]).ToArray(); // BMP magic
        await Assert.ThrowsAsync<ValidationException>(
            () => lib.UploadPhotoAsync(Guid.NewGuid(), bmpData, "test.bmp", "image/bmp"));
    }

    [Fact]
    public async Task UploadPhoto_FakeExtensionReallyExe_Throws()
    {
        var (lib, _) = CreatePhotoLibrary();
        // MZ header (Windows executable), renamed to .jpg
        var exeData = new byte[] { 0x4D, 0x5A, 0x00, 0x00 }.Concat(new byte[100]).ToArray();
        await Assert.ThrowsAsync<ValidationException>(
            () => lib.UploadPhotoAsync(Guid.NewGuid(), exeData, "malicious.jpg", "image/jpeg"));
    }

    [Fact]
    public async Task DeletePhoto_RemovesFromStore()
    {
        var (lib, repo) = CreatePhotoLibrary();
        var photo = await lib.UploadPhotoAsync(Guid.NewGuid(), ValidJpeg, "test.jpg", "image/jpeg");
        await lib.DeletePhotoAsync(photo.PhotoId);
        Assert.Empty(repo.Store);
    }

    // --- Test doubles ---

    private sealed class InMemoryPhotoRepo : IPhotoRepository
    {
        public Dictionary<Guid, Photo> Store { get; } = new();

        public Task<Photo?> GetByIdAsync(Guid photoId, CancellationToken ct = default) =>
            Task.FromResult(Store.GetValueOrDefault(photoId));

        public Task<IReadOnlyList<Photo>> ListByOwnerAsync(Guid ownerUserId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Photo>>(Store.Values.Where(p => p.OwnerUserId == ownerUserId).ToList());

        public Task AddAsync(Photo photo, CancellationToken ct = default)
        {
            Store[photo.PhotoId] = photo;
            return Task.CompletedTask;
        }

        public Task UpdateCurrentEditStateAsync(Guid photoId, EditState newState, CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid photoId, CancellationToken ct = default)
        {
            Store.Remove(photoId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeRenderer : IImageRenderer
    {
        public Task<byte[]> RenderFinalAsync(byte[] originalImageData, EditState editState, RenderOptions options, CancellationToken ct = default) =>
            Task.FromResult(new byte[] { 0x01, 0x02, 0x03 });

        public Task<byte[]> GenerateThumbnailAsync(byte[] originalImageData, string originalContentType, CancellationToken ct = default) =>
            Task.FromResult(new byte[] { 0xFF, 0xD8, 0xFF }); // fake thumbnail

        public Task<(int Width, int Height)> GetImageDimensionsAsync(byte[] imageData, CancellationToken ct = default) =>
            Task.FromResult((800, 600));
    }
}
