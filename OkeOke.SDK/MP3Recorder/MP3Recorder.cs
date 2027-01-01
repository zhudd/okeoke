using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Diagnostics;
using Yeti.MMedia;
using Yeti.MMedia.Mp3;
using WaveLib;
using System.Threading;

namespace OkeOke.SDK
{
    public class MP3Recorder : IDisposable
    {
        public bool IsRunning { get { return _recorder != null; } }

        public string FileName { get { return _mp3FileName; } }

        public uint BitRate = 128;

        //public bool RecordingCancelled { get; set; }

        private WaveInRecorder _recorder;
        private MemoryStream _recorderOutputStream = null;
        private string _mp3FileName = null;
        private byte[] _recordBuffer;

        private bool _maxBufferReached = false;

        private void DataArrived(IntPtr data, int size)
        {
           try
           {
              if (_maxBufferReached)
                 return;

              if (_recordBuffer == null || _recordBuffer.Length < size)
                 _recordBuffer = new byte[size];
              System.Runtime.InteropServices.Marshal.Copy(data, _recordBuffer, 0, size);
              _recorderOutputStream.Write(_recordBuffer, 0, _recordBuffer.Length);

              Debug.WriteLine(_recorderOutputStream.Length.ToString());

              //force to stop after record 256MB of data
              //TODO: check how long that takes ~20min
              if (_recorderOutputStream.Length > 1024 * 1024 * 256)
                 _maxBufferReached = true;
           }
           catch (Exception)
           {
              Stop();
           }
        }

        public void Stop()
        {
            WaveFormat m_Format = new WaveFormat(44100, 16, 2);
            if (_recorder != null)
            {
                try
                {
                    // chunksize is length of wave data and the header.
                    long chunksize = _recorderOutputStream.Length + 36;

                    // writing wave header and data
                    //System.IO.BinaryWriter bw = new BinaryWriter(fs);
                    MemoryStream ms = new MemoryStream();
                    System.IO.BinaryWriter bw = new BinaryWriter(ms);

                    WriteChars(bw, "RIFF");
                    bw.Write((int)chunksize);
                    WriteChars(bw, "WAVEfmt ");
                    bw.Write((int)16);
                    bw.Write(m_Format.wFormatTag);
                    bw.Write(m_Format.nChannels);
                    bw.Write(m_Format.nSamplesPerSec);
                    bw.Write(m_Format.nAvgBytesPerSec);
                    bw.Write(m_Format.nBlockAlign);
                    bw.Write(m_Format.wBitsPerSample);
                    WriteChars(bw, "data");
                    bw.Write(_recorderOutputStream.Length);
                    byte[] buffer = new byte[1048576];
                    _recorderOutputStream.Seek(0, SeekOrigin.Begin);
                    int length = 1;
                    while (length > 0)
                    {
                       length = _recorderOutputStream.Read(buffer, 0, 1048576);
                       bw.Write(buffer, 0, length);
                    }
                    //out of mem exception could throw
                    //bw.Write(_recorderOutputStream.ToArray());

                    //write to wave file
                    //System.IO.BinaryWriter bw2 = new BinaryWriter(_mp3FileStream);
                    //bw2.Write(ms.ToArray());

                    //convert to mp3
                    WriteToMP3FileAsync(_mp3FileName, new WaveStream(ms));

                    //bw.Close();
                    //bw2.Close();
                    _recorder.Dispose();
                }
                catch { throw; }
                finally
                {
                    _recorder = null;
                }
            }
        }

        private void WriteChars(BinaryWriter wrtr, string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = (char)text[i];
                wrtr.Write(c);
            }
        }

        public void Start(string fileName)
        {
            if (_recorder != null)
            {
                throw (new Exception("Recorder is running, please to stop it before try again."));
            }

            if (File.Exists(fileName))
            {
                throw (new Exception("Failed to create MP3 file. File already exists!"));
            }

            //Stop();
            
            try
            {
                // create a new file and wave recorder
                _mp3FileName = fileName;
                _recorderOutputStream = new MemoryStream();
                WaveFormat fmt = new WaveFormat(44100, 16, 2);
                _recorder = new WaveInRecorder(Int16.Parse("-1"), fmt, 65536, 3, new BufferDoneEventHandler(DataArrived));
                _maxBufferReached = false;
            }
            catch
            {
                Stop();
                throw;
            }
        }

        public void Cancel()
        {
            try 
            {
               if (_recorder != null)
               {
                  _recorder.Dispose();
                  _recorder = null;
               }
            }
            catch(Exception ex)
            {
                Debug.WriteLine(ex.Message + ex.StackTrace);
            }
        }

        public void Dispose()
        {
           if (_recorder != null)
           {
              this.Cancel();
           }
        }

        private void WriteToMP3FileAsync(string fileName, WaveStream waveStream)
        {
           Thread thread = new Thread(WriteToMP3FileWorker);
           thread.Start((object)(new object[]{fileName, waveStream}));
        }

        private void WriteToMP3FileWorker(object parameters)
        {
            object[] args = (object[])parameters;
            WriteToMP3File(args[0] as string, args[1] as WaveStream);
        }

        private void WriteToMP3File(string fileName, WaveStream waveStream)
        {
           Mp3WriterConfig mp3Config = new Mp3WriterConfig(new WaveLib.WaveFormat(44100, 16, 2),
              new Yeti.Lame.BE_CONFIG(new WaveLib.WaveFormat(44100, 16, 2), BitRate == 0 ? 128 : BitRate));
            try
            {
               string path = Path.GetDirectoryName(Path.GetFullPath(fileName));
               if (!Directory.Exists(path))
                  Directory.CreateDirectory(path);

                Mp3Writer writer = new Mp3Writer(new FileStream(fileName, FileMode.Create), mp3Config);
                try
                {
                   byte[] buff = new byte[writer.OptimalBufferSize];
                   int read = 0;
                   int actual = 0;
                   long total = waveStream.Length;

                   while ((read = waveStream.Read(buff, 0, buff.Length)) > 0)
                   {
                      writer.Write(buff, 0, read);
                      actual += read;
                   }
                }                
                finally
                {
                    writer.Close();
                }
            }
            finally
            {
                waveStream.Close();
            }
        }
    }
}
