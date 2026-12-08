using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;
using NIECheckCommon.Models.ECheckModels;
using Xunit;

namespace NIECheckCommon.Tests.Models
{
    public class EndorsementTransferRequestTests
    {
        [Fact]
        public void ValidEndorsementTransferRequest_ShouldPassValidation()
        {
            // Arrange
            var request = new EndorsementTransferRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 100000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                endrseeBkCod = "0123456",
                trnsfDate = "20260120",
                endrseeAcctInfo = "0000001234567890",
                endrseeNo = "01",
                endrseIdNo = "12345678",
                exuserSignValue = "SGVsbG8gV29ybGQgU2lnbmF0dXJl"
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
            var isValid = EndorsementTransferRequestValidator.IsValidCheckNo(checkNo);

            // Assert
            Assert.Equal(expected, isValid);
        }

        [Theory]
        [InlineData("0123456", true)]
        [InlineData("9876543", true)]
        [InlineData("012345", false)] // 只有 6 碼
        [InlineData("01234567", false)] // 8 碼
        [InlineData("ABC1234", false)] // 包含英文
        public void EndrseeBkCod_Validation(string bankCode, bool expected)
        {
            // Arrange & Act
            var isValid = EndorsementTransferRequestValidator.IsValidBankCode(bankCode);

            // Assert
            Assert.Equal(expected, isValid);
        }

        [Theory]
        [InlineData("123456789", "0000000123456789")]
        [InlineData("1", "0000000000000001")]
        [InlineData("9999999999999999", "9999999999999999")]
        public void EndorseeAccount_Padding(string input, string expected)
        {
            // Arrange & Act
            var result = EndorsementTransferRequestValidator.PadEndorseeAccount(input);

            // Assert
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("01", true)]
        [InlineData("02", true)]
        [InlineData("03", true)]
        [InlineData("04", true)]
        [InlineData("05", false)]
        [InlineData("00", false)]
        public void EndorseeNo_Validation(string endrseeNo, bool expected)
        {
            // Arrange & Act
            var isValid = EndorsementTransferRequestValidator.IsValidEndorseeNo(endrseeNo);

            // Assert
            Assert.Equal(expected, isValid);
        }

        [Theory]
        [InlineData("03", "01", false)] // 轉存必須為企業戶統編
        [InlineData("03", "02", false)]
        [InlineData("03", "03", false)]
        [InlineData("03", "04", false)]
        [InlineData("03", "01", true)]
        [InlineData("01", "01", true)] // 背書轉讓任何都可以
        [InlineData("01", "02", true)]
        [InlineData("01", "03", true)]
        [InlineData("01", "04", true)]
        public void TransferTransaction_EndorseeNoValidation(string txType, string endrseeNo, bool expected)
        {
            // Arrange & Act
            var isValid = EndorsementTransferRequestValidator.IsValidForTransferTransaction(txType, endrseeNo);

            // Assert
            Assert.Equal(expected, isValid);
        }

        #region Base64 Serialization Tests (Newtonsoft.Json)

        [Fact]
        public void ToBase64_ValidRequest_ReturnsBase64String()
        {
            // Arrange
            var request = new EndorsementTransferRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 100000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                endrseeBkCod = "0123456",
                trnsfDate = "20260120",
                endrseeAcctInfo = "0000001234567890",
                endrseeNo = "01",
                endrseIdNo = "12345678",
                exuserSignValue = "SGVsbG8gV29ybGQgU2lnbmF0dXJl"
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
            var originalRequest = new EndorsementTransferRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 100000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                endrseeBkCod = "0123456",
                trnsfDate = "20260120",
                endrseeAcctInfo = "0000001234567890",
                endrseeNo = "01",
                endrseIdNo = "12345678",
                exuserSignValue = "SGVsbG8gV29ybGQgU2lnbmF0dXJl"
            };

            string base64 = originalRequest.ToBase64();

            // Act
            var restoredRequest = EndorsementTransferRequest.FromBase64(base64);

            // Assert
            Assert.NotNull(restoredRequest);
            Assert.Equal(originalRequest.checkNo, restoredRequest.checkNo);
            Assert.Equal(originalRequest.checkD, restoredRequest.checkD);
            Assert.Equal(originalRequest.currCod, restoredRequest.currCod);
            Assert.Equal(originalRequest.amt, restoredRequest.amt);
            Assert.Equal(originalRequest.checkType, restoredRequest.checkType);
            Assert.Equal(originalRequest.payingBkCod, restoredRequest.payingBkCod);
            Assert.Equal(originalRequest.drwrAcctNo, restoredRequest.drwrAcctNo);
            Assert.Equal(originalRequest.endrseeBkCod, restoredRequest.endrseeBkCod);
            Assert.Equal(originalRequest.trnsfDate, restoredRequest.trnsfDate);
            Assert.Equal(originalRequest.endrseeAcctInfo, restoredRequest.endrseeAcctInfo);
            Assert.Equal(originalRequest.endrseeNo, restoredRequest.endrseeNo);
            Assert.Equal(originalRequest.endrseIdNo, restoredRequest.endrseIdNo);
            Assert.Equal(originalRequest.exuserSignValue, restoredRequest.exuserSignValue);
        }

        [Fact]
        public void ToBase64_ThenFromBase64_RoundTrip_Success()
        {
            // Arrange
            var originalRequest = new EndorsementTransferRequest
            {
                checkNo = "ZZ9999999",
                checkD = "20261231",
                currCod = "TWD",
                amt = 9999999999,
                checkType = "62",
                payingBkCod = "211234567",
                drwrAcctNo = "987654321",
                endrseeBkCod = "9876543",
                trnsfDate = "20261231",
                endrseeAcctInfo = "9999999999999999",
                endrseeNo = "04",
                endrseIdNo = "5678",
                exuserSignValue = "VGVzdFNpZ25hdHVyZVZhbHVl"
            };

            // Act
            string base64 = originalRequest.ToBase64();
            var restoredRequest = EndorsementTransferRequest.FromBase64(base64);

            // Assert
            Assert.Equal(originalRequest.checkNo, restoredRequest.checkNo);
            Assert.Equal(originalRequest.amt, restoredRequest.amt);
            Assert.Equal(originalRequest.payingBkCod, restoredRequest.payingBkCod);
            Assert.Equal(originalRequest.endrseeBkCod, restoredRequest.endrseeBkCod);
            Assert.Equal(originalRequest.exuserSignValue, restoredRequest.exuserSignValue);
        }

        [Fact]
        public void FromBase64_NullOrEmptyString_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => EndorsementTransferRequest.FromBase64(null!));
            Assert.Throws<ArgumentNullException>(() => EndorsementTransferRequest.FromBase64(""));
            Assert.Throws<ArgumentNullException>(() => EndorsementTransferRequest.FromBase64("   "));
        }

        [Fact]
        public void FromBase64_InvalidBase64String_ThrowsFormatException()
        {
            // Arrange
            string invalidBase64 = "This is not a valid base64 string!!!";

            // Act & Assert
            Assert.Throws<FormatException>(() => EndorsementTransferRequest.FromBase64(invalidBase64));
        }

        [Fact]
        public void FromBase64_InvalidJsonString_ThrowsJsonException()
        {
            // Arrange
            string invalidJson = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("{ invalid json }"));

            // Act & Assert
            Assert.Throws<JsonException>(() => EndorsementTransferRequest.FromBase64(invalidJson));
        }

        [Fact]
        public void ToBase64_WithChineseCharacters_EncodesCorrectly()
        {
            // Arrange
            var request = new EndorsementTransferRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 50000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                endrseeBkCod = "0123456",
                trnsfDate = "20260120",
                endrseeAcctInfo = "0000001234567890",
                endrseeNo = "03",
                endrseIdNo = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("張三")), // 中文姓名
                exuserSignValue = "U2lnbmF0dXJl"
            };

            // Act
            string base64 = request.ToBase64();
            var restored = EndorsementTransferRequest.FromBase64(base64);

            // Assert
            Assert.NotNull(restored);
            Assert.Equal(request.endrseIdNo, restored.endrseIdNo);
        }

        [Fact]
        public void ToBase64_UsesNewtonsoftJson_CamelCase()
        {
            // Arrange
            var request = new EndorsementTransferRequest
            {
                checkNo = "AB1234567",
                checkD = "20260115",
                currCod = "TWD",
                amt = 100000,
                checkType = "61",
                payingBkCod = "011234567",
                drwrAcctNo = "123456789",
                endrseeBkCod = "0123456",
                trnsfDate = "20260120",
                endrseeAcctInfo = "0000001234567890",
                endrseeNo = "01",
                endrseIdNo = "12345678",
                exuserSignValue = "SGVsbG8gV29ybGQgU2lnbmF0dXJl"
            };

            // Act
            string base64 = request.ToBase64();
            byte[] jsonBytes = Convert.FromBase64String(base64);
            string jsonString = System.Text.Encoding.UTF8.GetString(jsonBytes);

            // Assert - should be camelCase
            Assert.Contains("\"checkNo\":", jsonString);
            Assert.Contains("\"checkD\":", jsonString);
            Assert.Contains("\"endrseeBkCod\":", jsonString);
            Assert.Contains("\"exuserSignValue\":", jsonString);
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