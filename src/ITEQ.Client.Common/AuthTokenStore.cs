using System.IO;

namespace ITEQ.Client.Common
{
    public static class AuthTokenStore
    {
        private static string TokenPath => Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
            "ITEQ", "token.txt");

        public static void SaveToken(string token)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TokenPath)!);
            File.WriteAllText(TokenPath, token);
        }

        public static string? LoadToken()
        {
            if (!File.Exists(TokenPath)) return null;
            return File.ReadAllText(TokenPath);
        }
    }
}