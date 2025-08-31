using DBBusiness;
using System;
using System.ServiceModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace DBClient
{
    public partial class MainWindow : Window
    {
        private ChannelFactory<BusinessServerInterface> chanFactory;
        private BusinessServerInterface foob;

        private delegate void SearchDelegate(string lastName, out uint acctNo, out uint pin, out int bal, out string fName, out int index, out string lName);

        public MainWindow()
        {
            InitializeComponent();
            try
            {
                var tcp = new NetTcpBinding
                {
                    MaxReceivedMessageSize = 2147483647,
                    MaxBufferSize = 2147483647,
                    ReceiveTimeout = TimeSpan.FromMinutes(10),
                    SendTimeout = TimeSpan.FromMinutes(10),
                    OpenTimeout = TimeSpan.FromMinutes(10),
                    CloseTimeout = TimeSpan.FromMinutes(10),
                    Security = { Mode = SecurityMode.None }
                };
                chanFactory = new ChannelFactory<BusinessServerInterface>(tcp, "net.tcp://localhost:8200/BusinessService");
                foob = chanFactory.CreateChannel();
                NoItems.Content = "Total Items: " + foob.GetNumEntries();
                LoadData(0);
                IndexBox.Text = "0";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Initialization error: {ex.Message}");
            }
        }

        private void IndexButton_OnClick(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(IndexBox.Text, out var index))
            {
                LoadData(index);
            }
            else
            {
                MessageBox.Show($"\"{IndexBox.Text}\" is not a valid integer...");
            }
        }

        private async void SearchButton_OnClick(object sender, RoutedEventArgs e)
        {
            try
            {
                string lastName = SearchBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(lastName))
                {
                    MessageBox.Show("Please enter a valid last name.");
                    return;
                }
                if (!System.Text.RegularExpressions.Regex.IsMatch(lastName, @"^[a-zA-Z]+$"))
                {
                    MessageBox.Show("Last name must contain only letters.");
                    return;
                }

                SetGuiWaitingState(true);

                SearchDelegate searchDel = foob.SearchByLastName;
                var asyncResult = searchDel.BeginInvoke(lastName, out _, out _, out _, out _, out _, out _, null, null);

                var task = Task.Factory.FromAsync(asyncResult, ar => searchDel.EndInvoke(out uint resultAcctNo, out uint resultPin, out int resultBal, out string resultFName, out int resultIndex, out string resultLName, ar));
                if (!await Task.Run(() => task.Wait(TimeSpan.FromSeconds(30))))
                {
                    Dispatcher.Invoke(() =>
                    {
                        SetGuiWaitingState(false);
                        MessageBox.Show("Search timed out after 30 seconds.");
                    });
                    return;
                }

                if (task.Exception != null)
                {
                    Dispatcher.Invoke(() =>
                    {
                        SetGuiWaitingState(false);
                        MessageBox.Show($"Search error: {task.Exception.InnerException?.Message}");
                    });
                    return;
                }

                searchDel.EndInvoke(out uint acctNo, out uint pin, out int bal, out string fName, out int index, out string lName, asyncResult);
                Dispatcher.Invoke(() =>
                {
                    FirstName.Text = fName;
                    LastName.Text = lName;
                    Balance.Text = bal.ToString("C");
                    AcctNo.Text = acctNo.ToString();
                    Pin.Text = pin.ToString("D4");
                    IndexBox.Text = index.ToString();
                    SetGuiWaitingState(false);
                });
            }
            catch (FaultException ex)
            {
                Dispatcher.Invoke(() =>
                {
                    SetGuiWaitingState(false);
                    MessageBox.Show($"Search failed: {ex.Message}");
                });
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    SetGuiWaitingState(false);
                    MessageBox.Show($"Search error: {ex.Message}");
                });
            }
        }

        private void SetGuiWaitingState(bool waiting)
        {
            Dispatcher.Invoke(() =>
            {
                FirstName.IsReadOnly = waiting;
                LastName.IsReadOnly = waiting;
                Balance.IsReadOnly = waiting;
                AcctNo.IsReadOnly = waiting;
                Pin.IsReadOnly = waiting;
                IndexButton.IsEnabled = !waiting;
                SearchButton.IsEnabled = !waiting;
                SearchProgress.IsIndeterminate = waiting;
            });
        }

        private void LoadData(int index)
        {
            try
            {
                if (foob is ICommunicationObject channel && channel.State == CommunicationState.Faulted)
                {
                    channel.Close();
                    foob = chanFactory.CreateChannel();
                }

                foob.GetValuesForEntry(index, out uint acctNo, out uint pin, out int bal, out string fName, out string lName);

                FirstName.Text = fName;
                LastName.Text = lName;
                Balance.Text = bal.ToString("C");
                AcctNo.Text = acctNo.ToString();
                Pin.Text = pin.ToString("D4");
            }
            catch (FaultException<IndexOutOfRangeFault> exception)
            {
                MessageBox.Show(exception.Detail.Issue);
            }
            catch (CommunicationException ex)
            {
                MessageBox.Show($"Communication error: {ex.Message}");
                if (foob is ICommunicationObject channel)
                {
                    try { channel.Close(); } catch { }
                    foob = chanFactory.CreateChannel();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading data: {ex.Message}");
            }
        }
    }
}