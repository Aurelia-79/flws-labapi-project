using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using LabApi.Features.Wrappers;
using SeeNoEvilLevelPlugin.Configs;
using SeeNoEvilLevelPlugin.Models;

namespace SeeNoEvilLevelPlugin.Services
{
    public sealed class CdkService : IDisposable
    {
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

        private readonly object syncRoot = new object();
        private readonly string dataFilePath;
        private readonly SeeNoEvilLevelPluginConfig config;
        private readonly DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(List<CdkCode>));
        private readonly Dictionary<string, CdkCode> codes = new Dictionary<string, CdkCode>(StringComparer.Ordinal);

        private bool isLoaded;

        public CdkService(string dataFilePath, SeeNoEvilLevelPluginConfig config)
        {
            this.dataFilePath = dataFilePath;
            this.config = config;
        }

        public void Initialize()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dataFilePath) ?? ".");

            lock (syncRoot)
            {
                EnsureLoaded();

                if (!File.Exists(dataFilePath) || new FileInfo(dataFilePath).Length == 0)
                {
                    SaveUnsafe();
                }
            }
        }

        public IReadOnlyList<CdkCode> CreateCodes(int vipDays, int count)
        {
            if (vipDays <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vipDays), "VIP days must be greater than 0.");
            }

            if (count <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), "Count must be greater than 0.");
            }

            lock (syncRoot)
            {
                EnsureLoaded();

                List<CdkCode> created = new List<CdkCode>(count);
                for (int i = 0; i < count; i++)
                {
                    string generatedCode;
                    do
                    {
                        generatedCode = GenerateCode();
                    }
                    while (codes.ContainsKey(generatedCode));

                    CdkCode code = CreateCodeRecord(generatedCode, vipDays);
                    codes[code.Code] = code;
                    created.Add(code);
                }

                SaveUnsafe();
                return created;
            }
        }

        public bool TryRedeem(Player player, string inputCode, out int vipDays, out string message)
        {
            vipDays = 0;

            if (player == null || string.IsNullOrWhiteSpace(player.UserId))
            {
                message = "兑换失败：无法识别玩家。";
                return false;
            }

            string normalizedCode = NormalizeCode(inputCode);
            if (string.IsNullOrWhiteSpace(normalizedCode))
            {
                message = "兑换失败：请输入 CDK。";
                return false;
            }

            lock (syncRoot)
            {
                EnsureLoaded();

                if (!codes.TryGetValue(normalizedCode, out CdkCode code))
                {
                    message = "兑换失败：CDK 不存在。";
                    return false;
                }

                if (code.IsRedeemed)
                {
                    message = "兑换失败：该 CDK 已被使用。";
                    return false;
                }

                code.IsRedeemed = true;
                code.RedeemedByUserId = player.UserId;
                code.RedeemedByName = player.DisplayName;
                code.RedeemedAtUtc = DateTime.UtcNow;
                vipDays = code.VipDays;
                SaveUnsafe();
            }

            ExecuteVipGrantCommands(player, normalizedCode, vipDays);
            message = string.Format(CultureInfo.InvariantCulture, "兑换成功，你已获得<color=red>{0}</color>天vip", vipDays);
            return true;
        }

        public void Dispose()
        {
        }

        private void ExecuteVipGrantCommands(Player player, string code, int vipDays)
        {
            if (config.VipGrantCommands == null || config.VipGrantCommands.Count == 0)
            {
                return;
            }

            foreach (string template in config.VipGrantCommands)
            {
                if (string.IsNullOrWhiteSpace(template))
                {
                    continue;
                }

                string command = template
                    .Replace("{userId}", player.UserId)
                    .Replace("{username}", player.DisplayName)
                    .Replace("{nickname}", player.Nickname)
                    .Replace("{playerId}", player.PlayerId.ToString(CultureInfo.InvariantCulture))
                    .Replace("{days}", vipDays.ToString(CultureInfo.InvariantCulture))
                    .Replace("{cdk}", code);

                Server.RunCommand(command);
            }
        }

        private void EnsureLoaded()
        {
            if (isLoaded)
            {
                return;
            }

            codes.Clear();

            if (File.Exists(dataFilePath))
            {
                using (FileStream stream = File.OpenRead(dataFilePath))
                {
                    if (stream.Length > 0)
                    {
                        List<CdkCode>? loaded = serializer.ReadObject(stream) as List<CdkCode>;
                        if (loaded != null)
                        {
                            foreach (CdkCode code in loaded)
                            {
                                if (string.IsNullOrWhiteSpace(code.Code))
                                {
                                    continue;
                                }

                                codes[NormalizeCode(code.Code)] = code;
                            }
                        }
                    }
                }
            }

            isLoaded = true;
        }

        private void SaveUnsafe()
        {
            using (FileStream stream = File.Create(dataFilePath))
            {
                serializer.WriteObject(stream, codes.Values.OrderBy(static x => x.Code).ToList());
            }
        }

        private CdkCode CreateCodeRecord(string code, int vipDays)
        {
            return new CdkCode
            {
                Code = NormalizeCode(code),
                VipDays = vipDays,
                CreatedAtUtc = DateTime.UtcNow,
            };
        }

        private string GenerateCode()
        {
            int length = Math.Max(1, config.CdkGeneratedCodeLength);
            byte[] bytes = new byte[length];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            StringBuilder builder = new StringBuilder(length);

            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(Alphabet[bytes[i] % Alphabet.Length]);
            }

            return builder.ToString();
        }

        private static string NormalizeCode(string code)
        {
            return (code ?? string.Empty).Trim().Replace("-", string.Empty).Replace(" ", string.Empty);
        }
    }
}
