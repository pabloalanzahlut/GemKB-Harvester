using FinanzasPersonal.Core.Validation;
using FluentAssertions;
using Xunit;

namespace FinanzasPersonal.Tests.Core.Validation
{
    public class TransactionValidatorTests
    {
        [Theory]
        [InlineData(-100, false)]
        [InlineData(0, false)]
        [InlineData(0.001, false)] // Menor al mínimo
        [InlineData(100, true)]
        [InlineData(100.50, true)]
        [InlineData(100.555, false)] // Más de 2 decimales
        public void ValidateAmount_ShouldReturnExpectedResult(decimal amount, bool expectedIsValid)
        {
            // Act
            var result = TransactionValidator.ValidateAmount(amount, false);

            // Assert
            result.IsValid.Should().Be(expectedIsValid);
        }

        [Fact]
        public void ValidateDescription_WithEmptyDescription_ShouldBeInvalid()
        {
            // Act
            var result = TransactionValidator.ValidateDescription("");

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.Contains("no puede estar vacía"));
        }

        [Fact]
        public void ValidateDescription_WithDangerousCharacters_ShouldBeInvalid()
        {
            // Act
            var result = TransactionValidator.ValidateDescription("<script>alert('xss')</script>");

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.Contains("caracteres no permitidos"));
        }

        [Fact]
        public void ValidateDate_WithFutureDate_ShouldBeInvalid()
        {
            // Arrange
            var futureDate = System.DateTime.Now.AddDays(2);

            // Act
            var result = TransactionValidator.ValidateDate(futureDate);

            // Assert
            result.IsValid.Should().BeFalse();
        }
    }
}