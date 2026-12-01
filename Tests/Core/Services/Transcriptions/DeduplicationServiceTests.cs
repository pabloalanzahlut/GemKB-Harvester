using KdpMasterSuite.Core.Interfaces;
using KdpMasterSuite.Core.Models;
using KdpMasterSuite.Services.Transcriptions;
using Moq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace KdpMasterSuite.Tests.Core.Services.Transcriptions
{
    public class DeduplicationServiceTests
    {
        private readonly Mock<IKnowledgeBaseRepository> _repositoryMock;
        private readonly DeduplicationService _service;

        public DeduplicationServiceTests()
        {
            _repositoryMock = new Mock<IKnowledgeBaseRepository>();
            _service = new DeduplicationService(_repositoryMock.Object);
        }

        #region ComputeMd5 Tests

        [Theory]
        [InlineData("", "d41d8cd98f00b204e9800998ecf8427e")] // Empty string MD5
        [InlineData("hello", "5d41402abc4b2a76b9719d911017c592")]
        [InlineData("Hello World", "b10a8db164e0754105b7a99be72e3fe5")]
        [InlineData("test content", "6ae999552d0b2c9024498916c20f7ee9")]
        public async Task ComputeMd5Async_KnownInputs_CorrectHash(string input, string expectedHash)
        {
            var result = await _service.ComputeMd5Async(input);

            Assert.Equal(expectedHash, result);
        }

        [Fact]
        public async Task ComputeMd5Async_SameInput_SameHash()
        {
            var input = "Test content for hashing";
            
            var hash1 = await _service.ComputeMd5Async(input);
            var hash2 = await _service.ComputeMd5Async(input);

            Assert.Equal(hash1, hash2);
        }

        [Fact]
        public async Task ComputeMd5Async_DifferentInput_DifferentHash()
        {
            var input1 = "Test content A";
            var input2 = "Test content B";
            
            var hash1 = await _service.ComputeMd5Async(input1);
            var hash2 = await _service.ComputeMd5Async(input2);

            Assert.NotEqual(hash1, hash2);
        }

        [Fact]
        public async Task ComputeMd5Async_UnicodeContent_HashedCorrectly()
        {
            var input = "こんにちは世界"; // Japanese
            
            var result = await _service.ComputeMd5Async(input);

            Assert.NotNull(result);
            Assert.Equal(32, result.Length);
            Assert.True(result.All(c => System.Uri.IsHexDigit(c)));
        }

        [Fact]
        public async Task ComputeMd5Async_LargeContent_HashedQuickly()
        {
            var input = new string('x', 100000); // 100KB of x's
            
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.ComputeMd5Async(input);
            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds < 100, $"Hashing took {sw.ElapsedMilliseconds}ms");
            Assert.NotNull(result);
        }

        #endregion

        #region Stream Hashing Tests

        [Fact]
        public async Task ComputeMd5FromStreamAsync_MemoryStream_CorrectHash()
        {
            var content = "Test stream content";
            var bytes = Encoding.UTF8.GetBytes(content);
            using var stream = new MemoryStream(bytes);

            var result = await _service.ComputeMd5FromStreamAsync(stream);
            var directHash = await _service.ComputeMd5Async(content);

            Assert.Equal(directHash, result);
        }

        [Fact]
        public async Task ComputeMd5FromStreamAsync_EmptyStream_EmptyHash()
        {
            using var stream = new MemoryStream();

            var result = await _service.ComputeMd5FromStreamAsync(stream);

            Assert.Equal("d41d8cd98f00b204e9800998ecf8427e", result); // Empty MD5
        }

        [Fact]
        public async Task ComputeMd5FromStreamAsync_LargeStream_Efficient()
        {
            var largeContent = new string('x', 1000000); // 1MB
            var bytes = Encoding.UTF8.GetBytes(largeContent);
            using var stream = new MemoryStream(bytes);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.ComputeMd5FromStreamAsync(stream);
            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds < 500, $"Stream hashing took {sw.ElapsedMilliseconds}ms");
            Assert.NotNull(result);
        }

        [Fact]
        public async Task ComputeMd5FromStreamAsync_NonSeekableStream_Works()
        {
            var content = "Non-seekable stream test";
            var bytes = Encoding.UTF8.GetBytes(content);
            
            // Create a non-seekable stream wrapper
            using var baseStream = new MemoryStream(bytes);
            using var nonSeekableStream = new NonSeekableStreamWrapper(baseStream);

            var result = await _service.ComputeMd5FromStreamAsync(nonSeekableStream);

            Assert.NotNull(result);
            Assert.Equal(32, result.Length);
        }

        #endregion

        #region Duplicate Detection Tests

        [Fact]
        public async Task IsDuplicateAsync_ContentExists_ReturnsTrue()
        {
            var content = "Existing content";
            var checksum = await _service.ComputeMd5Async(content);
            
            _repositoryMock.Setup(r => r.ExistsByChecksumAsync(checksum))
                .ReturnsAsync(true);

            var result = await _service.IsDuplicateAsync(content);

            Assert.True(result);
        }

        [Fact]
        public async Task IsDuplicateAsync_ContentNotExists_ReturnsFalse()
        {
            var content = "New unique content";
            var checksum = await _service.ComputeMd5Async(content);
            
            _repositoryMock.Setup(r => r.ExistsByChecksumAsync(checksum))
                .ReturnsAsync(false);

            var result = await _service.IsDuplicateAsync(content);

            Assert.False(result);
        }

        [Fact]
        public async Task IsDuplicateAsync_EmptyContent_ReturnsFalse()
        {
            var result = await _service.IsDuplicateAsync(string.Empty);

            Assert.False(result);
        }

        [Fact]
        public async Task IsDuplicateChecksumAsync_ChecksumExists_ReturnsTrue()
        {
            var checksum = "abc123def456";
            
            _repositoryMock.Setup(r => r.ExistsByChecksumAsync(checksum))
                .ReturnsAsync(true);

            var result = await _service.IsDuplicateChecksumAsync(checksum);

            Assert.True(result);
        }

        [Fact]
        public async Task IsDuplicateChecksumAsync_NullOrEmpty_ReturnsFalse()
        {
            Assert.False(await _service.IsDuplicateChecksumAsync(null!));
            Assert.False(await _service.IsDuplicateChecksumAsync(string.Empty));
        }

        #endregion

        #region Duplicate Count Tests

        [Fact]
        public async Task GetDuplicateCountAsync_NoDuplicates_ReturnsZero()
        {
            var checksum = "unique123";
            
            _repositoryMock.Setup(r => r.GetByChecksumAsync(checksum))
                .ReturnsAsync(System.Array.Empty<KnowledgeEntry>());

            var count = await _service.GetDuplicateCountAsync(checksum);

            Assert.Equal(0, count);
        }

        [Fact]
        public async Task GetDuplicateCountAsync_OneDuplicate_ReturnsOne()
        {
            var checksum = "duplicate456";
            var entry = new KnowledgeEntry { Id = 1, ChecksumMd5 = checksum };
            
            _repositoryMock.Setup(r => r.GetByChecksumAsync(checksum))
                .ReturnsAsync(new[] { entry });

            var count = await _service.GetDuplicateCountAsync(checksum);

            Assert.Equal(1, count);
        }

        [Fact]
        public async Task GetDuplicateCountAsync_MultipleDuplicates_ReturnsCount()
        {
            var checksum = "manyduplicates";
            var entries = new[]
            {
                new KnowledgeEntry { Id = 1, ChecksumMd5 = checksum },
                new KnowledgeEntry { Id = 2, ChecksumMd5 = checksum },
                new KnowledgeEntry { Id = 3, ChecksumMd5 = checksum }
            };
            
            _repositoryMock.Setup(r => r.GetByChecksumAsync(checksum))
                .ReturnsAsync(entries);

            var count = await _service.GetDuplicateCountAsync(checksum);

            Assert.Equal(3, count);
        }

        [Fact]
        public async Task GetDuplicateCountAsync_NullChecksum_ReturnsZero()
        {
            var count = await _service.GetDuplicateCountAsync(null!);

            Assert.Equal(0, count);
        }

        #endregion

        #region Collision Resistance Tests (0% false positives)

        [Fact]
        public async Task ComputeMd5Async_SimilarContent_DifferentHashes()
        {
            // These are similar but should have different hashes
            var inputs = new[]
            {
                "Hello world",
                "hello world", // Different case
                "Hello World", // Different case
                "Hello  world", // Extra space
                "Hello world ", // Trailing space
                "Hello world!", // Punctuation
            };

            var hashes = new System.Collections.Generic.HashSet<string>();
            foreach (var input in inputs)
            {
                var hash = await _service.ComputeMd5Async(input);
                hashes.Add(hash);
            }

            // All should be unique
            Assert.Equal(inputs.Length, hashes.Count);
        }

        [Fact]
        public async Task ComputeMd5Async_UnicodeVariations_DifferentHashes()
        {
            // NFC vs NFD forms
            var nfc = "café".Normalize(NormalizationForm.FormC);
            var nfd = "café".Normalize(NormalizationForm.FormD);
            
            var hashNfc = await _service.ComputeMd5Async(nfc);
            var hashNfd = await _service.ComputeMd5Async(nfd);

            Assert.NotEqual(hashNfc, hashNfd);
        }

        #endregion

        #region File Hashing Tests

        [Fact]
        public async Task ComputeMd5FromFileAsync_ExistingFile_ReturnsHash()
        {
            var tempFile = System.IO.Path.GetTempFileName();
            try
            {
                var content = "File test content";
                await System.IO.File.WriteAllTextAsync(tempFile, content);

                var fileHash = await _service.ComputeMd5FromFileAsync(tempFile);
                var contentHash = await _service.ComputeMd5Async(content);

                Assert.Equal(contentHash, fileHash);
            }
            finally
            {
                System.IO.File.Delete(tempFile);
            }
        }

        [Fact]
        public async Task ComputeMd5FromFileAsync_NonExistingFile_ThrowsException()
        {
            var nonExistingFile = @"C:\non\existing\file.txt";

            await Assert.ThrowsAsync<System.IO.FileNotFoundException>(
                async () => await _service.ComputeMd5FromFileAsync(nonExistingFile));
        }

        #endregion
    }

    // Helper class for non-seekable stream testing
    public class NonSeekableStreamWrapper : Stream
    {
        private readonly Stream _baseStream;

        public NonSeekableStreamWrapper(Stream baseStream)
        {
            _baseStream = baseStream;
        }

        public override bool CanRead => _baseStream.CanRead;
        public override bool CanSeek => false; // Key: non-seekable
        public override bool CanWrite => false;
        public override long Length => throw new System.NotSupportedException();
        public override long Position 
        { 
            get => throw new System.NotSupportedException(); 
            set => throw new System.NotSupportedException(); 
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            return _baseStream.Read(buffer, offset, count);
        }

        public override void Flush() => _baseStream.Flush();
        public override long Seek(long offset, SeekOrigin origin) => throw new System.NotSupportedException();
        public override void SetLength(long value) => throw new System.NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new System.NotSupportedException();
    }
}
