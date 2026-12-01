using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using FinanzasPersonal.Mobile.Services; // Usa SecureSyncService existente
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Interfaces;
using System.Collections.Generic;

namespace FinanzasPersonal.Services
{
    public class LocalP2pService : ILocalP2pService
    {
        private readonly SecureSyncService _secureSync;
        private readonly SqliteDataService _dataService;
        private const int Port = 15555;

        public LocalP2pService(SqliteDataService dataService)
        {
            _dataService = dataService;
            _secureSync = new SecureSyncService();
        }

        // Modo Servidor: Espera conexión y recibe datos
        public async Task<string> StartServerAsync()
        {
            var ip = GetLocalIPAddress();
            var listener = new TcpListener(IPAddress.Any, Port);
            listener.Start();
            
            try
            {
                using var client = await listener.AcceptTcpClientAsync();
                using var stream = client.GetStream();
                
                // Leer longitud primero (protocolo simple)
                byte[] lengthBuffer = new byte[4];
                await stream.ReadAsync(lengthBuffer, 0, 4);
                int length = BitConverter.ToInt32(lengthBuffer, 0);

                // Leer datos
                byte[] buffer = new byte[length];
                int bytesRead = 0;
                while (bytesRead < length)
                {
                    bytesRead += await stream.ReadAsync(buffer, bytesRead, length - bytesRead);
                }

                var encryptedData = Encoding.UTF8.GetString(buffer);
                var transactions = await _secureSync.ImportEncryptedDataAsync(encryptedData);
                
                // Lógica de fusión (Merge)
                int count = 0;
                foreach (var tx in transactions)
                {
                    if (!await _dataService.TransactionExistsAsync(tx))
                    {
                        await _dataService.AddTransactionAsync(tx);
                        count++;
                    }
                }
                
                return $"Sincronización completada. {count} transacciones nuevas recibidas.";
            }
            finally
            {
                listener.Stop();
            }
        }

        // Modo Cliente: Conecta a IP y envía datos
        public async Task<string> SendDataAsync(string targetIp)
        {
            try
            {
                var transactions = await _dataService.GetAllTransactionsAsync();
                var encryptedData = await _secureSync.ExportEncryptedDataAsync(transactions);
                var dataBytes = Encoding.UTF8.GetBytes(encryptedData);
                var lengthBytes = BitConverter.GetBytes(dataBytes.Length);

                using var client = new TcpClient();
                await client.ConnectAsync(targetIp, Port);
                using var stream = client.GetStream();

                await stream.WriteAsync(lengthBytes, 0, 4);
                await stream.WriteAsync(dataBytes, 0, dataBytes.Length);

                return "Datos enviados exitosamente.";
            }
            catch (Exception ex)
            {
                return $"Error al enviar: {ex.Message}";
            }
        }

        public string GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
            return "127.0.0.1";
        }
    }
}