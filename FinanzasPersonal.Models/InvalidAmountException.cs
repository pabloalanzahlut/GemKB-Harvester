namespace FinanzasPersonal.Models
{
    public class InvalidAmountException : Exception
    {
        public decimal InvalidAmount { get; }

        public InvalidAmountException(decimal amount)
            : base($"Monto inválido: {amount}. Los montos para ingresos y gastos deben ser positivos.")
        {
            InvalidAmount = amount;
        }

        public InvalidAmountException(decimal amount, string message)
            : base(message)
        {
            InvalidAmount = amount;
        }
    }
}