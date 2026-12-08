using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using NIECheckCommon.Models.ECheckModels;
using Xunit;

namespace NIECheckCommon.Tests.Models
{
    public class CheckIssueRequestTests
    {
        [Fact]
        public void ValidCheckIssueRequest_ShouldPassValidation()
        {
            // Arrange
            var request = new CheckIssueRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 100000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                payeeBkCod = "0123456",
                payeeAcctInfo = "0000001234567890",
                payeeNo = "01",
                payeeIdNo = "12345678"
            };

            // Act
            var validationResults = new List<ValidationResult>();
            var isValid = Validator.TryValidateObject(request, new ValidationContext(request), validationResults, true);

            // Assert
            Assert.True(isValid);
            Assert.Empty(validationResults);
        }

        [Theory]
        [InlineData("AB1234567", true)]
        [InlineData("AA0000001", true)]
        [InlineData("ZZ9999999", true)]
        [InlineData("A1234567", false)] // 只有 1 碼英文
        [InlineData("ABC123456", false)] // 3 碼英文
        [InlineData("AB123456", false)] // 只有 6 碼數字
        public void CheckNo_Validation(string checkNo, bool expected)
        {
            // Arrange & Act
            var isValid = CheckIssueRequestValidator.IsValidCheckNo(checkNo);

            // Assert
            Assert.Equal(expected, isValid);
        }

        [Theory]
        [InlineData("011234567", true)]
        [InlineData("071234567", true)]
        [InlineData("001234567", false)] // 無效交換區碼
        [InlineData("0212345678", false)] // 長度錯誤
        public void PayingBkCod_Validation(string payingBkCod, bool expected)
        {
            // Arrange & Act
            var isValid = CheckIssueRequestValidator.IsValidPayingBkCod(payingBkCod);

            // Assert
            Assert.Equal(expected, isValid);
        }

        [Theory]
        [InlineData("123456789", "0000000123456789")]
        [InlineData("1", "0000000000000001")]
        [InlineData("9999999999999999", "9999999999999999")]
        public void PayeeAccount_Padding(string input, string expected)
        {
            // Arrange & Act
            var result = CheckIssueRequestValidator.PadPayeeAccount(input);

            // Assert
            Assert.Equal(expected, result);
        }

        #region Base64 Serialization Tests (Newtonsoft.Json)

        [Fact]
        public void ToBase64_ValidRequest_ReturnsBase64String()
        {
            // Arrange
            var request = new CheckIssueRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 100000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                payeeBkCod = "0123456",
                payeeAcctInfo = "0000001234567890",
                payeeNo = "01",
                payeeIdNo = "12345678"
            };

            // Act
            string base64 = request.ToBase64();

            // Assert
            Assert.NotNull(base64);
            Assert.NotEmpty(base64);
            Assert.True(IsBase64String(base64));
        }

        [Fact]
        public void FromBase64_ValidBase64String_ReturnsCorrectObject()
        {
            // Arrange
            var originalRequest = new CheckIssueRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 100000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                payeeBkCod = "0123456",
                payeeAcctInfo = "0000001234567890",
                payeeNo = "01",
                payeeIdNo = "12345678"
            };

            string base64 = originalRequest.ToBase64();

            // Act
            var restoredRequest = CheckIssueRequest.FromBase64(base64);

            // Assert
            Assert.NotNull(restoredRequest);
            Assert.Equal(originalRequest.checkNo, restoredRequest.checkNo);
            Assert.Equal(originalRequest.checkD, restoredRequest.checkD);
            Assert.Equal(originalRequest.currCod, restoredRequest.currCod);
            Assert.Equal(originalRequest.amt, restoredRequest.amt);
            Assert.Equal(originalRequest.checkType, restoredRequest.checkType);
            Assert.Equal(originalRequest.payingBkCod, restoredRequest.payingBkCod);
            Assert.Equal(originalRequest.drwrAcctNo, restoredRequest.drwrAcctNo);
            Assert.Equal(originalRequest.payeeBkCod, restoredRequest.payeeBkCod);
            Assert.Equal(originalRequest.payeeAcctInfo, restoredRequest.payeeAcctInfo);
            Assert.Equal(originalRequest.payeeNo, restoredRequest.payeeNo);
            Assert.Equal(originalRequest.payeeIdNo, restoredRequest.payeeIdNo);
        }

        [Fact]
        public void ToBase64_ThenFromBase64_RoundTrip_Success()
        {
            // Arrange
            var originalRequest = new CheckIssueRequest
            {
                checkNo = "ZZ9999999",
                checkD = "20261231",
                currCod = "TWD",
                amt = 9999999999,
                checkType = "62",
                payingBkCod = "211234567",
                drwrAcctNo = "987654321",
                payeeBkCod = "9876543",
                payeeAcctInfo = "9999999999999999",
                payeeNo = "04",
                payeeIdNo = "5678",
                userUnsignedData = new { test = "data", number = 123 }
            };

            // Act
            string base64 = originalRequest.ToBase64();
            var restoredRequest = CheckIssueRequest.FromBase64(base64);

            // Assert
            Assert.Equal(originalRequest.checkNo, restoredRequest.checkNo);
            Assert.Equal(originalRequest.amt, restoredRequest.amt);
            Assert.Equal(originalRequest.payingBkCod, restoredRequest.payingBkCod);
        }

        [Fact]
        public void FromBase64_NullOrEmptyString_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => CheckIssueRequest.FromBase64(null!));
            Assert.Throws<ArgumentNullException>(() => CheckIssueRequest.FromBase64(""));
            Assert.Throws<ArgumentNullException>(() => CheckIssueRequest.FromBase64("   "));
        }

        [Fact]
        public void FromBase64_InvalidBase64String_ThrowsFormatException()
        {
            // Arrange
            string invalidBase64 = "This is not a valid base64 string!!!";

            // Act & Assert
            Assert.Throws<FormatException>(() => CheckIssueRequest.FromBase64(invalidBase64));
        }

        [Fact]
        public void FromBase64_InvalidJsonString_ThrowsJsonException()
        {
            // Arrange
            string invalidJson = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("{ invalid json }"));

            // Act & Assert
            Assert.Throws<JsonException>(() => CheckIssueRequest.FromBase64(invalidJson));
        }

        [Fact]
        public void ToBase64_WithChineseCharacters_EncodesCorrectly()
        {
            // Arrange
            var request = new CheckIssueRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 50000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                payeeBkCod = "0123456",
                payeeAcctInfo = "0000001234567890",
                payeeNo = "03",
                payeeIdNo = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("王小明")) // 中文姓名
            };

            // Act
            string base64 = request.ToBase64();
            var restored = CheckIssueRequest.FromBase64(base64);

            // Assert
            Assert.NotNull(restored);
            Assert.Equal(request.payeeIdNo, restored.payeeIdNo);
        }

        [Fact]
        public void ToBase64_UsesNewtonsoftJson_CamelCase()
        {
            // Arrange
            var request = new CheckIssueRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 100000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                payeeBkCod = "0123456",
                payeeAcctInfo = "0000001234567890",
                payeeNo = "01",
                payeeIdNo = "12345678"
            };

            // Act
            string base64 = request.ToBase64();
            byte[] jsonBytes = Convert.FromBase64String(base64);
            string jsonString = System.Text.Encoding.UTF8.GetString(jsonBytes);

            // Assert - should be camelCase
            Assert.Contains("\"checkNo\":", jsonString);
            Assert.Contains("\"checkD\":", jsonString);
            Assert.Contains("\"currCod\":", jsonString);
        }

        #endregion

        #region Helper Methods

        private static bool IsBase64String(string base64)
        {
            if (string.IsNullOrEmpty(base64))
                return false;

            try
            {
                Convert.FromBase64String(base64);
                return true;
            }
            catch
            {
                return false;
            }
        }

        #endregion
    }
}