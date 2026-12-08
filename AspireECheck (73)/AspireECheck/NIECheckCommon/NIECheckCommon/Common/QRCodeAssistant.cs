using AutoMapper;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using QRCoder;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using JsonSerializer = Newtonsoft.Json.JsonSerializer;


namespace NIECheckCommon.Common
{
    internal class QRCodeAssistant
    {
        public static string EncryptJson(string plainText, byte[] key, byte[] iv)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter sw = new StreamWriter(cs))
                        {
                            sw.Write(plainText);
                        }
                        return Convert.ToBase64String(ms.ToArray());
                    }
                }
            }
        }
        public static string DecryptJson(string cipherText, byte[] key, byte[] iv)
        {
        // Convert the Base64 string back to byte array
        byte[] buffer = Convert.FromBase64String(cipherText);

        using (Aes aes = Aes.Create())
        {
            aes.Key = key;
            aes.IV = iv;

            ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

            using (MemoryStream ms = new MemoryStream(buffer))
            {
                using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                {
                    using (StreamReader sr = new StreamReader(cs))
                    {
                        // Read the decrypted bytes from the stream and return as a string
                        return sr.ReadToEnd();
                    }
                }
            }
        }
        }

        public static string EncryptAndPackage(string plainText, byte[] key)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV(); // Create a fresh, random IV
                byte[] iv = aes.IV;

                using (var encryptor = aes.CreateEncryptor(aes.Key, iv))
                using (var ms = new MemoryStream())
                {
                    // 1. Write the IV to the start of the stream
                    ms.Write(iv, 0, iv.Length);

                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (var sw = new StreamWriter(cs))
                    {
                        sw.Write(plainText);
                    }

                    // 2. Return everything as one Base64 string
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public static string DecryptFromPackage(string combinedBase64, byte[] key)
        {
            byte[] combinedBytes = Convert.FromBase64String(combinedBase64);

            using (Aes aes = Aes.Create())
            {
                aes.Key = key;

                // 1. Extract the first 16 bytes as the IV
                byte[] iv = new byte[16];
                Buffer.BlockCopy(combinedBytes, 0, iv, 0, 16);
                aes.IV = iv;

                // 2. The rest is the actual encrypted ciphertext
                int cipherTextLength = combinedBytes.Length - 16;
                byte[] cipherText = new byte[cipherTextLength];
                Buffer.BlockCopy(combinedBytes, 16, cipherText, 0, cipherTextLength);

                using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                using (var ms = new MemoryStream(cipherText))
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var sr = new StreamReader(cs))
                {
                    return sr.ReadToEnd();
                }
            }
        }


        public static byte[] JsonToQrCodePng(string json)
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrData = qrGenerator.CreateQrCode(json, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new QRCode(qrData);
            using var bitmap = qrCode.GetGraphic(20);
            using var ms = new MemoryStream();
            bitmap.Save(ms, ImageFormat.Png);
            return ms.ToArray(); // 可直接回傳給 Blazor/ASP.NET Core
        }

        public static byte[] CreateCompactQr(string jsonInput)
        {
            // 1. Minify to save space
            var tempObj = JsonConvert.DeserializeObject< object>(jsonInput);
            string payload = JsonConvert.SerializeObject(tempObj);

            // 2. Generate QR
            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            {
                // Use ECC Level L for JSON to keep the modules large and readable
                QRCodeData qrCodeData = qrGenerator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.L);

                using (QRCode qrCode = new QRCode(qrCodeData))
                {
                    using (Bitmap qrImage = qrCode.GetGraphic(20))
                    {
                        using var ms = new MemoryStream();
                        qrImage.Save(ms, ImageFormat.Png);
                        return ms.ToArray(); // 可直接回傳給

                    //    qrImage.Save("optimized_qr.png");
                    //    Console.WriteLine("QR Code generated successfully!");
                    }
                }
            }
        }
    }
}

