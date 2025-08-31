using System.ServiceModel;

namespace DBBusiness
{
    [ServiceContract]
    public interface BusinessServerInterface
    {
        [OperationContract]
        int GetNumEntries();

        [OperationContract]
        [FaultContract(typeof(IndexOutOfRangeFault))]
        void GetValuesForEntry(int index, out uint acctNo, out uint pin, out int bal, out string fName, out string lName);

        [OperationContract]
        void SearchByLastName(string lastName, out uint acctNo, out uint pin, out int bal, out string fName, out int index, out string lName);
    }
}