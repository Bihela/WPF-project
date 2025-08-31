using System;
using System.ServiceModel;

namespace DBBusiness
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("hey so like welcome to my business server");
            try
            {
                using (ServiceHost host = new ServiceHost(typeof(BusinessServer)))
                {
                    host.Faulted += (sender, e) => Console.WriteLine("ServiceHost entered Faulted state.");
                    host.Opening += (sender, e) => Console.WriteLine("Opening ServiceHost...");
                    host.Opened += (sender, e) => Console.WriteLine("ServiceHost opened successfully.");
                    host.Closed += (sender, e) => Console.WriteLine("ServiceHost closed.");

                    host.Open();
                    Console.WriteLine("System is onlinee!!!!!!!!!!!!!!");
                    Console.WriteLine("Press Enter to shut down the server...");
                    Console.ReadLine();
                    host.Close();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting server: {ex.Message}");
                if (ex.InnerException != null)
                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                Console.ReadLine();
            }
        }
    }
}