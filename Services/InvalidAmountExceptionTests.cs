namespace FinanzasPersonal.Tests
{
    [TestClass]
    public class InvalidAmountExceptionTests
    {
        [TestMethod]
        public void InvalidAmountException_CorrectMessage()
        {
            var exception = new InvalidAmountException(-100);

            Assert.IsTrue(exception.Message.Contains("-100"));
            Assert.AreEqual(-100m, exception.InvalidAmount);
        }

        [TestMethod]
        public void InvalidAmountException_CustomMessage()
        {
            var exception = new InvalidAmountException(-50, "Monto personalizado.");

            Assert.AreEqual("Monto personalizado.", exception.Message);
            Assert.AreEqual(-50m, exception.InvalidAmount);
        }
    }
}