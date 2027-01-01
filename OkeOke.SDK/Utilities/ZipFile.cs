using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.IO.Compression;

namespace OkeOke.SDK
{
    public class ZipFile
    {
        /// <summary>
        /// zip a file with size up to 2GB
        /// </summary>
        /// <param name="resFileName">name of the file to be zipped</param>
        /// <param name="targetFileName">name of the zip file to be created, if it's null, an auto name (resFileName.zip) will be used.</param>
        /// <returns>true if succeed, otherwise false</returns>
        public static bool Compress(string resFileName, ref string targetFileName)
        {
            if (string.IsNullOrEmpty(resFileName))
            {
                throw (new ArgumentNullException());
            }

            if (!File.Exists(resFileName))
            {
                throw (new Exception("Source file does not exist!"));
            }

            if (File.Exists(targetFileName))
            {
                throw (new Exception("Target file already existed!"));
            }

            if(string.IsNullOrEmpty(targetFileName))
            {
                targetFileName = resFileName + ".gzip";
            }

            bool isSuccess = true;

            try
            {
                using (FileStream sourceFile = File.OpenRead(resFileName))
                {
                    using (FileStream destinationFile = File.Create(targetFileName))
                    {
                        using (GZipStream unzip = new GZipStream(destinationFile, CompressionMode.Compress))
                        {
                            byte[] bytes = new byte[4096];
                            int n;
                            while ((n = sourceFile.Read(bytes, 0, bytes.Length)) != 0)
                            {
                                unzip.Write(bytes, 0, n);
                            }
                        }
                    }
                }
            }
            catch
            {
                isSuccess = false;
            }
           
            return isSuccess;
        }

        /// <summary>
        /// unzip a file to sdf file
        /// </summary>
        /// <param name="resFileName">ame of the file to be unzipped</param>
        /// <param name="targetFileName">name of the sdf file to be created, if it's null, an auto name (resFileName.sdf) will be used.</param>
        /// <returns>true if succeed, otherwise false</returns>
        public static bool Decompress(string resFileName, ref string targetFileName)
        {
            if (string.IsNullOrEmpty(resFileName))
            {
                throw (new ArgumentNullException());
            }

            if (!File.Exists(resFileName))
            {
                throw (new Exception("Source file does not exist!"));
            }

            if (File.Exists(targetFileName))
            {
                throw (new Exception("Target file already existed!"));
            }

            if (string.IsNullOrEmpty(targetFileName))
            {
                targetFileName = resFileName + ".sdf";
            }

            bool isSuccess = true;

            try
            {
                using (FileStream sourceFile = File.OpenRead(resFileName))
                {
                    using (FileStream destinationFile = File.Create(targetFileName))
                    {
                        using (GZipStream unzip = new GZipStream(sourceFile, CompressionMode.Decompress))
                        {
                            byte[] bytes = new byte[4096];
                            int n;
                            while ((n = unzip.Read(bytes, 0, bytes.Length)) != 0)
                            {
                                destinationFile.Write(bytes, 0, n);
                            }
                        }
                    }
                }
            }
            catch
            {
                isSuccess = false;
            }

            return isSuccess;
        }
    }
}
