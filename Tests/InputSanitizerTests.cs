using Xunit;
using FinanzasPersonal.Core.Security;

namespace FinanzasPersonal.Tests.Core.Security
{
    public class InputSanitizerTests
    {
        [Theory]
        [InlineData("<script>alert('xss')</script>", "alert('xss')")]
        [InlineData("Normal Text", "Normal Text")]
        [InlineData("DROP TABLE Users;--", "DROP TABLE Users")]
        [InlineData("Select * From Users /* comment */", "Select * From Users ")]
        public void SanitizeText_RemovesDangerousPatterns(string input, string expected)
        {
            // Act
            var result = InputSanitizer.SanitizeText(input);

            // Assert
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(100, true)]
        [InlineData(0, true)]
        [InlineData(-1, false)] // No negativos
        [InlineData(1000000001, false)] // Límite superior excedido
        public void ValidateAmount_ChecksRanges(decimal amount, bool expected)
        {
            // Act
            var result = InputSanitizer.ValidateAmount(amount);

            // Assert
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("Food", true)]
        [InlineData("Invalid@Category", false)] // Caracteres especiales no permitidos
        public void ValidateCategory_EnforcesRegex(string category, bool expected)
        {
            var result = InputSanitizer.ValidateCategory(category);
            Assert.Equal(expected, result);
        }
    }
}