using DBServer;
using System;
using System.Runtime.CompilerServices;
using System.ServiceModel;
using System.Threading;

namespace DBBusiness
{
    [ServiceBehavior(ConcurrencyMode = ConcurrencyMode.Multiple, UseSynchronizationContext = false)]
    internal class BusinessServer : BusinessServerInterface
    {
        private readonly DataServerInterface foob;
        private uint LogNumber = 0;

        public BusinessServer()
        {
            var tcp = new NetTcpBinding
            {
                Security = { Mode = SecurityMode.None },
                MaxReceivedMessageSize = 2147483647,
                MaxBufferSize = 2147483647,
                ReceiveTimeout = TimeSpan.FromMinutes(10),
                SendTimeout = TimeSpan.FromMinutes(10),
                OpenTimeout = TimeSpan.FromMinutes(10),
                CloseTimeout = TimeSpan.FromMinutes(10)
            };
            var foobFactory = new ChannelFactory<DataServerInterface>(tcp, "net.tcp://localhost:8100/DataService");
            foob = foobFactory.CreateChannel();
        }

        [MethodImpl(MethodImplOptions.Synchronized)]
        private void Log(string logString)
        {
            LogNumber++;
            Console.WriteLine($"Log #{LogNumber}: {logString}");
        }

        public int GetNumEntries()
        {
            Log("GetNumEntries called.");
            try
            {
                int numEntries = foob.GetNumEntries();
                Log($"Number of entries: {numEntries}");
                return numEntries;
            }
            catch (Exception ex)
            {
                Log($"Error in GetNumEntries: {ex.Message}");
                throw;
            }
        }

        public void GetValuesForEntry(int index, out uint acctNo, out uint pin, out int bal, out string fName, out string lName)
        {
            Log($"GetValuesForEntry called with index {index}.");
            try
            {
                foob.GetValuesForEntry(index, out acctNo, out pin, out bal, out fName, out lName);
                Log($"Values retrieved: Account No: {acctNo}, Name: {fName} {lName}, Balance: {bal}");
            }
            catch (Exception ex)
            {
                Log($"Error in GetValuesForEntry: {ex.Message}");
                throw new FaultException<IndexOutOfRangeFault>(
                    new IndexOutOfRangeFault { Issue = $"Invalid index {index}. Must be between 0 and {GetNumEntries() - 1}." },
                    ex.Message);
            }
        }

        public void SearchByLastName(string lastName, out uint acctNo, out uint pin, out int bal, out string fName, out int index, out string lName)
        {
            Log($"SearchByLastName called with last name {lastName}.");
            acctNo = 0;
            pin = 0;
            bal = 0;
            fName = "";
            lName = "";
            index = -1;

            if (string.IsNullOrWhiteSpace(lastName))
            {
                Log("Search failed: Last name is empty.");
                throw new FaultException("Last name cannot be empty.");
            }

            int numEntries = foob.GetNumEntries();
            var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20)); 
            try
            {
                for (int i = 0; i < numEntries; i++)
                {
                    cts.Token.ThrowIfCancellationRequested();
                    try
                    {
                        foob.GetValuesForEntry(i, out uint tempAcctNo, out uint tempPin, out int tempBal, out string tempFName, out string tempLName);
                        if (tempLName.ToLower().Contains(lastName.ToLower()))
                        {
                            acctNo = tempAcctNo;
                            pin = tempPin;
                            bal = tempBal;
                            fName = tempFName;
                            lName = tempLName;
                            index = i;
                            Log($"Match found: Account No: {acctNo}, Name: {fName} {lName}, Balance: {bal}, Index: {index}");
                            return;
                        }
                    }
                    catch (CommunicationException ex)
                    {
                        Log($"Communication error in SearchByLastName at index {i}: {ex.Message}");
                        throw;
                    }
                }
                Log($"No match found for last name {lastName}.");
                throw new FaultException($"Search result not available for last name {lastName}.");
            }
            catch (OperationCanceledException)
            {
                Log($"Search timed out for last name {lastName}.");
                throw new FaultException($"Search result not available for last name {lastName} due to timeout after 20 seconds.");
            }
            catch (Exception ex)
            {
                Log($"Error in SearchByLastName: {ex.Message}");
                throw;
            }
            finally
            {
                cts.Dispose();
            }
        }
    }
}