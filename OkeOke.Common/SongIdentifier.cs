using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using System.IO;

namespace OkeOke.Common
{
    public class MediaFileIdentifier
    {
        const string guid = "AF83F410F6724f5390D6A975DCBABB9E";
        
        /// <summary>
        /// locateions of crc bytes, must ordered from small to big
        /// </summary>
        static int[] CRCByteLocations = new int[2] { 3, 11};

        static public Guid GetID(string fileName)
        {
            FileStream sf = new FileStream(fileName, FileMode.Open, System.Security.AccessControl.FileSystemRights.Read, FileShare.Read, 262148, FileOptions.None);
            BinaryReader br = new BinaryReader(sf);

            long fileLen = br.BaseStream.Length;
            long octFileLen = fileLen / 8;

            byte[] songSnip = new byte[2097152];//2*1024*1024
            byte[] sampling = new byte[2];

            if (fileLen < 2097152)//10*1024*1024
                br.Read(songSnip, 0, Convert.ToInt32( fileLen));
            else
            {

                for (int i = 0; i < 8; i++)
                {
                    //skip the first 128kB of header info
                    if (i == 0)
                    {
                        br.BaseStream.Seek(131072, SeekOrigin.Begin);
                    }
                    br.Read(songSnip, 262144 * i, 262144);
                    br.Read(sampling, 0, 2);

                    long pos = br.BaseStream.Seek(i * octFileLen + (octFileLen - 262144) * (Convert.ToInt32(sampling[0]) + Convert.ToInt32(sampling[1])) / 512, SeekOrigin.Begin);
                    if(fileLen <= pos + 262148)
                        br.BaseStream.Seek(- 262148, SeekOrigin.Current);
                }
            }
            br.Close();
            sf.Close();

            //System.Text.Encoding.ASCII.GetEncoder().GetBytes(guid.ToCharArray(), 0, guid.Length, songSnip, songSnip.Length / 2, true);           

            return new Guid(GetMd5Sum(songSnip));
        }

        static public Guid GetFullSongID(string fileName)
        {
            FileStream sf = new FileStream(fileName, FileMode.Open);
            BinaryReader br = new BinaryReader(sf);

            long fileLen = br.BaseStream.Length;
            byte[] songSnip = new byte[fileLen];
            br.Read(songSnip, 0, Convert.ToInt32(fileLen));

            br.Close();
            sf.Close();

            //System.Text.Encoding.ASCII.GetEncoder().GetBytes(guid.ToCharArray(), 0, guid.Length, songSnip, Convert.ToInt32(fileLen/2), true);

            return new Guid(GetMd5Sum(songSnip));
        }

        static public string GetMd5Sum(string str)
        {
            // First we need to convert the string into bytes, which
            // means using a text encoder.
            Encoder enc = System.Text.Encoding.Unicode.GetEncoder();

            // Create a buffer large enough to hold the string
            byte[] unicodeText = new byte[str.Length * 2];
            enc.GetBytes(str.ToCharArray(), 0, str.Length, unicodeText, 0, true);

            return MediaFileIdentifier.GetMd5Sum(unicodeText);
        }

        static public string GetMd5Sum(byte[] unicodeText)
        {
            // Now that we have a byte array we can ask the CSP to hash it
            MD5 md5 = new MD5CryptoServiceProvider();
            byte[] result = md5.ComputeHash(unicodeText);

            //get bits of crc code of result excuding byte index 3, 11
            //then insert the bit at index 3, 11
            byte[] crcbytes = MediaFileIdentifier.GetCRCBytes(result);
            int j = 0;
            foreach (int i in MediaFileIdentifier.CRCByteLocations)
            {
                result[i] = crcbytes[j];
                j++;
            }

            // Build the final string by converting each byte
            // into hex and appending it to a StringBuilder
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < result.Length; i++)
            {
                sb.Append(result[i].ToString("X2"));
            }
           
            // And return it
            return sb.ToString();
        }

        static public string GetMd5Sum(string fileName, bool isFileName)
        {
           if (!isFileName)
              return GetMd5Sum(fileName);

           FileStream sf = new FileStream(fileName, FileMode.Open);
           BinaryReader br = new BinaryReader(sf);

           long fileLen = br.BaseStream.Length;
           byte[] content = new byte[fileLen];
           br.Read(content, 0, Convert.ToInt32(fileLen));

           br.Close();
           sf.Close();

           return GetMd5Sum(content);
        }

        static public bool ValidateLID(Guid id)
        {
           return ValidateLIDString(id.ToString().Replace("-", ""));
        }

        static public bool ValidateLIDString(string lid)
        {
            //98628CE08D810B59373C48B01A3B38EE
            if (string.IsNullOrEmpty(lid) || lid.Length != 32)
            {
                return false;
            }

            byte[] bytes = new byte[16];
            for (int i = 0; i < 16; i++)
            {
                bytes[i] = Convert.ToByte(lid.Substring(i*2, 2), 16);
            }

            byte[] crcbytes = new byte[2];
            int j = 0;
            foreach (int i in MediaFileIdentifier.CRCByteLocations)
            {
                crcbytes[j] = bytes[i];
                j++;
            }

            byte[] actualCRCbytes = MediaFileIdentifier.GetCRCBytes(bytes);

            for (int i = 0; i < 2; i++)
            {
                if (crcbytes[i] != actualCRCbytes[i])
                {
                    return false;
                }
            }
            return true;
        }

        static public Guid GetInvalidateLID()
        {
           while (true)
           {
              Guid guid = Guid.NewGuid();
              if (!ValidateLID(guid))
              {
                 return guid;
              }
           }
        }

        /// <summary>
        /// get the first 4 bytes of 64bits crc checksum of bytes
        /// </summary>
        /// <param name="bytes"></param>
        /// <returns></returns>
        public static byte[] GetCRCBytes(byte[] bytes)
        {
            List<byte> partResult = new List<byte>(bytes);
            int j = 0;
            foreach (int i in MediaFileIdentifier.CRCByteLocations)
            {
                partResult.RemoveAt(i-j);
                j++;
            }

            long crcResult = MediaFileIdentifier.ComputeCRC(partResult.ToArray());
            byte[] crcBytes = System.BitConverter.GetBytes(crcResult);
            byte[] first2CRCBytes = new byte[2];
            int b1 = crcBytes[0] << 3 | crcBytes[1] >> 5;
            int b2 = crcBytes[0] >> 5 | crcBytes[1] << 3;

            first2CRCBytes[0] = System.BitConverter.GetBytes(b1)[0];
            first2CRCBytes[1] = System.BitConverter.GetBytes(b2)[0];
            
            return first2CRCBytes;
        }

        public static long ComputeCRC(byte[] val)
        {
            long crc;
            long q;
            byte c;
            crc = 0;
            for (int i = 0; i < val.Length; i++)
            {
                c = val[i];
                q = (crc ^ c) & 0x0f;
                crc = (crc >> 4) ^ (q * 0x1081);
                q = (crc ^ (c >> 4)) & 0xf;
                crc = (crc >> 4) ^ (q * 0x1081);
            }
            return crc;
        }
    }
}
