using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using SkiaSharp;
using SinirliCarsi.Domain.Exceptions;
using SinirliCarsi.Infrastructure.Services;
using Xunit;

namespace SinirliCarsi.IntegrationTests;

public class PasswordAndImageTests
{
    [Fact]
    public void Passwords_RoundTrip_WithIndependentSalts()
    {
        var hasher = new PasswordHasher();
        const string password = "Test-only password 2026!";
        var first = hasher.Hash(password);
        var second = hasher.Hash(password);
        first.Should().NotBe(second);
        hasher.Verify(password, first).Should().BeTrue();
        hasher.Verify(password, second).Should().BeTrue();
        hasher.Verify("wrong password", first).Should().BeFalse();
        hasher.Verify(password, "not-a-password-hash").Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("short")]
    public void JwtConfiguration_RejectsMissingOrShortKeys(string? secret)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Jwt:Secret"] = secret }).Build();
        Action getKey = () => JwtConfiguration.GetSigningSecret(config);
        getKey.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("<html><script>alert(1)</script></html>")]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'></svg>")]
    [InlineData("not an image")]
    public void ImageUpload_RejectsNonImageContent(string content)
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(content));
        Action normalize = () => ProductImageValidator.Normalize(input, input.Length);
        normalize.Should().Throw<DomainException>();
    }

    [Fact]
    public void ImageUpload_NormalizesValidPngToWebP()
    {
        using var bitmap = new SKBitmap(20, 20);
        bitmap.Erase(SKColors.Teal);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using var input = new MemoryStream(png.ToArray());
        var output = ProductImageValidator.Normalize(input, input.Length);
        using var data = SKData.CreateCopy(output);
        using var codec = SKCodec.Create(data);
        codec.EncodedFormat.Should().Be(SKEncodedImageFormat.Webp);
        codec.Info.Width.Should().Be(20);
        codec.Info.Height.Should().Be(20);
    }

    [Fact]
    public void ImageUpload_RejectsOversizeInputBeforeDecode()
    {
        using var input = new MemoryStream(new byte[1]);
        Action normalize = () => ProductImageValidator.Normalize(input, ProductImageValidator.MaxBytes + 1L);
        normalize.Should().Throw<DomainException>();
    }
}
