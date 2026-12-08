using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace NIAdminV1.Common
{
    //  台北市大安區復興南路一段390巷12弄8號5樓
    //新北市板橋區文化路一段123號
    //台北市中山區民生東路三段128巷5弄20號4樓
    //高雄市苓雅區中正一路105號

    public class TaiwanAddressAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var address = value as string;
            if (string.IsNullOrWhiteSpace(address))
                return ValidationResult.Success;

            var pattern = @"^[\u4e00-\u9fff]{2,6}(市|縣)[\u4e00-\u9fff]{1,6}(區|鎮|鄉)[\u4e00-\u9fff]{1,20}(路|街|大道)(一段|二段|三段|四段|五段)?\d*巷?\d*弄?\d+號(\d+樓)?$";

            if(taiwanAddressRegex.IsMatch(address)) return ValidationResult.Success;


            //if (Regex.IsMatch(address, pattern))
            //    return ValidationResult.Success;

            return new ValidationResult("地址格式不正確，請輸入完整台灣地址");
        }


        Regex taiwanAddressRegex0 = new Regex(
            @"^(?<city>[台北市新北市基隆市桃園市新竹市新竹縣台中市苗栗縣彰化縣南投縣雲林縣嘉義市嘉義縣台南市高雄市屏東縣宜蘭縣花蓮縣台東縣澎湖縣金門縣連江縣])" +
            @"(?<district>[\u4e00-\u9fa5]{1,5}(市|區|鎮|鄉))" +
            @"(?<road>[\u4e00-\u9fa5]{1,20}(路|街|大道))" +
            @"(?<section>[一二三四五六七八九十]段)?" +
            @"(?<lane>\d+巷)?" +
            @"(?<alley>\d+弄)?" +
            @"(?<number>\d+號)?" +
            @"(?<floor>\d+樓)?$"
        );
        //  improve 4樓, 4-1樓, 10之2樓, B1樓(basement)
        Regex taiwanAddressRegex = new Regex(
            @"^(?<city>(?:台北市|新北市|基隆市|桃園市|新竹市|新竹縣|台中市|苗栗縣|彰化縣|南投縣|雲林縣|嘉義市|嘉義縣|台南市|高雄市|屏東縣|宜蘭縣|花蓮縣|台東縣|澎湖縣|金門縣|連江縣))" +
            @"(?<district>[\u4e00-\u9fa5]{1,5}(?:市|區|鎮|鄉))" +
            @"(?<road>[\u4e00-\u9fa5]{1,20}(?:路|街|大道))" +
            @"(?<section>[一二三四五六七八九十]段)?" +
            @"(?<lane>\d+巷)?" +
            @"(?<alley>\d+弄)?" +
            @"(?<number>\d+號)?" +
            @"(?<floor>(B\d+|\d+(-\d+)?(之\d+)?)+樓)?$"
        );


    }
}


/*
 string input = "台北市中山區民生東路三段128巷5弄20號4樓";

var match = taiwanAddressRegex.Match(input);
if (match.Success)
{
    Console.WriteLine("✅ Address matched!");
    Console.WriteLine("City:     " + match.Groups["city"].Value);
    Console.WriteLine("District: " + match.Groups["district"].Value);
    Console.WriteLine("Road:     " + match.Groups["road"].Value);
    Console.WriteLine("Section:  " + match.Groups["section"].Value);
    Console.WriteLine("Lane:     " + match.Groups["lane"].Value);
    Console.WriteLine("Alley:    " + match.Groups["alley"].Value);
    Console.WriteLine("Number:   " + match.Groups["number"].Value);
    Console.WriteLine("Floor:    " + match.Groups["floor"].Value);
}
else
{
    Console.WriteLine("❌ Address did not match.");
}

 Address matched!
City:     台北市
District: 中山區
Road:     民生東路
Section:  三段
Lane:     128巷
Alley:    5弄
Number:   20號
Floor:    4樓



"台北市中山區民生東路三段128巷5弄20號4-1樓";

✅ Address matched!
City:     台北市
District: 中山區
Road:     民生東路
Section:  三段
Lane:     128巷
Alley:    5弄
Number:   20號
Floor:    4-1樓

*/
