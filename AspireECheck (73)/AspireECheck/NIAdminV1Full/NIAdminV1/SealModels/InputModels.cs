using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NIAdminV1.SealModels
{
    /// <summary>
    /// Convert the byte array to a string representation, such as Base64 encoding. This is necessary because JSON only supports string values, not binary data.
    /// Create a JSON object that includes the byte array as a property. For example:
    /// jsonCopy code
    /// { 
    /// "name": "file.txt", 
    /// "data": "...Base64-encoded byte array..." 
    ///}
    /// </summary>
    public class UpdateSealISAM
    {
        public Int64 Id { get; set; }
        [Unicode(false)]
        public string AccountNum { get; set; }

        public int SealNum { get; set; }


        public byte[] RecBuf { get; set; }
        public byte[] SealHead { get; set; }
        public byte[] ImageBuf { get; set; }
        public int bReserve { get; set; } = 1;
        public int bRemote { get; set; } = 0;
    }

    public class UpdateSealISAMText
    {
        public Int64 Id { get; set; }
        [Unicode(false)]
        public string AccountNum { get; set; }

        public int SealNum { get; set; }

        public string strText { get; set; }

        public int bToPass { get; set; } = 0;
    }
}

