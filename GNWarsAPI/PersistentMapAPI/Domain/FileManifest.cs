using System.Collections.Generic;
using System.Runtime.Serialization;

namespace PersistentMapAPI.Domain
{
    [DataContract]
    public class FileManifest
    {
        [DataMember]
        public string Version { get; set; }
        
        [DataMember]
        public Dictionary<string, string> FileHashes { get; set; } = new Dictionary<string, string>();
    }
}
