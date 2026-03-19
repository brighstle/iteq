using System.IO;
using System.Text.Json;

namespace ITEQ.Client.Common
{
    public static class TokenStorage
    {
        private static readonly string TokenPath = "C:/ProgramData/ITEQ/token.json";

        public static void SaveToken(string token)
        {
            var obj = new TokenObj { Token = token };
            File.WriteAllText(TokenPath, JsonSerializer.Serialize(obj));
        }

        public static string? LoadToken()
        {
            if (!File.Exists(TokenPath)) return null;
            var json = File.ReadAllText(TokenPath);
            var obj = JsonSerializer.Deserialize<TokenObj>(json);
            return obj?.Token;
        }

        private class TokenObj
        {
            public string? Token { get; set; }
        }
    }
}
