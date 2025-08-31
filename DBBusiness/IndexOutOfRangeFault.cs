using System.Runtime.Serialization;

namespace DBBusiness
{
    [DataContract]
    public class IndexOutOfRangeFault
    {
        [DataMember]
        public string Issue { get; set; }
    }
}