using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using System.IO;

namespace OkeOke.Net
{
   [MessageContract]
   class StreamData
   {
#if !SILVERLIGHT
      [MessageHeader]
#else
      //[MessageParameter]
#endif
      public string FileName;

#if !SILVERLIGHT
      [MessageHeader]
#else
      //[MessageParameter]
#endif
      public long ZipLength;

      [MessageBodyMember]
      public Stream Stream;
   }
}
