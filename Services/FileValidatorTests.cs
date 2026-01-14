using FinanzasPersonal.Core.Validation;
using FluentAssertions;
using Xunit;

namespace FinanzasPersonal.Tests.Core.Validation
{
    public class FileValidatorTests
    {
        [Theory]
        [InlineData("document.pdf", true)]
        [InlineData("data.csv", true)]
        [InlineData("notes.txt", true)]
        [InlineData("image.png", false)]
        [InlineData("script.exe", false)]
        public void ValidateFile_ExtensionCheck_ShouldWork(string fileName, bool expectedValid)
        {
            // Nota: ValidateFile verifica existencia física, por lo que probamos la lógica de extensión simulada
            // o probamos ValidateFileName si contiene la lógica de extensión, pero FileValidator.ValidateFile
            // hace todo junto. Para unit testing puro, refactorizaríamos para separar lógica de I/O.
            // Aquí probaremos ValidateFileName que es puro.
            
            // Act
            // Como ValidateFileName solo chequea caracteres inválidos y vacío, 
            // crearemos un test específico para la lógica de extensiones si fuera pública.
            // Dado que está dentro de ValidateFile, crearemos un archivo temporal para probar el flujo completo.
            
            var tempFile = Path.GetTempFileName();
            var testPath = Path.ChangeExtension(tempFile, Path.GetExtension(fileName));
            if (File.Exists(testPath)) File.Delete(testPath);
            File.Move(tempFile, testPath);

            try
            {
                // Act
                var result = FileValidator.ValidateFile(testPath);

                // Assert
                result.IsValid.Should().Be(expectedValid);
            }
            finally
            {
                if (File.Exists(testPath)) File.Delete(testPath);
            }
        }
    }
}