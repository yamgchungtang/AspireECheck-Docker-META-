using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace YTBUserInfo
{
    public static class Extension
    {
        public static BitArray ToBits(this byte b)
        {
            return new BitArray(new byte[]
            {
                b
            });
        }
        public static BitArray ToBits(this int b)
        {
            return new BitArray(new byte[]
            {
                Convert.ToByte(b)
            });
        }
        public static byte[] Slice(this byte[,] array, int row)
        {
            return array.SliceP(row).ToArray<byte>();
        }
        private static IEnumerable<byte> SliceP(this byte[,] array, int row)
        {
            for (int i = array.GetLowerBound(1); i <= array.GetUpperBound(1); i++)
            {
                yield return array[row, i];
            }
            yield break;
        }
        public static byte[] Offset(this byte[] array, int index)
        {
            return array.OffsetP(index).ToArray<byte>();
        }
        private static IEnumerable<byte> OffsetP(this byte[] array, int index)
        {
            for (int i = index; i <= array.Length; i++)
            {
                yield return array[i];
            }
            yield break;
        }
        public static void PasteTo(this byte[] source, ref byte[] target)
        {
            int len = (source.Length > target.Length) ? target.Length : source.Length;
            Array.Copy(source, 0, target, 0, len);
        }
        public static void Populate(this byte[,] target, int targetRow, byte[] source)
        {
            int len = (source.Length > target.GetUpperBound(1) + 1) ? (target.GetUpperBound(1) + 1) : source.Length;
            for (int i = 0; i < len; i++)
            {
                target[targetRow, i] = source[i];
            }
        }
        public static string CompareString(this byte[] a, byte[] b)
        {
            StringBuilder sb = new StringBuilder();
            a.ToList<byte>().ForEach(delegate (byte o)
            {
                sb.Append(o.ToString() + " ");
            });
            sb.Append("\r\n");
            b.ToList<byte>().ForEach(delegate (byte o)
            {
                sb.Append(o.ToString() + " ");
            });
            return sb.ToString();
        }
        public static byte[] TrimF(this byte[] array)
        {
            return array.TrimFP().ToArray<byte>();
        }
        private static IEnumerable<byte> TrimFP(this byte[] array)
        {
            for (int i = 0; i < array.Length; i++)
            {
                if (array[i] != 15 && array[i] != 0)
                {
                    yield return array[i];
                }
            }
            yield break;
        }
    }
}
