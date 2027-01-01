using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.ZMPlayer
{
    [DataContract]
    public class AudioFilters
    {
        [DataMember]
        public string Equalizer { get; set; }

        [DataMember]
        public float PitchOffset { get; set; }

        [DataMember]
        public bool Enable51Audio { get; set; }
    }
}
