using System;
using System.Diagnostics.Metrics;
//using Elfie.Serialization;

namespace NIBankAttendance.OutputModels
{
    /*
	2020-03-26||103049693||ESS||0000000001||99xxxxx                 ||10.xxx.xx.xxx                           ||查詢                                                                                                ||P1xxxxxxxx      ||傅ＯＯ                                  ||00xxxxxxxxxxxx  ||                ||          ||          ||                    ||印鑑文件查詢作業
	*/

    /// <summary>
    /// A customized log system for bcp
    /// </summary>
    public class BCPLog
    {
        public static byte[] EXEC_DATE = new byte[10];  // 2020-03-26
        public static byte[] EXEC_TIME = new byte[9];   // 103049693
        public static byte[] SYSTEM_CD = new byte[3];   // ESS

        public static byte[] JRNL_NO = new byte[10]; // 0000000001  ?
        public static byte[] TELLER_EMP_ID = new byte[24]; // 99xxxxx
        public static byte[] TELLER_NODE = new byte[40]; // 10.xxx.xx.xxx

        public static byte[] TXN_CD = new byte[100];  //查詢;;變更項目:變更印鑑;理由:掛失暨更換印鑑  
        public static byte[] PARTY_ID = new byte[16]; //P1xxxxxxxx
        public static byte[] PARTY_NAME = new byte[40]; //傅ＯＯ

        public static byte[] ACCT_NUM = new byte[16]; //00xxxxxxxxxxxx
        public static byte[] FACILITY_NUM = new byte[16]; //
        public static byte[] START_DATE = new byte[10];//

        public static byte[] END_DATE = new byte[10];//
        public static byte[] SEQ_NUM = new byte[20];//
        public static byte[] OTHER_KEY = new byte[200];  //印鑑文件查詢作業

        public static object[] ooo = new object[] { EXEC_DATE, EXEC_TIME , SYSTEM_CD , JRNL_NO ,
            TELLER_EMP_ID, TELLER_NODE , TXN_CD , PARTY_ID ,
            PARTY_NAME, ACCT_NUM , FACILITY_NUM , START_DATE ,
            END_DATE, SEQ_NUM , OTHER_KEY
        };


        public static byte[] SerizeOut()
        {
            byte[] sep = new byte[2];
            sep[0] = (byte)'|';
            sep[1] = (byte)'|';

            int len = 0;
            foreach (var item0 in ooo)
            {
                len = len + 2 + ((byte[])item0).Length;
            }
            len = len - 2;

            int offsetDest = 0;
            byte[] outChar = new byte[len];
            foreach (byte[] item in ooo)
            {
                Array.Copy(item, 0, outChar, offsetDest, (item).Length);
                offsetDest += SYSTEM_CD.Length;
                Array.Copy(sep, 0, outChar, offsetDest, sep.Length);
                offsetDest += sep.Length;
            }
            return outChar;
        }
    }

    public class BCPLogChar
    {
        public char[] EXEC_DATE { get; set; } = new char[10];  // 2020-03-26
        public char[] EXEC_TIME { get; set; } = new char[9];   // 103049693
        public char[] SYSTEM_CD { get; set; } = new char[3];   // ESS

        public char[] JRNL_NO { get; set; } = new char[10]; // 0000000001  ?
        public char[] TELLER_EMP_ID { get; set; } = new char[24]; // 99xxxxx
        public char[] TELLER_NODE { get; set; } = new char[40]; // 10.xxx.xx.xxx

        public char[] TXN_CD { get; set; } = new char[100];  //查詢;;變更項目:變更印鑑;理由:掛失暨更換印鑑  
        public char[] PARTY_ID { get; set; } = new char[16]; //P1xxxxxxxx
        public char[] PARTY_NAME { get; set; } = new char[40]; //傅ＯＯ

        public char[] ACCT_NUM { get; set; } = new char[16]; //00xxxxxxxxxxxx
        public char[] FACILITY_NUM { get; set; } = new char[16]; //
        public char[] START_DATE { get; set; } = new char[10];//

        public char[] END_DATE { get; set; } = new char[10];//
        public char[] SEQ_NUM { get; set; } = new char[20];//
        public char[] OTHER_KEY { get; set; } = new char[200];  //印鑑文件查詢作業

        public char[] SerizeOut()
        {
            char[] sep = new char[2];
            sep[0] = (char)'|';
            sep[1] = (char)'|';

            var type = GetType();
            var properties = type.GetProperties();
            int len = 0;
            foreach (var p in properties)
            {
                string name = p.Name;
                char[] one = (char[])p.GetValue(this);
                len = one.Length + len + 2;
            }
            len = len - 2;

            int offsetDest = 0;
            char[] outChar = new char[len];
            foreach (var p in properties)
            {
                char[] one = (char[])p.GetValue(this);
                Array.Copy(one, 0, outChar, offsetDest, one.Length);
                offsetDest += one.Length;
                Array.Copy(sep, 0, outChar, offsetDest, sep.Length);
                offsetDest += sep.Length;
            }
            return outChar;



            //char[] sep= new char[2];
            //sep[0] = '|';
            //sep[1] = '|';
            //int len = EXEC_DATE.Length + 2 +
            //		  EXEC_TIME.Length + 2 +
            //		  SYSTEM_CD.Length + 2 +
            //		  JRNL_NO.Length + 2 +

            //		  TELLER_EMP_ID.Length + 2 +
            //		  TELLER_NODE.Length + 2 +
            //		  TXN_CD.Length + 2 +
            //		  PARTY_ID.Length + 2 +


            //		  PARTY_NAME.Length + 2 +
            //		  ACCT_NUM.Length + 2 +
            //		  FACILITY_NUM.Length + 2 +
            //		  START_DATE.Length + 2 +

            //		  END_DATE.Length + 2 +
            //		  SEQ_NUM.Length + 2 +
            //		  OTHER_KEY.Length;

            //int offsetDest = 0;
            //char[] outChar = new char[len];

            //Array.Copy(EXEC_DATE, 0, outChar, offsetDest, EXEC_DATE.Length);
            //offsetDest += EXEC_DATE.Length;
            //Array.Copy(sep, 0, outChar, offsetDest, sep.Length);


            //Array.Copy(EXEC_DATE, 0, outChar, offsetDest, EXEC_DATE.Length);
            //offsetDest += EXEC_DATE.Length;
            //Array.Copy(sep, 0, outChar, offsetDest, sep.Length);


            //Array.Copy(SYSTEM_CD, 0, outChar, offsetDest, SYSTEM_CD.Length);
            //offsetDest += SYSTEM_CD.Length;
            //Array.Copy(sep, 0, outChar, offsetDest, sep.Length);



            //return outChar;
        }
    }

    public class BCPLogbyte
    {
        public byte[] EXEC_DATE { get; set; } = Enumerable.Repeat((byte)' ', 10).ToArray();  // 2020-03-26 Enumerable.Repeat((byte)' ', 10).ToArray();
        public byte[] EXEC_TIME { get; set; } = Enumerable.Repeat((byte)' ', 9).ToArray(); //new byte[9];   // 103049693
        public byte[] SYSTEM_CD { get; set; } = Enumerable.Repeat((byte)' ', 3).ToArray();//new byte[3];   // ESS

        public byte[] JRNL_NO { get; set; } = Enumerable.Repeat((byte)' ', 10).ToArray();//new byte[10]; // 0000000001  ?
        public byte[] TELLER_EMP_ID { get; set; } = Enumerable.Repeat((byte)' ', 24).ToArray();//new byte[24]; // 99xxxxx
        public byte[] TELLER_NODE { get; set; } = Enumerable.Repeat((byte)' ', 40).ToArray();//new byte[40]; // 10.xxx.xx.xxx

        public byte[] TXN_CD { get; set; } = Enumerable.Repeat((byte)' ', 100).ToArray();//new byte[100];  //查詢;;變更項目:變更印鑑;理由:掛失暨更換印鑑  
        public byte[] PARTY_ID { get; set; } = Enumerable.Repeat((byte)' ', 16).ToArray();//new byte[16]; //P1xxxxxxxx
        public byte[] PARTY_NAME { get; set; } = Enumerable.Repeat((byte)' ', 40).ToArray();//new byte[40]; //傅ＯＯ

        public byte[] ACCT_NUM { get; set; } = Enumerable.Repeat((byte)' ', 16).ToArray();//new byte[16]; //00xxxxxxxxxxxx
        public byte[] FACILITY_NUM { get; set; } = Enumerable.Repeat((byte)' ', 16).ToArray();//new byte[16]; //
        public byte[] START_DATE { get; set; } = Enumerable.Repeat((byte)' ', 10).ToArray(); //new byte[10];//

        public byte[] END_DATE { get; set; } = Enumerable.Repeat((byte)' ', 10).ToArray(); //new byte[10];//
        public byte[] SEQ_NUM { get; set; } = Enumerable.Repeat((byte)' ', 20).ToArray(); //new byte[20];//
        public byte[] OTHER_KEY { get; set; } = Enumerable.Repeat((byte)' ', 200).ToArray(); //new byte[200];  //印鑑文件查詢作業

        public byte[] SerizeOut()
        {
            byte[] sep = new byte[2];
            sep[0] = (byte)'|';
            sep[1] = (byte)'|';

            var type = GetType();
            var properties = type.GetProperties();
            int len = 0;
            foreach (var p in properties)
            {
                string name = p.Name;
                byte[] one = (byte[])p.GetValue(this);
                len = one.Length + len + 2;
            }


            //len = len - 2;

            int offsetDest = 0;
            byte[] outByte = new byte[len];
            foreach (var p in properties)
            {
                byte[] one = (byte[])p.GetValue(this);
                Array.Copy(one, 0, outByte, offsetDest, one.Length);
                offsetDest += one.Length;
                if (offsetDest < len)
                {
                    Array.Copy(sep, 0, outByte, offsetDest, sep.Length);
                    offsetDest += sep.Length;
                }
            }
            // add /r/n
            outByte[len - 2] = 0x0D;
            outByte[len - 1] = 0x0A;

            return outByte;



            //char[] sep= new char[2];
            //sep[0] = '|';
            //sep[1] = '|';
            //int len = EXEC_DATE.Length + 2 +
            //		  EXEC_TIME.Length + 2 +
            //		  SYSTEM_CD.Length + 2 +
            //		  JRNL_NO.Length + 2 +

            //		  TELLER_EMP_ID.Length + 2 +
            //		  TELLER_NODE.Length + 2 +
            //		  TXN_CD.Length + 2 +
            //		  PARTY_ID.Length + 2 +


            //		  PARTY_NAME.Length + 2 +
            //		  ACCT_NUM.Length + 2 +
            //		  FACILITY_NUM.Length + 2 +
            //		  START_DATE.Length + 2 +

            //		  END_DATE.Length + 2 +
            //		  SEQ_NUM.Length + 2 +
            //		  OTHER_KEY.Length;

            //int offsetDest = 0;
            //char[] outChar = new char[len];

            //Array.Copy(EXEC_DATE, 0, outChar, offsetDest, EXEC_DATE.Length);
            //offsetDest += EXEC_DATE.Length;
            //Array.Copy(sep, 0, outChar, offsetDest, sep.Length);


            //Array.Copy(EXEC_DATE, 0, outChar, offsetDest, EXEC_DATE.Length);
            //offsetDest += EXEC_DATE.Length;
            //Array.Copy(sep, 0, outChar, offsetDest, sep.Length);


            //Array.Copy(SYSTEM_CD, 0, outChar, offsetDest, SYSTEM_CD.Length);
            //offsetDest += SYSTEM_CD.Length;
            //Array.Copy(sep, 0, outChar, offsetDest, sep.Length);



            //return outChar;
        }
    }
}
