using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM
{
    public interface IIPSGenerator
    {
        IPSDocument GenerateIPS(UserFinancialData data);
        string GenerateIPSYaml(IPSDocument ips);
        void SaveIPS(IPSDocument ips, string filePath);
        IPSDocument LoadIPS(string filePath);
        void ValidateIPS(IPSDocument ips, out List<string> errors, out List<string> warnings);
    }
}
