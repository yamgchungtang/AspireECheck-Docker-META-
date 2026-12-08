using Microsoft.EntityFrameworkCore;
using NIAdminV1.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.Metrics;
using System.Security.Cryptography.Pkcs;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NIAdminV1.SealModels
{
    public class SealISAM
    {
        public Int64 Id { get; set; }

        [Column("AccountNum")]
        [StringLength(30)]
        [Unicode(false)]
        public string AccountNum { get; set; }

        [Column("SealNum")]
        public int SealNum { get; set; }

        [Column("RecBuf")]
        public byte[] RecBuf { get; set; }

        public byte[] SealHead { get; set; }
        public byte[] ImageBuf { get; set; }

        public int bRemote { get; set; } = 0;


        public SealHeader ToSealHeader()  // to do
        {
            SealHeader sealHeader = new();

            sealHeader.sealtype = SealHead[0];

            byte[] result = new byte[4];
            Array.Copy(SealHead, 1, result, 0, 4);  // offset = 5
            if (BitConverter.IsLittleEndian)
                Array.Reverse(result);
            sealHeader.sealsize = BitConverter.ToInt32(result, 0);

            Array.Copy(SealHead, 5, sealHeader.nimark, 0, 6); // offset = 11

            sealHeader.compresstype = SealHead[11];
            sealHeader.sitebysite = SealHead[12];
            sealHeader.menusealqty = SealHead[13];
            sealHeader.entrymode = SealHead[14];
            sealHeader.sealscale = SealHead[15];
            sealHeader.inputtype = SealHead[16];
            sealHeader.mangerpass = SealHead[17];
            Array.Copy(SealHead, 18, sealHeader.deletedate, 0, 8);
            Array.Copy(SealHead, 26, sealHeader.deletetime, 0, 6);

            sealHeader.whydelete = SealHead[27];

            Array.Copy(SealHead, 28, sealHeader.sealpassname, 0, 4);

            sealHeader.inch3_4 = SealHead[32];
            sealHeader.morestatus = SealHead[33];
            sealHeader.extentlink = SealHead[34];

            result = new byte[2];
            Array.Copy(SealHead, 32 + 3, result, 0, 2);  // offset = 5
            if (BitConverter.IsLittleEndian)
                Array.Reverse(result);
            sealHeader.width_pixel = BitConverter.ToUInt16(result, 0);

            result = new byte[2];
            Array.Copy(SealHead, 34 + 3, result, 0, 2);  // offset = 5
            if (BitConverter.IsLittleEndian)
                Array.Reverse(result);
            sealHeader.height_pixel = BitConverter.ToUInt16(result, 0);

            sealHeader.passtype = SealHead[36 + 3];

            if (SealHead.Count<byte>() > 37 + 3)
            {
                sealHeader.sealExtent = new();

                result = new byte[2];
                Array.Copy(SealHead, 37 + 3, result, 0, 2);  // offset = 5
                if (BitConverter.IsLittleEndian)
                    Array.Reverse(result);
                sealHeader.sealExtent.totalsite = BitConverter.ToUInt16(result, 0);

                result = new byte[2];
                Array.Copy(SealHead, 39 + 3, result, 0, 2);  // offset = 5
                if (BitConverter.IsLittleEndian)
                    Array.Reverse(result);
                sealHeader.sealExtent.bysite = BitConverter.ToUInt16(result, 0);

                Array.Copy(SealHead, 40 + 3, sealHeader.sealExtent.lossdate, 0, 8);
                Array.Copy(SealHead, 48 + 3, sealHeader.sealExtent.losstime, 0, 6);
                Array.Copy(SealHead, 54 + 3, sealHeader.sealExtent.res, 0, 14);
                Array.Copy(SealHead, 68 + 3, sealHeader.sealExtent.res, 0, 4);

                sealHeader.sealExtent.nMaxVer = SealHead[69 + 3];
                sealHeader.sealExtent.acctype = SealHead[70 + 3];
                sealHeader.sealExtent.morestatus1 = SealHead[71 + 3];
                sealHeader.sealExtent.acctype = SealHead[72 + 3];
            }

            return sealHeader;
        }

        public OneSeal ToOneSeal()
        {
            OneSeal oneSeal = new();
            oneSeal.AccountNum = AccountNum;
            oneSeal.SealNum = SealNum;
            oneSeal.RecBuf = RecBuf;
            oneSeal.SealHeader = ToSealHeader();
            oneSeal.ImageBuf = ImageBuf;

            return oneSeal;
        }
    }


    public class OneSeal
    {
        public Int64 Id { get; set; }

        [Column("AccountNum")]
        [StringLength(30)]
        [Unicode(false)]
        public string AccountNum { get; set; }

        [Column("SealNum")]
        public int SealNum { get; set; }

        [Column("RecBuf")]
        public byte[] RecBuf { get; set; }

        //public byte[] SealHead { get; set; }

        public SealHeader SealHeader { get; set; }

        public byte[] ImageBuf { get; set; }

        public int bRemote { get; set; } = 0;
    }


    public class SealHeader
    {
        public Int64 Id { get; set; }

        public byte sealtype { get; set; }   // 0 bit = 刪除保留
                                             // 1 bit = 印鑑掛失
                                             // 2 bit = 主管核可
                                             // 3 bit = 刪除不保留
                                             // 4 bit ──┐
                                             // 5 bit     ├─ 式號
                                             // 6 bit ──┘
                                             // 7 bit = 授權印章
        public long sealsize { get; set; }   // 該印鑑大小
        public byte[] nimark/*[6]*/{ get; set; }  // NIDBMS
        public byte compresstype { get; set; } // 壓縮方式 // save 2
        public byte sitebysite { get; set; }   // 幾式憑幾式
        public byte menusealqty { get; set; }  // MENU 印鑑數
        public byte entrymode { get; set; }  //20030417 建檔型態 //old name: no_use
                                             //bit 0-->身分證建檔
                                             //bit 1-->開戶文件(上海) 20080121 //文件建檔(未用)
                                             //bit 2-->客戶開戶本人相片
                                             //bit 3-->護照
                                             //bit 4-->聯徵(上海) 20080121
                                             //bit 5-6: no use
                                             //bit 7-->加密
        public byte sealscale { get; set; }    // MENU 時是否為原比例大小, '1' 為是
        public byte inputtype { get; set; }    // 印鑑建檔類別, 如新建, 更正等
        public byte mangerpass { get; set; }   // 主管已核
        public byte[] deletedate/*[8]*/{ get; set; }   // 刪除日期
        public byte[] deletetime/*[6]*/{ get; set; }   // 刪除時間
        public byte whydelete { get; set; }       // why 刪除(更新或直接刪除)
        public byte[] sealpassname/*[4]*/{ get; set; } // 核可者
        public byte inch3_4 { get; set; }    // low byte: 建檔為３" 或 ４" ; high byte: threshold value
        public byte morestatus { get; set; } // 為sealtype的延伸 //19990120
                                             // bit 0 = 確認
                                             // bit 1 = 是否使用通提戶分類
                                             // bit 2 = 是否通提戶
                                             // bit 3 = 是否待變更(需配合掛失bit) //20010130 開始使用 (v4.3)
                                             // bit 4-7 = 延伸式號(最高可達127式)
        public byte extentlink { get; set; } //是否使用extent buffer.未用到的bit不可挪作他用.
                                             //bit 0-->extent 40 bytes
                                             //bit 1-7 未使用,設為0
        public ushort width_pixel { get; set; }  // ||: (1/1000000)cm/pixel
        public ushort height_pixel { get; set; } // =: 同上.
        public byte passtype { get; set; } //各種動作之主管核可與否  0:動作未發生或已完成核可  1:動作發生後尚未核可
                                           // 0 bit = seal locked
                                           // 1 bit = add seal
                                           // 2 bit = update text
                                           // 3 bit = update text and image
                                           // 4 bit = unloss (NOTE: 掛失永不需核可)
                                           // 5 bit = delete reserve
                                           // 6 bit = delete no reserve
                                           // 7 bit = recover delete
                                           //# ifdef __SEALHD_V3
                                           //        //contain nothing
                                           //#else
        public SealExtent? sealExtent { get; set; } //40 bytes

    }


    public class SealExtent  //seal header extension: 40 bytes total
    {
        public Int64 Id { get; set; }

        public ushort totalsite { get; set; } //共幾式
        public ushort bysite { get; set; }    //憑幾式
        public byte[] lossdate/*[8]*/{ get; set; } //掛失日期(yyyymmdd)
        public byte[] losstime/*[6]*/{ get; set; } //掛失時間(hhmmss)
        public byte[] res/*[14]*/{ get; set; }     //保留 //res[0]已用於保留舊的sealtype狀態
                                                   //res[1]已用於保留舊的passtype狀態
        public byte[] begintime/*[4]*/{ get; set; } //啟用日期的時/分(上海商銀) 格式hhmm //20080307
        public byte nMaxVer { get; set; }  //20041007
                                           //bit 0-6: 舊版最大版本號 
                                           //bit 7: 是否有-1版
        public byte nVer { get; set; }  //20041007
                                        //bit 0-6: 自身版本號 
                                        //bit 7: -1版
        public byte acctype { get; set; }  //20040615 //竹企 00010001-活存 00010010-定存 00010011-國外14碼 00010100-國外15碼
        public byte morestatus1 { get; set; }  //sealtype的延伸(2) //20031029
                                               // bit 0 = 靜止戶
                                               // bit 1 = 不需核可(代為預先核可)
                                               // bit 2 = 轉籍前暫停使用(誠泰20050620) 舊信託轉新信託未核可(竹企20051207)
                                               // bit 3 = 圖檔已加浮水印 //20070927
                                               // bit 4 = 台北富邦引用共同印鑑 //20150813
                                               // bit 5 = 台北富邦舊版本註記失效 //20160323
                                               // bit 6 = 台北富邦日盛帳號 //20220624
                                               // bit 7 = 未使用,設為0

    }
}


/*
 * FIELD account TYPE ASCII LENGTH 14 KEY;
FIELD sealno TYPE INT KEY;
FIELD inpdate TYPE ASCII LENGTH 8;
FIELD inptime TYPE ASCII LENGTH 6;
FIELD date TYPE ASCII LENGTH 24;
FIELD user TYPE ASCII LENGTH 8;
  */


public class RecBuf
{
    int AccountNumLen = 14; // FIELD account TYPE ASCII LENGTH
    int SealNumLen = 4;
    int inpdateLen = 8;
    int inptimeLen = 6;
    int dateLen = 24;
    int userLen = 8;
}

