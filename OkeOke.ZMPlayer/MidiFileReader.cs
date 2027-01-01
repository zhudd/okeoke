using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Collections;
using System.Diagnostics;
using OkeOke.ZMPlayer;

//reference
//http://253.ccarh.org/handout/smf/#variable_length
//Outline of the Standard MIDI File Structure 

//http://home.roadrunner.com/~jgglatt/tech/midifile/tempo.htm
//Tempo

//http://www.devmaster.net/forums/archive/index.php/t-9163.html
//ticks and tempo

//http://cs.fit.edu/~ryan/cse4051/projects/midi/midi.html
//The MIDI File Format - MIDI File Structure 

//source code: Steganography V - Hiding Messages in MIDI Songs
//http://www.codeproject.com/KB/security/steganodotnet5.aspx


namespace OkeOke.ZMPlayer
{
   /// <summary>Analyse a MIDI file</summary>
   public class MidiFileReader
   {
      public static void ReadFile(String srcFileName, out String report, out LRCFile lrcFile, out TimeSpan mediaDuration)
      {
         lrcFile = new LRCFile();
         mediaDuration = TimeSpan.FromSeconds(0);

         int countProgramChange;
         long fileSize;

         FileStream srcFile = new FileStream(srcFileName, FileMode.Open, FileAccess.Read);
         BinaryReader srcReader = new BinaryReader(srcFile);

         report = String.Empty;
         fileSize = 0;
         countProgramChange = 0;
         int countNoteOff = 0;
         int countNoteOn = 0;
         int countAfterTouch = 0;
         int countChannelPressure = 0;
         int countControlChange = 0;
         int countPitchWheel = 0;
         int countSysEx = 0;
         int countNonMidi = 0;

         try
         {

            MidiFileHeader header = new MidiFileHeader();

            //Read type
            header.HeaderType = srcReader.ReadChars(4);
            header.DataLength = new byte[4];
            header.DataLength = srcReader.ReadBytes(4);

            if ((new String(header.HeaderType) != "MThd")
               || (header.DataLength[3] != 6))
            {
               srcReader.Close();
               throw new Exception("This is not a standard MIDI file!");
            }

            //These values are Int16, stored in reverse byte order
            header.FileType = (Int16)(srcReader.ReadByte() * 16 + srcReader.ReadByte());
            header.CountTracks = (Int16)(srcReader.ReadByte() * 16 + srcReader.ReadByte());

            //only consider positive value, if it's nagative, need more logic
            //http://cs.fit.edu/~ryan/cse4051/projects/midi/midi.html
            #region division
            //            <division> 
            //This defines the default unit of delta-time for this MIDI file. 
            //This is a 16-bit binary value, MSB first. 
            //This may be in either of two formats, depending on the value of MS bit: 

            //Bit: 15 14 ... 8 7 ... 0 
            //<division> 0 ticks per quarter note  
            //1 -frames/second ticks / frame  



            //bit 15 = 0: 
            //bits 0-14 
            //number of delta-time units in each a quarter-note. 

            //bit 15 = 1: 
            //bits 0-7
            //number of delta-time units per SMTPE frame 
            //bits 8-14
            //form a negative number, representing the number of SMTPE frames per second. Valid values correspond to those in the MTC Quarter Frame message. 

            //   -24 = 24 frames per second
            //   -25 = 25 frames per second
            //   -29 = 30 frames per second, drop frame
            //   -30 = 30 frames per second, non-drop frame
            #endregion
            header.Division = (Int16)(srcReader.ReadByte() * 256 + srcReader.ReadByte());

            //-------------------------------- Read Tracks

            MidiMessage midiMessage = new MidiMessage();
            midiMessage.MessageData = new byte[2];

            for (int track = 0; track < header.CountTracks; track++)
            {

               if (srcReader.BaseStream.Position == srcReader.BaseStream.Length)
               {
                  //no more tracks found
                  break;
               }

               //Read track header

               MidiTrackHeader th = new MidiTrackHeader();
               th.HeaderType = srcReader.ReadChars(4);
               if (new String(th.HeaderType) != "MTrk")
               {
                  //not a standard track - search the next track
                  while (srcReader.BaseStream.Position + 8 < srcReader.BaseStream.Length)
                  {
                     th.HeaderType = srcReader.ReadChars(4);
                     if (new String(th.HeaderType) == "MTrk")
                     {
                        break;
                     }
                  }
               }

               //Read the length field and convert it to Int32
               //srcReader.ReadInt32() returns a wrong value,
               //because of the reverse byte order					
               byte[] trackLength = srcReader.ReadBytes(4);

               th.DataLength = trackLength[3]
                  + trackLength[2] * 256
                  + trackLength[1] * 4096
                  + trackLength[0] * 65536;

               double currentTime = 0; //ms
               int msPerQuarterNote = 0; //tempo
               double msPerTicks = 0;// = msPerQuarterNote/header.Division

               LRCLine currentLine = null;

               long startOfTrack = srcReader.BaseStream.Position;
               bool isEndOfTrack = false;
               //while((srcReader.BaseStream.Position - startOfTrack) < th.DataLength){
               while (!isEndOfTrack)
               {

                  //Read the messages

                  /* 1st field: Time - variable length
                   * 2nd fiels: Message type and channel - 1 byte
                   *    The lower four bits contain channel (0-15),
                   *    the higher four bits contain the message type (8-F)
                   * 3rd and 4th field: Message parameters - 1 byte each */

                  //Read time
                  //http://253.ccarh.org/handout/smf/
                  //Outline of the Standard MIDI File Structure 
                  ReadVariableLengthValue(srcReader, out midiMessage.Time);
                  int delta = 0;
                  int multiply = 1;
                  for (int i = midiMessage.Time.Length - 1; i >= 0; i--)
                  {
                     int b = (midiMessage.Time[i] & 0x7f) >> (midiMessage.Time.Length - 1 - i);
                     if (i != 0)
                     {
                        b = (midiMessage.Time[i - 1] << (8 - (midiMessage.Time.Length - i)) & 0xff) + b;
                     }
                     delta += multiply * b;
                     multiply *= 256;
                  }
                  currentTime += delta * msPerTicks;
                  //Read type and channel
                  midiMessage.MessageType = srcReader.ReadByte();

                  if (midiMessage.MessageType == 0xFF)
                  { //non-MIDI event
                     byte name = srcReader.ReadByte();
                     int length = (int)ReadVariableLengthValue(srcReader, out midiMessage.MessageData);
                     byte[] bytes = srcReader.ReadBytes(length);

                     switch (name)
                     {
                        case 0x51:
                           //            FF 51 03 tt tt tt 
                           //Indicates a tempo change. The 3 data bytes of tt tt tt are the tempo in microseconds per quarter note. In other words, the microsecond tempo value tells you how long each one of your sequencer's "quarter notes" should be. For example, if you have the 3 bytes of 07 A1 20, then each quarter note should be 0x07A120 (or 500,000) microseconds long. 
                           //The MIDI header chunk contains a 16-bit value that gives the number of ticks per quarter note. (Ticks are the units measured by the delta-time values). This value is a constant over the whole file. Within the MIDI data stream are tempo meta-events, which contain a 24-bit value that give the number of microseconds per quarter note. Divide this one by the first one, and you get the number of microseconds per tick, which should be what you want. Note that the track may contain multiple tempo events, since the tempo frequently changes in the middle of a piece.
                           msPerQuarterNote = 0;
                           int m = 1;
                           for (int i = bytes.Length - 1; i >= 0; i--)
                           {
                              msPerQuarterNote += m * (int)bytes[i];
                              m *= 256;
                           }
                           msPerTicks = msPerQuarterNote / (double)header.Division;
                           break;

                        case 0x05:
                           if (length == 0 ||
                              (length == 1 && bytes[0] == '\r'))
                           {
                              if (currentLine == null)
                              {
                                 //insert an empty line
                                 currentLine = new LRCLine();
                                 TimeSpan currentTimeSpan = TimeSpan.FromMilliseconds(currentTime / 1000);
                                 lrcFile.Data[currentTimeSpan] = currentLine;
                                 currentLine.StartTime = currentTimeSpan;
                                 currentLine.Text = string.Empty;
                              }

                              //start a new line
                              currentLine = null;
                           }
                           else
                           {
                              string message = Encoding.ASCII.GetString(bytes);
                              Debug.WriteLine(string.Format("Time: {0} \tName: {1} \tMessage: {2}", currentTime, name, message));
                              TimeSpan currentTimeSpan = TimeSpan.FromMilliseconds(currentTime / 1000);
                              bool isNewLine = false;
                              if (currentLine == null)
                              {
                                 isNewLine = true;
                                 currentLine = new LRCLine();
                                 lrcFile.Data[currentTimeSpan] = currentLine;
                                 currentLine.StartTime = currentTimeSpan;
                              }

                              if (isNewLine)
                              {
                                 currentLine.Text = message;
                              }
                              else
                              {
                                 if (currentLine.StartTime == currentTimeSpan)
                                 {
                                    currentLine.Text += message;
                                 }
                                 else
                                 {
                                    if (currentLine.Words.Count == 0)
                                    {
                                       currentLine.Words[currentLine.StartTime] = new LRCWord();
                                       currentLine.Words[currentLine.StartTime].StartTime = currentLine.StartTime;
                                       currentLine.Words[currentLine.StartTime].Text = currentLine.Text;
                                       currentLine.Text = null;
                                    }

                                    if (currentLine.Words.ContainsKey(currentTimeSpan))
                                    {
                                       currentLine.Words[currentTimeSpan].Text += message;
                                    }
                                    else
                                    {
                                       currentLine.Words[currentTimeSpan] = new LRCWord();
                                       currentLine.Words[currentTimeSpan].StartTime = currentTimeSpan;
                                       currentLine.Words[currentTimeSpan].Text = message;
                                    }
                                 }
                              }
                           }
                           break;
                     }

                     countNonMidi++;

                     if ((name == 0x2F) && (length == 0))
                     { // End Of Track
                        mediaDuration = TimeSpan.FromMilliseconds(currentTime / 1000);
                        break; //continue with next track
                     }
                  }
                  else
                  {

                     //remove channel information by resetting the 4 lower bits
                     byte cleanMessageType = midiMessage.MessageType;
                     byte[] bitValues = { 1, 2, 4, 8 };
                     foreach (byte bitValue in bitValues)
                     {
                        if ((cleanMessageType & bitValue) > 0)
                        {
                           cleanMessageType = (byte)(cleanMessageType ^ bitValue);
                        }
                     }

                     switch (cleanMessageType)
                     {
                        case 0x80:
                           { //Note Off - Note and Velocity following
                              midiMessage.MessageData = srcReader.ReadBytes(2);
                              countNoteOff++;
                              break;
                           }
                        case 0x90:
                           { //Note On - Note and Velocity following
                              midiMessage.MessageData = srcReader.ReadBytes(2);
                              countNoteOn++;
                              break;
                           }
                        case 0xA0:
                           { //After Touch - Note and Pressure following
                              srcReader.ReadBytes(2);
                              countAfterTouch++;
                              break;
                           }
                        case 0xB0:
                           { //Control Change - Control and Value following
                              srcReader.ReadBytes(2);
                              countControlChange++;
                              break;
                           }
                        case 0xC0:
                           { //Program Change - Program following
                              midiMessage.MessageData = new byte[1] { srcReader.ReadByte() };
                              countProgramChange++;
                              break;
                           }
                        case 0xD0:
                           { //Channel Pressure - Value following
                              srcReader.ReadByte();
                              countChannelPressure++;
                              break;
                           }
                        case 0xE0:
                           { //Pitch Wheel - 14-bit value following
                              srcReader.ReadBytes(2);
                              countPitchWheel++;
                              break;
                           }
                        case 0xF0:
                           { //SysEx - no static length, read until end tag 0xF7 is found
                              byte b = 0;
                              //byte[] timeBytes = new byte[10];
                              //int counter = 0;
                              while (b != 0xF7)
                              {
                                 b = srcReader.ReadByte();
                                 //if (counter < 10)
                                 //{
                                 //   timeBytes[counter] = b;
                                 //}
                                 //counter++;
                              }
                              //if (counter == 9)
                              //{
                              //   int frameRateCode = (int)(timeBytes[5] >> 5);
                              //   int frameRate = 30;
                              //   switch (frameRateCode)
                              //   {
                              //      case 0:
                              //         frameRate = 24;
                              //         break;
                              //      case 1:
                              //         frameRate = 25;
                              //         break;
                              //      case 2:
                              //         frameRate = 30;
                              //         break;
                              //      case 3:
                              //         frameRate = 30;
                              //         break;
                              //   }
                              //   int hour = (int)(timeBytes[5] << 3 >> 3);
                              //   int min = (int)(timeBytes[6]);
                              //   int sec = (int)(timeBytes[7]);
                              //   int frm = (int)(timeBytes[8]);
                              //   int mil = (int)(1000 * frm / frameRate);

                              //   currentTimeCode = new TimeSpan(0, hour, min, sec, mil);
                              //   Debug.WriteLine(currentTimeCode.ToString());
                              //}
                              countSysEx++;
                              break;
                           }
                     }
                  } //else - MIDI message

               } //while() over messages

            }//for() over tracks

            //Fill return variables
            fileSize = srcFile.Length;
            report += "---- MIDI Messages ----\r\n";
            report += "Program Change: " + countProgramChange + "\r\n";
            report += "Note Off: " + countNoteOff + "\r\n";
            report += "Note On: " + countNoteOn + "\r\n";
            report += "After Touch: " + countAfterTouch + "\r\n";
            report += "Channel Pressure: " + countChannelPressure + "\r\n";
            report += "Control Change: " + countControlChange + "\r\n";
            report += "PitchWheel: " + countPitchWheel + "\r\n";
            report += "System Exclusive Messages: " + countSysEx + "\r\n";
            report += "Non-Midi Messages: " + countNonMidi + "\r\n";

         }
         catch (Exception ex)
         {
            throw new Exception("This is not a standard MIDI file!\r\n\r\n" + ex.ToString());
         }
         finally
         {
            srcReader.Close();
         }
      }

      private static long ReadVariableLengthValue(BinaryReader srcReader, out byte[] rawDataBuffer)
      {
         long returnValue;
         byte b;
         ArrayList allBytes = new ArrayList();

         //read the first byte
         returnValue = srcReader.ReadByte();
         allBytes.Add((byte)returnValue);

         if ((returnValue & 0x80) > 0)
         { //bit 7 is set: there are more bytes to read
            returnValue &= 0x7F; //remove bit 7 - it is only a not-the-last-one flag
            do
            {
               b = srcReader.ReadByte(); //read next byte
               allBytes.Add(b);
               //remove flag and append byte
               returnValue = (returnValue << 7) + (b & 0x7F);
            } while ((b & 0x80) > 0); //until bit-7 is not set
         }

         rawDataBuffer = (byte[])allBytes.ToArray(typeof(byte));
         return returnValue;
      }
   }

   /// <summary>Header of a MIDI file (MThd)</summary>
   public struct MidiFileHeader
   {
      /// <summary>char[4] - must be "MThd" (beginning of file)</summary>
      public char[] HeaderType;
      ///<summary>
      ///Length of the header data - must be 6.
      ///This value is an Int32 in Big Endian format (reverse byte order)
      ///</summary>
      public byte[] DataLength;
      /// <summary>
      /// Format of the file
      /// 0 (one track)
      /// 1 (multiple simultaneous
      /// 2 (multiple independent tracks)</summary>
      public Int16 FileType;
      /// <summary>Number of tracks</summary>
      public Int16 CountTracks;
      /// <summary>Pulses Per Quarter Note</summary>
      public Int16 Division;
   }

   /// <summary>Header of a MIDI track (MTrk)</summary>
   public struct MidiTrackHeader
   {
      /// <summary>char[4] - must be "MTrk" (beginning of track)</summary>
      public char[] HeaderType;
      ///<summary>
      ///Length in bytes of all messages in the track
      ///This value is stored in Big Endian format (reverse byte order)
      ///</summary>
      public Int32 DataLength;
   }

   /// <summary>Time, Type and Data of an event</summary>
   public struct MidiMessage
   {
      /// <summary>Delta time - variable-length field</summary>
      public byte[] Time;
      /// <summary>//higher 4 bits type, lower 4 bits channel</summary>
      public byte MessageType;
      /// <summary>One or two data bytes - SysEx (F0) messages can have more data bytes, but we don't need them</summary>
      public byte[] MessageData;

      /// <summary>Creates a new message from a template message</summary>
      /// <param name="template">Template for Time and Type</param>
      /// <param name="messageData">Value for the data bytes</param>
      public MidiMessage(MidiMessage template, byte[] messageData)
      {
         Time = template.Time;
         MessageType = template.MessageType;
         MessageData = messageData;
      }
   }
}
